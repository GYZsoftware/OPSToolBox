using System;
using System.Text;
using System.Text.RegularExpressions;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Read-only detection of the Windows licensing channel.
    /// KMS activation is only valid for VL/VOL (Volume) licenses, which report channels such as
    /// "Volume:GVLK" (KMS client) or "Volume:MAK"; Retail / OEM channels must be refused.
    /// </summary>
    internal sealed class WindowsLicenseInfo
    {
        public bool Detected { get; set; }
        public string ProductKeyChannel { get; set; }
        public string Description { get; set; }
        public string LicenseStatus { get; set; }
        public string Error { get; set; }

        public bool IsVolumeLicense => Detected && IsVolumeChannel(ProductKeyChannel, Description);

        internal static bool IsVolumeChannel(string channel, string description)
        {
            string c = (channel ?? string.Empty).Trim();
            if (c.StartsWith("Volume", StringComparison.OrdinalIgnoreCase)) return true;

            string d = description ?? string.Empty;
            return d.IndexOf("VOLUME_KMSCLIENT", StringComparison.OrdinalIgnoreCase) >= 0
                || d.IndexOf("VOLUME_MAK", StringComparison.OrdinalIgnoreCase) >= 0
                || d.IndexOf("VOLUME_CSVLK", StringComparison.OrdinalIgnoreCase) >= 0;
        }

        /// <summary>
        /// Queries SoftwareLicensingProduct first (structured ProductKeyChannel),
        /// and falls back to parsing "slmgr /dli" output if WMI/PowerShell is unavailable.
        /// Never changes any licensing state.
        /// </summary>
        public static WindowsLicenseInfo Detect()
        {
            var info = new WindowsLicenseInfo();

            string script =
                "$ErrorActionPreference='Stop';" +
                "$p = Get-CimInstance -ClassName SoftwareLicensingProduct -Filter \"PartialProductKey IS NOT NULL AND Name LIKE 'Windows%'\" | Select-Object -First 1;" +
                "if($p){ Write-Output ($p.ProductKeyChannel + '|' + $p.Description + '|' + $p.LicenseStatus) }";
            string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
            CommandResult result = CommandRunner.RunEx(
                "powershell.exe",
                "-NoProfile -NonInteractive -EncodedCommand " + encoded,
                30000);

            string output = (result.Output ?? string.Empty).Trim();
            if (!string.IsNullOrEmpty(output))
            {
                string[] lines = output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                foreach (string line in lines)
                {
                    string[] parts = line.Split('|');
                    if (parts.Length >= 2)
                    {
                        info.ProductKeyChannel = parts[0].Trim();
                        info.Description = parts[1].Trim();
                        info.LicenseStatus = parts.Length >= 3 ? parts[2].Trim() : string.Empty;
                        info.Detected = !string.IsNullOrEmpty(info.ProductKeyChannel) || !string.IsNullOrEmpty(info.Description);
                        if (info.Detected) return info;
                    }
                }
            }

            // Fallback: slmgr /dli displays the English channel token (e.g. "OEM_DM channel",
            // "VOLUME_KMSCLIENT channel") even on localized Windows. This is read-only.
            CommandResult slmgr = CommandRunner.RunSlmgr("/dli");
            string slmgrText = slmgr.Output ?? string.Empty;
            string channel = ExtractChannelFromText(slmgrText);
            if (!string.IsNullOrEmpty(channel))
            {
                info.ProductKeyChannel = channel;
                info.Description = slmgrText;
                info.Detected = true;
                info.Error = null;
                return info;
            }

            info.Error = string.IsNullOrWhiteSpace(output)
                ? (string.IsNullOrWhiteSpace(slmgrText) ? "未能获取 Windows 授权信息" : slmgrText)
                : output;
            return info;
        }

        private static string ExtractChannelFromText(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;

            // Examples: "Windows(R) Operating System, OEM_DM channel",
            //           "Windows(R) Operating System, VOLUME_KMSCLIENT channel",
            //           "Windows(R) Operating System, VOLUME_MAK channel".
            var match = Regex.Match(
                text,
                @"\b(VOLUME_[A-Z]+|OEM_[A-Z]+|RETAIL|Volume:[A-Z]+)\b",
                RegexOptions.IgnoreCase);
            if (!match.Success) return null;

            string matched = match.Groups[1].Value;
            if (matched.StartsWith("VOLUME_", StringComparison.OrdinalIgnoreCase))
            {
                return "Volume:" + matched.Substring(7);
            }
            return matched;
        }
    }
}
