using System.Windows;
using Ion.Shared.UI.Constants;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace Ion.Shell.ViewModels
{
    public class ShellViewModel : BindableBase
    {
        private readonly IRegionManager _regionManager;

        public ShellViewModel(IRegionManager regionManager)
        {
            _regionManager = regionManager;
        }

        /// <summary>Shell 显示后把主页面加载进来，Shell 本身不承载任何业务。</summary>
        public void OnShellLoaded() => NavigateToMain();

        private void NavigateToMain(int attempt = 0)
        {
            if (_regionManager.Regions.ContainsRegionWithName(RegionNames.MainRegion))
            {
                _regionManager.RequestNavigate(RegionNames.MainRegion, ViewNames.Main);
                return;
            }

            if (attempt < 5)
            {
                Application.Current?.Dispatcher.BeginInvoke(
                    new Action(() => NavigateToMain(attempt + 1)),
                    System.Windows.Threading.DispatcherPriority.Background);
            }
        }
    }
}
