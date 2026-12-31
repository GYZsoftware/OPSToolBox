using System;
using System.IO;
using System.Linq;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 11a: find WPS installers (file names containing "WPS") and open the WPS installer.
    /// The install package cache may contain helper programs with "WPS" in their name
    /// (e.g. HiteWPSHelper.exe = 鸿合演示助手); those are filtered out by SourceLocator.
    /// </summary>
    public sealed class InstallWpsOperation : IOpsOperation
    {
        public string Name => "WPS 64位";

        public OperationResult Run()
        {
            var candidates = SourceLocator.FindWpsInstallers();
            if (candidates.Count == 0)
            {
                return new OperationResult
                {
                    Success = false,
                    FileMissing = true,
                    Message = "文件缺失，请检查！"
                };
            }

            FileInfo installer = candidates[0];

            if (string.Equals(installer.Extension, ".msi", StringComparison.OrdinalIgnoreCase))
            {
                CommandRunner.StartShell("msiexec.exe", "/i \"" + installer.FullName + "\"");
            }
            else
            {
                CommandRunner.StartShell(installer.FullName, null, installer.DirectoryName);
            }

            string list = string.Join("\n", candidates.Take(5).Select((f, i) => "  " + (i + 1) + ". " + f.FullName));
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message =
                    "已打开 WPS 安装程序：\n" + installer.FullName + "\n\n" +
                    "匹配到的安装包：\n" + list
            };
        }
    }
}
