using System;
using System.Diagnostics;
using Microsoft.Win32;

namespace WinMix.Native
{
    public static class RegistryDuckingGuard
    {
        private const string AudioSubkey = @"Software\Microsoft\Multimedia\Audio";
        private const string DuckingValueName = "UserDuckingPreference";

        public const uint DuckingMuteAll = 0;
        public const uint DuckingReduce80 = 1;
        public const uint DuckingReduce50 = 2;
        public const uint DuckingDoNothing = 3;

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
                return true;
            }
            catch
            {
                return false;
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
