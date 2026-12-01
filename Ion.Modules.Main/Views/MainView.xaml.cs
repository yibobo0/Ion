using System.Windows;
using System.Windows.Controls;
using Ion.Modules.Main.ViewModels;

namespace Ion.Modules.Main.Views
{
    public partial class MainView : UserControl
    {
        public MainView()
        {
            InitializeComponent();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            Dispatcher.BeginInvoke(new Action(() => (DataContext as MainViewModel)?.OnViewLoaded()));
        }
    }
}
