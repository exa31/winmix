using System;
using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace WinMix.Native
{
    public static class ProcessMetadata
    {
        private const uint PROCESS_QUERY_LIMITED_INFORMATION = 0x1000;
        private const uint SHGFI_ICON = 0x000000100;
        private const uint SHGFI_LARGEICON = 0x000000000;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint dwDesiredAccess, [MarshalAs(UnmanagedType.Bool)] bool bInheritHandle, uint dwProcessId);

        [DllImport("kernel32.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool QueryFullProcessImageName(IntPtr hProcess, uint dwFlags, StringBuilder lpExeName, ref uint lpdwSize);

        [DllImport("kernel32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool CloseHandle(IntPtr hObject);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern IntPtr SHGetFileInfo(string pszPath, uint dwFileAttributes, ref SHFILEINFO psfi, uint cbFileInfo, uint uFlags);

        [DllImport("user32.dll", SetLastError = true)]
        [return: MarshalAs(UnmanagedType.Bool)]
        private static extern bool DestroyIcon(IntPtr hIcon);

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct SHFILEINFO
        {
            public IntPtr hIcon;
            public int iIcon;
            public uint dwAttributes;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
            public string szDisplayName;
            [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 80)]
            public string szTypeName;
        }

        private static readonly ConcurrentDictionary<string, ImageSource?> IconCache = new(StringComparer.OrdinalIgnoreCase);

        public static (string ExePath, string? FileDescription) QueryProcessInfo(uint pid)
        {
            if (pid == 0) return (string.Empty, null);

            string exePath = string.Empty;
            IntPtr hProcess = OpenProcess(PROCESS_QUERY_LIMITED_INFORMATION, false, pid);
            if (hProcess != IntPtr.Zero)
            {
                try
                {
                    var sb = new StringBuilder(1024);
                    uint cap = (uint)sb.Capacity;
                    if (QueryFullProcessImageName(hProcess, 0, sb, ref cap))
                    {
                        exePath = sb.ToString();
                    }
                }
                finally
                {
                    CloseHandle(hProcess);
                }
            }

            if (string.IsNullOrEmpty(exePath))
            {
                return (string.Empty, null);
            }

            string? desc = null;
            try
            {
                var info = FileVersionInfo.GetVersionInfo(exePath);
                if (!string.IsNullOrWhiteSpace(info.FileDescription))
                {
                    desc = info.FileDescription.Trim();
                }
            }
            catch
            {
                // WindowsApps ACL may restrict reading version resource directly; AppIdentity still resolves cleanly
            }

            return (exePath, desc);
        }

        /// <summary>
        /// Must be called on WPF UI thread (or returns Frozen BitmapSource ready for UI thread).
        /// </summary>
        public static ImageSource? GetAppIcon(string? exePath)
        {
            if (string.IsNullOrWhiteSpace(exePath)) return null;
            return IconCache.GetOrAdd(exePath, LoadFrozenIcon);
        }

        private static ImageSource? LoadFrozenIcon(string exePath)
        {
            try
            {
                var shfi = new SHFILEINFO();
                IntPtr res = SHGetFileInfo(
                    exePath,
                    FILE_ATTRIBUTE_NORMAL,
                    ref shfi,
                    (uint)Marshal.SizeOf<SHFILEINFO>(),
                    SHGFI_ICON | SHGFI_LARGEICON);

                if (res != IntPtr.Zero && shfi.hIcon != IntPtr.Zero)
                {
                    try
                    {
                        var bmp = Imaging.CreateBitmapSourceFromHIcon(
                            shfi.hIcon,
                            Int32Rect.Empty,
                            BitmapSizeOptions.FromWidthAndHeight(32, 32));
                        bmp.Freeze();
                        return bmp;
                    }
                    finally
                    {
                        DestroyIcon(shfi.hIcon);
                    }
                }

                using System.Drawing.Icon? extracted = System.Drawing.Icon.ExtractAssociatedIcon(exePath);
                if (extracted != null)
                {
                    var bmp = Imaging.CreateBitmapSourceFromHIcon(
                        extracted.Handle,
                        Int32Rect.Empty,
                        BitmapSizeOptions.FromWidthAndHeight(32, 32));
                    bmp.Freeze();
                    return bmp;
                }
            }
            catch
            {
                // Cleanly fall back to vector badge icon
            }
            return null;
        }
    }
}
