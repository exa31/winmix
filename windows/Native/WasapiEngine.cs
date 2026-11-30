using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Threading;
using WinMix.Core;

namespace WinMix.Native
{
    public sealed class WasapiEngine : IDisposable
    {
        private static Guid WinMixEventContext = new("7A2B9F41-9C83-4E55-B712-638D8C9A1001");
        private static readonly TimeSpan Hysteresis = TimeSpan.FromSeconds(30);

        private readonly WinMixConfig _config;
        private readonly string _configPath;
        private readonly ConcurrentQueue<Action<EngineRuntimeState>> _commands = new();
        private readonly CancellationTokenSource _cts = new();
        private readonly Thread _thread;
        private readonly object _snapshotLock = new();
        private MixerSnapshot _latestSnapshot;

        public event Action<MixerSnapshot>? SnapshotUpdated;

        public WasapiEngine(WinMixConfig config, string configPath)
        {
            _config = config;
            _configPath = configPath;
            _latestSnapshot = new MixerSnapshot
            {
                AntiDuckingEnabled = config.AntiDuckingEnabled
            };

            _thread = new Thread(EngineLoop)
            {
                Name = "WinMix-WASAPI-Engine",
                IsBackground = true,
                Priority = ThreadPriority.AboveNormal
            };
            _thread.SetApartmentState(ApartmentState.MTA);
            _thread.Start();
        }

        public MixerSnapshot GetLatestSnapshot()
        {
            lock (_snapshotLock)
            {
                return _latestSnapshot;
            }
        }

        public void SetEndpointVolume(string endpointId, float gain)
            => _commands.Enqueue(st => st.PendingEndpointVolumes[endpointId] = Math.Clamp(gain, 0.0f, 1.0f));

        public void SetEndpointMute(string endpointId, bool muted)
            => _commands.Enqueue(st => st.PendingEndpointMutes[endpointId] = muted);

        public void SetAppVolume(string sessionKey, float gain)
            => _commands.Enqueue(st =>
            {
                _config.SetAppGain(sessionKey, gain);
                st.PendingAppVolumeKeys.Add(sessionKey);
                st.MarkConfigDirty();
            });

        public void SetAppMute(string sessionKey, bool muted)
            => _commands.Enqueue(st =>
            {
                _config.SetAppMute(sessionKey, muted);
                st.PendingAppMuteKeys.Add(sessionKey);
                st.MarkConfigDirty();
            });

        public void SetAppOutputEndpoint(string sessionKey, string? endpointId)
            => _commands.Enqueue(st =>
            {
                string? normalized = string.IsNullOrWhiteSpace(endpointId) ? null : endpointId.Trim();
                _config.SetAppOutput(sessionKey, normalized);
                st.PendingAppOutputKeys.Add(sessionKey);
                st.MarkConfigDirty();
                RemoveLastSeenOtherEndpoints(st.LastSeenGroups, sessionKey, normalized ?? st.LastDefaultEndpointId);
            });

        public void SetDefaultSystemEndpoint(string endpointId)
            => _commands.Enqueue(_ =>
            {
                if (!string.IsNullOrWhiteSpace(endpointId))
                {
                    AudioRouter.SetSystemDefaultEndpoint(endpointId);
                }
            });

        public void SetAntiDucking(bool enabled)
            => _commands.Enqueue(st =>
            {
                st.Ducking.AntiDuckingEnabled = enabled;
                _config.AntiDuckingEnabled = enabled;
                if (SyncRegistryDuckingPolicy(_config, enabled))
                {
                    st.RegistryChangedThisSession = true;
                    st.AudioServiceReloaded = false;
                }
                st.MarkConfigDirty();
            });

        public void SetTestingDucking(bool active)
            => _commands.Enqueue(st => st.Ducking.IsTestingDucking = active);

        public void OpenWindowsSoundRouting()
            => RegistryDuckingGuard.OpenWindowsUri("ms-settings:apps-volume");

        public void OpenCommunicationsPanel()
            => RegistryDuckingGuard.OpenCommunicationsPanel();

        public void OpenWindowsSoundSettings()
            => RegistryDuckingGuard.OpenWindowsUri("ms-settings:sound");

        public void ReloadWindowsAudioService()
            => _commands.Enqueue(st => st.PendingAudioServiceReload = true);

        public void Dispose()
        {
            _cts.Cancel();
            if (_thread.IsAlive)
            {
                _thread.Join(1500);
            }
            _cts.Dispose();
        }

