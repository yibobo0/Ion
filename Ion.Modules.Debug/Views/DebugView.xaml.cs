using System.Windows;
using System.Windows.Controls;
using Ion.Modules.Debug.ViewModels;

namespace Ion.Modules.Debug.Views
{
    public partial class DebugView : UserControl
    {
        public DebugView()
        {
            InitializeComponent();
        }

        private void OnLoaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is DebugViewModel vm)
            {
                vm.OnLoaded();
            }
        }

        private void OnUnloaded(object sender, RoutedEventArgs e)
        {
            if (DataContext is DebugViewModel vm)
            {
                vm.OnUnloaded();
            }
        }
    }
}
