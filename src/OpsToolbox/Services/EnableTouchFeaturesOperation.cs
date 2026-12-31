using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 6: enable the taskbar touch keyboard icon and the touchpad / virtual touchpad.
    /// </summary>
    public sealed class EnableTouchFeaturesOperation : IOpsOperation
    {
        public string Name => "触摸键盘/触摸板";

        public OperationResult Run()
        {
            // Touch keyboard taskbar icon (per user).
            // The real key lives under Software\Microsoft\TabletTip\1.7 (NOT under ...\CurrentVersion).
            RegistryHelper.SetDword(
                "HKCU",
                @"Software\Microsoft\TabletTip\1.7",
                "TipbandDesiredVisibility",
                1);

            // Turn the precision touchpad itself on (Settings -> Bluetooth & devices -> Touchpad).
            RegistryHelper.SetDword(
                "HKCU",
                @"Software\Microsoft\Windows\CurrentVersion\PrecisionTouchPad\Status",
                "Enabled",
                1);

            // Virtual touchpad taskbar icon (per user).
            RegistryHelper.SetDword(
                "HKCU",
                @"Software\Microsoft\Touchpad",
                "TouchpadDesiredVisibility",
                1);

            // Allow the virtual touchpad (per device, extra safety).
            RegistryHelper.SetDword(
                "HKLM",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\PrecisionTouchPad",
                "EnableVirtualTouchpad",
                1);

            // Restart Explorer to refresh the system tray icons.
            CommandRunner.RestartExplorer();

            return new OperationResult
            {
                Success = true,
                Message =
                    "触摸键盘任务栏图标 → 显示\n" +
                    "精密触摸板 → 启用\n" +
                    "虚拟触摸板任务栏图标 → 显示\n\n" +
                    "已重启资源管理器。若图标未出现，请到「设置 → 个性化 → 任务栏 → 系统托盘图标」中查看；\n" +
                    "触摸板/虚拟触摸板还需要设备具备相应的触摸板硬件。"
            };
        }
    }
}
