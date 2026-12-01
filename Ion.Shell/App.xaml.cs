using System.Windows;
using Ion.Modules.Administration;
using Ion.Modules.Analysis;
using Ion.Modules.Initialization;
using Ion.Modules.Login;
using Ion.Modules.Login.Views;
using Ion.Modules.Main;
using Ion.Modules.Settings;
using Ion.Services.Auth;
using Ion.Services.Roles;
using Ion.Services.Users;
using Ion.Shell.Views;
using Prism;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Shell
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : PrismApplication
    {
        public App()
        {
            // 登录窗口关闭时不能因为「最后一个窗口」把进程带走
            ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
        }

        protected override Window CreateShell() => Container.Resolve<ShellView>();

        /// <summary>
        /// 模块顺序：初始化（配置 + 数据库 + 种子数据）必须最先，其它模块依赖它的注册。
        /// </summary>
        protected override void ConfigureModuleCatalog(IModuleCatalog moduleCatalog)
        {
            moduleCatalog.AddModule<InitializationModule>();
            moduleCatalog.AddModule<LoginModule>();
            moduleCatalog.AddModule<MainModule>();
            moduleCatalog.AddModule<AnalysisModule>();
            moduleCatalog.AddModule<AdministrationModule>();
            moduleCatalog.AddModule<SettingsModule>();
        }

        /// <summary>
        /// 登录通过且启动初始化完成后才显示主窗口。Prism 在 OnInitialized 里才 Show() 主窗口，
        /// 因此这里既不会先闪一个空白 Shell，也不用担心模块还没加载完。
        /// </summary>
        protected override void OnInitialized()
        {
            var loginWindow = Container.Resolve<LoginWindow>();

            if (loginWindow.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            if (!InitializationModule.RunPostLoginInitialization())
            {
                Container.Resolve<ISessionService>().SignOut();
                Shutdown();
                return;
            }

            ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose;
            base.OnInitialized();
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // 只注册服务；数据库与配置由 InitializationModule 负责
            containerRegistry.RegisterSingleton<ISessionService, SessionService>();
            containerRegistry.RegisterSingleton<IAuthService, AuthService>();
            containerRegistry.RegisterSingleton<IUserService, UserService>();
            containerRegistry.RegisterSingleton<IRoleService, RoleService>();
        }
    }
}