        private void EngineLoop()
        {
            uint selfPid = unchecked((uint)Environment.ProcessId);
            var state = new EngineRuntimeState(_config.AntiDuckingEnabled);

            state.RegistryChangedThisSession = SyncRegistryDuckingPolicy(_config, state.Ducking.AntiDuckingEnabled);
            try { _config.SaveTo(_configPath); } catch { }

            IMMDeviceEnumerator? enumerator = null;
            RegisteredDuckHook? duckHook = null;

            try
            {
                var sw = Stopwatch.StartNew();
                double prevElapsed = sw.Elapsed.TotalSeconds;

                while (!_cts.IsCancellationRequested)
                {
                    double nowSec = sw.Elapsed.TotalSeconds;
                    float dt = (float)(nowSec - prevElapsed);
                    prevElapsed = nowSec;
                    DateTime utcNow = DateTime.UtcNow;

                    state.ClearPerTickPending();
                    while (_commands.TryDequeue(out var cmd))
                    {
                        cmd(state);
                    }

                    // Keep Registry UserDuckingPreference locked to Do Nothing (3) while Anti-Ducking is ON
                    if (state.Ducking.AntiDuckingEnabled)
                    {
                        uint? curPref = RegistryDuckingGuard.GetDuckingPreference();
                        if (!curPref.HasValue || curPref.Value != RegistryDuckingGuard.DuckingDoNothing)
                        {
                            if (RegistryDuckingGuard.SetDuckingPreference(RegistryDuckingGuard.DuckingDoNothing))
                            {
                                state.RegistryChangedThisSession = true;
                                state.AudioServiceReloaded = false;
                            }
                        }
                    }

                    if (state.PendingAudioServiceReload)
                    {
                        state.PendingAudioServiceReload = false;
                        if (state.Ducking.AntiDuckingEnabled)
                        {
                            _ = RegistryDuckingGuard.SetDuckingPreference(RegistryDuckingGuard.DuckingDoNothing);
                        }
                        if (RegistryDuckingGuard.ReloadAudioService())
                        {
                            state.AudioServiceReloaded = true;
                            state.RegistryChangedThisSession = false;
                            duckHook?.Dispose();
                            duckHook = null;
                            ReleaseCom(enumerator);
                            enumerator = null;
                            state.InstanceOptOutResults.Clear();
                            state.LastAppliedInstanceVols.Clear();
                            state.OsObservedPidRoutes.Clear();
                            Thread.Sleep(250);
                        }
                    }

                    if (enumerator == null)
                    {
                        Type? enumType = Type.GetTypeFromCLSID(ComIds.CLSID_MMDeviceEnumerator);
                        if (enumType != null)
                        {
                            enumerator = Activator.CreateInstance(enumType) as IMMDeviceEnumerator;
                        }
                    }

                    if (enumerator == null)
                    {
                        PublishSnapshot(new MixerSnapshot
                        {
                            AntiDuckingEnabled = state.Ducking.AntiDuckingEnabled,
                            WindowsDuckingPref = RegistryDuckingGuard.GetDuckingPreference(),
                            NeedsAudioServiceReload = state.RegistryChangedThisSession && !state.AudioServiceReloaded,
                            AudioServiceReloaded = state.AudioServiceReloaded,
                            ErrorMessage = "Gagal menginisialisasi WASAPI IMMDeviceEnumerator"
                        });
                        Thread.Sleep(250);
                        continue;
                    }

                    try
                    {
                        var (capturingPids, captureCallName, hfpCaptureDevice) =
                            ScanActiveCapturePids(enumerator, selfPid, state.ProcessCache);

                        string defaultEpId = GetDefaultRenderEndpointId(enumerator);
                        if (!string.IsNullOrEmpty(defaultEpId)
                            && (duckHook == null || !string.Equals(duckHook.EndpointId, defaultEpId, StringComparison.OrdinalIgnoreCase)))
                        {
                            duckHook?.Dispose();
                            duckHook = BindDuckNotification(enumerator, defaultEpId, state.DuckNotificationCounter);
                        }

                        var rawEndpoints = EnumerateActiveRenderEndpoints(enumerator, defaultEpId);
                        state.LastDefaultEndpointId = defaultEpId;

                        var validEndpointIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        foreach (var (id, _) in rawEndpoints) validEndpointIds.Add(id);
                        if (validEndpointIds.Count > 0 && _config.CleanOrphanedOutputs(validEndpointIds))
                        {
                            state.MarkConfigDirty();
                        }

                        ApplyPendingEndpointControls(rawEndpoints, state);

                        var endpointsOut = new List<AudioEndpointInfo>(rawEndpoints.Count);
                        var groups = new Dictionary<string, RuntimeGroup>(StringComparer.OrdinalIgnoreCase);

                        foreach (var (epId, dev) in rawEndpoints)
                        {
                            try
                            {
                                string epName = ReadFriendlyDeviceName(dev) ?? "Speakers";
                                var (masterGain, isMuted) = ReadEndpointVolumeAndMute(dev);
                                float epRawPeak = ReadEndpointPeak(dev);

                                float epScaled = isMuted ? 0.0f : MeterMath.DbScale(epRawPeak);
                                state.SmoothEndpointLevels.TryGetValue(epId, out var prevEp);
                                float smLvl = MeterMath.SmoothMeter(prevEp.Level, epScaled);
                                float smPk = MathF.Max(smLvl, prevEp.Peak * 0.96f);
                                state.SmoothEndpointLevels[epId] = (smLvl, smPk);

                                endpointsOut.Add(new AudioEndpointInfo
                                {
                                    Id = epId,
                                    Name = epName,
                                    IsDefault = string.Equals(epId, defaultEpId, StringComparison.OrdinalIgnoreCase),
                                    MasterGain = masterGain,
                                    IsMuted = isMuted,
                                    Level = smLvl,
                                    PeakHold = smPk
                                });

                                CollectEndpointSessions(
                                    dev,
                                    epId,
                                    epName,
                                    selfPid,
                                    capturingPids,
                                    state.ProcessCache,
                                    groups);
                            }
                            finally
                            {
                                ReleaseCom(dev);
                            }
                        }

                        // Detect live call (WhatsApp / Discord / Zoom / Mic Capture / Windows Comm Duck Notification)
                        var callNames = new List<string>();
                        if (!string.IsNullOrEmpty(captureCallName))
                        {
                            callNames.Add(captureCallName);
                        }

                        var activePids = new HashSet<uint>(capturingPids);
                        var activeEndpointsByKey = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                        foreach (RuntimeGroup grp in groups.Values)
                        {
                            foreach (uint p in grp.Pids) activePids.Add(p);
                            if (grp.IsActiveNow && !grp.IsSystemSounds && !activeEndpointsByKey.ContainsKey(grp.Key))
                            {
                                activeEndpointsByKey[grp.Key] = grp.EndpointId;
                            }
                            if (grp.IsCallApp && (grp.IsActiveNow || capturingPids.Overlaps(grp.Pids)))
                            {
                                if (!callNames.Contains(grp.DisplayName))
                                {
                                    callNames.Add(grp.DisplayName);
                                }
                            }
                        }

                        PruneDeadPidKeys(state.ProcessCache, activePids);
                        PruneDeadPidKeys(state.AppliedPidRoutes, activePids);
                        PruneDeadPidKeys(state.OsObservedPidRoutes, activePids);

                        int osCommCount = Volatile.Read(ref state.DuckNotificationCounter.ActiveCommSessions);
                        bool isCallActive = state.Ducking.IsTestingDucking
                            || callNames.Count > 0
                            || capturingPids.Count > 0
                            || osCommCount > 0;

                        string? activeCallApp = state.Ducking.IsTestingDucking
                            ? "Simulasi Call"
                            : (callNames.Count > 0
                                ? callNames[0]
                                : (capturingPids.Count > 0 || osCommCount > 0 ? "WhatsApp / Komunikasi" : null));

                        float duckMult = state.Ducking.Step(isCallActive, dt);

                        foreach (RuntimeGroup grp in groups.Values)
                        {
                            if (grp.IsActiveNow || (grp.IsCallApp && isCallActive))
                            {
                                state.LastSeenGroups[grp.GroupId] = utcNow;
                            }
                        }
                        RemoveExpiredHysteresis(state.LastSeenGroups, utcNow);

                        var ordered = new List<RuntimeGroup>(groups.Values);
                        ordered.Sort((a, b) =>
                        {
                            int sysCmp = a.IsSystemSounds.CompareTo(b.IsSystemSounds);
                            return sysCmp != 0 ? sysCmp : string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
                        });

                        var sessionsOut = new List<AudioSessionInfo>();
                        var liveInstanceIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                        int optOutOkCount = 0;
                        int optOutFailCount = 0;
                        int? lastOptOutHResult = null;
                        string? btHfpRenderName = null;

                        foreach (var ep in endpointsOut)
                        {
                            if (ep.IsDefault && DuckingController.IsBluetoothHandsFreeDeviceName(ep.Name))
                            {
                                btHfpRenderName = ep.Name;
                                break;
                            }
                        }

                        foreach (RuntimeGroup grp in ordered)
                        {
                            try
                            {
                                bool supersededByActive = !grp.IsActiveNow
                                    && !grp.IsSystemSounds
                                    && activeEndpointsByKey.TryGetValue(grp.Key, out string? activeEp)
                                    && !string.Equals(activeEp, grp.EndpointId, StringComparison.OrdinalIgnoreCase);

                                if (supersededByActive)
                                {
                                    state.LastSeenGroups.Remove(grp.GroupId);
                                    continue;
                                }

                                bool visible = grp.IsActiveNow
                                    || grp.IsSystemSounds
                                    || state.LastSeenGroups.ContainsKey(grp.GroupId);

                                if (!visible)
                                {
                                    continue;
                                }

                                if (btHfpRenderName == null
                                    && grp.IsActiveNow
                                    && DuckingController.IsBluetoothHandsFreeDeviceName(grp.EndpointName))
                                {
                                    btHfpRenderName = grp.EndpointName;
                                }

                                string? customOutputId = ApplyAndResolveAppOutput(grp, _config, validEndpointIds, state);

                                bool suppressDuckAdoption = state.Ducking.AntiDuckingEnabled
                                    && !grp.IsCallApp
                                    && (isCallActive || osCommCount > 0)
                                    && grp.ObservedVol < 0.35f;
                                float userGain = _config.GetAppGain(grp.Key)
                                    ?? AdoptInitialGain(grp.Key, suppressDuckAdoption ? 1.0f : grp.ObservedVol);
                                bool userMute = _config.GetAppMute(grp.Key) ?? AdoptInitialMute(grp.Key, grp.ObservedMute);

                                float syncedGain = userGain;
                                bool syncedMute = userMute;

                                foreach (SessionHandle sess in grp.Sessions)
                                {
                                    liveInstanceIds.Add(sess.InstanceId);

                                    if (!grp.IsCallApp && !grp.IsSystemSounds)
                                    {
                                        if (!state.InstanceOptOutResults.TryGetValue(sess.InstanceId, out int optHr))
                                        {
                                            optHr = sess.Ctrl2.SetDuckingPreference(true);
                                            state.InstanceOptOutResults[sess.InstanceId] = optHr;
                                        }
                                        if (optHr == 0)
                                        {
                                            optOutOkCount++;
                                        }
                                        else
                                        {
                                            optOutFailCount++;
                                            lastOptOutHResult = optHr;
                                        }
                                    }

                                    if (state.Ducking.AntiDuckingEnabled
                                        && !grp.IsCallApp
                                        && (isCallActive || osCommCount > 0)
                                        && sess.ChannelVol != null)
                                    {
                                        EnsureChannelsUnattenuated(sess.ChannelVol, WinMixEventContext);
                                    }

                                    bool needWriteVol = state.PendingAppVolumeKeys.Contains(grp.Key);
                                    bool needWriteMute = state.PendingAppMuteKeys.Contains(grp.Key);

                                    if (state.LastAppliedInstanceVols.TryGetValue(sess.InstanceId, out float prevApplied))
                                    {
                                        if (MathF.Abs(sess.CurrentOsVol - prevApplied) > 0.025f && !needWriteVol)
                                        {
                                            if (state.Ducking.ShouldLockRestore(
                                                sess.CurrentOsVol,
                                                syncedGain,
                                                grp.IsCallApp,
                                                isCallActive || osCommCount > 0))
                                            {
                                                needWriteVol = true;
                                            }
                                            else if (!isCallActive && MathF.Abs(duckMult - 1.0f) < 0.01f)
                                            {
                                                syncedGain = sess.CurrentOsVol;
                                                _config.SetAppGain(grp.Key, syncedGain);
                                                state.MarkConfigDirty();
                                            }
                                        }
                                    }

                                    if (sess.CurrentOsMute != syncedMute && !needWriteMute)
                                    {
                                        if (!isCallActive)
                                        {
                                            syncedMute = sess.CurrentOsMute;
                                            _config.SetAppMute(grp.Key, syncedMute);
                                            state.MarkConfigDirty();
                                        }
                                        else
                                        {
                                            needWriteMute = true;
                                        }
                                    }

                                    float desiredVol = state.Ducking.EffectiveVolume(syncedGain, grp.IsCallApp);
                                    if (needWriteVol || MathF.Abs(sess.CurrentOsVol - desiredVol) > 0.006f)
                                    {
                                        Guid ctx = WinMixEventContext;
                                        sess.SimpleVol.SetMasterVolume(desiredVol, ref ctx);
                                        state.LastAppliedInstanceVols[sess.InstanceId] = desiredVol;
                                    }
                                    else if (!state.LastAppliedInstanceVols.ContainsKey(sess.InstanceId))
                                    {
                                        state.LastAppliedInstanceVols[sess.InstanceId] = desiredVol;
                                    }

                                    if (needWriteMute || sess.CurrentOsMute != syncedMute)
                                    {
                                        Guid ctx = WinMixEventContext;
                                        sess.SimpleVol.SetMute(syncedMute, ref ctx);
                                    }
                                }

                                float finalEff = state.Ducking.EffectiveVolume(syncedGain, grp.IsCallApp);
                                bool isDucked = !state.Ducking.AntiDuckingEnabled
                                    && (isCallActive || state.Ducking.IsTestingDucking)
                                    && !grp.IsCallApp;

                                float rawScaled = syncedMute ? 0.0f : MeterMath.DbScale(grp.MaxPeak * finalEff);
                                state.SmoothAppLevels.TryGetValue(grp.GroupId, out var prevApp);
                                float smLvl = MeterMath.SmoothMeter(prevApp.Level, rawScaled);
                                float smPk = MathF.Max(smLvl, prevApp.Peak * 0.96f);
                                state.SmoothAppLevels[grp.GroupId] = (smLvl, smPk);

                                sessionsOut.Add(new AudioSessionInfo
                                {
                                    Key = grp.Key,
                                    DisplayName = grp.DisplayName,
                                    ExePath = grp.ExePath,
                                    EndpointId = grp.EndpointId,
                                    EndpointName = grp.EndpointName,
                                    CustomOutputEndpointId = customOutputId,
                                    UserGain = syncedGain,
                                    EffectiveGain = finalEff,
                                    Muted = syncedMute,
                                    Level = smLvl,
                                    PeakHold = smPk,
                                    IsCallApp = grp.IsCallApp,
                                    IsDucked = isDucked,
                                    IsSystemSounds = grp.IsSystemSounds
                                });
                            }
                            finally
                            {
                                grp.DisposeSessions();
                            }
                        }

                        PruneInstanceTracking(state.LastAppliedInstanceVols, state.InstanceOptOutResults, liveInstanceIds);

                        if (state.ConfigDirtySinceUtc.HasValue
                            && (utcNow - state.ConfigDirtySinceUtc.Value) >= TimeSpan.FromMilliseconds(300))
                        {
                            try { _config.SaveTo(_configPath); } catch { }
                            state.ConfigDirtySinceUtc = null;
                        }

                        string? hfpDevice = hfpCaptureDevice ?? btHfpRenderName;
                        bool needsReload = state.Ducking.AntiDuckingEnabled
                            && !state.AudioServiceReloaded
                            && (state.RegistryChangedThisSession || optOutFailCount > 0 || osCommCount > 0);

                        PublishSnapshot(new MixerSnapshot
                        {
                            Endpoints = endpointsOut,
                            Sessions = sessionsOut,
                            IsCallActive = isCallActive,
                            ActiveCallApp = activeCallApp,
                            AntiDuckingEnabled = state.Ducking.AntiDuckingEnabled,
                            IsTestingDucking = state.Ducking.IsTestingDucking,
                            WindowsDuckingPref = RegistryDuckingGuard.GetDuckingPreference(),
                            NeedsAudioServiceReload = needsReload,
                            AudioServiceReloaded = state.AudioServiceReloaded,
                            IsBluetoothHfpActive = !string.IsNullOrEmpty(hfpDevice),
                            BluetoothHfpDeviceName = hfpDevice,
                            OptOutOkCount = optOutOkCount,
                            OptOutFailCount = optOutFailCount,
                            LastOptOutHResult = lastOptOutHResult,
                            ErrorMessage = null
                        });
                    }
                    catch (Exception ex)
                    {
                        duckHook?.Dispose();
                        duckHook = null;
                        ReleaseCom(enumerator);
                        enumerator = null;

                        PublishSnapshot(new MixerSnapshot
                        {
                            AntiDuckingEnabled = state.Ducking.AntiDuckingEnabled,
                            WindowsDuckingPref = RegistryDuckingGuard.GetDuckingPreference(),
                            NeedsAudioServiceReload = state.RegistryChangedThisSession && !state.AudioServiceReloaded,
                            AudioServiceReloaded = state.AudioServiceReloaded,
                            ErrorMessage = $"WASAPI error: {ex.Message}"
                        });
                    }

                    double frameMs = (sw.Elapsed.TotalSeconds - nowSec) * 1000.0;
                    int sleepMs = (int)Math.Clamp(25.0 - frameMs, 4.0, 25.0);
                    Thread.Sleep(sleepMs);
                }
            }
            finally
            {
                if (state.ConfigDirtySinceUtc.HasValue)
                {
                    try { _config.SaveTo(_configPath); } catch { }
                }
                duckHook?.Dispose();
                ReleaseCom(enumerator);
            }
        }

