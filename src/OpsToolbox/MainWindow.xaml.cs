using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using Microsoft.Win32;
using OpsToolbox.Core;
using OpsToolbox.Dialogs;
using OpsToolbox.Services;

namespace OpsToolbox
{
    public partial class MainWindow : Window
    {
        private bool _busy;
        private DispatcherTimer _defaultBrowserWatch;
        private DateTime _defaultBrowserWatchStartedAt;
        private DispatcherTimer _defaultPhotoViewerWatch;
        private DateTime _defaultPhotoViewerWatchStartedAt;

        public MainWindow()
        {
            InitializeComponent();
            UpdateMaximizeButton();
            SourceInitialized += MainWindow_SourceInitialized;
        }

        #region Window maximize bounds (custom chrome must respect the monitor work area)

        private const int WM_GETMINMAXINFO = 0x0024;
        private const uint MONITOR_DEFAULTTONEAREST = 2;

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT
        {
            public int X;
            public int Y;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT
        {
            public int Left;
            public int Top;
            public int Right;
            public int Bottom;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MINMAXINFO
        {
            public POINT ptReserved;
            public POINT ptMaxSize;
            public POINT ptMaxPosition;
            public POINT ptMinTrackSize;
            public POINT ptMaxTrackSize;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct MONITORINFO
        {
            public int cbSize;
            public RECT rcMonitor;
            public RECT rcWork;
            public uint dwFlags;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr MonitorFromWindow(IntPtr hwnd, uint dwFlags);

        [DllImport("user32.dll", SetLastError = true)]
        private static extern bool GetMonitorInfo(IntPtr hMonitor, ref MONITORINFO lpmi);

        private void MainWindow_SourceInitialized(object sender, EventArgs e)
        {
            IntPtr handle = new WindowInteropHelper(this).Handle;
            HwndSource source = HwndSource.FromHwnd(handle);
            source?.AddHook(WindowMessageHook);
        }

        private IntPtr WindowMessageHook(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
        {
            if (msg != WM_GETMINMAXINFO) return IntPtr.Zero;

            IntPtr monitor = MonitorFromWindow(hwnd, MONITOR_DEFAULTTONEAREST);
            if (monitor == IntPtr.Zero) return IntPtr.Zero;

            var monitorInfo = new MONITORINFO { cbSize = Marshal.SizeOf(typeof(MONITORINFO)) };
            if (!GetMonitorInfo(monitor, ref monitorInfo)) return IntPtr.Zero;

            var minMaxInfo = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            minMaxInfo.ptMaxPosition.X = monitorInfo.rcWork.Left - monitorInfo.rcMonitor.Left;
            minMaxInfo.ptMaxPosition.Y = monitorInfo.rcWork.Top - monitorInfo.rcMonitor.Top;
            minMaxInfo.ptMaxSize.X = monitorInfo.rcWork.Right - monitorInfo.rcWork.Left;
            minMaxInfo.ptMaxSize.Y = monitorInfo.rcWork.Bottom - monitorInfo.rcWork.Top;
            Marshal.StructureToPtr(minMaxInfo, lParam, true);

            handled = true;
            return IntPtr.Zero;
        }

        #endregion

        private void Header_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (FindVisualParent<Button>(e.OriginalSource as DependencyObject) != null) return;

            if (e.ClickCount == 2)
            {
                ToggleMaximize();
                return;
            }

            if (e.LeftButton == MouseButtonState.Pressed && WindowState != WindowState.Maximized)
            {
                try { DragMove(); } catch (InvalidOperationException) { /* ignore */ }
            }
        }

        private void Minimize_Click(object sender, RoutedEventArgs e)
        {
            WindowState = WindowState.Minimized;
        }

        private void MaximizeRestore_Click(object sender, RoutedEventArgs e)
        {
            ToggleMaximize();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            Close();
        }

        private void ShowAbout_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;

            var dialog = new AboutDialog { Owner = this };
            dialog.ShowDialog();
        }

        private void Window_StateChanged(object sender, EventArgs e)
        {
            UpdateMaximizeButton();
        }

        private void ToggleMaximize()
        {
            WindowState = WindowState == WindowState.Maximized ? WindowState.Normal : WindowState.Maximized;
        }

        private void UpdateMaximizeButton()
        {
            if (MaximizeButton == null) return;

            bool maximized = WindowState == WindowState.Maximized;
            MaximizeButton.Content = maximized ? "\uE923" : "\uE922";
            MaximizeButton.ToolTip = maximized ? "还原" : "最大化";
        }

        private static T FindVisualParent<T>(DependencyObject child) where T : DependencyObject
        {
            DependencyObject current = child;
            while (current != null)
            {
                if (current is T found) return found;
                try { current = VisualTreeHelper.GetParent(current); }
                catch { current = LogicalTreeHelper.GetParent(current); }
            }
            return null;
        }

        private async void RunOperation_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;

            var tag = ((FrameworkElement)sender).Tag as string;

            if (tag == "localsend")
            {
                await HandleLocalSendAsync();
                return;
            }

            IOpsOperation op = CreateOperation(tag);
            if (op == null) return;

            bool completed = await ExecuteOperationAsync(op);
            if (completed && tag == "chrome")
            {
                OfferDefaultBrowser();
            }
            else if (completed && tag == "photoviewer")
            {
                OfferPhotoViewerDefault();
            }
        }

        private async Task HandleLocalSendAsync()
        {
            var dialog = new LocalSendDialog { Owner = this };
            dialog.ShowDialog();

            if (dialog.Result == LocalSendDialogResult.Run)
            {
                await ExecuteOperationAsync(new LaunchToolOperation("LocalSend", SourceLocator.FindLocalSend));
                return;
            }

            if (dialog.Result != LocalSendDialogResult.Install)
            {
                StatusText.Text = "已取消：LocalSend";
                return;
            }

            var picker = new OpenFolderDialog
            {
                Title = "选择 LocalSend 安装路径",
                Multiselect = false,
                InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory)
            };

            if (picker.ShowDialog(this) != true)
            {
                StatusText.Text = "已取消安装：LocalSend";
                return;
            }

            await ExecuteOperationAsync(new InstallLocalSendOperation(picker.FolderName));
        }

        private async void ShowWhiteboard_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;

            var options = new List<ChoiceOption>();
            foreach (string vendor in SourceLocator.WhiteboardVendors)
            {
                options.Add(new ChoiceOption(vendor, vendor));
            }

            var dialog = new ChoiceDialog("电子白板全家桶", options) { Owner = this };
            dialog.ShowDialog();

            if (string.IsNullOrEmpty(dialog.SelectedKey))
            {
                StatusText.Text = "已取消：电子白板全家桶";
                return;
            }

            await ExecuteOperationAsync(new OpenWhiteboardFolderOperation(dialog.SelectedKey));
        }

