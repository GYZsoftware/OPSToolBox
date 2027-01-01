using System;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace OpsToolbox.Services
{
    internal sealed class PhotoViewerSettingsResult
    {
        public string Uri { get; set; }
        public string RegisteredName { get; set; }
        public bool DeepLinked { get; set; }
    }

    /// <summary>
    /// Windows Photo Viewer registration helpers.
    /// Windows 10/11 protect per-extension UserChoice keys, so the supported flow is to register
    /// Photo Viewer, then open the Default Apps settings page and let the user confirm the choice.
    /// </summary>
    internal static class PhotoViewerIntegration
    {
        public const string RegisteredName = "Windows Photo Viewer";
        public const string ProgId = "PhotoViewer.FileAssoc.Tiff";

        public static readonly string[] Extensions =
        {
            ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".dib", ".gif", ".tif", ".tiff", ".ico", ".tga"
        };

        // Extensions used to decide whether Photo Viewer is already the default photo viewer.
        private static readonly string[] DefaultCheckExtensions =
        {
            ".jpg", ".jpeg", ".png", ".bmp", ".gif", ".tif", ".tiff"
        };

        public static bool IsAvailable()
        {
            try
            {
                string viewerDll = Path.Combine(
                    Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles),
                    "Windows Photo Viewer",
                    "PhotoViewer.dll");
                return File.Exists(viewerDll);
            }
            catch { return false; }
        }

        public static bool IsDefaultPhotoViewer()
        {
            foreach (string ext in DefaultCheckExtensions)
            {
                if (!string.Equals(ReadUserChoice(ext), ProgId, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Opens the Windows Default Apps page. On Windows 11 (supported builds) the page can be
        /// deep-linked directly to Windows Photo Viewer via its RegisteredApplications name.
        /// </summary>
        public static PhotoViewerSettingsResult OpenDefaultAppsSettings()
        {
            var result = new PhotoViewerSettingsResult
            {
                Uri = "ms-settings:defaultapps",
                RegisteredName = null,
                DeepLinked = false
            };

            int build = 0;
            try { build = Environment.OSVersion.Version.Build; }
            catch { /* ignore */ }

            if (build >= 22000)
            {
                if (RegisteredApplicationExists(Registry.LocalMachine, RegisteredName))
                {
                    result.RegisteredName = RegisteredName;
                    result.Uri = "ms-settings:defaultapps?registeredAppMachine=" + Uri.EscapeDataString(RegisteredName);
                    result.DeepLinked = true;
                }
                else if (RegisteredApplicationExists(Registry.CurrentUser, RegisteredName))
                {
                    result.RegisteredName = RegisteredName;
                    result.Uri = "ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(RegisteredName);
                    result.DeepLinked = true;
                }
            }

            try
            {
                LaunchSettingsUri(result.Uri);
            }
            catch when (result.DeepLinked)
            {
                result.Uri = "ms-settings:defaultapps";
                result.RegisteredName = null;
                result.DeepLinked = false;
                LaunchSettingsUri(result.Uri);
            }

            return result;
        }

        public static void NotifyAssociationsChanged()
        {
            SHChangeNotify(0x08000000, 0, IntPtr.Zero, IntPtr.Zero);
        }

        private static string ReadUserChoice(string extension)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\CurrentVersion\Explorer\FileExts\" + extension + @"\UserChoice", false))
                {
                    return key?.GetValue("ProgId") as string;
                }
            }
            catch { return null; }
        }

        private static void LaunchSettingsUri(string uri)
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
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "\"" + uri + "\"",
                    UseShellExecute = true
                });
            }
        }

        private static bool RegisteredApplicationExists(RegistryKey hive, string name)
        {
            try
            {
                using (var key = hive.OpenSubKey(@"SOFTWARE\RegisteredApplications", false))
                {
                    if (key == null) return false;
                    foreach (string valueName in key.GetValueNames())
                    {
                        if (string.Equals(valueName, name, StringComparison.OrdinalIgnoreCase))
                            return true;
                    }
                }
            }
            catch { /* ignore */ }
            return false;
        }

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(int wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);
    }
}