        private float AdoptInitialGain(string key, float observed)
        {
            float clamped = Math.Clamp(observed, 0.0f, 1.0f);
            _config.SetAppGain(key, clamped);
            return clamped;
        }

        private bool AdoptInitialMute(string key, bool observed)
        {
            _config.SetAppMute(key, observed);
            return observed;
        }

        private void PublishSnapshot(MixerSnapshot snap)
        {
            lock (_snapshotLock)
            {
                _latestSnapshot = snap;
            }
            SnapshotUpdated?.Invoke(snap);
        }

        private static bool SyncRegistryDuckingPolicy(WinMixConfig config, bool antiDuckEnabled)
        {
            uint? current = RegistryDuckingGuard.GetDuckingPreference();
            uint target;

            if (antiDuckEnabled)
            {
                if (!config.OriginalWindowsDuckingPref.HasValue
                    && current.HasValue
                    && current.Value != RegistryDuckingGuard.DuckingDoNothing)
                {
                    config.OriginalWindowsDuckingPref = current.Value;
                }
                target = RegistryDuckingGuard.DuckingDoNothing;
            }
            else
            {
                target = config.OriginalWindowsDuckingPref ?? RegistryDuckingGuard.DuckingReduce80;
            }

            bool changed = !current.HasValue || current.Value != target;
            if (changed)
            {
                _ = RegistryDuckingGuard.SetDuckingPreference(target);
            }
            return changed;
        }

