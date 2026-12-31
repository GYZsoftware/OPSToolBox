using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 1: disable IPv6 globally via registry (requires a reboot).
    /// </summary>
    public sealed class DisableIpv6Operation : IOpsOperation
    {
        public string Name => "禁用 IPv6";

        public OperationResult Run()
        {
            const int DisabledComponents_All = 0xFF; // decimal 255, disables all IPv6 components

            RegistryHelper.SetDword(
                "HKLM",
                @"SYSTEM\CurrentControlSet\Services\Tcpip6\Parameters",
                "DisabledComponents",
                DisabledComponents_All);

            return new OperationResult
            {
                Success = true,
                Message =
                    "已设置注册表：全局禁用 IPv6（DisabledComponents = 0xFF）。\n\n" +
                    "⚠️ 需要重启计算机后才能生效。"
            };
        }
    }
}
