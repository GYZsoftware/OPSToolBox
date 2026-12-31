using System.Windows;

namespace OpsToolbox.Dialogs
{
    /// <summary>
    /// Generic error dialog: uses the native Windows MessageBox so it has the classic
    /// system look (same as the confirmation dialogs).
    /// </summary>
    public static class ErrorDialog
    {
        public static void ShowError(Window owner, string message, string title = "错误")
        {
            if (owner != null)
            {
                MessageBox.Show(owner, message ?? string.Empty, title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
            else
            {
                MessageBox.Show(message ?? string.Empty, title, MessageBoxButton.OK, MessageBoxImage.Error);
            }
        }
    }
}