        private async void ShowPrinter_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;

            var brandOptions = new List<ChoiceOption>
            {
                new ChoiceOption("hp", "惠普"),
                new ChoiceOption("pantum", "奔图")
            };

            var brandDialog = new ChoiceDialog("打印机驱动", brandOptions) { Owner = this };
            brandDialog.ShowDialog();

            if (string.IsNullOrEmpty(brandDialog.SelectedKey))
            {
                StatusText.Text = "已取消：打印机驱动";
                return;
            }

            bool isHp = brandDialog.SelectedKey == "hp";
            string brandName = isHp ? "惠普" : "奔图";

            var drivers = new List<DriverChoiceItem>();
            foreach (var file in SourceLocator.FindPrinterDrivers(brandDialog.SelectedKey))
            {
                drivers.Add(new DriverChoiceItem { DisplayName = file.Name, FilePath = file.FullName });
            }

            if (drivers.Count == 0)
            {
                ErrorDialog.ShowError(this, "文件缺失，请检查！");
                StatusText.Text = "失败：" + brandName + "打印机驱动";
                return;
            }

            var driverDialog = new DriverSelectDialog(brandName, drivers) { Owner = this };
            driverDialog.ShowDialog();

            if (driverDialog.SelectedDriver == null)
            {
                StatusText.Text = "已取消：" + brandName + "打印机驱动";
                return;
            }

            string selectedPath = driverDialog.SelectedDriver.FilePath;
            await ExecuteOperationAsync(new LaunchToolOperation(brandName + "打印机驱动", () => selectedPath));
        }

