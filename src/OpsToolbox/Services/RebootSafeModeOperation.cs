using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Reboots to the Windows Startup Settings screen (the blue menu with "启用安全模式" etc.,
    /// equivalent to Advanced startup -> Troubleshoot -> Advanced options -> Startup Settings).
    /// Uses the one-time BCD flag "onetimeadvancedoptions", so the menu is shown on the next boot only.
    /// </summary>
    public sealed class RebootSafeModeOperation : IOpsOperation, IConfirmableOperation
    {
        public string Name => "重启进入安全模式";

        public string ConfirmTitle => "重启进入安全模式";

        public string ConfirmMessage =>
            "将设置下一次启动显示 Windows「启动设置」画面（与在高级启动中选择「启动设置」相同），然后重启计算机。\n\n" +
            "重启后会出现蓝色「启动设置」菜单，请按数字键 4 选择「启用安全模式」，\n" +
            "或按 5 选择「启用带网络连接的安全模式」。\n\n" +
            "⚠️ 请先保存所有未保存的工作。\n" +
            "⚠️ 若磁盘启用了 BitLocker，进入启动设置前可能需要输入恢复密钥。\n\n" +
            "确定现在重启吗？";

        public OperationResult Run()
        {
            // A leftover persistent safeboot flag (for example from an older version or msconfig)
            // would skip the Startup Settings menu, so clear it first (failure is harmless if absent).
            CommandRunner.RunEx("bcdedit.exe", "/deletevalue {current} safeboot");

            // one-time: the Startup Settings screen is shown on the next boot only.
            CommandResult set = CommandRunner.RunEx("bcdedit.exe", "/set {current} onetimeadvancedoptions on");
            if (!set.Success)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "无法设置「启动设置」一次性启动项（bcdedit 返回 " + set.ExitCode + "）：\n" +
                        (set.Output ?? "(无输出)") + "\n\n计算机未重启。"
                };
            }

            CommandResult shutdown = CommandRunner.RunEx(
                "shutdown.exe",
                "/r /t 5 /c \"运维工具箱：即将重启，请在启动设置中选择安全模式\"");
            if (!shutdown.Success)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "启动项已设置，但重启命令失败（退出码 " + shutdown.ExitCode + "）：\n" +
                        (shutdown.Output ?? "(无输出)") + "\n\n请手动重启计算机。"
                };
            }

            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已设置下一次启动显示「启动设置」画面，计算机将在 5 秒后重启。"
            };
        }
    }
}
