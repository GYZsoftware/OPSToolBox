using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Shows the four requested desktop icons: This PC, Recycle Bin, User's Files, Network.
    /// HideDesktopIcons values are 1 = hidden, 0 = shown.
    /// </summary>
    public sealed class DesktopIconsOperation : IOpsOperation
    {
        public string Name => "桌面图标设置";

        private const string NewStartPanelKey =
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\NewStartPanel";

        private const string ClassicStartMenuKey =
            @"Software\Microsoft\Windows\CurrentVersion\Explorer\HideDesktopIcons\ClassicStartMenu";

        private static readonly string[] Guids =
        {
            "{20D04FE0-3AEA-1069-A2D8-08002B30309D}", // 计算机（此电脑）
            "{645FF040-5081-101B-9F08-00AA002F954E}", // 回收站
            "{59031A47-3F72-44A7-89C5-5595FE6B30EE}", // 用户的文件
            "{F02C1A0D-BE21-4350-88B0-7367FC96EF3C}"  // 网络
        };

        public OperationResult Run()
        {
            foreach (string guid in Guids)
            {
                RegistryHelper.SetDword("HKCU", NewStartPanelKey, guid, 0);
                RegistryHelper.SetDword("HKCU", ClassicStartMenuKey, guid, 0);
            }

            CommandRunner.RestartExplorer();

            return new OperationResult
            {
                Success = true,
                Message =
                    "已启用以下桌面图标：\n" +
                    "  计算机（此电脑）\n" +
                    "  回收站\n" +
                    "  用户的文件\n" +
                    "  网络\n\n" +
                    "已重启资源管理器，设置立即生效。"
            };
        }
    }
}
