using System.IO;
using System.Windows;
using Ion.Core.Contracts;
using Ion.Engine.Facades;
using Ion.Engine.Pipeline;
using Ion.Engine.Plc;
using Ion.Engine.Telemetry;
using Ion.Hardware.Core;
using Ion.Hardware.Plc;
using Ion.Hardware.Plc.Beckhoff;
using Ion.Hardware.Plc.Mock;
using Ion.Hardware.Temperature;
using Ion.Hardware.Temperature.Implementations;
using Ion.Hardware.Temperature.Mock;
using Ion.Hardware.Temperature.ZTIO;
using Ion.Infrastructure.Repositories;
using Ion.Modules.Administration;
using Ion.Modules.Analysis;
using Ion.Modules.Debug;
using Ion.Modules.Initialization;
using Ion.Modules.Login;
using Ion.Modules.Login.Views;
using Ion.Modules.Main;
using Ion.Modules.Settings;
using Ion.Services.Auth;
using Ion.Services.Roles;
using Ion.Services.Users;
using Ion.Shell.Views;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Prism;
using Prism.Ioc;
using Prism.Modularity;
using Serilog;

namespace Ion.Shell
{
    /// <summary>
    /// Interaction logic for App.xaml
    /// </summary>
    public partial class App : PrismApplication
    {
        private IHardwareFacade? _hardware;
        private TelemetryPipeline? _pipeline;

        public App()
        {
            // 登录窗口关闭时不能因为「最后一个窗口」把进程带走
            ShutdownMode = System.Windows.ShutdownMode.OnExplicitShutdown;
            ConfigureSerilog();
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
            moduleCatalog.AddModule<DebugModule>();
        }

        /// <summary>
        /// 登录通过且启动初始化完成后才显示主窗口。
        /// </summary>
        protected override void OnInitialized()
        {
            var loginWindow = Container.Resolve<LoginWindow>();

            if (loginWindow.ShowDialog() != true)
            {
                Shutdown();
                return;
            }

            bool initialized;
            try
            {
                initialized = InitializationModule.RunPostLoginInitialization(Container);
            }
            catch (Exception ex)
            {
                Log.Error(ex, "硬件装配失败");
                MessageBox.Show(ex.GetBaseException().Message, "硬件初始化失败", MessageBoxButton.OK, MessageBoxImage.Error);
                initialized = false;
            }

            if (!initialized)
            {
                Container.Resolve<ISessionService>().SignOut();
                Shutdown();
                return;
            }

            ShutdownMode = System.Windows.ShutdownMode.OnMainWindowClose;
            base.OnInitialized();
        }

        protected override void OnExit(ExitEventArgs e)
        {
            try
            {
                try { _hardware?.ShutdownAsync().GetAwaiter().GetResult(); }
                finally { _pipeline?.DisposeAsync().AsTask().GetAwaiter().GetResult(); }
            }
            catch (Exception ex) { Log.Error(ex, "硬件下电失败"); }
            finally
            {
                Log.CloseAndFlush();
                base.OnExit(e);
            }
        }

        protected override void RegisterTypes(IContainerRegistry containerRegistry)
        {
            // 只注册服务；数据库与配置由 InitializationModule 负责
            containerRegistry.RegisterSingleton<ISessionService, SessionService>();
            containerRegistry.RegisterSingleton<IAuthService, AuthService>();
            containerRegistry.RegisterSingleton<IUserService, UserService>();
            containerRegistry.RegisterSingleton<IRoleService, RoleService>();

            RegisterHardware(containerRegistry);
        }

        /// <summary>Serilog：按日期滚动文件 + 控制台，桥接为 ILoggerFactory。</summary>
        private static void ConfigureSerilog()
        {
            string logDir = Path.Combine(AppContext.BaseDirectory, "Logs");

            Log.Logger = new LoggerConfiguration()
                .MinimumLevel.Debug()
                .WriteTo.Console()
                .WriteTo.File(
                    Path.Combine(logDir, "ion-.log"),
                    rollingInterval: RollingInterval.Day,
                    retainedFileCountLimit: 31,
                    outputTemplate: "{Timestamp:yyyy-MM-dd HH:mm:ss.fff} [{Level:u3}] [{SourceContext}] {Message:lj}{NewLine}{Exception}")
                .CreateLogger();

            Log.Information("Serilog 日志已初始化，目录：{LogDir}", logDir);
        }