        private static string GetDefaultRenderEndpointId(IMMDeviceEnumerator enumerator)
        {
            IMMDevice? dev = null;
            try
            {
                if (enumerator.GetDefaultAudioEndpoint(EDataFlow.eRender, ERole.eMultimedia, out dev) == 0 && dev != null)
                {
                    if (dev.GetId(out string id) == 0)
                    {
                        return id ?? string.Empty;
                    }
                }
            }
            catch { }
            finally
            {
                ReleaseCom(dev);
            }
            return string.Empty;
        }

        private static List<(string Id, IMMDevice Device)> EnumerateActiveRenderEndpoints(
            IMMDeviceEnumerator enumerator,
            string defaultEpId)
        {
            var result = new List<(string Id, IMMDevice Device)>();
            IMMDeviceCollection? collection = null;
            try
            {
                if (enumerator.EnumAudioEndpoints(EDataFlow.eRender, ComIds.DEVICE_STATE_ACTIVE, out collection) != 0 || collection == null)
                {
                    return result;
                }
                if (collection.GetCount(out uint count) != 0)
                {
                    return result;
                }
                for (uint i = 0; i < count; i++)
                {
                    if (collection.Item(i, out IMMDevice? dev) == 0 && dev != null)
                    {
                        if (dev.GetId(out string id) == 0 && !string.IsNullOrEmpty(id))
                        {
                            result.Add((id, dev));
                        }
                        else
                        {
                            ReleaseCom(dev);
                        }
                    }
                }
            }
            finally
            {
                ReleaseCom(collection);
            }

            result.Sort((a, b) =>
            {
                bool aDef = string.Equals(a.Id, defaultEpId, StringComparison.OrdinalIgnoreCase);
                bool bDef = string.Equals(b.Id, defaultEpId, StringComparison.OrdinalIgnoreCase);
                return bDef.CompareTo(aDef);
            });
            return result;
        }