        private async void ShowHarmonyOsSans_Click(object sender, RoutedEventArgs e)
        {
            if (_busy) return;

            var options = new List<ChoiceOption>
            {
                new ChoiceOption("install", "仅安装"),
                new ChoiceOption("default", "设置默认字体")
            };

            var dialog = new ChoiceDialog("HarmonyOS Sans", options) { Owner = this };
            dialog.ShowDialog();

            if (string.IsNullOrEmpty(dialog.SelectedKey))
            {
                StatusText.Text = "已取消：HarmonyOS Sans";
                return;
            }

            await ExecuteOperationAsync(new InstallHarmonyOsSansOperation(dialog.SelectedKey == "default"));
        }

        private void ForceRestart_Click(object sender, RoutedEventArgs e)
        {
            try
            {
                AppRestarter.Restart();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "失败\n\n无法自动重启本程序：\n\n" + ex.Message + "\n\n请手动关闭本窗口后重新打开。",
                    "强制重启",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
            }
        }

        private async Task<bool> ExecuteOperationAsync(IOpsOperation op)
        {
            if (_busy) return false;

            if (op is IConfirmableOperation confirm)
            {
                var answer = MessageBox.Show(
                    this,
                    confirm.ConfirmMessage,
                    confirm.ConfirmTitle,
                    MessageBoxButton.YesNo,
                    MessageBoxImage.Warning,
                    MessageBoxResult.No);

                if (answer != MessageBoxResult.Yes)
                {
                    StatusText.Text = "已取消：" + op.Name;
                    return false;
                }
            }

            StopDefaultBrowserWatch();
            StopPhotoViewerWatch();
            _busy = true;
            SetContentEnabled(false);
            ForceRestartButton.Visibility = Visibility.Visible;
            StatusText.Text = "正在执行：" + op.Name + "…";

            bool success = false;
            try
            {
                // Run off the UI thread so long operations (time sync, silent install) keep the window responsive.
                OperationResult result = await Task.Run(() => op.Run());
                success = result.Success;

                if (result.FileMissing)
                {
                    ErrorDialog.ShowError(this, "文件缺失，请检查！");
                }
                else if (!(result.Success && result.SuppressSuccessDialog))
                {
                    MessageBox.Show(
                        this,
                        BuildResultMessage(result),
                        op.Name,
                        MessageBoxButton.OK,
                        result.Success ? MessageBoxImage.Information : MessageBoxImage.Error);
                }

                StatusText.Text = result.Success ? "完成：" + op.Name : "失败：" + op.Name;
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "失败\n\n执行过程中发生异常：\n\n" + ex.Message,
                    op.Name,
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                StatusText.Text = "出错：" + op.Name;
            }
            finally
            {
                _busy = false;
                SetContentEnabled(true);
                ForceRestartButton.Visibility = Visibility.Collapsed;
            }

            return success;
        }

        /// <summary>
        /// Unified result-dialog style: the title is the operation name, the body starts with
        /// "成功" or "失败" on its own line, followed by a blank line and the details/output.
        /// </summary>
        private static string BuildResultMessage(OperationResult result)
        {
            string status = result.Success ? "成功" : "失败";
            string detail = (result.Message ?? string.Empty).Trim();
            return string.IsNullOrEmpty(detail) ? status : status + "\n\n" + detail;
        }

