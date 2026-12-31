using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 5: change the taskbar search box to a search icon.
    /// SearchboxTaskbarMode: 0 = hidden, 1 = icon, 2 = box, 3 = box with label.
    /// </summary>
    public sealed class SearchBoxToIconOperation : IOpsOperation
    {
        public string Name => "搜索栏改为图标";

        public OperationResult Run()
        {
            RegistryHelper.SetDword(
                "HKCU",
                @"Software\Microsoft\Windows\CurrentVersion\Search",
                "SearchboxTaskbarMode",
                1);

            CommandRunner.RestartExplorer();

            return new OperationResult
            {
                Success = true,
                Message =
                    "已设置 SearchboxTaskbarMode = 1（搜索图标）。\n" +
                    "已重启资源管理器。"
            };
        }
    }
}
