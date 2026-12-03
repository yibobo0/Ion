using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Threading;
using Ion.Core.Configuration;
using Ion.Core.Permissions;
using Ion.Services.Auth;
using Ion.Shared.UI.Constants;
using Prism.Commands;
using Prism.Mvvm;
using Prism.Navigation;
using Prism.Navigation.Regions;
using Wpf.Ui.Controls;

namespace Ion.Modules.Main.ViewModels
{
    public sealed class MainMenuEntry
    {
        public required string Key { get; init; }

        public required string Title { get; init; }

        public required string ViewName { get; init; }

        public required SymbolRegular Icon { get; init; }

        public override string ToString() => Title;
    }

    /// <summary>
    /// 主窗口的内容导航、会话和系统状态。
    /// </summary>
    public class MainViewModel : BindableBase
    {
        private readonly IRegionManager _regionManager;
        private readonly ISessionService _sessionService;
        private readonly AppOptions _options;
        private readonly DispatcherTimer _clockTimer;
        private readonly DateTime _startTime = DateTime.Now;

        private MainMenuEntry? _selectedMenu;
        private string _clockText = string.Empty;
        private string _systemLine = string.Empty;

        public MainViewModel(
            IRegionManager regionManager,
            ISessionService sessionService,
            AppOptions options)
        {
            _regionManager = regionManager;
            _sessionService = sessionService;
            _options = options;

            LogoutCommand = new DelegateCommand(Logout);
            NavigateToPageCommand = new DelegateCommand<string>(SelectPage);

            _clockTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _clockTimer.Tick += (_, _) => UpdateClock();
        }

        public ObservableCollection<MainMenuEntry> MenuItems { get; } = [];

        public DelegateCommand LogoutCommand { get; }

        public DelegateCommand<string> NavigateToPageCommand { get; }

        public string CompanyName => _options.CompanyName;

        public string ProductName => _options.ProductName;

        public string VersionText => $"v{_options.Version}";

        public string UserLabel => _sessionService.DisplayName;

        public string RoleLabel => string.IsNullOrWhiteSpace(_sessionService.RoleName)
            ? "未分配角色"
            : _sessionService.RoleName;

        public string ClockText
        {
            get => _clockText;
            private set => SetProperty(ref _clockText, value);
        }

        /// <summary>机器名 · 系统版本 · 运行时长。</summary>
        public string SystemLine
        {
            get => _systemLine;
            private set => SetProperty(ref _systemLine, value);
        }

        public MainMenuEntry? SelectedMenu
        {
            get => _selectedMenu;
            set => SelectMenu(value);
        }

        /// <summary>页面加载完成后构建菜单、启动时钟、打开第一个可用页面。</summary>
        public void OnViewLoaded()
        {
            UpdateClock();
            _clockTimer.Start();

            if (MenuItems.Count == 0)
            {
                BuildMenu();
            }

            if (SelectedMenu is null && MenuItems.Count > 0)
            {
                SelectedMenu = MenuItems[0];
            }
        }

        private void BuildMenu()
        {
            MenuItems.Add(new MainMenuEntry
            {
                Key = PermissionCatalog.Home,
                Title = "首页",
                ViewName = ViewNames.Home,
                Icon = SymbolRegular.Home24,
            });

            MenuItems.Add(new MainMenuEntry
            {
                Key = PermissionCatalog.Analysis,
                Title = "分析",
                ViewName = ViewNames.Analysis,
                Icon = SymbolRegular.DataLine24,
            });

            MenuItems.Add(new MainMenuEntry
            {
                Key = "settings",
                Title = "设置",
                ViewName = ViewNames.Settings,
                Icon = SymbolRegular.Settings24,
            });

            if (PermissionCatalog.AdministrationPages.Any(CanOpenPage))
            {
                MenuItems.Add(new MainMenuEntry
                {
                    Key = "administration",
                    Title = "系统管理",
                    ViewName = ViewNames.Administration,
                    Icon = SymbolRegular.ShieldTask24,
                });
            }

            MenuItems.Add(new MainMenuEntry
            {
                Key = "debug",
                Title = "调试",
                ViewName = ViewNames.Debug,
                Icon = SymbolRegular.Bug24,
            });

            MenuItems.Add(new MainMenuEntry
            {
                Key = "about",
                Title = "关于",
                ViewName = ViewNames.About,
                Icon = SymbolRegular.Info24,
            });
        }

        private bool CanOpenPage(PageDefinition page) =>
            !page.RequiresPermission || _sessionService.HasPermission(page.Key);

        private void SelectPage(string? key)
        {
            MainMenuEntry? entry = MenuItems.FirstOrDefault(item => item.Key == key);
            if (entry is not null)
            {
                SelectMenu(entry);
                return;
            }

            if (PermissionCatalog.AdministrationPages.Any(page => page.Key == key && CanOpenPage(page)))
            {
                MainMenuEntry? administration = MenuItems.FirstOrDefault(item => item.ViewName == ViewNames.Administration);
                SelectMenu(administration, key);
            }
        }

        private void SelectMenu(MainMenuEntry? entry, string? pageKey = null)
        {
            if (entry is null || !MenuItems.Contains(entry))
            {
                return;
            }

            bool changed = SetProperty(ref _selectedMenu, entry, nameof(SelectedMenu));
            if (changed || pageKey is not null)
            {
                var parameters = new NavigationParameters();
                if (pageKey is not null)
                {
                    parameters.Add(NavigationParameterNames.PageKey, pageKey);
                }

                NavigateToContent(entry.ViewName, parameters);
            }
        }

        private void NavigateToContent(string viewName, NavigationParameters parameters, int attempt = 0)
        {
            if (_regionManager.Regions.ContainsRegionWithName(RegionNames.ContentRegion))
            {
                _regionManager.RequestNavigate(RegionNames.ContentRegion, viewName, parameters);
                return;
            }

            // 内容区域是主页面里的嵌套区域，窗口还没完成加载时延后重试
            if (attempt < 5)
            {
                Application.Current?.Dispatcher.BeginInvoke(
                    new Action(() => NavigateToContent(viewName, parameters, attempt + 1)),
                    DispatcherPriority.Background);
            }
        }

        private void UpdateClock()
        {
            DateTime now = DateTime.Now;
            TimeSpan uptime = now - _startTime;

            ClockText = now.ToString("HH:mm:ss");
            SystemLine =
                $"{Environment.MachineName} · {ShortOsName()} · 运行 {(int)uptime.TotalHours:00}:{uptime.Minutes:00}:{uptime.Seconds:00}";
        }

        private static string ShortOsName() =>
            RuntimeInformation.OSDescription.Replace("Microsoft ", string.Empty, StringComparison.OrdinalIgnoreCase);

        private void Logout()
        {
            _clockTimer.Stop();
            _sessionService.SignOut();

            if (Environment.ProcessPath is { } executable)
            {
                try
                {
                    Process.Start(executable);
                }
                catch
                {
                    // 无法重启时直接退出
                }
            }

            Application.Current.Shutdown();
        }
    }
}
