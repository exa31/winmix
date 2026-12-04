using System;
using System.Collections.Generic;

namespace WinMix.Core
{
    public sealed class AudioEndpointInfo
    {
        public string Id { get; init; } = string.Empty;
        public string Name { get; init; } = string.Empty;
        public bool IsDefault { get; init; }
        public float MasterGain { get; init; } = 1.0f;
        public bool IsMuted { get; init; }
        public float Level { get; init; }
        public float PeakHold { get; init; }
    }

    public sealed class AudioSessionInfo
    {
        public string Key { get; init; } = string.Empty;
        public string DisplayName { get; init; } = string.Empty;
        public string ExePath { get; init; } = string.Empty;
        public string EndpointId { get; init; } = string.Empty;
        public string EndpointName { get; init; } = string.Empty;
        public string? CustomOutputEndpointId { get; init; }
        public bool IsNotFollowingDefault { get; init; }
        public float UserGain { get; init; } = 1.0f;
        public float EffectiveGain { get; init; } = 1.0f;
        public bool Muted { get; init; }
        public float Level { get; init; }
        public float PeakHold { get; init; }
        public bool IsCallApp { get; init; }
        public bool IsDucked { get; init; }
        public bool IsSystemSounds { get; init; }
    }

    public sealed class MixerSnapshot
    {
        public IReadOnlyList<AudioEndpointInfo> Endpoints { get; init; } = Array.Empty<AudioEndpointInfo>();
        public IReadOnlyList<AudioSessionInfo> Sessions { get; init; } = Array.Empty<AudioSessionInfo>();
        public bool IsCallActive { get; init; }
        public string? ActiveCallApp { get; init; }
        public bool AntiDuckingEnabled { get; init; } = true;
        public bool IsTestingDucking { get; init; }
        public uint? WindowsDuckingPref { get; init; }
        public bool NeedsAudioServiceReload { get; init; }
        public bool AudioServiceReloaded { get; init; }
        public bool IsBluetoothHfpActive { get; init; }
        public string? BluetoothHfpDeviceName { get; init; }
        public int OptOutOkCount { get; init; }
        public int OptOutFailCount { get; init; }
        public int? LastOptOutHResult { get; init; }
        public long DeviceTopologyVersion { get; init; }
        public string? ErrorMessage { get; init; }
    }

    public static class EndpointSelector
    {
        /// <summary>
        /// Returns active in-use Master Devices side-by-side:
        /// 1. System default output device first.
        /// 2. Any secondary output device that currently hosts an active app audio session.
        /// </summary>
        public static List<AudioEndpointInfo> SelectInUseEndpoints(
            IReadOnlyList<AudioEndpointInfo> all,
            IReadOnlyList<AudioSessionInfo> sessions)
        {
            var result = new List<AudioEndpointInfo>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            AudioEndpointInfo? def = null;
            for (int i = 0; i < all.Count; i++)
            {
                if (all[i].IsDefault)
                {
                    def = all[i];
                    break;
                }
            }
            if (def == null && all.Count > 0)
            {
                def = all[0];
            }
            if (def != null)
            {
                result.Add(def);
                seen.Add(def.Id);
            }

            foreach (var session in sessions)
            {
                TryAddEndpointById(all, session.EndpointId, seen, result);
                TryAddEndpointById(all, session.CustomOutputEndpointId, seen, result);
            }

            return result;
        }

        private static void TryAddEndpointById(
            IReadOnlyList<AudioEndpointInfo> all,
            string? endpointId,
            HashSet<string> seen,
            List<AudioEndpointInfo> result)
        {
            if (string.IsNullOrEmpty(endpointId) || !seen.Add(endpointId))
            {
                return;
            }

            foreach (var ep in all)
            {
                if (string.Equals(ep.Id, endpointId, StringComparison.OrdinalIgnoreCase))
                {
                    result.Add(ep);
                    return;
                }
            }

            seen.Remove(endpointId);
        }
    }
}
