using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Switches the touch keyboard back to the legacy (pre-Windows 10) keyboard experience.
    /// </summary>
    public sealed class LegacyTouchKeyboardOperation : IOpsOperation
    {
        public string Name => "旧版触摸键盘";

        private const string TabletTipKey = @"Software\Microsoft\TabletTip\1.7";

        public OperationResult Run()
        {
            RegistryHelper.SetDword("HKCU", TabletTipKey, "DisableNewKeyboardExperience", 1);

            // End the currently running touch keyboard so the next launch reads the new setting,
            // then restart Explorer to refresh the taskbar integration.
            CommandRunner.RunEx("taskkill.exe", "/F /IM TabTip.exe", 10000);
            CommandRunner.RestartExplorer();

            int? value = RegistryHelper.GetDword("HKCU", TabletTipKey, "DisableNewKeyboardExperience");
            bool success = value == 1;

            return new OperationResult
            {
                Success = success,
                Message = success
                    ? "已设置 HKCU\\" + TabletTipKey + "\\DisableNewKeyboardExperience = 1（DWORD）。\n" +
                      "已结束 TabTip.exe 并重启资源管理器；再次打开触摸键盘时将使用旧版触摸键盘界面。"
                    : "写入后读取到的 DisableNewKeyboardExperience 不是 1，设置可能未生效。"
            };
        }
    }
}
