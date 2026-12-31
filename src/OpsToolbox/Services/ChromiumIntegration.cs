using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using Microsoft.Win32;

namespace OpsToolbox.Services
{
    internal sealed class DefaultBrowserSettingsResult
    {
        public string Uri { get; set; }
        public string RegisteredName { get; set; }
        public bool DeepLinked { get; set; }
    }

    /// <summary>
    /// Chromium detection and default-browser helpers.
    /// Windows 10/11 do not allow an application to silently take over the default browser;
    /// the supported flow is to open the Default Apps settings page and let the user confirm.
    /// </summary>
    internal static class ChromiumIntegration
    {
        private const string ChromiumRegisteredName = "Chromium";

        /// <summary>
        /// Finds an installed Chromium chrome.exe: common install folders first, then uninstall registry entries.
        /// </summary>
        public static string FindInstalledChrome()
        {
            var paths = new List<string>();
            AddCandidate(paths, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), @"Chromium\Application\chrome.exe");
            AddCandidate(paths, Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), @"Chromium\Application\chrome.exe");
            AddCandidate(paths, Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), @"Chromium\Application\chrome.exe");

            foreach (string path in paths)
            {
                try { if (File.Exists(path)) return path; }
                catch { /* ignore */ }
            }

            foreach (var info in GetChromiumUninstallInfo())
            {
                string iconPath = CleanDisplayIcon(info.Key);
                if (!string.IsNullOrEmpty(iconPath))
                {
                    try { if (File.Exists(iconPath)) return iconPath; }
                    catch { /* ignore */ }
                }

                if (!string.IsNullOrWhiteSpace(info.Value))
                {
                    foreach (string relative in new[] { @"Application\chrome.exe", "chrome.exe" })
                    {
                        try
                        {
                            string exe = Path.Combine(info.Value.Trim().Trim('"'), relative);
                            if (File.Exists(exe)) return exe;
                        }
                        catch { /* ignore */ }
                    }
                }
            }

            return null;
        }

        /// <summary>
        /// True when both http and https are currently associated with Chromium's ProgId.
        /// </summary>
        public static bool IsDefaultBrowser()
        {
            string chromiumProgId = GetChromiumProgId();
            foreach (string protocol in new[] { "http", "https" })
            {
                string current = ReadUserChoice(protocol);
                if (string.IsNullOrEmpty(current) ||
                    !string.Equals(current, chromiumProgId, StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }
            return true;
        }

        /// <summary>
        /// Opens the Windows Default Apps page. On Windows 11 (supported builds) the page can be
        /// deep-linked directly to Chromium using its RegisteredApplications name.
        /// </summary>
        public static DefaultBrowserSettingsResult GetDefaultAppsSettingsTarget()
        {
            var result = new DefaultBrowserSettingsResult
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
                if (RegisteredApplicationExists(Registry.LocalMachine, ChromiumRegisteredName))
                {
                    result.RegisteredName = ChromiumRegisteredName;
                    result.Uri = "ms-settings:defaultapps?registeredAppMachine=" + Uri.EscapeDataString(ChromiumRegisteredName);
                    result.DeepLinked = true;
                }
                else if (RegisteredApplicationExists(Registry.CurrentUser, ChromiumRegisteredName))
                {
                    result.RegisteredName = ChromiumRegisteredName;
                    result.Uri = "ms-settings:defaultapps?registeredAppUser=" + Uri.EscapeDataString(ChromiumRegisteredName);
                    result.DeepLinked = true;
                }
            }

            return result;
        }

        public static DefaultBrowserSettingsResult OpenDefaultAppsSettings()
        {
            DefaultBrowserSettingsResult result = GetDefaultAppsSettingsTarget();

            try
            {
                LaunchSettingsUri(result.Uri);
            }
            catch when (result.DeepLinked)
            {
                // Some Windows 11 builds may not understand the query string; fall back to the top-level page.
                result.Uri = "ms-settings:defaultapps";
                result.RegisteredName = null;
                result.DeepLinked = false;
                LaunchSettingsUri(result.Uri);
            }

            return result;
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
                // Launch through Explorer as a fallback, which also works from elevated processes.
                Process.Start(new ProcessStartInfo
                {
                    FileName = "explorer.exe",
                    Arguments = "\"" + uri + "\"",
                    UseShellExecute = true
                });
            }
        }

        private static string GetChromiumProgId()
        {
            foreach (string basePath in new[]
            {
                @"SOFTWARE\Clients\StartMenuInternet\Chromium\Capabilities\URLAssociations",
                @"SOFTWARE\WOW6432Node\Clients\StartMenuInternet\Chromium\Capabilities\URLAssociations"
            })
            {
                try
                {
                    using (var key = Registry.LocalMachine.OpenSubKey(basePath, false))
                    {
                        string progId = key?.GetValue("http") as string;
                        if (!string.IsNullOrEmpty(progId)) return progId;
                    }
                }
                catch { /* ignore */ }
            }

            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"SOFTWARE\Clients\StartMenuInternet\Chromium\Capabilities\URLAssociations", false))
                {
                    string progId = key?.GetValue("http") as string;
                    if (!string.IsNullOrEmpty(progId)) return progId;
                }
            }
            catch { /* ignore */ }

            return "ChromiumHTM";
        }

        private static string ReadUserChoice(string protocol)
        {
            try
            {
                using (var key = Registry.CurrentUser.OpenSubKey(
                    @"Software\Microsoft\Windows\Shell\Associations\UrlAssociations\" + protocol + @"\UserChoice", false))
                {
                    return key?.GetValue("ProgId") as string;
                }
            }
            catch { return null; }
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

        private static void AddCandidate(List<string> paths, string baseDir, string relative)
        {
            if (string.IsNullOrEmpty(baseDir)) return;
            try { paths.Add(Path.Combine(baseDir, relative)); }
            catch { /* ignore */ }
        }

        private static string CleanDisplayIcon(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw)) return null;
            string s = raw.Trim();

            if (s.StartsWith("\"", StringComparison.Ordinal))
            {
                int end = s.IndexOf('"', 1);
                if (end > 0) return s.Substring(1, end - 1);
            }

            int comma = s.LastIndexOf(',');
            if (comma > 0)
            {
                int dummy;
                if (int.TryParse(s.Substring(comma + 1).Trim(), out dummy))
                {
                    s = s.Substring(0, comma).Trim();
                }
            }
            return s.Trim('"');
        }

        /// <summary>
        /// Returns (DisplayIcon, InstallLocation) pairs for installed products whose name mentions Chromium.
        /// </summary>
        private static List<KeyValuePair<string, string>> GetChromiumUninstallInfo()
        {
            var results = new List<KeyValuePair<string, string>>();
            var roots = new[]
            {
                Tuple.Create(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall"),
                Tuple.Create(Registry.LocalMachine, @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"),
                Tuple.Create(Registry.CurrentUser, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall")
            };

            foreach (var root in roots)
            {
                try
                {
                    using (var uninstall = root.Item1.OpenSubKey(root.Item2, false))
                    {
                        if (uninstall == null) continue;

                        foreach (string subName in uninstall.GetSubKeyNames())
                        {
                            try
                            {
                                using (var sub = uninstall.OpenSubKey(subName, false))
                                {
                                    if (sub == null) continue;
                                    string displayName = sub.GetValue("DisplayName") as string;
                                    if (string.IsNullOrEmpty(displayName) ||
                                        displayName.IndexOf("chromium", StringComparison.OrdinalIgnoreCase) < 0)
                                    {
                                        continue;
                                    }

                                    string icon = sub.GetValue("DisplayIcon") as string;
                                    string location = sub.GetValue("InstallLocation") as string;
                                    results.Add(new KeyValuePair<string, string>(icon, location));
                                }
                            }
                            catch { /* skip unreadable entry */ }
                        }
                    }
                }
                catch { /* skip unreadable hive */ }
            }

            return results;
        }
    }
}
