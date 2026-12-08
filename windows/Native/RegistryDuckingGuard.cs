using System;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace WinMix.Native
{
    public static class RegistryDuckingGuard
    {
        private const string AudioSubkey = @"Software\Microsoft\Multimedia\Audio";
        private const string DuckingValueName = "UserDuckingPreference";
        private const uint WmSettingChange = 0x001A;
        private const uint SmtoAbortIfHung = 0x0002;
        private static readonly IntPtr HwndBroadcast = new(0xFFFF);

        public const uint DuckingMuteAll = 0;
        public const uint DuckingReduce80 = 1;
        public const uint DuckingReduce50 = 2;
        public const uint DuckingDoNothing = 3;

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeoutW(
            IntPtr hWnd,
            uint msg,
            IntPtr wParam,
            string lParam,
            uint fuFlags,
            uint uTimeout,
            out UIntPtr lpdwResult);

        public static uint? GetDuckingPreference()
        {
            try
            {
                using RegistryKey? key = Registry.CurrentUser.OpenSubKey(AudioSubkey, writable: false);
                object? val = key?.GetValue(DuckingValueName);
                if (val is int intVal)
                {
                    return unchecked((uint)intVal);
                }
                if (val is uint uintVal)
                {
                    return uintVal;
                }
            }
            catch
            {
                // Ignore registry read failure on restricted profiles
            }
            return null;
        }

        public static bool SetDuckingPreference(uint preference)
        {
            try
            {
                using RegistryKey key = Registry.CurrentUser.CreateSubKey(AudioSubkey, writable: true);
                key.SetValue(DuckingValueName, unchecked((int)preference), RegistryValueKind.DWord);
                BroadcastAudioSettingChange();
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static void BroadcastAudioSettingChange()
        {
            try
            {
                _ = SendMessageTimeoutW(
                    HwndBroadcast,
                    WmSettingChange,
                    IntPtr.Zero,
                    AudioSubkey,
                    SmtoAbortIfHung,
                    300,
                    out _);
            }
            catch
            {
                // Best-effort setting change broadcast
            }
        }

        /// <summary>
        /// Emergency elevated restart of Windows Audio Service (Audiosrv).
        /// Only invoked when the user explicitly confirms from the troubleshooting menu,
        /// because restarting Audiosrv momentarily disconnects USB/Bluetooth audio devices.
        /// Waits until Audiosrv is cleanly back in Running state before returning.
        /// </summary>
        public static bool ReloadAudioService()
        {
            try
            {
                const string script =
                    "Stop-Service -Name Audiosrv -Force -ErrorAction Stop; " +
                    "Start-Sleep -Milliseconds 600; " +
                    "Start-Service -Name Audiosrv -ErrorAction Stop; " +
                    "$svc = Get-Service -Name Audiosrv; " +
                    "$svc.WaitForStatus('Running', [TimeSpan]::FromSeconds(10))";

                using Process? proc = Process.Start(new ProcessStartInfo
                {
                    FileName = "powershell.exe",
                    Arguments = $"-NoProfile -NonInteractive -WindowStyle Hidden -Command \"{script}\"",
                    UseShellExecute = true,
                    Verb = "runas",
                    WindowStyle = ProcessWindowStyle.Hidden
                });

                if (proc == null)
                {
                    return false;
                }

                if (!proc.WaitForExit(15000))
                {
                    return false;
                }

                return proc.ExitCode == 0;
            }
            catch (Win32Exception)
            {
                // User declined UAC prompt or service restart blocked
                return false;
            }
            catch
            {
                return false;
            }
        }

        public static void OpenCommunicationsPanel()
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = "control.exe",
                    Arguments = "mmsys.cpl,,2",
                    UseShellExecute = true
                });
            }
            catch
            {
                OpenWindowsUri("ms-settings:sound");
            }
        }

        public static void OpenWindowsUri(string uri)
        {
            try
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = uri,
                    UseShellExecute = true
                });
            }
            catch
            {
                // Ignore URI open errors
            }
        }
    }
}
