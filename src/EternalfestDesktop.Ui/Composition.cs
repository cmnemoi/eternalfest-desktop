using System.Globalization;
using System.Reflection;
using EternalfestDesktop.Application;
using EternalfestDesktop.Infrastructure;
using EternalfestDesktop.Infrastructure.FileSystem;
using EternalfestDesktop.Infrastructure.LocalServer;
using EternalfestDesktop.Ui.ViewModels;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Serilog;
using Serilog.Extensions.Logging;

namespace EternalfestDesktop.Ui;

/// <summary>Wires the app on its real adapters.</summary>
internal sealed class Composition : IDisposable
{
    private readonly AppFolders _folders;
    private readonly PreferencesFile _preferences;
    private readonly Serilog.Core.Logger _log;
    private readonly SerilogLoggerFactory _loggers;
    private readonly HttpMessageHandler _eternalfest;
    private readonly Func<AvailableScreenArea?> _launcherScreen;
    private ServiceProvider? _services;

    /// <param name="eternalfest">How requests reach eternalfest.net.</param>
    /// <param name="launcherScreen">The screen the launcher is on, which game windows fill.</param>
    public Composition(AppFolders folders, HttpMessageHandler eternalfest, Func<AvailableScreenArea?> launcherScreen)
    {
        _folders = folders;
        _eternalfest = eternalfest;
        _launcherScreen = launcherScreen;
        _preferences = new PreferencesFile(folders.Preferences);
        _log = new LoggerConfiguration()
            .MinimumLevel.Information()
            .WriteTo.File(Path.Combine(folders.Logs, "eternalfest-desktop-.log"), formatProvider: CultureInfo.InvariantCulture, rollingInterval: RollingInterval.Day, retainedFileCountLimit: 7)
            .CreateLogger();
        _loggers = new SerilogLoggerFactory(_log);
        _log.Information(
            "Eternalfest Desktop {Version} started on {Os} ({Runtime}), data in {Data}",
            typeof(Composition).Assembly.GetName().Version?.ToString(3),
            System.Runtime.InteropServices.RuntimeInformation.OSDescription,
            System.Runtime.InteropServices.RuntimeInformation.RuntimeIdentifier,
            folders.Data);
    }

    /// <summary>On Linux, adds the app to the applications menu. Development builds leave the menu alone.</summary>
    /// @spec packaging::linux-desktop-entry
    public void AddToApplicationsMenu()
    {
        if (OperatingSystem.IsLinux() && !IsDevelopmentBuild)
            XdgDesktopEntry.ForThisApp(_loggers.CreateLogger<XdgDesktopEntry>()).Register();
    }

    private static readonly bool IsDevelopmentBuild =
        typeof(Composition).Assembly.GetCustomAttribute<AssemblyConfigurationAttribute>()?.Configuration == "Debug";

    /// <summary>Applies the chosen launcher language: before any view is created.</summary>
    public void ApplyLanguage()
    {
        if (_preferences.Current.UiLanguage is { } language)
            CultureInfo.CurrentUICulture = CultureInfo.DefaultThreadCurrentUICulture = CultureInfo.GetCultureInfo(language);
    }

    public MainWindowViewModel MainWindow()
    {
        var cacheFolder = _preferences.Current.CacheFolder ?? _folders.Cache;
        _services?.Dispose();
        var services = _services = new ServiceCollection()
            .AddSingleton<ILoggerFactory>(_loggers)
            .AddSingleton(_eternalfest)
            .AddEternalfest(cacheFolder, _folders.Catalog)
            .AddThisComputer(_launcherScreen)
            .Build();
        var catalog = services.GetRequiredService<GameCatalog>();
        var store = services.GetRequiredService<GameStore>();
        var downloadGame = services.GetRequiredService<DownloadGame>();
        var playGame = services.GetRequiredService<PlayGame>();
        var quests = services.GetRequiredService<QuestBook>();
        return new MainWindowViewModel(
            services.GetRequiredService<BrowseCatalog>(),
            new BitmapContreeIcons(services.GetRequiredService<FetchIcon>()),
            _preferences,
            (contree, back) => new ContreePageViewModel(contree, catalog, store, downloadGame, playGame, quests, BundledFlashFiles.LoaderVersion, _preferences, back),
            back => new SettingsViewModel(_preferences, services.GetRequiredService<ClearCache>(), cacheFolder, _folders.Logs, back));
    }

    public void Dispose()
    {
        _services?.Dispose();
        _loggers.Dispose();
        _log.Dispose();
    }
}
