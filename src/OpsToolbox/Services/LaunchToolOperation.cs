using System;
using System.IO;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Generic "launch this tool/installer" operation. The locator returns the executable or
    /// installer path on the application's drive; .msi files are opened through msiexec.
    /// </summary>
    public sealed class LaunchToolOperation : IOpsOperation
    {
        private readonly string _name;
        private readonly Func<string> _locator;

        public LaunchToolOperation(string name, Func<string> locator)
        {
            _name = name;
            _locator = locator;
        }

        public string Name => _name;

        public OperationResult Run()
        {
            string path = null;
            try { path = _locator?.Invoke(); }
            catch { /* treated as not found below */ }

            if (string.IsNullOrEmpty(path) || !File.Exists(path))
            {
                return new OperationResult
                {
                    Success = false,
                    FileMissing = true,
                    Message = "文件缺失，请检查！"
                };
            }

            try
            {
                if (path.EndsWith(".msi", StringComparison.OrdinalIgnoreCase))
                {
                    CommandRunner.StartShell("msiexec.exe", "/i \"" + path + "\"");
                }
                else
                {
                    CommandRunner.StartShell(path, null, Path.GetDirectoryName(path));
                }

                return new OperationResult
                {
                    Success = true,
                    SuppressSuccessDialog = true,
                    Message = "已启动：" + path
                };
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = "启动失败：" + ex.Message + "\n\n" + path
                };
            }
        }
    }
}
