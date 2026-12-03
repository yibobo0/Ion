using System.Windows.Controls;
using Ion.Modules.Administration.ViewModels;
using Ion.Modules.Administration.Views;
using Ion.Shared.UI.Constants;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Administration
{
    /// <summary>
    /// 注册管理模块入口，管理子页面由入口页加载。
    /// </summary>
    public class AdministrationModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            containerRegistry.Register<UsersViewModel>();
            containerRegistry.Register<RolesViewModel>();

            containerRegistry.RegisterForNavigation<AdministrationView>(ViewNames.Administration);
            containerRegistry.Register<UserControl, UsersView>(ViewNames.Users);
            containerRegistry.Register<UserControl, RolesView>(ViewNames.Roles);
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
        }
    }
}
