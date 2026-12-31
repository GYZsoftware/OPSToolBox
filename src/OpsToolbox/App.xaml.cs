using System.Windows;
using OpsToolbox.Core;

namespace OpsToolbox
{
    public partial class App : Application
    {
        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            if (!SingleInstanceGuard.TryAcquire())
            {
                MessageBox.Show(
                    "一次只能运行一个程序！",
                    "OpsToolbox 运维工具箱",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                SingleInstanceGuard.Release();
                Shutdown(0);
                return;
            }

            var window = new MainWindow();
            MainWindow = window;
            window.Show();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            SingleInstanceGuard.Release();
            base.OnExit(e);
        }
    }
}
