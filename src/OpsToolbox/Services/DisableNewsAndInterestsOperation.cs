using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 4: turn off "News and interests" on the taskbar
    /// (also hides the Windows 11 widgets entry, which replaced it).
    /// </summary>
    public sealed class DisableNewsAndInterestsOperation : IOpsOperation
    {
        public string Name => "关闭资讯与兴趣";

        public OperationResult Run()
        {
            const string advanced = @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced";

            // Windows 10: News and interests on the taskbar.
            RegistryHelper.SetDword("HKCU", advanced, "TaskbarMn", 0);

            // Windows 11: Widgets (the successor of News and interests).
            RegistryHelper.SetDword("HKCU", advanced, "TaskbarDa", 0);

            CommandRunner.RestartExplorer();

            return new OperationResult
            {
                Success = true,
                Message =
                    "已设置 TaskbarMn = 0（关闭「资讯和兴趣」）。\n" +
                    "已设置 TaskbarDa = 0（关闭 Windows 11「小组件」）。\n" +
                    "已重启资源管理器。"
            };
        }
    }
}