        private static void ApplyPendingEndpointControls(
            List<(string Id, IMMDevice Device)> endpoints,
            EngineRuntimeState state)
        {
            if (state.PendingEndpointVolumes.Count == 0 && state.PendingEndpointMutes.Count == 0)
            {
                return;
            }
            foreach (var (epId, dev) in endpoints)
            {
                bool hasVol = state.PendingEndpointVolumes.TryGetValue(epId, out float targetVol);
                bool hasMute = state.PendingEndpointMutes.TryGetValue(epId, out bool targetMute);
                if (!hasVol && !hasMute) continue;

                IAudioEndpointVolume? volIface = null;
                try
                {
                    Guid iid = typeof(IAudioEndpointVolume).GUID;
                    if (dev.Activate(ref iid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object raw) == 0)
                    {
                        volIface = raw as IAudioEndpointVolume;
                        if (volIface != null)
                        {
                            Guid ctx = WinMixEventContext;
                            if (hasVol) volIface.SetMasterVolumeLevelScalar(targetVol, ref ctx);
                            if (hasMute) volIface.SetMute(targetMute, ref ctx);
                        }
                    }
                }
                catch { }
                finally
                {
                    ReleaseCom(volIface);
                }
            }
        }

        private static string? ReadFriendlyDeviceName(IMMDevice dev)
        {
            IPropertyStore? store = null;
            try
            {
                if (dev.OpenPropertyStore(ComIds.STGM_READ, out store) == 0 && store != null)
                {
                    PropertyKey key = PropertyKey.DeviceFriendlyName;
                    if (store.GetValue(ref key, out PropVariant pv) == 0)
                    {
                        string? name = pv.GetStringAndClear();
                        if (!string.IsNullOrWhiteSpace(name))
                        {
                            return name.Trim();
                        }
                    }
                }
            }
            catch { }
            finally
            {
                ReleaseCom(store);
            }
            return null;
        }

        private static (float Volume, bool Muted) ReadEndpointVolumeAndMute(IMMDevice dev)
        {
            IAudioEndpointVolume? volIface = null;
            try
            {
                Guid iid = typeof(IAudioEndpointVolume).GUID;
                if (dev.Activate(ref iid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object raw) == 0)
                {
                    volIface = raw as IAudioEndpointVolume;
                    if (volIface != null)
                    {
                        float vol = volIface.GetMasterVolumeLevelScalar(out float v) == 0 ? v : 1.0f;
                        bool muted = volIface.GetMute(out bool m) == 0 && m;
                        return (vol, muted);
                    }
                }
            }
            catch { }
            finally
            {
                ReleaseCom(volIface);
            }
            return (1.0f, false);
        }

        private static float ReadEndpointPeak(IMMDevice dev)
        {
            IAudioMeterInformation? meter = null;
            try
            {
                Guid iid = typeof(IAudioMeterInformation).GUID;
                if (dev.Activate(ref iid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object raw) == 0)
                {
                    meter = raw as IAudioMeterInformation;
                    if (meter != null && meter.GetPeakValue(out float p) == 0)
                    {
                        return p;
                    }
                }
            }
            catch { }
            finally
            {
                ReleaseCom(meter);
            }
            return 0.0f;
        }

