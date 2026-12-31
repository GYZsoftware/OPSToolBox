namespace OpsToolbox.Core
{
    public sealed class OperationResult
    {
        public bool Success { get; set; }
        public string Message { get; set; }

        /// <summary>
        /// When true and the operation succeeded, the UI skips the result dialog.
        /// Used for operations whose visible effect is the feedback itself
        /// (opening an app, a folder, or an installer).
        /// </summary>
        public bool SuppressSuccessDialog { get; set; }

        /// <summary>
        /// When true, the UI shows the generic error dialog "文件缺失，请检查！" instead of the
        /// regular result dialog. Used whenever a required file/folder could not be found.
        /// </summary>
        public bool FileMissing { get; set; }
    }
}
