using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 5: disable SmartScreen (Windows Apps and Browser control + Edge filters).
    /// </summary>
    public sealed class DisableSmartScreenOperation : IOpsOperation
    {
        public string Name => "关闭 SmartScreen";

        public OperationResult Run()
        {
            // Windows Apps and Browser control (runtime policy, takes effect immediately)
            RegistryHelper.SetString(
                "HKLM",
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Explorer",
                "SmartScreenEnabled",
                "Off");

            // Lock via policy to prevent it from being re-enabled: EnableSmartScreen = 0
            RegistryHelper.SetDword(
                "HKLM",
                @"SOFTWARE\Policies\Microsoft\Windows\System",
                "EnableSmartScreen",
                0);

            // Microsoft Edge SmartScreen and PUA detection
            RegistryHelper.SetDword(
                "HKLM",
                @"SOFTWARE\Policies\Microsoft\Edge",
                "SmartScreenEnabled",
                0);
            RegistryHelper.SetDword(
                "HKLM",
                @"SOFTWARE\Policies\Microsoft\Edge",
                "SmartScreenPuaEnabled",
                0);

            return new OperationResult
            {
                Success = true,
                Message =
                    "Windows 应用与浏览器控制 → Off\n" +
                    "组策略 EnableSmartScreen = 0（防止被改回）\n" +
                    "Edge SmartScreenEnabled = 0\n" +
                    "Edge SmartScreenPuaEnabled = 0\n\n" +
                    "⚠️ 这会降低系统对恶意下载/未知应用的防护，请谨慎使用。"
            };
        }
    }
}
