using Ion.Modules.Login.ViewModels;
using Ion.Modules.Login.Views;
using Prism.Ioc;
using Prism.Modularity;
using Prism.Mvvm;

namespace Ion.Modules.Login
{
    /// <summary>
    /// 登录模块：只负责登录窗口与它的 ViewModel。
    /// </summary>
    public class LoginModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.Register<LoginViewModel>();
            containerRegistry.Register<LoginWindow>();

            // 默认约定是 LoginWindow → LoginWindowViewModel，这里显式映射到 LoginViewModel
            ViewModelLocationProvider.Register<LoginWindow, LoginViewModel>();
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
        }
    }
}