        private static (HashSet<uint> Pids, string? DetectedName, string? HfpDeviceName) ScanActiveCapturePids(
            IMMDeviceEnumerator enumerator,
            uint selfPid,
            Dictionary<uint, (string ExePath, string? FileDesc)> metaCache)
        {
            var pids = new HashSet<uint>();
            string? detectedName = null;
            string? hfpDeviceName = null;
            IMMDeviceCollection? collection = null;

            try
            {
                if (enumerator.EnumAudioEndpoints(EDataFlow.eCapture, ComIds.DEVICE_STATE_ACTIVE, out collection) != 0 || collection == null)
                {
                    return (pids, detectedName, hfpDeviceName);
                }
                if (collection.GetCount(out uint count) != 0)
                {
                    return (pids, detectedName, hfpDeviceName);
                }
                for (uint i = 0; i < count; i++)
                {
                    IMMDevice? dev = null;
                    IAudioSessionManager2? mgr = null;
                    IAudioSessionEnumerator? sessionEnum = null;
                    try
                    {
                        if (collection.Item(i, out dev) != 0 || dev == null) continue;
                        Guid mgrIid = typeof(IAudioSessionManager2).GUID;
                        if (dev.Activate(ref mgrIid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object rawMgr) != 0) continue;
                        mgr = rawMgr as IAudioSessionManager2;
                        if (mgr == null || mgr.GetSessionEnumerator(out sessionEnum) != 0 || sessionEnum == null) continue;
                        if (sessionEnum.GetCount(out int scount) != 0) continue;

                        bool deviceHasActiveCapture = false;
                        for (int s = 0; s < scount; s++)
                        {
                            IAudioSessionControl? ctrl = null;
                            try
                            {
                                if (sessionEnum.GetSession(s, out ctrl) != 0 || ctrl == null) continue;
                                if (ctrl.GetState(out AudioSessionState st) != 0 || st != AudioSessionState.Active) continue;
                                if (ctrl is not IAudioSessionControl2 ctrl2) continue;
                                if (ctrl2.IsSystemSoundsSession() == 0) continue;
                                if (ctrl2.GetProcessId(out uint pid) != 0 || pid == 0 || pid == selfPid) continue;

                                deviceHasActiveCapture = true;
                                pids.Add(pid);
                                if (detectedName == null)
                                {
                                    if (!metaCache.TryGetValue(pid, out var meta))
                                    {
                                        meta = ProcessMetadata.QueryProcessInfo(pid);
                                        metaCache[pid] = meta;
                                    }
                                    _ = ctrl.GetDisplayName(out string disp);
                                    _ = ctrl2.GetSessionIdentifier(out string sid);
                                    var identity = AppIdentity.Resolve(meta.ExePath, meta.FileDesc, disp, sid, isSystemSounds: false, isCapturingMic: true);
                                    detectedName = identity.DisplayName;
                                }
                            }
                            finally
                            {
                                ReleaseCom(ctrl);
                            }
                        }

                        if (deviceHasActiveCapture && hfpDeviceName == null)
                        {
                            string? devName = ReadFriendlyDeviceName(dev);
                            if (DuckingController.IsBluetoothHandsFreeDeviceName(devName))
                            {
                                hfpDeviceName = devName;
                            }
                        }
                    }
                    finally
                    {
                        ReleaseCom(sessionEnum);
                        ReleaseCom(mgr);
                        ReleaseCom(dev);
                    }
                }
            }
            finally
            {
                ReleaseCom(collection);
            }

            return (pids, detectedName, hfpDeviceName);
        }

        private static void CollectEndpointSessions(
            IMMDevice dev,
            string endpointId,
            string endpointName,
            uint selfPid,
            HashSet<uint> capturingPids,
            Dictionary<uint, (string ExePath, string? FileDesc)> metaCache,
            Dictionary<string, RuntimeGroup> groups)
        {
            IAudioSessionManager2? mgr = null;
            IAudioSessionEnumerator? sessionEnum = null;
            try
            {
                Guid mgrIid = typeof(IAudioSessionManager2).GUID;
                if (dev.Activate(ref mgrIid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object rawMgr) != 0) return;
                mgr = rawMgr as IAudioSessionManager2;
                if (mgr == null || mgr.GetSessionEnumerator(out sessionEnum) != 0 || sessionEnum == null) return;
                if (sessionEnum.GetCount(out int count) != 0) return;

                for (int i = 0; i < count; i++)
                {
                    IAudioSessionControl? ctrl = null;
                    bool transferredOwnership = false;
                    try
                    {
                        if (sessionEnum.GetSession(i, out ctrl) != 0 || ctrl == null) continue;
                        if (ctrl.GetState(out AudioSessionState st) != 0 || st == AudioSessionState.Expired) continue;
                        if (ctrl is not IAudioSessionControl2 ctrl2) continue;

                        bool isSys = ctrl2.IsSystemSoundsSession() == 0;
                        uint pid = ctrl2.GetProcessId(out uint p) == 0 ? p : 0;
                        if (!isSys && pid == selfPid) continue;

                        if (ctrl is not ISimpleAudioVolume simpleVol) continue;
                        float curVol = simpleVol.GetMasterVolume(out float v) == 0 ? v : 1.0f;
                        bool curMute = simpleVol.GetMute(out bool m) == 0 && m;
                        float peak = 0.0f;
                        if (ctrl is IAudioMeterInformation meter && meter.GetPeakValue(out float pk) == 0)
                        {
                            peak = pk;
                        }

                        (string ExePath, string? FileDesc) meta = (string.Empty, null);
                        if (!isSys && pid != 0)
                        {
                            if (!metaCache.TryGetValue(pid, out meta))
                            {
                                meta = ProcessMetadata.QueryProcessInfo(pid);
                                metaCache[pid] = meta;
                            }
                        }

                        _ = ctrl.GetDisplayName(out string disp);
                        _ = ctrl2.GetSessionIdentifier(out string sid);
                        string instId = ctrl2.GetSessionInstanceIdentifier(out string inst) == 0 && !string.IsNullOrEmpty(inst)
                            ? inst
                            : $"{endpointId}::pid.{pid}::{i}";

                        bool isCapturing = capturingPids.Contains(pid);
                        var identity = AppIdentity.Resolve(meta.ExePath, meta.FileDesc, disp, sid, isSys, isCapturing);

                        string groupId = $"{endpointId}::{identity.Key}";
                        bool isActiveNow = st == AudioSessionState.Active || peak > 0.001f;

                        if (!groups.TryGetValue(groupId, out RuntimeGroup? grp))
                        {
                            grp = new RuntimeGroup
                            {
                                Key = identity.Key,
                                GroupId = groupId,
                                Pid = pid,
                                DisplayName = identity.DisplayName,
                                ExePath = meta.ExePath,
                                EndpointId = endpointId,
                                EndpointName = endpointName,
                                IsCallApp = identity.IsCallApp,
                                IsSystemSounds = identity.IsSystemSounds,
                                ObservedVol = curVol,
                                ObservedMute = curMute
                            };
                            groups[groupId] = grp;
                        }

                        grp.IsActiveNow |= isActiveNow;
                        if (pid != 0) grp.Pids.Add(pid);
                        if (isCapturing) grp.IsCallApp = true;
                        if (peak > grp.MaxPeak) grp.MaxPeak = peak;

                        grp.Sessions.Add(new SessionHandle
                        {
                            InstanceId = instId,
                            Ctrl = ctrl,
                            Ctrl2 = ctrl2,
                            SimpleVol = simpleVol,
                            ChannelVol = ctrl as IChannelAudioVolume,
                            CurrentOsVol = curVol,
                            CurrentOsMute = curMute
                        });
                        transferredOwnership = true;
                    }
                    finally
                    {
                        if (!transferredOwnership)
                        {
                            ReleaseCom(ctrl);
                        }
                    }
                }
            }
            catch { }
            finally
            {
                ReleaseCom(sessionEnum);
                ReleaseCom(mgr);
            }
        }

