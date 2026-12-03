using Ion.Modules.Main.ViewModels;
using Ion.Modules.Main.Views;
using Ion.Shared.UI.Constants;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Main
{
    /// <summary>
    /// 主页面模块：三段式外壳（顶部信息 / 中间内容 / 底部菜单）。
    /// </summary>
    public class MainModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.Register<MainViewModel>();
            containerRegistry.RegisterForNavigation<MainView>(ViewNames.Main);
            containerRegistry.RegisterForNavigation<HomeView>(ViewNames.Home);
            containerRegistry.RegisterForNavigation<AboutView, AboutViewModel>(ViewNames.About);
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
        }
    }
}
