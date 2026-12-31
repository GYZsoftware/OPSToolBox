using System;
using System.IO;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// "我要安装" flow for LocalSend: copy the whole LocalSend folder from the application's
    /// drive to a user-selected install directory, then create a desktop shortcut.
    /// </summary>
    public sealed class InstallLocalSendOperation : IOpsOperation
    {
        private readonly string _installDirectory;
        private readonly string _shortcutDirectory;

        /// <param name="installDirectory">Target folder chosen by the user.</param>
        /// <param name="shortcutDirectory">Overridable shortcut folder for testing; null means the Desktop.</param>
        public InstallLocalSendOperation(string installDirectory, string shortcutDirectory = null)
        {
            _installDirectory = installDirectory;
            _shortcutDirectory = shortcutDirectory;
        }

        public string Name => "LocalSend 安装";

        public OperationResult Run()
        {
            string sourceExe = SourceLocator.FindLocalSend();
            if (string.IsNullOrEmpty(sourceExe) || !File.Exists(sourceExe))
            {
                return new OperationResult
                {
                    Success = false,
                    FileMissing = true,
                    Message = "文件缺失，请检查！"
                };
            }

            if (string.IsNullOrWhiteSpace(_installDirectory))
            {
                return new OperationResult { Success = false, Message = "未选择安装路径。" };
            }

            string sourceDir;
            string destDir;
            try
            {
                sourceDir = Path.GetFullPath(Path.GetDirectoryName(sourceExe));
                destDir = Path.GetFullPath(_installDirectory);
            }
            catch (Exception ex)
            {
                return new OperationResult { Success = false, Message = "安装路径无效：" + ex.Message };
            }

            string sourceTrimmed = sourceDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string destTrimmed = destDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);

            if (destTrimmed.Equals(sourceTrimmed, StringComparison.OrdinalIgnoreCase) ||
                destTrimmed.StartsWith(sourceTrimmed + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "安装路径不能选择 LocalSend 源目录或其子目录。\n\n" +
                        "源目录：" + sourceDir + "\n" +
                        "所选路径：" + destDir
                };
            }

            try
            {
                Directory.CreateDirectory(destDir);
                CopyDirectory(sourceDir, destDir);

                string targetExe = Path.Combine(destDir, Path.GetFileName(sourceExe));
                if (!File.Exists(targetExe))
                {
                    return new OperationResult
                    {
                        Success = false,
                        FileMissing = true,
                        Message = "文件复制后未找到目标程序：\n" + targetExe
                    };
                }

                string shortcutDir = string.IsNullOrEmpty(_shortcutDirectory)
                    ? Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
                    : _shortcutDirectory;
                string shortcutPath = Path.Combine(shortcutDir, "LocalSend.lnk");
                ShortcutHelper.CreateShortcut(shortcutPath, targetExe, destDir, "LocalSend");

                return new OperationResult
                {
                    Success = true,
                    Message =
                        "LocalSend 已安装到：\n" + destDir + "\n\n" +
                        "已创建快捷方式：\n" + shortcutPath
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "安装 LocalSend 失败：" + ex.Message + "\n\n" +
                        "源目录：" + sourceDir + "\n" +
                        "安装路径：" + destDir
                };
            }
        }

        private static void CopyDirectory(string sourceDir, string destDir)
        {
            Directory.CreateDirectory(destDir);

            foreach (string file in Directory.GetFiles(sourceDir))
            {
                string target = Path.Combine(destDir, Path.GetFileName(file));
                File.Copy(file, target, true);
            }

            foreach (string subDir in Directory.GetDirectories(sourceDir))
            {
                try
                {
                    // Do not follow junctions/symlinks (avoids copy loops).
                    if ((File.GetAttributes(subDir) & FileAttributes.ReparsePoint) != 0) continue;
                }
                catch { continue; }

                CopyDirectory(subDir, Path.Combine(destDir, Path.GetFileName(subDir)));
            }
        }
    }
}
