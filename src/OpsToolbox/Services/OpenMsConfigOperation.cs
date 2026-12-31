using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Opens Windows System Configuration (msconfig.exe).
    /// </summary>
    public sealed class OpenMsConfigOperation : IOpsOperation
    {
        public string Name => "MSConfig";

        public OperationResult Run()
        {
            CommandRunner.StartShell("msconfig.exe");
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已打开系统配置（msconfig）。"
            };
        }
    }
}
