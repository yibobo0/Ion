using System.Windows;
using Ion.Shell.ViewModels;
using Wpf.Ui.Controls;

namespace Ion.Shell.Views
{
    /// <summary>
    /// ShellView.xaml 的交互逻辑
    /// </summary>
    public partial class ShellView : FluentWindow
    {
        private bool _initialized;

        public ShellView()
        {
            InitializeComponent();
            Loaded += OnLoaded;
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;

            Dispatcher.BeginInvoke(new Action(() => (DataContext as ShellViewModel)?.OnShellLoaded()));
        }
    }
}
