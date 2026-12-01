using Ion.Core.Permissions;
using Ion.Services.Auth;
using Prism.Mvvm;

namespace Ion.Modules.Main.ViewModels
{
    public class HomeViewModel : BindableBase
    {
        public HomeViewModel(ISessionService sessionService)
        {
            DisplayName = sessionService.DisplayName;
            RoleName = string.IsNullOrWhiteSpace(sessionService.RoleName) ? "未分配角色" : sessionService.RoleName;

            Pages = PermissionCatalog.AdministrationPages
                .Where(p => !p.RequiresPermission || sessionService.HasPermission(p.Key))
                .OrderBy(p => p.SortOrder)
                .ToList();
        }

        public string DisplayName { get; }

        public string RoleName { get; }

        public IReadOnlyList<PageDefinition> Pages { get; }

        public bool HasShortcuts => Pages.Count > 0;
    }
}
