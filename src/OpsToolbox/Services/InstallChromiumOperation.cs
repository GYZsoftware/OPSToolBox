using System;
using System.Diagnostics;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 11b: install ungoogled-chromium 64-bit.
    /// Tries a silent per-machine install first (/silent /install --system-level);
    /// if that fails or cannot be verified, opens the installer interactively (like WPS).
    /// </summary>
    public sealed class InstallChromiumOperation : IOpsOperation
    {
        private const int SilentTimeoutMs = 300000;

        // Chromium mini_installer switches: /silent /install is the documented unattended mode,
        // --system-level installs per-machine (Program Files), --do-not-launch-chrome avoids auto-start.
        private const string SilentArguments = "/silent /install --system-level --do-not-launch-chrome";

        public string Name => "Chrome 64位";

        public OperationResult Run()
        {
            var candidates = SourceLocator.FindChromiumInstallers();
            if (candidates.Count == 0)
            {
                // The installer may be unavailable while Chromium is already installed.
                // Returning success here still lets the caller offer the "set default browser" step.
                string existing = ChromiumIntegration.FindInstalledChrome();
                if (!string.IsNullOrEmpty(existing))
                {
                    return new OperationResult
                    {
                        Success = true,
                        SuppressSuccessDialog = true,
                        Message = "未找到安装包，但检测到已安装的 Chromium：\n" + existing
                    };
                }

                return new OperationResult
                {
                    Success = false,
                    FileMissing = true,
                    Message = "文件缺失，请检查！"
                };
            }

            FileInfo installer = candidates[0];
            bool isExe = string.Equals(installer.Extension, ".exe", StringComparison.OrdinalIgnoreCase);
            string reason;

            if (isExe)
            {
                CommandResult silent = new CommandResult { ExitCode = -1, Output = "未执行" };
                Exception silentError = null;

                try
                {
                    silent = RunInstallerSilently(installer);
                }
                catch (Exception ex)
                {
                    silentError = ex;
                }

                string foundPath = null;
                if (silent.Success)
                {
                    // Give the installer a moment to finish writing files / registry entries.
                    for (int i = 0; i < 10 && foundPath == null; i++)
                    {
                        foundPath = ChromiumIntegration.FindInstalledChrome();
                        if (foundPath == null) Thread.Sleep(1000);
                    }
                }

                if (silent.Success && foundPath != null)
                {
                    return new OperationResult
                    {
                        Success = true,
                        SuppressSuccessDialog = true,
                        Message = "已静默安装 ungoogled-chromium 64 位：\n" + foundPath
                    };
                }

                if (silentError != null)
                {
                    reason = "启动静默安装失败：" + silentError.Message;
                }
                else if (!silent.Success)
                {
                    reason = "静默安装退出码 " + silent.ExitCode +
                             (string.IsNullOrWhiteSpace(silent.Output) ? string.Empty : "，" + silent.Output);
                }
                else
                {
                    reason = "静默安装返回成功，但未在常见位置检测到 chrome.exe";
                }
            }
            else
            {
                reason = "该安装包是 MSI，交由 Windows Installer 打开";
            }

            // Fallback: open the installer interactively, same as the WPS button.
            if (isExe)
            {
                CommandRunner.StartShell(installer.FullName, null, installer.DirectoryName);
            }
            else
            {
                CommandRunner.StartShell("msiexec.exe", "/i \"" + installer.FullName + "\"");
            }

            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = false,
                Message =
                    "静默安装未完成（" + reason + "），已改为打开安装程序：\n" +
                    installer.FullName + "\n\n请在弹出的安装界面中完成安装。"
            };
        }

        private static CommandResult RunInstallerSilently(FileInfo installer)
        {
            var psi = new ProcessStartInfo
            {
                FileName = installer.FullName,
                Arguments = SilentArguments,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                WorkingDirectory = installer.DirectoryName
            };

            using (var proc = Process.Start(psi))
            {
                if (proc == null)
                {
                    return new CommandResult { ExitCode = -1, Output = "无法启动安装程序" };
                }

                Task<string> stdout = proc.StandardOutput.ReadToEndAsync();
                Task<string> stderr = proc.StandardError.ReadToEndAsync();

                if (!proc.WaitForExit(SilentTimeoutMs))
                {
                    try { proc.Kill(true); } catch { /* best effort */ }
                    return new CommandResult
                    {
                        ExitCode = -1,
                        Output = "静默安装超时（" + (SilentTimeoutMs / 1000) + " 秒）"
                    };
                }

                string output = (stdout.GetAwaiter().GetResult().Trim() + "\n" +
                                 stderr.GetAwaiter().GetResult().Trim()).Trim();
                return new CommandResult { ExitCode = proc.ExitCode, Output = output };
            }
        }
    }
}
