using System;
using System.Runtime.InteropServices;

namespace WinMix.Native
{
    /// <summary>
    /// Native Windows per-application audio output routing (Windows.Media.Internal.AudioPolicyConfig)
    /// and system default output device switching (PolicyConfigClient / IPolicyConfigWin7).
    /// Uses InterfaceIsIUnknown + explicit HSTRING handles so it runs cleanly on .NET 8 without
    /// legacy .NET Framework WinRT marshaling.
    /// </summary>
    public static class AudioRouter
    {
        private const string AudioPolicyConfigClassId = "Windows.Media.Internal.AudioPolicyConfig";
        private const string DevInterfaceAudioRender = "#{e6327cad-dcec-4949-ae8a-991e976a79d2}";
        private const string MmDevApiPrefix = @"\\?\SWD#MMDEVAPI#";
        private const int Win10_21H2_Build = 21390;

        private static readonly Guid IidPolicyConfig21H2 = new("ab3d4648-e242-459f-b02f-541c70306324");
        private static readonly Guid IidPolicyConfigDownlevel = new("2a59116d-6c4f-45e0-a74f-707e3fef9258");

        [DllImport("combase.dll", PreserveSig = true)]
        private static extern int WindowsCreateString(
            [MarshalAs(UnmanagedType.LPWStr)] string sourceString,
            uint length,
            out IntPtr hstring);

        [DllImport("combase.dll", PreserveSig = true)]
        private static extern int WindowsDeleteString(IntPtr hstring);

        [DllImport("combase.dll", PreserveSig = true)]
        private static extern IntPtr WindowsGetStringRawBuffer(IntPtr hstring, out uint length);

        [DllImport("combase.dll", PreserveSig = true)]
        private static extern int RoGetActivationFactory(
            IntPtr activatableClassId,
            ref Guid iid,
            out IntPtr factory);

