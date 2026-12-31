using System;
using System.IO;
using System.Linq;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Opens the 赫山教育云 installer: walks the current application's search scope
    /// (its own drive only) for installer files whose names start with "hsjyy".
    /// </summary>
    public sealed class InstallHsjyyOperation : IOpsOperation
    {
        public string Name => "赫山教育云";

        public OperationResult Run()
        {
            var candidates = SourceLocator.FindHsjyyInstallers();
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
                    "已打开赫山教育云安装程序：\n" + installer.FullName + "\n\n" +
                    "匹配到的安装包：\n" + list
            };
        }
    }
}
