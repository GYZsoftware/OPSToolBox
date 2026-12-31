using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 12: open System Information (msinfo32).
    /// </summary>
    public sealed class OpenSystemInfoOperation : IOpsOperation
    {
        public string Name => "系统信息";

        public OperationResult Run()
        {
            CommandRunner.StartShell("msinfo32.exe");
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已打开系统信息（msinfo32）。"
            };
        }
    }
}
