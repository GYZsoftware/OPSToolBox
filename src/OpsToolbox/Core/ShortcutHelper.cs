using System;
using System.IO;
using System.Runtime.InteropServices;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Creates Windows .lnk shortcuts through WScript.Shell.
    /// </summary>
    public static class ShortcutHelper
    {
        public static string CreateShortcut(
            string shortcutPath,
            string targetPath,
            string workingDirectory = null,
            string description = null,
            string iconPath = null)
        {
            if (string.IsNullOrWhiteSpace(shortcutPath))
                throw new ArgumentException("快捷方式路径不能为空。", nameof(shortcutPath));
            if (string.IsNullOrWhiteSpace(targetPath) || !File.Exists(targetPath))
                throw new FileNotFoundException("快捷方式指向的程序不存在。", targetPath);

            string shortcutDir = Path.GetDirectoryName(shortcutPath);
            if (!string.IsNullOrEmpty(shortcutDir))
            {
                Directory.CreateDirectory(shortcutDir);
            }

            Type shellType = Type.GetTypeFromProgID("WScript.Shell");
            if (shellType == null)
            {
                throw new InvalidOperationException("系统不支持 WScript.Shell，无法创建快捷方式。");
            }

            object shellObject = null;
            object shortcutObject = null;
            try
            {
                shellObject = Activator.CreateInstance(shellType);
                dynamic shell = shellObject;
                shortcutObject = shell.CreateShortcut(shortcutPath);
                dynamic shortcut = shortcutObject;

                shortcut.TargetPath = targetPath;
                shortcut.WorkingDirectory = string.IsNullOrEmpty(workingDirectory)
                    ? (Path.GetDirectoryName(targetPath) ?? string.Empty)
                    : workingDirectory;
                shortcut.IconLocation = (string.IsNullOrEmpty(iconPath) ? targetPath : iconPath) + ",0";
                shortcut.Description = description ?? string.Empty;
                shortcut.Save();
            }
            finally
            {
                if (shortcutObject != null)
                {
                    try { Marshal.FinalReleaseComObject(shortcutObject); } catch { /* best effort */ }
                }
                if (shellObject != null)
                {
                    try { Marshal.FinalReleaseComObject(shellObject); } catch { /* best effort */ }
                }
            }

            if (!File.Exists(shortcutPath))
            {
                throw new IOException("快捷方式创建失败：" + shortcutPath);
            }
            return shortcutPath;
        }

        public static string CreateDesktopShortcut(
            string name,
            string targetPath,
            string workingDirectory = null,
            string description = null)
        {
            string desktop = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            return CreateShortcut(Path.Combine(desktop, name + ".lnk"), targetPath, workingDirectory, description);
        }
    }
}
