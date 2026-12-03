using System.Windows.Controls;
using Ion.Core.Permissions;
using Ion.Services.Auth;
using Ion.Shared.UI.Constants;
using Prism.Ioc;
using Prism.Mvvm;
using Prism.Navigation.Regions;

namespace Ion.Modules.Administration.ViewModels
{
    public class AdministrationViewModel : BindableBase, INavigationAware
    {
        private AdministrationTab? _selectedTab;

        public AdministrationViewModel(ISessionService sessionService, IContainerProvider containerProvider)
        {
            Tabs = PermissionCatalog.AdministrationPages
                .Where(page => !page.RequiresPermission || sessionService.HasPermission(page.Key))
                .OrderBy(page => page.SortOrder)
                .Select(page => new AdministrationTab(page, () => containerProvider.Resolve<UserControl>(ResolveViewName(page))))
                .ToArray();
            _selectedTab = Tabs.FirstOrDefault();
        }

        public IReadOnlyList<AdministrationTab> Tabs { get; }

        public AdministrationTab? SelectedTab
        {
            get => _selectedTab;
            set
            {
                if (value is not null && Tabs.Contains(value))
                {
                    SetProperty(ref _selectedTab, value);
                }
            }
        }

        public bool IsNavigationTarget(NavigationContext navigationContext) => true;

        public void OnNavigatedTo(NavigationContext navigationContext)
        {
            if (navigationContext.Parameters.TryGetValue(NavigationParameterNames.PageKey, out string? pageKey))
            {
                SelectedTab = Tabs.FirstOrDefault(tab => tab.Key == pageKey);
            }
        }

        public void OnNavigatedFrom(NavigationContext navigationContext)
        {
        }

        /// <summary>页面清单在 Ion.Core，视图名映射属于 UI 层，避免领域层依赖 WPF 导航名。</summary>
        private static string ResolveViewName(PageDefinition page) => page.Key switch
        {
            PermissionCatalog.Users => ViewNames.Users,
            PermissionCatalog.Roles => ViewNames.Roles,
            _ => throw new InvalidOperationException($"页面 {page.Key} 未注册管理视图。"),
        };
    }

    public sealed class AdministrationTab(PageDefinition page, Func<UserControl> createContent)
    {
        private readonly Lazy<UserControl> _content = new(createContent);

        public string Key => page.Key;

        public string Title => page.Name;

        public UserControl Content => _content.Value;
    }
}
