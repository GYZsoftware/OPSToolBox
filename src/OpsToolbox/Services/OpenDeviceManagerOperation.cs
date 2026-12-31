using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 9: open Windows Device Manager.
    /// </summary>
    public sealed class OpenDeviceManagerOperation : IOpsOperation
    {
        public string Name => "设备管理器";

        public OperationResult Run()
        {
            CommandRunner.StartShell("devmgmt.msc");
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已打开设备管理器。"
            };
        }
    }
}
