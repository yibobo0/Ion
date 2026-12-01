using System.IO;
using Ion.Core.Configuration;
using Ion.Infrastructure.Data;
using Ion.Modules.Initialization.Views;
using Microsoft.Extensions.Configuration;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Initialization
{
    /// <summary>
    /// 启动初始化：读取配置 → 建库建表 → 写入种子数据；后续硬件连接也放这里。
    /// 该模块在其它模块之前注册，保证后面的模块和登录时数据库已经就绪。
    /// </summary>
    public class InitializationModule : IModule
    {
        public void RegisterTypes(IContainerRegistry containerRegistry)
        {
            AppOptions options = LoadOptions();
            containerRegistry.RegisterInstance(options);

            string databasePath = ResolveDatabasePath(options);

            var database = new IonDbContext(databasePath);

            // 建表
            database.EnsureSchema();

            // 种子数据：页面权限、内置管理员角色与 admin 账号
            database.Seed();

            containerRegistry.RegisterInstance(database);
        }

        public void OnInitialized(IContainerProvider containerProvider)
        {
            // TODO: 硬件连接（相机、运动控制卡）在这里初始化。
            // 需要把连接结果反馈到界面时，可以通过 containerProvider 解析服务或事件聚合器发布状态。
        }

        public static bool RunPostLoginInitialization() => new InitializationWindow().ShowDialog() == true;

        private static AppOptions LoadOptions()
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .Build();

            IConfigurationSection section = configuration.GetSection(AppOptions.SectionName);

            return new AppOptions
            {
                CompanyName = section["CompanyName"] ?? "Ion",
                ProductName = section["ProductName"] ?? "Ion 控制平台",
                Version = section["Version"] ?? "1.0.0",
                DatabasePath = section["DatabasePath"] ?? string.Empty,
            };
        }

        private static string ResolveDatabasePath(AppOptions options)
        {
            // 环境变量优先级最高，方便多环境与自动化测试
            string? fromEnvironment = Environment.GetEnvironmentVariable("ION_DB_PATH");

            if (!string.IsNullOrWhiteSpace(fromEnvironment))
            {
                return fromEnvironment;
            }

            if (!string.IsNullOrWhiteSpace(options.DatabasePath))
            {
                return Path.IsPathRooted(options.DatabasePath)
                    ? options.DatabasePath
                    : Path.Combine(AppContext.BaseDirectory, options.DatabasePath);
            }

            return Path.Combine(AppContext.BaseDirectory, "Data", "ion.db");
        }
    }
}
