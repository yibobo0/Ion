using System.IO;
using Ion.Core.Configuration;
using Ion.Engine.Facades;
using Ion.Infrastructure.Data;
using Ion.Modules.Initialization.Views;
using Microsoft.Extensions.Configuration;
using Prism.Ioc;
using Prism.Modularity;

namespace Ion.Modules.Initialization
{
    /// <summary>
    /// 启动初始化：读取配置 → 建库建表 → 写入种子数据；登录后驱动硬件初始化。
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
            // 硬件初始化放在登录后的 RunPostLoginInitialization（需要进度展示窗口）。
        }

        /// <summary>登录通过后执行：驱动 IHardwareFacade 初始化并连接全部硬件。</summary>
        public static bool RunPostLoginInitialization(IContainerProvider containerProvider)
        {
            IHardwareFacade facade = containerProvider.Resolve<IHardwareFacade>();
            return new InitializationWindow(facade).ShowDialog() == true;
        }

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