        /// <summary>组合根：硬件契约 + 驱动工厂 + 遥测管道 + 门面。</summary>
        private void RegisterHardware(IContainerRegistry containerRegistry)
        {
            IConfiguration configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json", optional: true, reloadOnChange: false)
                .Build();
            TemperatureControllerOptions options = LoadTemperatureOptions(configuration.GetSection("Hardware:TemperatureController"));
            IConfigurationSection plcSection = configuration.GetSection("Hardware:Plc");
            containerRegistry.RegisterInstance(options);

            ILoggerFactory loggerFactory = LoggerFactory.Create(builder => builder.AddSerilog(Log.Logger, dispose: false));
            containerRegistry.RegisterInstance(loggerFactory);

            containerRegistry.RegisterSingleton<IHardwareManager, HardwareManager>();
            containerRegistry.RegisterSingleton<ITemperatureSampleRepository, TemperatureSampleRepository>();

            string csvDir = Path.Combine(AppContext.BaseDirectory, "Data", "TemperatureControllerData");
            containerRegistry.RegisterInstance(new CsvTemperatureExporter(csvDir));

            containerRegistry.RegisterSingleton<ITemperatureController>(() =>
                CreateTemperatureController(options, loggerFactory));

            containerRegistry.RegisterSingleton<PlcAccessService>(() =>
                new PlcAccessService(CreatePlcController(plcSection, loggerFactory), loggerFactory.CreateLogger<PlcAccessService>()));
            containerRegistry.RegisterSingleton<IPlcSnapshotSource>(sp => sp.Resolve<PlcAccessService>());
            containerRegistry.RegisterSingleton<IPlcCommands>(sp => sp.Resolve<PlcAccessService>());

            containerRegistry.RegisterSingleton<TelemetryPipeline>(sp =>
                _pipeline = new TelemetryPipeline(
                    sp.Resolve<ITemperatureSampleRepository>(),
                    sp.Resolve<CsvTemperatureExporter>(),
                    loggerFactory.CreateLogger<TelemetryPipeline>()));

            containerRegistry.RegisterSingleton<ITemperatureTelemetryService>(sp =>
                new TemperatureTelemetryService(
                    sp.Resolve<ITemperatureController>(),
                    sp.Resolve<TelemetryPipeline>(),
                    loggerFactory.CreateLogger<TemperatureTelemetryService>()));

            containerRegistry.RegisterSingleton<IHardwareFacade>(sp =>
                _hardware = new HardwareFacade(
                    sp.Resolve<IHardwareManager>(),
                    sp.Resolve<ITemperatureController>(),
                    sp.Resolve<ITemperatureTelemetryService>(),
                    loggerFactory.CreateLogger<HardwareFacade>(),
                    sp.Resolve<PlcAccessService>()));

            Log.Information("硬件装配完成：温控驱动 {Driver}，启用 {IsEnable}", options.Driver, options.IsEnable);
        }

        private static IPlcController? CreatePlcController(IConfigurationSection section, ILoggerFactory loggerFactory)
        {
            if (!bool.TryParse(section["IsEnable"] ?? "true", out bool enabled))
                throw new InvalidOperationException("Hardware:Plc:IsEnable 必须为 true 或 false。");
            if (!enabled) return null;

            string driver = section["Driver"]?.Trim() ?? "Mock";
            if (string.Equals(driver, "Mock", StringComparison.OrdinalIgnoreCase))
                return new MockPlcController(loggerFactory.CreateLogger<MockPlcController>());
            if (!string.Equals(driver, "Beckhoff", StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"未知的 Hardware:Plc:Driver：{driver}。");

            string? amsNetId = section["AmsNetId"]?.Trim();
            if (string.IsNullOrEmpty(amsNetId))
                throw new InvalidOperationException("Beckhoff 驱动需要配置 Hardware:Plc:AmsNetId。");
            if (!int.TryParse(section["AdsPort"] ?? "851", out int port) || port is < 1 or > ushort.MaxValue)
                throw new InvalidOperationException("Hardware:Plc:AdsPort 必须是 1 到 65535 的整数。");
            return new BeckhoffPlcController(amsNetId, port, loggerFactory.CreateLogger<BeckhoffPlcController>());
        }

        private static TemperatureControllerOptions LoadTemperatureOptions(IConfigurationSection section)
        {
            return new TemperatureControllerOptions
            {
                IsEnable = ParseBool(section["IsEnable"], true),
                Driver = section["Driver"] ?? "Mock",
                PortName = section["PortName"] ?? "COM3",
                BaudRate = ParseInt(section["BaudRate"], 19200),
                ParityStopBitsDataBits = section["ParityStopBitsDataBits"] ?? "8N1",
                SlaveNumber = ParseInt(section["SlaveNumber"], 1),
                ChannelCount = ParseInt(section["ChannelCount"], 3),
            };
        }

        private static ITemperatureController CreateTemperatureController(TemperatureControllerOptions options, ILoggerFactory loggerFactory)
        {
            if (!options.IsEnable)
            {
                return new NullTemperatureController();
            }

            return options.Driver switch
            {
                "ZTIO" => new ZtioTemperatureController(options, loggerFactory.CreateLogger<ZtioTemperatureController>()),
                _ => new MockTemperatureController(options, loggerFactory.CreateLogger<MockTemperatureController>()),
            };
        }

        private static int ParseInt(string? value, int fallback) => int.TryParse(value, out int r) ? r : fallback;

        private static bool ParseBool(string? value, bool fallback) => bool.TryParse(value, out bool r) ? r : fallback;
    }
}
