using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 13: open DirectX Diagnostic Tool (dxdiag).
    /// </summary>
    public sealed class OpenDxDiagOperation : IOpsOperation
    {
        public string Name => "DxDiag";

        public OperationResult Run()
        {
            CommandRunner.StartShell("dxdiag.exe");
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已打开 DirectX 诊断工具（DxDiag）。"
            };
        }
    }
}
