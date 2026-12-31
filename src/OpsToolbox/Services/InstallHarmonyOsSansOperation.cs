using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Installs the HarmonyOS Sans font family from the application's drive for the current user
    /// (fonts folder under LocalAppData + HKCU font registry), or additionally maps the default
    /// Microsoft YaHei / Microsoft YaHei UI substitutes to "HarmonyOS Sans SC Regular".
    /// </summary>
    public sealed class InstallHarmonyOsSansOperation : IOpsOperation
    {
        private const string FontsRegistryKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\Fonts";
        private const string FontSubstitutesKey = @"SOFTWARE\Microsoft\Windows NT\CurrentVersion\FontSubstitutes";
        private const string DefaultFontSubstitute = "HarmonyOS Sans SC Regular";

        private readonly bool _setDefaultFont;

        public InstallHarmonyOsSansOperation(bool setDefaultFont)
        {
            _setDefaultFont = setDefaultFont;
        }

        public string Name => "HarmonyOS Sans";

        [DllImport("gdi32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern int AddFontResourceEx(string lpszFilename, uint fl, IntPtr pdv);

        [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr SendMessageTimeout(
            IntPtr hWnd,
            uint msg,
            IntPtr wParam,
            IntPtr lParam,
            uint fuFlags,
            uint uTimeout,
            out IntPtr lpdwResult);

        private static readonly IntPtr HWND_BROADCAST = new IntPtr(0xFFFF);
        private const uint WM_FONTCHANGE = 0x001D;
        private const uint SMTO_ABORTIFHUNG = 0x0002;

        public OperationResult Run()
        {
            string sourceDir = SourceLocator.FindHarmonyOsSansDirectory();
            if (string.IsNullOrEmpty(sourceDir))
            {
                return new OperationResult { Success = false, FileMissing = true, Message = "文件缺失，请检查！" };
            }

            List<string> fontFiles;
            try
            {
                fontFiles = Directory.GetFiles(sourceDir, "*.ttf", SearchOption.AllDirectories)
                    .Concat(Directory.GetFiles(sourceDir, "*.otf", SearchOption.AllDirectories))
                    .Concat(Directory.GetFiles(sourceDir, "*.ttc", SearchOption.AllDirectories))
                    .OrderBy(f => f, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            }
            catch (Exception ex)
            {
                return new OperationResult
                {
                    Success = false,
                    Message = "读取字体目录失败：" + ex.Message + "\n\n" + sourceDir
                };
            }

            if (fontFiles.Count == 0)
            {
                return new OperationResult { Success = false, FileMissing = true, Message = "文件缺失，请检查！" };
            }

            string fontsDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                @"Microsoft\Windows\Fonts");
            Directory.CreateDirectory(fontsDir);

            int copied = 0;
            int existing = 0;
            int registered = 0;
            var errors = new List<string>();

            foreach (string source in fontFiles)
            {
                string fileName = Path.GetFileName(source);
                string target = Path.Combine(fontsDir, fileName);
                try
                {
                    if (!File.Exists(target))
                    {
                        File.Copy(source, target, false);
                        copied++;
                    }
                    else
                    {
                        existing++;
                    }

                    RegistryHelper.SetString("HKCU", FontsRegistryKey, BuildFontDisplayName(fileName), target);
                    registered++;

                    try { AddFontResourceEx(target, 0, IntPtr.Zero); } catch { /* best effort */ }
                }
                catch (Exception ex)
                {
                    errors.Add(fileName + "：" + ex.Message);
                }
            }

            BroadcastFontChange();

            if (errors.Count > 0)
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "字体安装过程中有 " + errors.Count + " 个文件失败：\n" +
                        string.Join("\n", errors.Take(8)) +
                        (errors.Count > 8 ? "\n..." : string.Empty)
                };
            }

            if (_setDefaultFont)
            {
                try
                {
                    RegistryHelper.SetString("HKLM", FontSubstitutesKey, "Microsoft YaHei", DefaultFontSubstitute);
                    RegistryHelper.SetString("HKLM", FontSubstitutesKey, "Microsoft YaHei UI", DefaultFontSubstitute);
                }
                catch (Exception ex)
                {
                    return new OperationResult
                    {
                        Success = false,
                        Message =
                            "字体已安装（" + registered + " 个），但设置默认字体失败（需要管理员权限）：\n" +
                            ex.Message
                    };
                }

                BroadcastFontChange();
            }

            string message =
                "已安装 " + registered + " 个字体文件（新复制 " + copied + " 个，已存在 " + existing + " 个）。\n" +
                "字体已注册到当前用户字体列表。";

            if (_setDefaultFont)
            {
                message +=
                    "\n\n默认字体已设置：\n" +
                    "Microsoft YaHei / Microsoft YaHei UI → " + DefaultFontSubstitute + "\n" +
                    "开始菜单、标题栏等系统界面需注销或重启后完全生效；新打开的程序会优先使用新字体。";
            }

            return new OperationResult { Success = true, Message = message };
        }

        internal static string BuildFontDisplayName(string fileName)
        {
            string extension = Path.GetExtension(fileName).ToLowerInvariant();
            string name = Path.GetFileNameWithoutExtension(fileName).Replace('_', ' ').Trim();

            if (name.EndsWith(" Regular Italic", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - " Regular Italic".Length) + " Italic";
            }
            else if (name.EndsWith(" Regular", StringComparison.OrdinalIgnoreCase))
            {
                name = name.Substring(0, name.Length - " Regular".Length);
            }

            string suffix = extension == ".otf" ? " (OpenType)" : " (TrueType)";
            return name + suffix;
        }

        private static void BroadcastFontChange()
        {
            try
            {
                SendMessageTimeout(HWND_BROADCAST, WM_FONTCHANGE, IntPtr.Zero, IntPtr.Zero, SMTO_ABORTIFHUNG, 1000, out _);
            }
            catch { /* best effort */ }
        }
    }
}
