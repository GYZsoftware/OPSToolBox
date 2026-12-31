using System;
using System.Diagnostics;
using System.IO;
using System.Text;
using System.Threading;

namespace OpsToolbox.Core
{
    /// <summary>
    /// Restarts the currently running application process.
    /// Used by the "强制重启" button to recover from an operation that appears stuck.
    /// </summary>
    public static class AppRestarter
    {
        public static void Restart()
        {
            string processPath = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(processPath))
            {
                throw new InvalidOperationException("无法获取当前程序的可执行文件路径。");
            }

            string[] args = Environment.GetCommandLineArgs();
            string processName = Path.GetFileName(processPath);
            bool hostedByDotnet =
                string.Equals(processName, "dotnet.exe", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(processName, "dotnet", StringComparison.OrdinalIgnoreCase);

            var psi = new ProcessStartInfo
            {
                FileName = processPath,
                UseShellExecute = true,
                WorkingDirectory = hostedByDotnet ? Environment.CurrentDirectory : AppContext.BaseDirectory
            };

            var arguments = new StringBuilder();
            if (hostedByDotnet)
            {
                // Started as "dotnet OpsToolbox.dll [args]": args[0] is the managed dll path.
                foreach (string arg in args)
                {
                    AppendQuoted(arguments, arg);
                }
                psi.UseShellExecute = false;
            }
            else
            {
                // Started as OpsToolbox.exe [args]: args[0] is the exe itself, forward the rest.
                for (int i = 1; i < args.Length; i++)
                {
                    AppendQuoted(arguments, args[i]);
                }
            }
            psi.Arguments = arguments.ToString().TrimEnd();

            // Release the single-instance lock before starting the replacement process,
            // otherwise the fresh instance would be rejected as a duplicate.
            SingleInstanceGuard.Release();
            try
            {
                Process.Start(psi);
            }
            catch
            {
                // Starting the replacement failed; keep this instance usable.
                SingleInstanceGuard.TryAcquire();
                throw;
            }

            // Give the fresh instance a moment to initialize, then terminate this one immediately.
            // This abandons any background operation that is still running in this process.
            Thread.Sleep(200);
            Environment.Exit(0);
        }

        private static void AppendQuoted(StringBuilder sb, string value)
        {
            if (sb.Length > 0) sb.Append(' ');
            sb.Append('"').Append((value ?? string.Empty).Replace("\"", "\\\"")).Append('"');
        }
    }
}
