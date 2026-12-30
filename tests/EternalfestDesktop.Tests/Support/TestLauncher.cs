using EternalfestDesktop.Application;
using EternalfestDesktop.Domain;
using EternalfestDesktop.Infrastructure;
using EternalfestDesktop.Infrastructure.FileSystem;
using EternalfestDesktop.Infrastructure.LocalServer;
using EternalfestDesktop.Ui;
using EternalfestDesktop.Ui.ViewModels;
using Microsoft.Extensions.DependencyInjection;

namespace EternalfestDesktop.Tests.Support;

/// <summary>The launcher wired on its real adapters, against a fake eternalfest.net and a temporary cache folder.</summary>
internal sealed class TestLauncher : IDisposable
{
    private readonly ServiceProvider _services;

    public TestLauncher()
    {
        CacheFolder = Directory.CreateTempSubdirectory("eternalfest-desktop-tests-");
        Disk = new DiskThatFillsUp(new FileSystemGameStore(CacheFolder.FullName));
        _services = new ServiceCollection()
            .AddEternalfest(CacheFolder.FullName, SavedCatalogPath)
            .AddFakes(Eternalfest, FlashPlayer)
            .AddSingleton<GameStore>(Disk)
            .Build();
    }

    public FakeEternalfestServer Eternalfest { get; } = new();
    public FakeFlashPlayer FlashPlayer { get; } = new();
    public DirectoryInfo CacheFolder { get; }
    public DiskThatFillsUp Disk { get; }
    public QuestBook Quests => _services.GetRequiredService<QuestBook>();
    public GameCatalog Catalog => _services.GetRequiredService<GameCatalog>();
    public GameStore Store => _services.GetRequiredService<GameStore>();
    public DownloadGame DownloadGame => _services.GetRequiredService<DownloadGame>();
    public PlayGame PlayGame => _services.GetRequiredService<PlayGame>();
    public FetchIcon FetchIcon => _services.GetRequiredService<FetchIcon>();
    public BrowseCatalog BrowseCatalog => _services.GetRequiredService<BrowseCatalog>();
    public List<DownloadProgress> ReportedProgress { get; } = [];

    public Task<Game> Download(PublishedContree contree) =>
        DownloadGame.Execute(contree.Id, new SynchronousProgress<DownloadProgress>(ReportedProgress.Add), TestContext.Current.CancellationToken);

    public Task<RunResult?> Play(PublishedContree contree, RunChoices? choices = null) =>
        PlayGame.Execute(contree.Id, choices ?? new RunChoices(), progress: null, TestContext.Current.CancellationToken);

    public string SavedCatalogPath => Path.Combine(CacheFolder.FullName, "catalog.json");

    public PreferencesFile Preferences => _preferences ??= new PreferencesFile(Path.Combine(CacheFolder.FullName, "preferences.json"));
    private PreferencesFile? _preferences;

    public MainWindowViewModel MainWindow() => new(
        BrowseCatalog,
        new NoIcons(),
        Preferences,
        ContreePage,
        Settings);

    public ContreePageViewModel ContreePage(ContreeCardViewModel contree, Func<Task> back) =>
        new(contree, Catalog, Store, DownloadGame, PlayGame, Quests, BundledFlashFiles.LoaderVersion, Preferences, back);

    public SettingsViewModel Settings(Func<Task> back) =>
        new(Preferences, _services.GetRequiredService<ClearCache>(), CacheFolder.FullName, Path.Combine(CacheFolder.FullName, "logs"), back);

    /// <summary>A launcher started again, on the same cache and preferences.</summary>
    public void Restart() => _preferences = null;

    public Task<Game?> FindDownloaded(PublishedContree contree) =>
        Store.FindGame(contree.Id, TestContext.Current.CancellationToken);

    public void Dispose()
    {
        _services.Dispose();
        Eternalfest.Dispose();
        CacheFolder.Delete(recursive: true);
    }

    private sealed class NoIcons : ContreeIcons
    {
        public Task<Avalonia.Media.IImage?> Load(Blob icon, CancellationToken cancellationToken) => Task.FromResult<Avalonia.Media.IImage?>(null);
    }

    private sealed class SynchronousProgress<T>(Action<T> report) : IProgress<T>
    {
        public void Report(T value) => report(value);
    }
}