        [ComImport]
        [Guid("ab3d4648-e242-459f-b02f-541c70306324")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioPolicyConfigFactory21H2
        {
            // IInspectable vtable slots (needed under InterfaceIsIUnknown on .NET 8)
            [PreserveSig] int GetIids(out uint iidCount, out IntPtr iids);
            [PreserveSig] int GetRuntimeClassName(out IntPtr className);
            [PreserveSig] int GetTrustLevel(out int trustLevel);

            // Undocumented AudioPolicyConfig methods preceding SetPersistedDefaultAudioEndpoint
            [PreserveSig] int __slot01();
            [PreserveSig] int __slot02();
            [PreserveSig] int __slot03();
            [PreserveSig] int __slot04();
            [PreserveSig] int __slot05();
            [PreserveSig] int __slot06();
            [PreserveSig] int __slot07();
            [PreserveSig] int __slot08();
            [PreserveSig] int __slot09();
            [PreserveSig] int __slot10();
            [PreserveSig] int __slot11();
            [PreserveSig] int __slot12();
            [PreserveSig] int __slot13();
            [PreserveSig] int __slot14();
            [PreserveSig] int __slot15();
            [PreserveSig] int __slot16();
            [PreserveSig] int __slot17();
            [PreserveSig] int __slot18();
            [PreserveSig] int __slot19();

            [PreserveSig]
            int SetPersistedDefaultAudioEndpoint(uint processId, EDataFlow flow, ERole role, IntPtr deviceIdHstring);

            [PreserveSig]
            int GetPersistedDefaultAudioEndpoint(uint processId, EDataFlow flow, ERole role, out IntPtr deviceIdHstring);

            [PreserveSig]
            int ClearAllPersistedApplicationDefaultEndpoints();
        }

        [ComImport]
        [Guid("2a59116d-6c4f-45e0-a74f-707e3fef9258")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IAudioPolicyConfigFactoryDownlevel
        {
            [PreserveSig] int GetIids(out uint iidCount, out IntPtr iids);
            [PreserveSig] int GetRuntimeClassName(out IntPtr className);
            [PreserveSig] int GetTrustLevel(out int trustLevel);

            [PreserveSig] int __slot01();
            [PreserveSig] int __slot02();
            [PreserveSig] int __slot03();
            [PreserveSig] int __slot04();
            [PreserveSig] int __slot05();
            [PreserveSig] int __slot06();
            [PreserveSig] int __slot07();
            [PreserveSig] int __slot08();
            [PreserveSig] int __slot09();
            [PreserveSig] int __slot10();
            [PreserveSig] int __slot11();
            [PreserveSig] int __slot12();
            [PreserveSig] int __slot13();
            [PreserveSig] int __slot14();
            [PreserveSig] int __slot15();
            [PreserveSig] int __slot16();
            [PreserveSig] int __slot17();
            [PreserveSig] int __slot18();
            [PreserveSig] int __slot19();

            [PreserveSig]
            int SetPersistedDefaultAudioEndpoint(uint processId, EDataFlow flow, ERole role, IntPtr deviceIdHstring);

            [PreserveSig]
            int GetPersistedDefaultAudioEndpoint(uint processId, EDataFlow flow, ERole role, out IntPtr deviceIdHstring);

            [PreserveSig]
            int ClearAllPersistedApplicationDefaultEndpoints();
        }

        [ComImport]
        [Guid("F8679F50-850A-41CF-9C72-430F290290C8")]
        [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
        private interface IPolicyConfigWin7
        {
            [PreserveSig] int Unused1();
            [PreserveSig] int Unused2();
            [PreserveSig] int Unused3();
            [PreserveSig] int Unused4();
            [PreserveSig] int Unused5();
            [PreserveSig] int Unused6();
            [PreserveSig] int Unused7();
            [PreserveSig] int Unused8();
            [PreserveSig] int GetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, ref PropertyKey pkey, ref PropVariant pv);
            [PreserveSig] int SetPropertyValue([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, ref PropertyKey pkey, ref PropVariant pv);
            [PreserveSig] int SetDefaultEndpoint([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, ERole eRole);
            [PreserveSig] int SetEndpointVisibility([MarshalAs(UnmanagedType.LPWStr)] string wszDeviceId, [MarshalAs(UnmanagedType.I2)] short isVisible);
        }

        [ComImport]
        [Guid("870AF99C-171D-4F9E-AF0D-E63DF40C2BC9")]
        private class PolicyConfigClientCom
        {
        }

        public static string PackRenderDeviceId(string endpointId)
            => $"{MmDevApiPrefix}{endpointId}{DevInterfaceAudioRender}";

        public static string? UnpackRenderDeviceId(string? raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
            {
                return null;
            }

            string id = raw.Trim();
            if (id.StartsWith(MmDevApiPrefix, StringComparison.OrdinalIgnoreCase))
            {
                id = id.Substring(MmDevApiPrefix.Length);
            }
            if (id.EndsWith(DevInterfaceAudioRender, StringComparison.OrdinalIgnoreCase))
            {
                id = id.Substring(0, id.Length - DevInterfaceAudioRender.Length);
            }

            return string.IsNullOrWhiteSpace(id) ? null : id;
        }

        public static bool SetSystemDefaultEndpoint(string endpointId)
        {
            if (string.IsNullOrWhiteSpace(endpointId))
            {
                return false;
            }

            object? clientObj = null;
            try
            {
                clientObj = new PolicyConfigClientCom();
                var policy = (IPolicyConfigWin7)clientObj;
                int hrConsole = policy.SetDefaultEndpoint(endpointId, ERole.eConsole);
                int hrMultimedia = policy.SetDefaultEndpoint(endpointId, ERole.eMultimedia);
                int hrComms = policy.SetDefaultEndpoint(endpointId, ERole.eCommunications);
                return hrConsole == 0 || hrMultimedia == 0 || hrComms == 0;
            }
            catch
            {
                return false;
            }
            finally
            {
                if (clientObj != null && Marshal.IsComObject(clientObj))
                {
                    try { Marshal.FinalReleaseComObject(clientObj); } catch { }
                }
            }
        }

        public static bool SetApplicationEndpoint(uint processId, string? endpointId)
        {
            if (processId == 0)
            {
                return false;
            }

            IntPtr hDeviceId = IntPtr.Zero;
            try
            {
                if (!string.IsNullOrWhiteSpace(endpointId))
                {
                    string packed = PackRenderDeviceId(endpointId.Trim());
                    int hr = WindowsCreateString(packed, (uint)packed.Length, out hDeviceId);
                    if (hr != 0)
                    {
                        return false;
                    }
                }

                return WithPolicyFactory((f21, fDown) =>
                {
                    int SetRole(ERole role) => f21 != null
                        ? f21.SetPersistedDefaultAudioEndpoint(processId, EDataFlow.eRender, role, hDeviceId)
                        : fDown!.SetPersistedDefaultAudioEndpoint(processId, EDataFlow.eRender, role, hDeviceId);

                    int hrM = SetRole(ERole.eMultimedia);
                    int hrC = SetRole(ERole.eConsole);
                    int hrComm = SetRole(ERole.eCommunications);
                    return hrM == 0 || hrC == 0 || hrComm == 0;
                });
            }
            catch
            {
                return false;
            }
            finally
            {
                if (hDeviceId != IntPtr.Zero)
                {
                    _ = WindowsDeleteString(hDeviceId);
                }
            }
        }

        public static bool ClearAllApplicationEndpoints()
        {
            return WithPolicyFactory((f21, fDown) =>
            {
                int hr = f21 != null
                    ? f21.ClearAllPersistedApplicationDefaultEndpoints()
                    : fDown!.ClearAllPersistedApplicationDefaultEndpoints();
                return hr == 0;
            });
        }

        /// <summary>
        /// Nudges a stubborn app that is stuck on a non-default device back onto the system default
        /// by briefly routing it to <paramref name="defaultEndpointId"/> and then clearing the persisted
        /// override so it continues following future system default changes.
        /// </summary>
        public static bool NudgeApplicationToDefault(uint processId, string? defaultEndpointId)
        {
            if (processId == 0)
            {
                return false;
            }
            if (!string.IsNullOrWhiteSpace(defaultEndpointId))
            {
                _ = SetApplicationEndpoint(processId, defaultEndpointId);
            }
            return SetApplicationEndpoint(processId, null);
        }

        public static string? GetApplicationEndpoint(uint processId)
        {
            if (processId == 0)
            {
                return null;
            }

            return WithPolicyFactory<string?>((f21, fDown) =>
            {
                ERole[] roles = { ERole.eMultimedia, ERole.eConsole, ERole.eCommunications };
                foreach (ERole role in roles)
                {
                    IntPtr hResult = IntPtr.Zero;
                    try
                    {
                        int hr = f21 != null
                            ? f21.GetPersistedDefaultAudioEndpoint(processId, EDataFlow.eRender, role, out hResult)
                            : fDown!.GetPersistedDefaultAudioEndpoint(processId, EDataFlow.eRender, role, out hResult);

                        if (hr != 0 || hResult == IntPtr.Zero)
                        {
                            continue;
                        }

                        IntPtr rawPtr = WindowsGetStringRawBuffer(hResult, out uint len);
                        if (rawPtr == IntPtr.Zero || len == 0)
                        {
                            continue;
                        }

                        string? rawStr = Marshal.PtrToStringUni(rawPtr, (int)len);
                        string? unpacked = UnpackRenderDeviceId(rawStr);
                        if (!string.IsNullOrEmpty(unpacked))
                        {
                            return unpacked;
                        }
                    }
                    finally
                    {
                        if (hResult != IntPtr.Zero)
                        {
                            _ = WindowsDeleteString(hResult);
                        }
                    }
                }
                return null;
            });
        }

        private static T? WithPolicyFactory<T>(Func<IAudioPolicyConfigFactory21H2?, IAudioPolicyConfigFactoryDownlevel?, T> action)
        {
            IntPtr hClassId = IntPtr.Zero;
            IntPtr pFactory = IntPtr.Zero;
            object? rcw = null;

            try
            {
                int hr = WindowsCreateString(AudioPolicyConfigClassId, (uint)AudioPolicyConfigClassId.Length, out hClassId);
                if (hr != 0 || hClassId == IntPtr.Zero)
                {
                    return default;
                }

                bool prefer21H2 = Environment.OSVersion.Version.Build >= Win10_21H2_Build;
                bool use21H2 = TryCreatePolicyFactory(hClassId, prefer21H2, out pFactory);
                if (pFactory == IntPtr.Zero)
                {
                    return default;
                }

                rcw = Marshal.GetObjectForIUnknown(pFactory);
                if (use21H2 && rcw is IAudioPolicyConfigFactory21H2 f21)
                {
                    return action(f21, null);
                }
                if (rcw is IAudioPolicyConfigFactoryDownlevel fDown)
                {
                    return action(null, fDown);
                }

                return default;
            }
            catch
            {
                return default;
            }
            finally
            {
                if (rcw != null && Marshal.IsComObject(rcw))
                {
                    try { Marshal.FinalReleaseComObject(rcw); } catch { }
                }
                if (pFactory != IntPtr.Zero)
                {
                    Marshal.Release(pFactory);
                }
                if (hClassId != IntPtr.Zero)
                {
                    _ = WindowsDeleteString(hClassId);
                }
            }
        }

        private static bool TryCreatePolicyFactory(IntPtr hClassId, bool prefer21H2, out IntPtr pFactory)
        {
            pFactory = IntPtr.Zero;
            Guid primary = prefer21H2 ? IidPolicyConfig21H2 : IidPolicyConfigDownlevel;
            Guid fallback = prefer21H2 ? IidPolicyConfigDownlevel : IidPolicyConfig21H2;

            if (RoGetActivationFactory(hClassId, ref primary, out pFactory) == 0 && pFactory != IntPtr.Zero)
            {
                return prefer21H2;
            }

            if (RoGetActivationFactory(hClassId, ref fallback, out pFactory) == 0 && pFactory != IntPtr.Zero)
            {
                return !prefer21H2;
            }

            return prefer21H2;
        }
    }
}