        private static RegisteredDuckHook? BindDuckNotification(
            IMMDeviceEnumerator enumerator,
            string endpointId,
            DuckCounter counter)
        {
            IMMDevice? dev = null;
            IAudioSessionManager2? mgr = null;
            try
            {
                if (enumerator.GetDevice(endpointId, out dev) != 0 || dev == null) return null;
                Guid iid = typeof(IAudioSessionManager2).GUID;
                if (dev.Activate(ref iid, ComIds.CLSCTX_ALL, IntPtr.Zero, out object rawMgr) != 0) return null;
                mgr = rawMgr as IAudioSessionManager2;
                if (mgr == null) return null;

                var sink = new DuckNotificationSink(counter);
                if (mgr.RegisterDuckNotification(null, sink) == 0)
                {
                    var hook = new RegisteredDuckHook(mgr, sink, endpointId);
                    mgr = null; // Ownership transferred to hook
                    return hook;
                }
            }
            catch { }
            finally
            {
                ReleaseCom(mgr);
                ReleaseCom(dev);
            }
            return null;
        }

        private static void PruneDeadPidKeys<T>(Dictionary<uint, T> map, HashSet<uint> activePids)
        {
            if (map.Count == 0) return;
            List<uint>? toRemove = null;
            foreach (uint pid in map.Keys)
            {
                if (!activePids.Contains(pid))
                {
                    toRemove ??= new List<uint>();
                    toRemove.Add(pid);
                }
            }
            if (toRemove == null) return;
            foreach (uint pid in toRemove) map.Remove(pid);
        }

        private static void RemoveLastSeenOtherEndpoints(
            Dictionary<string, DateTime> lastSeenGroups,
            string sessionKey,
            string? keepEndpointId)
        {
            string suffix = $"::{sessionKey}";
            List<string>? toRemove = null;
            foreach (string groupId in lastSeenGroups.Keys)
            {
                if (!groupId.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)) continue;
                if (!string.IsNullOrEmpty(keepEndpointId)
                    && groupId.Equals($"{keepEndpointId}{suffix}", StringComparison.OrdinalIgnoreCase))
                {
                    continue;
                }
                toRemove ??= new List<string>();
                toRemove.Add(groupId);
            }
            if (toRemove == null) return;
            foreach (string id in toRemove) lastSeenGroups.Remove(id);
        }

        private static string? ApplyAndResolveAppOutput(
            RuntimeGroup grp,
            WinMixConfig config,
            HashSet<string> validEndpointIds,
            EngineRuntimeState state)
        {
            if (grp.IsSystemSounds || grp.Pids.Count == 0)
            {
                return null;
            }

            string? configured = config.GetAppOutput(grp.Key);
            if (configured != null && !validEndpointIds.Contains(configured))
            {
                configured = null;
            }

            bool forceApply = state.PendingAppOutputKeys.Contains(grp.Key);

            foreach (uint pid in grp.Pids)
            {
                if (forceApply)
                {
                    _ = AudioRouter.SetApplicationEndpoint(pid, configured);
                    state.AppliedPidRoutes[pid] = configured;
                    state.OsObservedPidRoutes[pid] = configured;
                }
                else if (configured != null
                    && (!state.AppliedPidRoutes.TryGetValue(pid, out string? prev)
                        || !string.Equals(prev, configured, StringComparison.OrdinalIgnoreCase)))
                {
                    _ = AudioRouter.SetApplicationEndpoint(pid, configured);
                    state.AppliedPidRoutes[pid] = configured;
                    state.OsObservedPidRoutes[pid] = configured;
                }
                else if (configured == null && !state.OsObservedPidRoutes.ContainsKey(pid))
                {
                    string? osRoute = AudioRouter.GetApplicationEndpoint(pid);
                    if (!string.IsNullOrEmpty(osRoute) && !validEndpointIds.Contains(osRoute))
                    {
                        osRoute = null;
                    }
                    state.OsObservedPidRoutes[pid] = osRoute;
                }
            }

            if (configured != null)
            {
                return configured;
            }

            foreach (uint pid in grp.Pids)
            {
                if (state.OsObservedPidRoutes.TryGetValue(pid, out string? obs) && !string.IsNullOrWhiteSpace(obs))
                {
                    return obs;
                }
            }
            return null;
        }

        private static void RemoveExpiredHysteresis(Dictionary<string, DateTime> map, DateTime utcNow)
        {
            var expired = new List<string>();
            foreach (var kv in map)
            {
                if (utcNow - kv.Value >= Hysteresis) expired.Add(kv.Key);
            }
            foreach (string k in expired) map.Remove(k);
        }

