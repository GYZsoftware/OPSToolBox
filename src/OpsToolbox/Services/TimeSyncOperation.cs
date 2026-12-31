using System.Threading;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 3: synchronize the system clock with Fudan University's NTP server.
    /// </summary>
    public sealed class TimeSyncOperation : IOpsOperation
    {
        private const string NtpHost = "ntp.fudan.edu.cn";
        // 0x8 = client mode; the server is used as a normal NTP upstream.
        private const string NtpServer = NtpHost + ",0x8";

        public string Name => "复旦 NTP 时间同步";

        public OperationResult Run()
        {
            // 1. Make sure the Windows Time service is automatic and running.
            CommandRunner.RunEx("sc.exe", "config W32Time start= auto");
            CommandRunner.RunEx("net.exe", "start W32Time");

            // 2. Point the time client at Fudan University's NTP server.
            RegistryHelper.SetString(
                "HKLM",
                @"SYSTEM\CurrentControlSet\Services\W32Time\Parameters",
                "NtpServer",
                NtpServer);

            RegistryHelper.SetString(
                "HKLM",
                @"SYSTEM\CurrentControlSet\Services\W32Time\Parameters",
                "Type",
                "NTP");

            RegistryHelper.SetDword(
                "HKLM",
                @"SYSTEM\CurrentControlSet\Services\W32Time\TimeProviders\NtpClient",
                "Enabled",
                1);

            RegistryHelper.SetDword(
                "HKLM",
                @"SYSTEM\CurrentControlSet\Services\W32Time\TimeProviders\NtpClient",
                "SpecialPollInterval",
                3600);

            // 3. Apply the configuration.
            CommandResult config = CommandRunner.RunEx(
                "w32tm.exe",
                "/config /manualpeerlist:\"" + NtpServer + "\" /syncfromflags:manual /reliable:no /update");

            // 4. Force an immediate synchronization. Retry once: the service may need a moment.
            CommandResult resync = CommandRunner.RunEx("w32tm.exe", "/resync", 60000);
            if (!resync.Success)
            {
                Thread.Sleep(3000);
                resync = CommandRunner.RunEx("w32tm.exe", "/resync", 60000);
            }

            CommandResult status = CommandRunner.RunEx("w32tm.exe", "/query /status");

            bool success = config.Success && resync.Success;

            string configLabel = config.Success ? "【w32tm /config】" : "【w32tm /config（退出码 " + config.ExitCode + "）】";
            string resyncLabel = resync.Success ? "【w32tm /resync】" : "【w32tm /resync（退出码 " + resync.ExitCode + "）】";
            string statusLabel = status.Success ? "【w32tm /query /status】" : "【w32tm /query /status（退出码 " + status.ExitCode + "）】";
            string failureHint = success
                ? string.Empty
                : "\n\n请检查本机是否能访问外网（UDP 123 端口）后重试；时间服务器配置本身已写入。";

            return new OperationResult
            {
                Success = success,
                Message =
                    "时间服务器：" + NtpHost + "（复旦大学）\n\n" +
                    configLabel + "\n" + (config.Output ?? "(无输出)") + "\n\n" +
                    resyncLabel + "\n" + (resync.Output ?? "(无输出)") + "\n\n" +
                    statusLabel + "\n" + (status.Output ?? "(无输出)") + failureHint
            };
        }
    }
}
