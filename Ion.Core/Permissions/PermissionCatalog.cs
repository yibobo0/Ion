using Ion.Core.Constants;

namespace Ion.Core.Permissions
{
    /// <summary>一个可被授权的页面。</summary>
    public sealed record PageDefinition(
        string Key,
        string Name,
        string GroupName,
        string ViewName,
        string Icon,
        int SortOrder,
        bool RequiresPermission = true);

    /// <summary>
    /// 页面清单的唯一来源：启动时同步进 sys_permission 表，角色勾选的就是这里的页面。
    /// 新增业务页面时，在这里加一行、注册导航，再到角色管理里勾选即可。
    /// </summary>
    public static class PermissionCatalog
    {
        public const string Home = "home";
        public const string Analysis = "analysis";
        public const string Users = "users";
        public const string Roles = "roles";

        public static IReadOnlyList<PageDefinition> AdministrationPages { get; } =
        [
            new(Users, "用户管理", "系统管理", ViewNames.Users, "People24", 10),
            new(Roles, "角色权限", "系统管理", ViewNames.Roles, "ShieldTask24", 20),
        ];

        public static IReadOnlyList<PageDefinition> Pages { get; } =
        [
            new(Home, "首页", "常规", ViewNames.Home, "Home24", 0, RequiresPermission: false),
            new(Analysis, "分析", "常规", ViewNames.Analysis, "DataLine24", 1, RequiresPermission: false),
            .. AdministrationPages,
        ];

        public static PageDefinition? Find(string key) =>
            Pages.FirstOrDefault(p => string.Equals(p.Key, key, StringComparison.OrdinalIgnoreCase));
    }
}
