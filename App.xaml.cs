using System.IO;
using System.Windows;
using EchoCL.Configs;
using EchoCL.Helpers;
using EchoCL.Services;
using EchoCL.Services.Interfaces;
using EchoCL.UI.Themes;
using EchoCL.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EchoCL;

public partial class App : Application
{
    public static IServiceProvider Services { get; private set; } = null!;

    public static ConfigManager ConfigManager { get; private set; } = null!;

    private static void App_DispatcherUnhandledException(object sender, System.Windows.Threading.DispatcherUnhandledExceptionEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[DispatcherUnhandledException] {e.Exception.Message}\n{e.Exception.StackTrace}");
        MessageBox.Show($"发生未处理的异常：{e.Exception.Message}\n\n{e.Exception.StackTrace}", "错误", MessageBoxButton.OK, MessageBoxImage.Error);
        e.Handled = true;
    }

    private static void CurrentDomain_UnhandledException(object sender, UnhandledExceptionEventArgs e)
    {
        if (e.ExceptionObject is Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[UnhandledException] {ex.Message}\n{ex.StackTrace}");
        }
    }

    private static void TaskScheduler_UnobservedTaskException(object? sender, UnobservedTaskExceptionEventArgs e)
    {
        System.Diagnostics.Debug.WriteLine($"[UnobservedTaskException] {e.Exception.Message}");
        e.SetObserved();
    }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        DispatcherUnhandledException += App_DispatcherUnhandledException;
        AppDomain.CurrentDomain.UnhandledException += CurrentDomain_UnhandledException;
        TaskScheduler.UnobservedTaskException += TaskScheduler_UnobservedTaskException;

        DispatcherHelper.Initialize();

        var configPath = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
            "EchoCL", "config.json");
        ConfigManager = new ConfigManager(configPath);
        ConfigManager.Load();

        var services = new ServiceCollection();
        ConfigureServices(services);
        Services = services.BuildServiceProvider();

        InitializeDatabase();

        var mainWindow = new MainWindow();
        var vm = Services.GetRequiredService<MainWindowViewModel>();
        mainWindow.DataContext = vm;
        mainWindow.Width = ConfigManager.Current.WindowWidth;
        mainWindow.Height = ConfigManager.Current.WindowHeight;
        mainWindow.Topmost = ConfigManager.Current.Topmost;
        mainWindow.Show();

        var navService = (NavigationService)Services.GetRequiredService<INavigationService>();
        navService.NavigateTo<HomeViewModel>();
    }

    private static void InitializeDatabase()
    {
        var dbService = Services.GetRequiredService<IDatabaseService>();
        dbService.InitializeAsync().Wait();
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton(ConfigManager);
        services.AddSingleton<IDialogService, DialogService>();
        services.AddSingleton<IHttpClientService, HttpClientService>();
        services.AddSingleton<IAuthenticationService, AuthenticationService>();
        services.AddSingleton<IVersionDownloadService, VersionDownloadService>();
        services.AddSingleton<IGameLauncherService, GameLauncherService>();
        services.AddSingleton<IModManagerService, ModManagerService>();
        services.AddSingleton<IModpackService, ModpackService>();
        services.AddSingleton<IDatabaseService, DatabaseService>();
        services.AddSingleton<ILogService, LogService>();
        services.AddSingleton<ThemeManager>(_ => ThemeManager.Instance);

        services.AddSingleton<IResourceSearchService, ModrinthSearchService>();
        services.AddSingleton<IResourceSearchService, CurseForgeSearchService>();
        services.AddSingleton<IResourceSearchService, RedenMCSearchService>();
        services.AddSingleton<IResourceSearchService, McSchematicSearchService>();
        services.AddSingleton<IResourceSearchService, ShadersModsSearchService>();
        services.AddSingleton<IAggregateSearchService, AggregateSearchService>();

        services.AddSingleton<INavigationService>(sp =>
        {
            var mainWindow = Current.MainWindow as MainWindow;
            var frame = mainWindow?.MainContentFrame;
            return new NavigationService(frame ?? new System.Windows.Controls.Frame(), sp);
        });

        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindowViewModel>();
        services.AddTransient<HomeViewModel>();
        services.AddTransient<InstanceListViewModel>();
        services.AddTransient<InstanceDetailViewModel>();
        services.AddTransient<VersionListViewModel>();
        services.AddTransient<AccountListViewModel>();
        services.AddTransient<AccountLoginViewModel>();
        services.AddTransient<SettingsViewModel>();
        services.AddTransient<ToolsViewModel>();
        services.AddTransient<SkinManagerViewModel>();
        services.AddTransient<ModManagerViewModel>();
        services.AddTransient<DownloadManagerViewModel>();
        services.AddTransient<DownloadCenterViewModel>();
        services.AddTransient<ResourceDetailViewModel>();
        services.AddTransient<ToolListViewModel>();
        services.AddTransient<ServerMOTDViewModel>();
        services.AddTransient<LogViewerViewModel>();
        services.AddTransient<PersonalizationViewModel>();
    }
}