        /// <summary>
        /// After Chromium is installed, offer to walk the user through making it the default browser.
        /// Windows 10/11 forbid silent takeover, so the flow opens the Default Apps settings page.
        /// </summary>
        private void OfferDefaultBrowser()
        {
            string chromePath = ChromiumIntegration.FindInstalledChrome();
            if (string.IsNullOrEmpty(chromePath))
            {
                // The installer was opened interactively and may not be finished yet;
                // the offer will appear next time the Chrome button is used.
                return;
            }

            if (ChromiumIntegration.IsDefaultBrowser())
            {
                StatusText.Text = "完成：Chromium 已是默认浏览器。";
                return;
            }

            var answer = MessageBox.Show(
                this,
                "Chromium 已安装。\n\n是否现在将它设为默认浏览器？\n\n" +
                "Windows 10/11 不允许程序静默接管默认浏览器，接下来会打开系统「默认应用」设置页。\n" +
                "请在页面中找到 Chromium，并把默认浏览器设为 Chromium。",
                "设置默认浏览器",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.Yes);

            if (answer != MessageBoxResult.Yes)
            {
                StatusText.Text = "未修改默认浏览器。";
                return;
            }

            try
            {
                DefaultBrowserSettingsResult opened = ChromiumIntegration.OpenDefaultAppsSettings();
                StatusText.Text = opened.DeepLinked
                    ? "已打开 Chromium 的默认应用设置页，请在页面中点击「设为默认」。"
                    : "已打开 Windows 默认应用设置页，请把默认浏览器设为 Chromium。";
                StartDefaultBrowserWatch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "失败\n\n无法打开 Windows 默认应用设置页：\n\n" + ex.Message +
                    "\n\n请手动打开「设置 → 应用 → 默认应用」，把 Chromium 设为默认浏览器。",
                    "设置默认浏览器",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                StatusText.Text = "未能打开默认应用设置页。";
            }
        }

        /// <summary>
        /// Watches the http/https associations for a few minutes after the settings page is opened,
        /// and updates the status bar once Chromium becomes the default browser.
        /// </summary>
        private void StartDefaultBrowserWatch()
        {
            StopDefaultBrowserWatch();
            _defaultBrowserWatchStartedAt = DateTime.UtcNow;
            _defaultBrowserWatch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _defaultBrowserWatch.Tick += (s, e) =>
            {
                if (ChromiumIntegration.IsDefaultBrowser())
                {
                    StopDefaultBrowserWatch();
                    StatusText.Text = "完成：Chromium 已设为默认浏览器。";
                }
                else if ((DateTime.UtcNow - _defaultBrowserWatchStartedAt).TotalMinutes >= 5)
                {
                    StopDefaultBrowserWatch();
                }
            };
            _defaultBrowserWatch.Start();
        }

        private void StopDefaultBrowserWatch()
        {
            if (_defaultBrowserWatch != null)
            {
                _defaultBrowserWatch.Stop();
                _defaultBrowserWatch = null;
            }
        }

        /// <summary>
        /// Windows 10/11 protect per-extension UserChoice keys, so Photo Viewer is only
        /// registered by the operation. Like the default-browser flow, offer to open the
        /// Default Apps settings page and let the user pick Windows Photo Viewer there.
        /// </summary>
        private void OfferPhotoViewerDefault()
        {
            if (!PhotoViewerIntegration.IsAvailable())
            {
                return;
            }

            if (PhotoViewerIntegration.IsDefaultPhotoViewer())
            {
                StatusText.Text = "完成：系统自带图片查看器已是默认图片查看器。";
                return;
            }

            var answer = MessageBox.Show(
                this,
                "系统自带的 Windows 照片查看器已启用。\n\n是否现在将它设为默认图片查看器？\n\n" +
                "Windows 10/11 不允许程序静默接管默认图片查看器，接下来会打开系统「默认应用」设置页。\n" +
                "请在页面中选择「Windows 照片查看器」作为默认图片查看器。",
                "设置默认图片查看器",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question,
                MessageBoxResult.Yes);

            if (answer != MessageBoxResult.Yes)
            {
                StatusText.Text = "已启用系统自带图片查看器，未修改默认应用。";
                return;
            }

            try
            {
                PhotoViewerSettingsResult opened = PhotoViewerIntegration.OpenDefaultAppsSettings();
                StatusText.Text = opened.DeepLinked
                    ? "已打开 Windows 照片查看器的默认应用设置页，请按页面提示设为默认。"
                    : "已打开 Windows 默认应用设置页，请把默认图片查看器设为「Windows 照片查看器」。";
                StartPhotoViewerWatch();
            }
            catch (Exception ex)
            {
                MessageBox.Show(
                    this,
                    "失败\n\n无法打开 Windows 默认应用设置页：\n\n" + ex.Message +
                    "\n\n请手动打开「设置 → 应用 → 默认应用」，把默认图片查看器设为「Windows 照片查看器」。",
                    "设置默认图片查看器",
                    MessageBoxButton.OK,
                    MessageBoxImage.Error);
                StatusText.Text = "未能打开默认应用设置页。";
            }
        }

