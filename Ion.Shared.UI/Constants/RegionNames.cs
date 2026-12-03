namespace Ion.Shared.UI.Constants
{
    public static class RegionNames
    {
        /// <summary>Shell 里唯一的区域，用来承载 Main 模块的三段式主页面。</summary>
        public const string MainRegion = "MainRegion";

        /// <summary>主页面中间的内容区域，承载各业务页面。</summary>
        public const string ContentRegion = "ContentRegion";
    }

    public static class ViewNames
    {
        public const string Main = "MainView";

        public const string Home = "HomeView";
        public const string About = "AboutView";
        public const string Analysis = "AnalysisView";

        public const string Administration = "AdministrationView";

        public const string Settings = "SettingsView";

        public const string Users = "UsersView";

        public const string Roles = "RolesView";

        public const string Debug = "DebugView";
    }

    public static class NavigationParameterNames
    {
        public const string PageKey = "pageKey";
    }
}
