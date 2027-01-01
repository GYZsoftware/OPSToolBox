using System;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Shows the four requested desktop icons (This PC, Recycle Bin, User's Files, Network),
    /// sorts desktop icons by item type (ascending, which keeps This PC first), and enables
    /// automatic arrangement and snap-to-grid.
    /// HideDesktopIcons values are 1 = hidden, 0 = shown.
    /// </summary>
    public sealed class DesktopIconsOperation : IOpsOperation
    {
        public string Name => "桌面图标设置";

        private const string DesktopBagKey = @"Software\Microsoft\Windows\Shell\Bags\1\Desktop";

        // FOLDERFLAGS values (shobjidl_core.h): FWF_AUTOARRANGE = 0x1, FWF_SNAPTOGRID = 0x4.
        private const int FwfAutoArrange = 0x00000001;
        private const int FwfSnapToGrid = 0x00000004;

        // Desktop bag base flags (FWF_DESKTOP and other default desktop view flags),
        // used only when the FFlags value does not exist yet.
        private const int DefaultDesktopFlags = 0x40200220;

        private static readonly byte[] SortByItemTypeAscending = BuildSortByItemType();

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

            // Keep all existing desktop view flags, then force Auto arrange + Snap to grid on.
            int flags = RegistryHelper.GetDword("HKCU", DesktopBagKey, "FFlags") ?? DefaultDesktopFlags;
            flags |= FwfAutoArrange | FwfSnapToGrid;
            RegistryHelper.SetDword("HKCU", DesktopBagKey, "FFlags", flags);

            // Persist "Sort by -> Item type" for the desktop folder view.
            RegistryHelper.SetBinary("HKCU", DesktopBagKey, "Sort", SortByItemTypeAscending);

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
                    "桌面图标排序方式：项目类型（升序，此电脑在前）\n" +
                    "自动排列图标：已启用\n" +
                    "将图标与网格对齐：已启用\n\n" +
                    "已重启资源管理器，设置立即生效。"
            };
        }

        /// <summary>
        /// Shell bag "Sort" binary layout:
        ///   16 zero bytes header, DWORD column count, then one SORTCOLUMN
        ///   (PROPERTYKEY fmtid + pid, then SORTDIRECTION).
        /// System.ItemType = {28636AA6-953D-11D2-B5D6-00C04FD918D0}, PID 11; ascending = 1.
        /// This is the native "Item type" sort used by the desktop context menu; ascending
        /// order places "This PC" first.
        /// </summary>
        private static byte[] BuildSortByItemType()
        {
            byte[] data = new byte[44];
            BitConverter.GetBytes((uint)1).CopyTo(data, 16);
            byte[] fmtid = new Guid("28636AA6-953D-11D2-B5D6-00C04FD918D0").ToByteArray();
            Array.Copy(fmtid, 0, data, 20, 16);
            BitConverter.GetBytes((uint)11).CopyTo(data, 36);
            BitConverter.GetBytes((int)1).CopyTo(data, 40);
            return data;
        }
    }
}
