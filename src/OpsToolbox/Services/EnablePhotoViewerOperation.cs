using System;
using System.IO;
using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Registers and enables the classic Windows Photo Viewer so it becomes selectable in the
    /// Windows Default Apps settings page. Per-extension UserChoice keys are protected by
    /// Windows and are deliberately not written here; MainWindow then offers to open the
    /// Default Apps page and lets the user confirm Photo Viewer as the default (same approach
    /// as the default-browser flow).
    /// </summary>
    public sealed class EnablePhotoViewerOperation : IOpsOperation
    {
        public string Name => "系统自带图片查看器";

        private const string ClassesRoot = @"Software\Classes\";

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

            string progId = PhotoViewerIntegration.ProgId;
            string rundll32 = Path.Combine(windows, "System32", "rundll32.exe");
            string openCommand = "\"" + rundll32 + "\" \"" + viewerDll + "\", ImageView_Fullscreen %1";
            string iconPath = Path.Combine(windows, "System32", "imageres.dll") + ",-122";
            string friendlyType = "@" + viewerDll + ",-3058";
            string muiVerb = "@" + Path.Combine(viewerDir, "photoviewer.dll") + ",-3043";

            // 1. Register the ProgID and its Open command for the current user.
            string progKey = ClassesRoot + progId;
            RegistryHelper.SetString("HKCU", progKey, "", "Windows Photo Viewer");
            RegistryHelper.SetString("HKCU", progKey, "FriendlyTypeName", friendlyType);
            RegistryHelper.SetDword("HKCU", progKey, "ImageOptionFlags", 1);
            RegistryHelper.SetString("HKCU", progKey + @"\DefaultIcon", "", iconPath);
            RegistryHelper.SetString("HKCU", progKey + @"\shell\open", "MuiVerb", muiVerb);
            RegistryHelper.SetString("HKCU", progKey + @"\shell\open\command", "", openCommand);

            string appKey = ClassesRoot + @"Applications\photoviewer.dll";
            RegistryHelper.SetString("HKCU", appKey + @"\shell\open", "MuiVerb", muiVerb);
            RegistryHelper.SetString("HKCU", appKey + @"\shell\open\command", "", openCommand);
            foreach (string ext in PhotoViewerIntegration.Extensions)
            {
                RegistryHelper.SetString("HKCU", appKey + @"\SupportedTypes", ext, "");
                // Fallback association for extensions that have no protected UserChoice yet.
                RegistryHelper.SetString("HKCU", ClassesRoot + ext, "", progId);
            }

            // 2. Make Photo Viewer appear as a registered image app in Windows Settings.
            const string capabilities = @"SOFTWARE\Microsoft\Windows Photo Viewer\Capabilities\FileAssociations";
            foreach (string ext in PhotoViewerIntegration.Extensions)
            {
                RegistryHelper.SetString("HKLM", capabilities, ext, progId);
            }
            RegistryHelper.SetString(
                "HKLM",
                @"SOFTWARE\RegisteredApplications",
                PhotoViewerIntegration.RegisteredName,
                @"Software\Microsoft\Windows Photo Viewer\Capabilities");

            PhotoViewerIntegration.NotifyAssociationsChanged();

            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message =
                    "已启用系统自带的 Windows 照片查看器。\n" +
                    "接下来可在系统「默认应用」设置页中将其设为默认图片查看器。"
            };
        }
    }
}
