using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 15: reboot into the firmware (BIOS/UEFI) settings screen.
    /// Uses "shutdown /r /fw", which requires UEFI firmware.
    /// </summary>
    public sealed class RebootToBiosOperation : IOpsOperation, IConfirmableOperation
    {
        public string Name => "重启进入 BIOS";

        public string ConfirmTitle => "重启进入 BIOS/UEFI";

        public string ConfirmMessage =>
            "将立即重启计算机，并请求固件进入 BIOS/UEFI 设置界面。\n\n" +
            "⚠️ 请先保存所有未保存的工作。\n" +
            "⚠️ 该功能需要 UEFI 启动模式；传统 Legacy BIOS 机型可能不支持（命令会报错，计算机不会重启）。\n\n" +
            "确定现在重启进入 BIOS 吗？";

        public OperationResult Run()
        {
            // /fw: firmware UI on next boot. Requires /r and UEFI firmware.
            CommandResult r = CommandRunner.RunEx("shutdown.exe", "/r /fw /t 0");
            if (!r.Success)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "无法请求固件进入 BIOS/UEFI（退出码 " + r.ExitCode + "）：\n" +
                        (r.Output ?? "(无输出)") + "\n\n" +
                        "提示：shutdown /fw 仅支持 UEFI 启动；传统 Legacy BIOS 机型请在开机时按 Del / F2 等热键进入 BIOS。\n" +
                        "计算机未重启。"
                };
            }

            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "计算机正在重启并进入 BIOS/UEFI 设置。"
            };
        }
    }
}