        private static void EnsureChannelsUnattenuated(IChannelAudioVolume chVol, Guid ctx)
        {
            try
            {
                if (chVol.GetChannelCount(out uint count) != 0 || count == 0 || count > 32)
                {
                    return;
                }
                for (uint c = 0; c < count; c++)
                {
                    if (chVol.GetChannelVolume(c, out float lvl) == 0 && lvl < 0.97f)
                    {
                        _ = chVol.SetChannelVolume(c, 1.0f, ref ctx);
                    }
                }
            }
            catch
            {
                // Ignore COM exceptions if session expired mid-tick
            }
        }

        private static void PruneInstanceTracking(
            Dictionary<string, float> vols,
            Dictionary<string, int> optedOut,
            HashSet<string> liveIds)
        {
            var dead = new List<string>();
            foreach (string id in vols.Keys)
            {
                if (!liveIds.Contains(id)) dead.Add(id);
            }
            foreach (string id in dead) vols.Remove(id);

            dead.Clear();
            foreach (string id in optedOut.Keys)
            {
                if (!liveIds.Contains(id)) dead.Add(id);
            }
            foreach (string id in dead) optedOut.Remove(id);
        }

        private static void ReleaseCom(object? obj)
        {
            if (obj != null && Marshal.IsComObject(obj))
            {
                try { Marshal.FinalReleaseComObject(obj); } catch { }
            }
        }

        private sealed class DuckCounter
        {
            public int ActiveCommSessions;
        }

        [ComVisible(true)]
        [ClassInterface(ClassInterfaceType.None)]
        private sealed class DuckNotificationSink : IAudioVolumeDuckNotification
        {
            private readonly DuckCounter _counter;
            public DuckNotificationSink(DuckCounter counter) => _counter = counter;

            public int OnVolumeDuckNotification(string sessionID, uint countCommunicationSessions)
            {
                Volatile.Write(ref _counter.ActiveCommSessions, Math.Max(1, (int)countCommunicationSessions));
                return 0;
            }

            public int OnVolumeUnduckNotification(string sessionID)
            {
                Volatile.Write(ref _counter.ActiveCommSessions, 0);
                return 0;
            }
        }

        private sealed class RegisteredDuckHook : IDisposable
        {
            private IAudioSessionManager2? _mgr;
            private readonly DuckNotificationSink _sink;
            public string EndpointId { get; }

            public RegisteredDuckHook(IAudioSessionManager2 mgr, DuckNotificationSink sink, string endpointId)
            {
                _mgr = mgr;
                _sink = sink;
                EndpointId = endpointId;
            }

            public void Dispose()
            {
                if (_mgr != null)
                {
                    try { _mgr.UnregisterDuckNotification(_sink); } catch { }
                    ReleaseCom(_mgr);
                    _mgr = null;
                }
            }
        }

        private sealed class EngineRuntimeState
        {
            public DuckingController Ducking { get; }
            public DuckCounter DuckNotificationCounter { get; } = new();
            public Dictionary<string, float> PendingEndpointVolumes { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, bool> PendingEndpointMutes { get; } = new(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> PendingAppVolumeKeys { get; } = new(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> PendingAppMuteKeys { get; } = new(StringComparer.OrdinalIgnoreCase);
            public HashSet<string> PendingAppOutputKeys { get; } = new(StringComparer.OrdinalIgnoreCase);
            public string LastDefaultEndpointId { get; set; } = string.Empty;
            public Dictionary<string, DateTime> LastSeenGroups { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, (float Level, float Peak)> SmoothEndpointLevels { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, (float Level, float Peak)> SmoothAppLevels { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, float> LastAppliedInstanceVols { get; } = new(StringComparer.OrdinalIgnoreCase);
            public Dictionary<string, int> InstanceOptOutResults { get; } = new(StringComparer.OrdinalIgnoreCase);
            public bool PendingAudioServiceReload { get; set; }
            public bool RegistryChangedThisSession { get; set; }
            public bool AudioServiceReloaded { get; set; }
            public Dictionary<uint, (string ExePath, string? FileDesc)> ProcessCache { get; } = new();
            public Dictionary<uint, string?> AppliedPidRoutes { get; } = new();
            public Dictionary<uint, string?> OsObservedPidRoutes { get; } = new();
            public DateTime? ConfigDirtySinceUtc { get; set; }

            public EngineRuntimeState(bool antiDuckingEnabled)
            {
                Ducking = new DuckingController { AntiDuckingEnabled = antiDuckingEnabled };
            }

            public void ClearPerTickPending()
            {
                PendingEndpointVolumes.Clear();
                PendingEndpointMutes.Clear();
                PendingAppVolumeKeys.Clear();
                PendingAppMuteKeys.Clear();
                PendingAppOutputKeys.Clear();
            }

            public void MarkConfigDirty()
            {
                ConfigDirtySinceUtc ??= DateTime.UtcNow;
            }
        }

        private sealed class SessionHandle
        {
            public string InstanceId { get; init; } = string.Empty;
            public IAudioSessionControl Ctrl { get; init; } = null!;
            public IAudioSessionControl2 Ctrl2 { get; init; } = null!;
            public ISimpleAudioVolume SimpleVol { get; init; } = null!;
            public IChannelAudioVolume? ChannelVol { get; init; }
            public float CurrentOsVol { get; init; }
            public bool CurrentOsMute { get; init; }
        }

        private sealed class RuntimeGroup
        {
            public string Key { get; init; } = string.Empty;
            public string GroupId { get; init; } = string.Empty;
            public uint Pid { get; init; }
            public HashSet<uint> Pids { get; } = new();
            public string DisplayName { get; init; } = string.Empty;
            public string ExePath { get; init; } = string.Empty;
            public string EndpointId { get; init; } = string.Empty;
            public string EndpointName { get; init; } = string.Empty;
            public bool IsCallApp { get; set; }
            public bool IsSystemSounds { get; init; }
            public bool IsActiveNow { get; set; }
            public float MaxPeak { get; set; }
            public float ObservedVol { get; init; }
            public bool ObservedMute { get; init; }
            public List<SessionHandle> Sessions { get; } = new();

            public void DisposeSessions()
            {
                foreach (var s in Sessions)
                {
                    ReleaseCom(s.Ctrl);
                }
                Sessions.Clear();
            }
        }
    }
}
