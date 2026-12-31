using System.Collections.Generic;
using System.Windows;
using System.Windows.Input;

namespace OpsToolbox.Dialogs
{
    public sealed class DriverChoiceItem
    {
        public string DisplayName { get; set; }
        public string FilePath { get; set; }
    }

    public partial class DriverSelectDialog : Window
    {
        public DriverChoiceItem SelectedDriver { get; private set; }

        public DriverSelectDialog(string brandName, IEnumerable<DriverChoiceItem> drivers)
        {
            InitializeComponent();

            TitleText.Text = Title;
            PromptText.Text = "选择要安装的" + brandName + "驱动程序：";

            var items = new List<DriverChoiceItem>(drivers);
            DriverCombo.ItemsSource = items;
            if (items.Count > 0) DriverCombo.SelectedIndex = 0;
        }

        private void Ok_Click(object sender, RoutedEventArgs e)
        {
            SelectedDriver = DriverCombo.SelectedItem as DriverChoiceItem;
            if (SelectedDriver == null) return;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            SelectedDriver = null;
            Close();
        }

        private void Close_Click(object sender, RoutedEventArgs e)
        {
            SelectedDriver = null;
            Close();
        }

        private void TitleBar_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.LeftButton == MouseButtonState.Pressed)
            {
                try { DragMove(); } catch { /* ignore */ }
            }
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                SelectedDriver = null;
                Close();
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }
    }
}
