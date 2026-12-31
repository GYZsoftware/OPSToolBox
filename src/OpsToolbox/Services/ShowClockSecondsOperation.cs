using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 2: show seconds in the taskbar system clock.
    /// </summary>
    public sealed class ShowClockSecondsOperation : IOpsOperation
    {
        public string Name => "任务栏时钟读秒";

        public OperationResult Run()
        {
            RegistryHelper.SetDword(
                "HKCU",
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\Advanced",
                "ShowSecondsInSystemClock",
                1);

            // Restart Explorer so the change takes effect immediately
            CommandRunner.RestartExplorer();

            return new OperationResult
            {
                Success = true,
                Message =
                    "已设置 ShowSecondsInSystemClock = 1，并重启资源管理器。\n" +
                    "任务栏时钟现在显示秒数。"
            };
        }
    }
}
