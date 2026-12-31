using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace OpsToolbox.Dialogs
{
    public sealed class ChoiceOption
    {
        public string Key { get; }
        public string Title { get; }

        public ChoiceOption(string key, string title)
        {
            Key = key;
            Title = title;
        }
    }

    public partial class ChoiceDialog : Window
    {
        public string SelectedKey { get; private set; }

        public ChoiceDialog(string title, IEnumerable<ChoiceOption> options)
        {
            InitializeComponent();

            Title = title;
            TitleText.Text = title;
            HeaderText.Text = title;

            var buttonStyle = (Style)FindResource("ClassicDialogButtonStyle");
            bool first = true;

            foreach (ChoiceOption option in options)
            {
                var button = new Button
                {
                    Style = buttonStyle,
                    Content = option.Title,
                    Tag = option.Key,
                    Margin = new Thickness(0, 0, 8, 0),
                    IsDefault = first
                };
                button.Click += Option_Click;
                ButtonsPanel.Children.Add(button);
                first = false;
            }

            var cancel = new Button
            {
                Style = buttonStyle,
                Content = "取消",
                IsCancel = true,
                Margin = new Thickness(0)
            };
            cancel.Click += Cancel_Click;
            ButtonsPanel.Children.Add(cancel);
        }

        private void Option_Click(object sender, RoutedEventArgs e)
        {
            SelectedKey = ((FrameworkElement)sender).Tag as string;
            DialogResult = true;
        }

        private void Cancel_Click(object sender, RoutedEventArgs e)
        {
            SelectedKey = null;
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
            SelectedKey = null;
            Close();
        }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (e.Key == Key.Escape)
            {
                SelectedKey = null;
                DialogResult = false;
                e.Handled = true;
                return;
            }
            base.OnKeyDown(e);
        }
    }
}
