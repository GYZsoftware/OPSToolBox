using System;
using System.Diagnostics;
using System.Threading;
using System.Threading.Tasks;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Result of a command-line invocation: exit code plus combined stdout/stderr text.
    /// </summary>
    public sealed class CommandResult
    {
        public int ExitCode { get; set; }
        public string Output { get; set; }
        public bool Success => ExitCode == 0;
    }

    /// <summary>
    /// Runs a command-line program in a hidden window and captures its output.
    /// </summary>
    public static class CommandRunner
    {
        /// <summary>
        /// Runs a program with the given arguments; returns stdout + stderr text.
        /// </summary>
        public static string Run(string fileName, string arguments)
        {
            return RunEx(fileName, arguments).Output;
        }

        /// <summary>
        /// Runs a program and waits for it to exit (with a timeout), returning the exit code and output.
        /// Both stdout and stderr are read asynchronously so large outputs cannot deadlock.
        /// </summary>
        public static CommandResult RunEx(string fileName, string arguments, int timeoutMs = 60000)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                WindowStyle = ProcessWindowStyle.Hidden,
                LoadUserProfile = false
            };

            using (var proc = Process.Start(psi))
            {
                if (proc == null)
                {
                    return new CommandResult { ExitCode = -1, Output = "无法启动进程：" + fileName };
                }

                Task<string> stdoutTask = proc.StandardOutput.ReadToEndAsync();
                Task<string> stderrTask = proc.StandardError.ReadToEndAsync();

                if (!proc.WaitForExit(timeoutMs))
                {
                    try { proc.Kill(true); } catch { /* best effort */ }
                    return new CommandResult
                    {
                        ExitCode = -1,
                        Output = "命令执行超时（" + timeoutMs + " ms）：" + fileName + " " + (arguments ?? string.Empty)
                    };
                }

                string output = stdoutTask.GetAwaiter().GetResult().Trim();
                string error = stderrTask.GetAwaiter().GetResult().Trim();

                string joined = output;
                if (!string.IsNullOrWhiteSpace(error))
                {
                    joined = string.IsNullOrWhiteSpace(joined)
                        ? error
                        : joined + "\n" + error;
                }

                return new CommandResult { ExitCode = proc.ExitCode, Output = joined };
            }
        }

        /// <summary>
        /// Runs slmgr.vbs under cscript.exe so the activation output goes to stdout.
        /// </summary>
        public static CommandResult RunSlmgr(string arguments)
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string slmgrPath = System.IO.Path.Combine(windows, "System32", "slmgr.vbs");
            return RunEx("cscript.exe", "//nologo \"" + slmgrPath + "\" " + (arguments ?? string.Empty));
        }

        /// <summary>
        /// Starts an executable/document through the Windows shell (UseShellExecute).
        /// </summary>
        public static void StartShell(string fileName, string arguments = null, string workingDirectory = null)
        {
            var psi = new ProcessStartInfo
            {
                FileName = fileName,
                Arguments = arguments ?? string.Empty,
                UseShellExecute = true
            };
            if (!string.IsNullOrEmpty(workingDirectory))
            {
                psi.WorkingDirectory = workingDirectory;
            }
            Process.Start(psi);
        }

        /// <summary>
        /// Restarts Windows Explorer (refreshes the taskbar).
        /// </summary>
        public static void RestartExplorer()
        {
            Run("taskkill.exe", "/F /IM explorer.exe");
            Thread.Sleep(700);
            StartShell("explorer.exe");
        }

        /// <summary>
        /// Restarts the computer after a short delay (used after disabling IPv6).
        /// </summary>
        public static void RestartComputer(int seconds = 5)
        {
            Run("shutdown.exe", "/r /t " + seconds + " /c \"运维工具箱：系统设置已修改，即将重启以生效\"");
        }
    }
}
