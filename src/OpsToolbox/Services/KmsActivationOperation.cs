using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 1: set the KMS host (kms.03k.org) and run activation (/skms + /ato).
    /// Only VL/VOL (Volume) editions are allowed; OEM / Retail editions are refused before
    /// any slmgr command is executed.
    /// </summary>
    public sealed class KmsActivationOperation : IOpsOperation
    {
        private const string KmsHost = "kms.03k.org";

        public string Name => "KMS 激活";

        public OperationResult Run()
        {
            // Detect the licensing channel first; never touch slmgr for non-volume editions.
            WindowsLicenseInfo license = WindowsLicenseInfo.Detect();

            string channel = string.IsNullOrWhiteSpace(license.ProductKeyChannel)
                ? "(未知)"
                : license.ProductKeyChannel.Trim();
            string description = string.IsNullOrWhiteSpace(license.Description)
                ? "(无)"
                : license.Description.Trim();

            if (!license.Detected)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "未能确认当前 Windows 的授权版本，KMS 激活未执行。\n\n" +
                        "检测输出：\n" +
                        (string.IsNullOrWhiteSpace(license.Error) ? "未能获取 Windows 授权信息" : license.Error.Trim()) + "\n\n" +
                        "未执行任何 slmgr 命令，系统激活状态未被修改。"
                };
            }

            if (!license.IsVolumeLicense)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "当前 Windows 不是 VL/VOL 批量许可版本，KMS 激活未执行。\n\n" +
                        "授权检测：\n" +
                        "  授权通道：" + channel + "\n" +
                        "  授权描述：" + description + "\n\n" +
                        "KMS 激活只适用于 VL/VOL（Volume）批量许可版本（如 Volume:GVLK、Volume:MAK）。\n" +
                        "OEM / Retail 版本请使用对应的正版激活方式。\n" +
                        "未执行任何 slmgr 命令，系统激活状态未被修改。"
                };
            }

            CommandResult setResult = CommandRunner.RunSlmgr("/skms " + KmsHost);
            CommandResult atoResult = CommandRunner.RunSlmgr("/ato");

            bool success = setResult.Success && atoResult.Success
                && !HasError(setResult.Output) && !HasError(atoResult.Output);

            // Only the raw slmgr output is shown; the unified dialog supplies the 成功/失败 header.
            string rawOutput = ((setResult.Output ?? string.Empty).Trim() + "\n\n" +
                                (atoResult.Output ?? string.Empty).Trim()).Trim();
            if (string.IsNullOrEmpty(rawOutput))
            {
                rawOutput = "(系统无输出)";
            }

            return new OperationResult
            {
                Success = success,
                Message = rawOutput
            };
        }

        private static bool HasError(string text)
        {
            var t = (text ?? string.Empty).ToLowerInvariant();
            return t.Contains("error") || t.Contains("0xc004") || t.Contains("0xc004f") ||
                   t.Contains("失败") || t.Contains("错误");
        }
    }
}
