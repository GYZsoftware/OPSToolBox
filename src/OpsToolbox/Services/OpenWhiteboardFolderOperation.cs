using OpsToolbox.Core;

namespace OpsToolbox.Services
{
    /// <summary>
    /// Operation 10: open the installer folder of a whiteboard vendor
    /// (希沃 / 海康 / 鸿合) located on the local disk.
    /// </summary>
    public sealed class OpenWhiteboardFolderOperation : IOpsOperation
    {
        private readonly string _vendor;

        public OpenWhiteboardFolderOperation(string vendor)
        {
            _vendor = vendor;
        }

        public string Name => "打开「" + _vendor + "」安装包文件夹";

        public OperationResult Run()
        {
            string folder = SourceLocator.FindWhiteboardFolder(_vendor);
            if (string.IsNullOrEmpty(folder))
            {
                return new OperationResult
                {
                    Success = false,
                    FileMissing = true,
                    Message = "文件缺失，请检查！"
                };
            }

            CommandRunner.StartShell("explorer.exe", "\"" + folder + "\"");
            return new OperationResult
            {
                Success = true,
                SuppressSuccessDialog = true,
                Message = "已打开文件夹：" + folder
            };
        }
    }
}
