using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Enables Microsoft Pinyin compatibility mode ("使用以前版本的微软拼音输入法").
    /// ConfigureImeVersion = 1 is the documented policy value that forces the previous IME
    /// engine; EnableLegacyIME = 1 records the same choice in the user's IME settings.
    /// </summary>
    public sealed class MicrosoftPinyinCompatibilityOperation : IOpsOperation
    {
        public string Name => "微软拼音兼容模式";

        private const string PolicyKey = @"Software\Policies\Microsoft\InputMethod\Settings\CHS";
        private const string SettingsKey = @"Software\Microsoft\InputMethod\Settings\CHS";

        public OperationResult Run()
        {
            RegistryHelper.SetDword("HKCU", PolicyKey, "ConfigureImeVersion", 1);
            RegistryHelper.SetDword("HKCU", SettingsKey, "EnableLegacyIME", 1);

            int? policy = RegistryHelper.GetDword("HKCU", PolicyKey, "ConfigureImeVersion");
            int? legacy = RegistryHelper.GetDword("HKCU", SettingsKey, "EnableLegacyIME");
            bool success = policy == 1 && legacy == 1;

            return new OperationResult
            {
                Success = success,
                Message = success
                    ? "已开启“使用以前版本的微软拼音输入法”（兼容模式）。\n\n" +
                      "HKCU\\" + PolicyKey + "\\ConfigureImeVersion = 1\n" +
                      "HKCU\\" + SettingsKey + "\\EnableLegacyIME = 1\n\n" +
                      "请注销当前用户或重启计算机后生效。"
                    : "写入后读取到的微软拼音兼容模式注册表值不是预期值，设置可能未生效。"
            };
        }
    }
}
