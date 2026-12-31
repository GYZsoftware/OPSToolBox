using System;
using System.Text;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 7: set the default input method to the built-in Microsoft Pinyin IME.
    /// </summary>
    public sealed class SetDefaultInputMethodOperation : IOpsOperation
    {
        private const string UserProfileKey = @"Control Panel\International\User Profile";
        private const string ZhCnProfileKey = @"Control Panel\International\User Profile\zh-Hans-CN";

        // InputTip of Microsoft Pinyin (微软拼音), the IME shipped with Windows.
        private const string MicrosoftPinyinTip =
            "0804:{81D4E9C9-1D3B-41BC-9E6C-4B40BF79E35E}{FA550B04-5AD7-411F-A5AC-CA038EC515D7}";

        public string Name => "微软拼音设为默认";

        public OperationResult Run()
        {
            string previous = RegistryHelper.GetString("HKCU", UserProfileKey, "InputMethodOverride");
            bool available = RegistryHelper.ValueExists("HKCU", ZhCnProfileKey, MicrosoftPinyinTip);

            // InputMethodOverride is the value written by Set-WinDefaultInputMethodOverride.
            RegistryHelper.SetString("HKCU", UserProfileKey, "InputMethodOverride", MicrosoftPinyinTip);

            string extra = string.Empty;
            if (!available)
            {
                // Microsoft Pinyin is not registered for zh-Hans-CN on this account yet.
                // Try to add it to the user's language list with the built-in International module.
                string script =
                    "$tip='" + MicrosoftPinyinTip + "';" +
                    "$list=Get-WinUserLanguageList;" +
                    "$zh=$list | Where-Object { $_.LanguageTag -eq 'zh-Hans-CN' } | Select-Object -First 1;" +
                    "if($zh -and ($zh.InputMethodTips -notcontains $tip)){" +
                    "  $zh.InputMethodTips.Add($tip); Set-WinUserLanguageList $list -Force; Write-Output 'ADDED'" +
                    "} else { Write-Output 'NOCHANGE' }";
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(script));
                CommandResult fix = CommandRunner.RunEx(
                    "powershell.exe",
                    "-NoProfile -NonInteractive -EncodedCommand " + encoded,
                    45000);
                available = RegistryHelper.ValueExists("HKCU", ZhCnProfileKey, MicrosoftPinyinTip);
                extra = "\n\n【语言列表补全】\n" + (fix.Output ?? "(无输出)");
            }

            string previousText = string.IsNullOrEmpty(previous) ? "(此前未设置)" : previous;

            return new OperationResult
            {
                Success = available,
                Message =
                    "默认输入法：微软拼音\n" +
                    "InputMethodOverride：" + MicrosoftPinyinTip + "\n\n" +
                    "【原默认输入法覆盖值】" + previousText + "\n" +
                    "【微软拼音是否已在语言列表中】" + (available ? "是" : "否") + extra + "\n\n" +
                    (available
                        ? "新打开的窗口/应用将默认使用微软拼音；个别已打开的应用可能需要重新激活窗口，或注销后生效。"
                        : "当前账户的语言列表中未找到微软拼音，可能不会生效。\n" +
                          "请到「设置 → 时间和语言 → 语言和区域」中添加微软拼音后重试。")
            };
        }
    }
}
