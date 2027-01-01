using System;
using System.Collections.Generic;
using System.IO;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Enables the classic Windows Photo Viewer and makes it the default app for common image
    /// file types. Sets per-user UserChoice associations (with the Windows 10 hash) so that the
    /// change overrides an existing default such as Photos or WPS.
    /// </summary>
    public sealed class EnablePhotoViewerOperation : IOpsOperation
    {
        public string Name => "系统自带图片查看器";

        private const string ProgId = "PhotoViewer.FileAssoc.Tiff";
        private const string ClassesRoot = @"Software\Classes\";

        private static readonly string[] Extensions =
        {
            ".jpg", ".jpeg", ".jpe", ".jfif", ".png", ".bmp", ".dib", ".gif", ".tif", ".tiff", ".ico", ".tga"
        };

        public OperationResult Run()
        {
            string windows = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string viewerDir = Path.Combine(programFiles, "Windows Photo Viewer");
            string viewerDll = Path.Combine(viewerDir, "PhotoViewer.dll");

            if (!File.Exists(viewerDll))
            {
                return new OperationResult
                {
                    Success = false,
                    Message =
                        "未找到系统自带的 Windows 照片查看器组件：\n" + viewerDll + "\n\n" +
                        "未修改任何文件关联。"
                };
            }

            string rundll32 = Path.Combine(windows, "System32", "rundll32.exe");
            string openCommand = "\"" + rundll32 + "\" \"" + viewerDll + "\", ImageView_Fullscreen %1";
            string iconPath = Path.Combine(windows, "System32", "imageres.dll") + ",-122";
            string friendlyType = "@" + viewerDll + ",-3058";
            string muiVerb = "@" + Path.Combine(viewerDir, "photoviewer.dll") + ",-3043";

            // 1. Register the ProgID and its Open command for the current user.
            string progKey = ClassesRoot + ProgId;
            RegistryHelper.SetString("HKCU", progKey, "", "Windows Photo Viewer");
            RegistryHelper.SetString("HKCU", progKey, "FriendlyTypeName", friendlyType);
            RegistryHelper.SetDword("HKCU", progKey, "ImageOptionFlags", 1);
            RegistryHelper.SetString("HKCU", progKey + @"\DefaultIcon", "", iconPath);
            RegistryHelper.SetString("HKCU", progKey + @"\shell\open", "MuiVerb", muiVerb);
            RegistryHelper.SetString("HKCU", progKey + @"\shell\open\command", "", openCommand);

            string appKey = ClassesRoot + @"Applications\photoviewer.dll";
            RegistryHelper.SetString("HKCU", appKey + @"\shell\open", "MuiVerb", muiVerb);
            RegistryHelper.SetString("HKCU", appKey + @"\shell\open\command", "", openCommand);
            foreach (string ext in Extensions)
            {
                RegistryHelper.SetString("HKCU", appKey + @"\SupportedTypes", ext, "");
            }

            // 2. Make Photo Viewer appear as a registered image app in Windows Settings.
            const string capabilities = @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations";
            foreach (string ext in Extensions)
            {
                RegistryHelper.SetString("HKLM", capabilities, ext, ProgId);
            }
            RegistryHelper.SetString(
                "HKLM",
                @"SOFTWARE\RegisteredApplications",
                "Windows Photo Viewer",
                @"Software\Microsoft\Windows Photo Viewer\Capabilities");

            // 3. Set the default association for each image extension.
            var done = new List<string>();
            var failed = new List<string>();
            foreach (string ext in Extensions)
            {
                try
                {
                    RegistryHelper.SetString("HKCU", ClassesRoot + ext, "", ProgId);
                    if (UserChoiceHelper.SetDefault(ext, ProgId))
                    {
                        done.Add(ext);
                    }
                    else
                    {
                        failed.Add(ext);
                    }
                }
                catch (Exception ex)
                {
                    failed.Add(ext + "（" + ex.Message + "）");
                }
            }

            UserChoiceHelper.NotifyAssociationsChanged();

            string message =
                "已启用系统自带的 Windows 照片查看器。\n\n" +
                "已设为默认应用的图片类型（" + done.Count + " 项）：\n" +
                (done.Count > 0 ? string.Join(" ", done.ToArray()) : "(无)");

            if (failed.Count > 0)
            {
                message += "\n\n以下类型设置失败：" + string.Join(" ", failed.ToArray()) +
                    "\n可在「设置 → 应用 → 默认应用」中手动选择“Windows 照片查看器”。";
            }

            return new OperationResult
            {
                Success = failed.Count == 0,
                Message = message
            };
        }
    }
}