        /// <summary>
        /// Watches the main image associations for a few minutes after the settings page is
        /// opened, and updates the status bar once Photo Viewer becomes the default.
        /// </summary>
        private void StartPhotoViewerWatch()
        {
            StopPhotoViewerWatch();
            _defaultPhotoViewerWatchStartedAt = DateTime.UtcNow;
            _defaultPhotoViewerWatch = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _defaultPhotoViewerWatch.Tick += (s, e) =>
            {
                if (PhotoViewerIntegration.IsDefaultPhotoViewer())
                {
                    StopPhotoViewerWatch();
                    StatusText.Text = "完成：Windows 照片查看器已设为默认图片查看器。";
                }
                else if ((DateTime.UtcNow - _defaultPhotoViewerWatchStartedAt).TotalMinutes >= 5)
                {
                    StopPhotoViewerWatch();
                }
            };
            _defaultPhotoViewerWatch.Start();
        }

        private void StopPhotoViewerWatch()
        {
            if (_defaultPhotoViewerWatch != null)
            {
                _defaultPhotoViewerWatch.Stop();
                _defaultPhotoViewerWatch = null;
            }
        }

        private void SetContentEnabled(bool enabled)
        {
            HomePanel.IsEnabled = enabled;
            AboutButton.IsEnabled = enabled;
        }

        private static IOpsOperation CreateOperation(string tag)
        {
            switch (tag)
            {
                case "ipv6": return new DisableIpv6Operation();
                case "clock": return new ShowClockSecondsOperation();
                case "desktopicons": return new DesktopIconsOperation();
                case "news": return new DisableNewsAndInterestsOperation();
                case "searchicon": return new SearchBoxToIconOperation();
                case "ime": return new SetDefaultInputMethodOperation();
                case "pinyincompat": return new MicrosoftPinyinCompatibilityOperation();
                case "touch": return new EnableTouchFeaturesOperation();
                case "legacytouch": return new LegacyTouchKeyboardOperation();
                case "kms": return new KmsActivationOperation();
                case "smartscreen": return new DisableSmartScreenOperation();
                case "photoviewer": return new EnablePhotoViewerOperation();
                case "timesync": return new TimeSyncOperation();
                case "pft": return new LaunchToolOperation("个人数据转移", SourceLocator.FindPft);
                case "dism": return new LaunchToolOperation("Dism++", SourceLocator.FindDismPlusPlus);

                case "wps": return new InstallWpsOperation();
                case "chrome": return new InstallChromiumOperation();
                case "hsjyy": return new InstallHsjyyOperation();
                case "huorong": return new LaunchToolOperation("火绒应用商店", SourceLocator.FindHuorongAppStore);
                case "7zip": return new LaunchToolOperation("7-Zip", SourceLocator.Find7Zip);
                case "runtimes": return new LaunchToolOperation("运行库", SourceLocator.FindRuntimes);
                case "devmgmt": return new OpenDeviceManagerOperation();
                case "msinfo": return new OpenSystemInfoOperation();
                case "dxdiag": return new OpenDxDiagOperation();
                case "msconfig": return new OpenMsConfigOperation();
                case "pa": return new LaunchToolOperation("傲梅分区助手", SourceLocator.FindPartitionAssistant);
                case "meltdown": return new LaunchToolOperation("冰点还原密码查看器", SourceLocator.FindMeltdownPasswordViewer);
                case "cpuz": return new LaunchToolOperation("CPU-Z", SourceLocator.FindCpuz);
                case "bginfo": return new LaunchToolOperation("BGInfo", SourceLocator.FindBginfo);
                case "hygon": return new LaunchToolOperation("海光芯片组驱动", SourceLocator.FindHygonDriver);
                case "intel": return new LaunchToolOperation("英特尔驱动助理", SourceLocator.FindIntelDriverAssistant);
                case "360drv": return new LaunchToolOperation("360驱动大师", SourceLocator.Find360DriverMaster);

                case "safemode": return new RebootSafeModeOperation();
                case "bios": return new RebootToBiosOperation();
                default: return null;
            }
        }
    }
}
