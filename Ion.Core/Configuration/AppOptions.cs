namespace Ion.Core.Configuration
{
    /// <summary>
    /// 来自 appsettings.json 的应用配置（Initialization 模块读取并注册到容器）。
    /// </summary>
    public sealed class AppOptions
    {
        public const string SectionName = "App";

        public string CompanyName { get; init; } = "Ion";

        public string ProductName { get; init; } = "Ion 控制平台";

        public string Version { get; init; } = "1.0.0";

        /// <summary>数据库路径；留空则使用程序目录 Data\ion.db。</summary>
        public string DatabasePath { get; init; } = string.Empty;
    }
}
