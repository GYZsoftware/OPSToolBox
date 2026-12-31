using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Locates installation packages on the drive that contains this application.
    /// No drive letter is hard-coded: if the USB stick shows up as F:, G:, H:, ... the scanner
    /// follows the drive on which OpsToolbox is running. Only that drive is scanned, to keep
    /// disk I/O low.
    /// </summary>
    public static class SourceLocator
    {
        public const string PackageFolderName = "软件安装包";
        public static readonly string[] WhiteboardVendors = { "希沃", "海康", "鸿合" };

        /// <summary>Human-readable scan scope used in error messages.</summary>
        public static string SearchScopeDescription
        {
            get
            {
                string drive = GetAppDriveRoot();
                string driveText = string.IsNullOrEmpty(drive) ? "(无法确定)" : "（" + drive + "）";
                return "仅扫描本程序所在磁盘" + driveText + "：优先「" + PackageFolderName +
                       "」文件夹；找不到时回退扫描该磁盘（最多 6 层，跳过系统目录和 WEPE 等重目录）";
            }
        }

        /// <summary>First search root (diagnostics / messages).</summary>
        public static string SearchRoot
        {
            get
            {
                var roots = GetSearchRoots();
                return roots.Count > 0 ? roots[0] : (GetAppDirectory() ?? string.Empty);
            }
        }

        /// <summary>Drive root on which the running program lives, e.g. "F:\".</summary>
        public static string AppDriveRoot => GetAppDriveRoot();

        private static string GetAppDirectory()
        {
            string directory = AppContext.BaseDirectory;
            if (string.IsNullOrWhiteSpace(directory))
            {
                try { directory = Path.GetDirectoryName(Environment.ProcessPath); }
                catch { directory = null; }
            }
            return NormalizeDirectory(directory);
        }

        private static string GetAppDriveRoot()
        {
            string appDir = GetAppDirectory();
            if (string.IsNullOrEmpty(appDir)) return null;
            try
            {
                string root = Path.GetPathRoot(appDir);
                return string.IsNullOrEmpty(root) ? null : root;
            }
            catch { return null; }
        }

        private static string NormalizeDirectory(string directory)
        {
            if (string.IsNullOrWhiteSpace(directory)) return null;
            try
            {
                string full = Path.GetFullPath(directory);
                string root = Path.GetPathRoot(full);
                if (!string.IsNullOrEmpty(root) && string.Equals(full, root, StringComparison.OrdinalIgnoreCase))
                {
                    return full; // keep the trailing separator of a drive root like "F:\"
                }
                return full.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            }
            catch { return null; }
        }

        private static bool IsDriveRoot(string directory)
        {
            try
            {
                string root = Path.GetPathRoot(directory);
                return !string.IsNullOrEmpty(root) &&
                       string.Equals(NormalizeDirectory(directory), root, StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private static bool LooksLikePackageRoot(string directory)
        {
            if (string.IsNullOrEmpty(directory) || !Directory.Exists(directory)) return false;

            foreach (string vendor in WhiteboardVendors)
            {
                try { if (Directory.Exists(Path.Combine(directory, vendor))) return true; }
                catch { /* ignore */ }
            }

            try
            {
                foreach (string file in Directory.GetFiles(directory))
                {
                    string name = Path.GetFileName(file).ToLowerInvariant();
                    if (!IsInstallerFile(name)) continue;
                    if (name.Contains("wps") || name.Contains("chromium")) return true;
                }
            }
            catch { /* ignore */ }

            return false;
        }

        /// <summary>
        /// Directories that may hold the packages, all on the application's own drive:
        /// the tool folder itself (when it already looks like a package folder),
        /// "软件安装包" folders next to the tool while walking up to the drive root,
        /// and &lt;drive&gt;\软件安装包.
        /// </summary>
        private static List<string> GetPackageDirectories()
        {
            var result = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            void Add(string directory)
            {
                string full = NormalizeDirectory(directory);
                if (full == null || !seen.Add(full)) return;
                try
                {
                    if (Directory.Exists(full)) result.Add(full);
                }
                catch { /* ignore */ }
            }

            string appDir = GetAppDirectory();
            if (string.IsNullOrEmpty(appDir)) return result;

            if (!IsDriveRoot(appDir))
            {
                string name = string.Empty;
                try { name = Path.GetFileName(appDir); } catch { /* ignore */ }
                bool namedPackageFolder = string.Equals(name, PackageFolderName, StringComparison.OrdinalIgnoreCase);
                if (namedPackageFolder || LooksLikePackageRoot(appDir))
                {
                    Add(appDir);
                }
            }

            // Walk from the application directory up to the drive root and look for a sibling "软件安装包".
            try
            {
                var dir = new DirectoryInfo(appDir);
                while (dir != null)
                {
                    Add(Path.Combine(dir.FullName, PackageFolderName));
                    if (IsDriveRoot(dir.FullName)) break;
                    dir = dir.Parent;
                }
            }
            catch { /* ignore */ }

            string appDrive = GetAppDriveRoot();
            if (!string.IsNullOrEmpty(appDrive))
            {
                Add(Path.Combine(appDrive, PackageFolderName));
            }

            return result;
        }

        /// <summary>
        /// Roots that are recursively scanned for installers.
        /// Preferred: existing "软件安装包" directories on the application's drive.
        /// Fallback: the application's drive root only (never any other drive).
        /// </summary>
        private static List<string> GetSearchRoots()
        {
            var packageDirs = GetPackageDirectories();
            if (packageDirs.Count > 0) return packageDirs;

            var roots = new List<string>();
            string appDir = GetAppDirectory();
            string appDrive = GetAppDriveRoot();

            void Add(string directory)
            {
                string full = NormalizeDirectory(directory);
                if (full == null) return;
                try
                {
                    if (Directory.Exists(full) && !roots.Contains(full, StringComparer.OrdinalIgnoreCase)) roots.Add(full);
                }
                catch { /* ignore */ }
            }

            Add(appDir);

            if (!string.IsNullOrEmpty(appDrive))
            {
                Add(appDrive);
                // If the drive root is available it already covers appDir; scan the drive once.
                if (roots.Count > 1)
                {
                    string drivePrefix = appDrive.EndsWith(Path.DirectorySeparatorChar.ToString(), StringComparison.Ordinal)
                        ? appDrive
                        : appDrive + Path.DirectorySeparatorChar;
                    if (roots[0].StartsWith(drivePrefix, StringComparison.OrdinalIgnoreCase))
                    {
                        roots.RemoveAt(0);
                    }
                }
            }

            return roots;
        }

        /// <summary>
        /// Finds the folder for a whiteboard vendor (希沃 / 海康 / 鸿合) on the application's drive.
        /// Prefers &lt;package folder&gt;\&lt;vendor&gt;, then &lt;app drive&gt;\&lt;vendor&gt;,
        /// then a bounded search of the application's drive only.
        /// </summary>
        public static string FindWhiteboardFolder(string vendor)
        {
            if (string.IsNullOrWhiteSpace(vendor)) return null;

            foreach (string packageDir in GetPackageDirectories())
            {
                try
                {
                    string candidate = Path.Combine(packageDir, vendor);
                    if (Directory.Exists(candidate)) return candidate;
                }
                catch { /* ignore */ }
            }

            string appDrive = GetAppDriveRoot();
            if (string.IsNullOrEmpty(appDrive)) return null;

            try
            {
                string atDriveRoot = Path.Combine(appDrive, vendor);
                if (Directory.Exists(atDriveRoot)) return atDriveRoot;
            }
            catch { /* ignore */ }

            // Last resort: bounded search, still on the application's own drive only.
            return FindDirectoryBfs(appDrive, vendor, 6);
        }

        private static string FindDirectoryBfs(string root, string folderName, int maxDepth)
        {
            if (!Directory.Exists(root)) return null;

            var queue = new Queue<KeyValuePair<string, int>>();
            queue.Enqueue(new KeyValuePair<string, int>(root, 0));

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                if (current.Value >= maxDepth) continue;

                string[] subDirs;
                try { subDirs = Directory.GetDirectories(current.Key); }
                catch { continue; }

                foreach (string sub in subDirs)
                {
                    string subName;
                    try { subName = Path.GetFileName(sub); }
                    catch { continue; }

                    if (IsExcludedScanDirectory(subName)) continue;

                    if (string.Equals(subName, folderName, StringComparison.OrdinalIgnoreCase))
                    {
                        return sub;
                    }

                    try
                    {
                        // Do not follow junctions / symlinks (avoids cycles).
                        if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue;
                    }
                    catch { continue; }

                    queue.Enqueue(new KeyValuePair<string, int>(sub, current.Value + 1));
                }
            }
            return null;
        }

        public static bool IsInstallerFile(string fileName)
        {
            string ext = Path.GetExtension(fileName);
            return string.Equals(ext, ".exe", StringComparison.OrdinalIgnoreCase)
                || string.Equals(ext, ".msi", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Recursively collects files whose file name matches the predicate.
        /// </summary>
        public static List<FileInfo> FindFiles(Func<string, bool> predicate, string root = null)
        {
            var results = new List<FileInfo>();
            root = root ?? SearchRoot;
            if (!Directory.Exists(root)) return results;

            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                string dir = stack.Pop();

                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch { files = Array.Empty<string>(); }

                foreach (string file in files)
                {
                    try
                    {
                        if (predicate(Path.GetFileName(file)))
                        {
                            results.Add(new FileInfo(file));
                        }
                    }
                    catch { /* skip unreadable entry */ }
                }

                string[] dirs;
                try { dirs = Directory.GetDirectories(dir); }
                catch { dirs = Array.Empty<string>(); }

                foreach (string sub in dirs)
                {
                    try
                    {
                        if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue;
                        stack.Push(sub);
                    }
                    catch { /* skip unreadable entry */ }
                }
            }
            return results;
        }

        private static List<FileInfo> FindFilesInSearchRoots(Func<string, bool> predicate)
        {
            var results = new List<FileInfo>();
            foreach (string root in GetPackageDirectories())
            {
                results.AddRange(FindFiles(predicate, root));
            }

            // Nothing in the standard "软件安装包" locations: fall back to a bounded scan of the
            // application's own drive so that a different folder layout still works.
            if (results.Count == 0)
            {
                results.AddRange(FindFilesOnAppDrive(predicate));
                if (results.Count == 0)
                {
                    string appDir = GetAppDirectory();
                    if (!string.IsNullOrEmpty(appDir)) results.AddRange(FindFiles(predicate, appDir));
                }
            }

            return results
                .GroupBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
        }

        private static readonly HashSet<string> ExcludedScanDirectories = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "System Volume Information",
            "$RECYCLE.BIN",
            "$WinREAgent",
            "$Windows.~BT",
            "$Windows.~WS",
            "WEPE",
            "Windows",
            "Program Files",
            "Program Files (x86)",
            "ProgramData",
            "Users",
            "AppData",
            "Config.Msi",
            "Recovery",
            "PerfLogs",
            "node_modules",
            ".git",
            "__pycache__"
        };

        private static bool IsExcludedScanDirectory(string name)
        {
            if (string.IsNullOrEmpty(name)) return false;
            if (ExcludedScanDirectories.Contains(name)) return true;
            // Transient 7-Zip self-extraction folders (7zSxxxx / 7zOxxxx) hold temporary copies
            // of installers; skip them so the same driver is not listed twice.
            return name.StartsWith("7zS", StringComparison.OrdinalIgnoreCase)
                || name.StartsWith("7zO", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// Bounded fallback scan of the application's own drive only.
        /// Excludes system directories and heavy boot/recovery folders (WEPE etc.) so that
        /// tools organized in custom folders are still found without long scans.
        /// </summary>
        private static List<FileInfo> FindFilesOnAppDrive(Func<string, bool> predicate, int maxDepth = 6)
        {
            var results = new List<FileInfo>();
            string appDrive = GetAppDriveRoot();
            if (string.IsNullOrEmpty(appDrive) || !Directory.Exists(appDrive)) return results;

            var queue = new Queue<KeyValuePair<string, int>>();
            queue.Enqueue(new KeyValuePair<string, int>(appDrive, 0));

            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                string dir = current.Key;
                int depth = current.Value;

                string[] files;
                try { files = Directory.GetFiles(dir); }
                catch { files = Array.Empty<string>(); }

                foreach (string file in files)
                {
                    try
                    {
                        if (predicate(Path.GetFileName(file))) results.Add(new FileInfo(file));
                    }
                    catch { /* skip unreadable entry */ }
                }

                if (depth >= maxDepth) continue;

                string[] subDirs;
                try { subDirs = Directory.GetDirectories(dir); }
                catch { subDirs = Array.Empty<string>(); }

                foreach (string sub in subDirs)
                {
                    string subName;
                    try { subName = Path.GetFileName(sub); }
                    catch { continue; }

                    if (IsExcludedScanDirectory(subName)) continue;

                    try
                    {
                        if ((File.GetAttributes(sub) & FileAttributes.ReparsePoint) != 0) continue;
                    }
                    catch { continue; }

                    queue.Enqueue(new KeyValuePair<string, int>(sub, depth + 1));
                }
            }
            return results;
        }

        /// <summary>
        /// Finds WPS Office installers by name. The bundled 鸿合演示助手 (HiteWPSHelper.exe)
        /// is deliberately excluded because it is not a WPS Office installer.
        /// </summary>
        public static List<FileInfo> FindWpsInstallers()
        {
            var found = FindFilesInSearchRoots(name =>
            {
                if (!IsInstallerFile(name)) return false;
                string lower = name.ToLowerInvariant();
                if (lower.Contains("hitewpshelper")) return false;
                return lower.Contains("wps");
            });

            return found
                .OrderByDescending(f => f.Name.StartsWith("WPS", StringComparison.OrdinalIgnoreCase))
                .ThenByDescending(f => f.Name.IndexOf("x64", StringComparison.OrdinalIgnoreCase) >= 0)
                .ThenByDescending(f => f.LastWriteTimeUtc)
                .ThenBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Finds ungoogled-chromium installers by name, preferring x64 installer builds.
        /// </summary>
        public static List<FileInfo> FindChromiumInstallers()
        {
            var found = FindFilesInSearchRoots(name =>
            {
                if (!IsInstallerFile(name)) return false;
                string lower = name.ToLowerInvariant();
                return lower.Contains("chromium");
            });

            return found
                .OrderByDescending(f => f.Name.IndexOf("x64", StringComparison.OrdinalIgnoreCase) >= 0)
                .ThenByDescending(f => f.Name.IndexOf("installer", StringComparison.OrdinalIgnoreCase) >= 0)
                .ThenByDescending(f => f.LastWriteTimeUtc)
                .ThenBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        /// <summary>
        /// Finds 赫山教育云 installers: files whose names start with "hsjyy".
        /// </summary>
        public static List<FileInfo> FindHsjyyInstallers()
        {
            var found = FindFilesInSearchRoots(name =>
            {
                if (!IsInstallerFile(name)) return false;
                return name.StartsWith("hsjyy", StringComparison.OrdinalIgnoreCase);
            });

            return found
                .OrderByDescending(f => f.LastWriteTimeUtc)
                .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        // ===== New buttons: standalone tools on the application's drive =====

        /// <summary>
        /// Finds an executable by preferred relative paths on the application's drive.
        /// Also checks a sibling "常用软件" folder (handy when the drive mirrors the toolkit layout)
        /// and the detected package directories. Only the application's own drive is consulted.
        /// </summary>
        private static string FindAppFile(params string[] relativePaths)
        {
            string appDrive = GetAppDriveRoot();
            string appDir = GetAppDirectory();

            var bases = new List<string>();
            if (!string.IsNullOrEmpty(appDrive))
            {
                bases.Add(appDrive);
                bases.Add(Path.Combine(appDrive, "常用软件"));
            }
            if (!string.IsNullOrEmpty(appDir) && !bases.Contains(appDir, StringComparer.OrdinalIgnoreCase))
            {
                bases.Add(appDir);
            }
            foreach (string packageDir in GetPackageDirectories())
            {
                if (!bases.Contains(packageDir, StringComparer.OrdinalIgnoreCase)) bases.Add(packageDir);
            }

            foreach (string baseDir in bases)
            {
                foreach (string relative in relativePaths)
                {
                    try
                    {
                        string candidate = Path.Combine(baseDir, relative);
                        if (File.Exists(candidate)) return candidate;
                    }
                    catch { /* ignore */ }
                }
            }

            // Nothing at the preferred locations: fall back to a bounded scan of the application's
            // own drive and match the file name only, so custom folder layouts still work.
            foreach (string relative in relativePaths)
            {
                string fileName;
                try { fileName = Path.GetFileName(relative); }
                catch { continue; }
                if (string.IsNullOrEmpty(fileName)) continue;

                var matches = FindFilesOnAppDrive(
                    name => string.Equals(name, fileName, StringComparison.OrdinalIgnoreCase));
                if (matches.Count > 0)
                {
                    return matches
                        .OrderBy(f => f.FullName.Length)
                        .ThenBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                        .First()
                        .FullName;
                }
            }
            return null;
        }

        private static string PickPackageInstaller(Func<string, bool> namePredicate, Func<string, int> priority = null)
        {
            var found = FindFilesInSearchRoots(name => IsInstallerFile(name) && namePredicate(name));
            if (found.Count == 0) return null;

            var ordered = priority == null
                ? found.OrderByDescending(f => f.LastWriteTimeUtc).ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                : found.OrderBy(f => priority(f.Name))
                       .ThenByDescending(f => f.LastWriteTimeUtc)
                       .ThenBy(f => f.Name, StringComparer.OrdinalIgnoreCase);
            return ordered.FirstOrDefault()?.FullName;
        }

        public static string FindPft() => FindAppFile("pft.exe");
        public static string FindLocalSend() => FindAppFile(@"LocalSend\localsend_app.exe");
        public static string FindDismPlusPlus() => FindAppFile(@"Dism\Dism++x64.exe", @"Dism++\Dism++x64.exe");
        public static string FindPartitionAssistant() => FindAppFile(@"PA_Green\PartAssist.exe", "PartAssist.exe");
        public static string FindMeltdownPasswordViewer() => FindAppFile(@"bdhymmckq\MeltdownDFC.exe", "MeltdownDFC.exe");
        public static string FindCpuz() => FindAppFile(@"CPUZ\cpuz_x64.exe", @"CPUZ\cpuz.exe", "cpuz_x64.exe");

        public static string FindBginfo() =>
            PickPackageInstaller(name => name.StartsWith("Bginfo", StringComparison.OrdinalIgnoreCase));

        public static string Find7Zip() =>
            PickPackageInstaller(
                name => name.Equals("7zfm.exe", StringComparison.OrdinalIgnoreCase) || name.StartsWith("7z", StringComparison.OrdinalIgnoreCase),
                name => name.Equals("7zfm.exe", StringComparison.OrdinalIgnoreCase) ? 0 : 1);

        public static string FindHuorongAppStore() =>
            PickPackageInstaller(
                name => name.IndexOf("HrAppStore", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("火绒"),
                name => name.IndexOf("HrAppStore", StringComparison.OrdinalIgnoreCase) >= 0 ? 0 : 1);

        public static string FindRuntimes() =>
            PickPackageInstaller(
                name => name.Contains("运行库") || name.IndexOf("vcredist", StringComparison.OrdinalIgnoreCase) >= 0 ||
                        name.IndexOf("VC_redist", StringComparison.OrdinalIgnoreCase) >= 0,
                name => name.Contains("运行库") ? 0 : 1);

        public static string FindHygonDriver() =>
            PickPackageInstaller(name => name.IndexOf("Hygon", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("海光"));

        public static string FindIntelDriverAssistant() =>
            PickPackageInstaller(name => name.IndexOf("Intel", StringComparison.OrdinalIgnoreCase) >= 0 &&
                                         (name.IndexOf("Driver", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                          name.IndexOf("Support", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                          name.IndexOf("Assistant", StringComparison.OrdinalIgnoreCase) >= 0));

        public static string Find360DriverMaster() =>
            PickPackageInstaller(name => name.IndexOf("360Drv", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("360驱动"));

        public static string FindHpPrinterDriver() =>
            PickPackageInstaller(name => name.StartsWith("LJPro", StringComparison.OrdinalIgnoreCase) ||
                                         name.StartsWith("HP", StringComparison.OrdinalIgnoreCase) ||
                                         name.Contains("惠普") ||
                                         name.IndexOf("HP ", StringComparison.OrdinalIgnoreCase) >= 0);

        public static string FindPantumPrinterDriver() =>
            PickPackageInstaller(name => name.IndexOf("Pantum", StringComparison.OrdinalIgnoreCase) >= 0 || name.Contains("奔图"));

        /// <summary>
        /// Scans all installers in the package search roots and returns the printer drivers
        /// belonging to the requested brand ("hp" or "pantum"). Matching is done by file name
        /// (LJPro/HP/惠普, Pantum/奔图) and by brand-named sub folders.
        /// </summary>
        public static List<FileInfo> FindPrinterDrivers(string brandKey)
        {
            bool isHp = string.Equals(brandKey, "hp", StringComparison.OrdinalIgnoreCase);
            var allInstallers = new List<FileInfo>();
            foreach (string root in GetPackageDirectories())
            {
                allInstallers.AddRange(FindFiles(IsInstallerFile, root));
            }
            // Always also scan the application's own drive so brand drivers kept in custom
            // folders are included, not only the ones under "软件安装包".
            allInstallers.AddRange(FindFilesOnAppDrive(IsInstallerFile));

            allInstallers = allInstallers
                .GroupBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .ToList();
            var result = new List<FileInfo>();

            foreach (FileInfo file in allInstallers)
            {
                string name = file.Name;
                bool matched;
                if (isHp)
                {
                    matched = name.IndexOf("LJPro", StringComparison.OrdinalIgnoreCase) >= 0
                           || name.IndexOf("惠普", StringComparison.OrdinalIgnoreCase) >= 0
                           || name.IndexOf("LaserJet", StringComparison.OrdinalIgnoreCase) >= 0
                           || (name.IndexOf("HP", StringComparison.OrdinalIgnoreCase) >= 0
                               && (name.IndexOf("Printer", StringComparison.OrdinalIgnoreCase) >= 0
                                   || name.Contains("打印")
                                   || name.IndexOf("LJ", StringComparison.OrdinalIgnoreCase) >= 0
                                   || name.IndexOf("MFP", StringComparison.OrdinalIgnoreCase) >= 0
                                   || name.IndexOf("Laser", StringComparison.OrdinalIgnoreCase) >= 0
                                   || name.IndexOf("Deskjet", StringComparison.OrdinalIgnoreCase) >= 0
                                   || name.IndexOf("OfficeJet", StringComparison.OrdinalIgnoreCase) >= 0))
                           || DirectoryHasKeyword(file.DirectoryName, "惠普", "LJPro", "LaserJet")
                           || DirectoryHasHpBrandSegment(file.DirectoryName);
                }
                else
                {
                    matched = name.IndexOf("Pantum", StringComparison.OrdinalIgnoreCase) >= 0
                           || name.IndexOf("奔图", StringComparison.OrdinalIgnoreCase) >= 0
                           || DirectoryHasKeyword(file.DirectoryName, "奔图", "Pantum");
                }

                if (matched) result.Add(file);
            }

            return result
                .GroupBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .Select(g => g.First())
                .OrderBy(f => f.Name, StringComparer.OrdinalIgnoreCase)
                .ThenBy(f => f.FullName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }

        private static bool DirectoryHasKeyword(string directory, params string[] keywords)
        {
            if (string.IsNullOrEmpty(directory)) return false;

            string[] segments = directory.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string segment in segments)
            {
                foreach (string keyword in keywords)
                {
                    if (segment.IndexOf(keyword, StringComparison.OrdinalIgnoreCase) >= 0) return true;
                }
            }
            return false;
        }

        /// <summary>
        /// True when a folder name is the HP brand on its own ("HP", "HP Drivers", "HP_Printer"...).
        /// A bare substring test would wrongly treat "HPUSBFW" or "php" as HP printer folders.
        /// </summary>
        private static bool DirectoryHasHpBrandSegment(string directory)
        {
            if (string.IsNullOrEmpty(directory)) return false;

            string[] segments = directory.Split(
                new[] { Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar },
                StringSplitOptions.RemoveEmptyEntries);
            foreach (string segment in segments)
            {
                if (segment.IndexOf("惠普", StringComparison.OrdinalIgnoreCase) >= 0) return true;
                if (!segment.StartsWith("HP", StringComparison.OrdinalIgnoreCase)) continue;
                if (segment.Length == 2) return true;
                char next = segment[2];
                if (!char.IsLetter(next)) return true;
            }
            return false;
        }

        /// <summary>
        /// Finds the HarmonyOS Sans font folder on the application's drive
        /// (normally &lt;drive&gt;\HarmonyOS Sans).
        /// </summary>
        public static string FindHarmonyOsSansDirectory()
        {
            string appDrive = GetAppDriveRoot();
            if (!string.IsNullOrEmpty(appDrive))
            {
                string direct = Path.Combine(appDrive, "HarmonyOS Sans");
                if (Directory.Exists(direct)) return direct;

                string common = Path.Combine(appDrive, "常用软件", "HarmonyOS Sans");
                if (Directory.Exists(common)) return common;
            }

            foreach (string packageDir in GetPackageDirectories())
            {
                string candidate = Path.Combine(packageDir, "HarmonyOS Sans");
                if (Directory.Exists(candidate)) return candidate;
            }

            if (!string.IsNullOrEmpty(appDrive))
            {
                string found = FindDirectoryBfs(appDrive, "HarmonyOS Sans", 6);
                if (!string.IsNullOrEmpty(found)) return found;
            }
            return null;
        }

        /// <summary>
        /// Counts installer files (exe/msi) directly inside a folder.
        /// </summary>
        public static int CountInstallerFiles(string folder)
        {
            if (string.IsNullOrEmpty(folder) || !Directory.Exists(folder)) return 0;
            try { return Directory.GetFiles(folder).Count(IsInstallerFile); }
            catch { return 0; }
        }
    }
}
