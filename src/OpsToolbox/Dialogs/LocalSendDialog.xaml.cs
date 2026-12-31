using System.Windows;
using System.Windows.Input;

namespace OpsToolbox.Dialogs
{
    public enum LocalSendDialogResult
    {
        Cancel,
        Run,
        Install
    }

    public partial class LocalSendDialog : Window
    {
        public LocalSendDialogResult Result { get; private set; } = LocalSendDialogResult.Cancel;

        public LocalSendDialog()
        {
            InitializeComponent();
        }

        private void Run_Click(object sender, RoutedEventArgs e)
        {
            Result = LocalSendDialogResult.Run;
            DialogResult = true;
        }

        private void Install_Click(object sender, RoutedEventArgs e)
        {
            Result = LocalSendDialogResult.Install;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            Result = LocalSendDialogResult.Cancel;
            DialogResult = false;
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { /* ignore */ }
            }
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Result = LocalSendDialogResult.Cancel;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                Result = LocalSendDialogResult.Cancel;
                DialogResult = false;
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }
    }
}
