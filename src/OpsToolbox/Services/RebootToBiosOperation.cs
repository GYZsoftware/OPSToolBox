using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 15: reboot into the firmware (UEFI BIOS) settings screen.
    /// Uses "shutdown /r /fw", which requires UEFI firmware that exposes the firmware settings boot option.
    /// </summary>
    public sealed class RebootToBiosOperation : IOpsOperation, IConfirmableOperation
    {
        public string Name => "重启进入 UEFI BIOS";

        public string ConfirmTitle => "重启进入 UEFI BIOS";

        public string ConfirmMessage =>
            "将立即重启计算机，并请求固件进入 UEFI BIOS 设置界面。\n\n" +
            "⚠️ 请先保存所有未保存的工作。\n" +
            "⚠️ 该功能要求 UEFI 启动模式，且固件需支持“进入固件设置”启动项；传统 Legacy 启动方式或固件不支持的机型会报错（如 203），计算机不会重启。\n\n" +
            "确定现在重启进入 UEFI BIOS 吗？";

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
                        "无法请求固件进入 UEFI BIOS（退出码 " + r.ExitCode + "）：\n" +
                        (r.Output ?? "(无输出)") + "\n\n" +
                        "提示：shutdown /fw 需要 UEFI 启动且固件支持“进入固件设置”启动项；传统 Legacy 启动方式或不支持的机型请在开机时按 Del / F2（Lenovo 机型可试 F1）等热键进入 UEFI BIOS。\n" +
                        "计算机未重启。"
                };
            }

            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "计算机正在重启并进入 UEFI BIOS 设置。"
            };
        }
    }
}
