using EternalfestDesktop.Application;
using EternalfestDesktop.Infrastructure.EternalfestApi;
using EternalfestDesktop.Infrastructure.FileSystem;
using EternalfestDesktop.Infrastructure.LocalServer;
using EternalfestDesktop.Infrastructure.Quests;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;

namespace EternalfestDesktop.Infrastructure;

/// <summary>Wires the use cases on their adapters, once for the app, the developer console and the tests.</summary>
public static class EternalfestServices
{
    /// <summary>
    /// Everything the tests run for real. What they replace is left out: the network, the Flash player and the clock,
    /// which come from <see cref="AddThisComputer"/> or from fakes. Forgetting them is an error, never a real call.
    /// </summary>
    public static IServiceCollection AddEternalfest(this IServiceCollection services, string cacheFolder, string savedCatalog)
    {
        services.AddLogging();
        services.AddSingleton(provider => new HttpClient(provider.GetRequiredService<HttpMessageHandler>())
        {
            BaseAddress = new Uri("https://eternalfest.net/"),
            Timeout = TimeSpan.FromSeconds(30),
        });
        services.AddSingleton<GameCatalog, EternalfestApiGameCatalog>();
        services.AddSingleton<BlobSource, EternalfestApiBlobSource>();
        services.AddSingleton<GameStore>(new FileSystemGameStore(cacheFolder));
        services.AddSingleton<CatalogSnapshots>(new JsonCatalogSnapshots(savedCatalog));
        services.AddSingleton<QuestBook, EmbeddedQuestBook>();
        services.AddSingleton<ContreeItems, XmlContreeItems>();
        services.AddSingleton(BundledFlashFiles.NextToApp());
        services.AddSingleton<OfflineBackend, KestrelOfflineBackend>();

        services.AddSingleton<BrowseCatalog>();
        services.AddSingleton<ClearCache>();
        services.AddSingleton<DownloadGame>();
        services.AddSingleton<FetchIcon>();
        services.AddSingleton<PlayGame>();
        return services;
    }

    /// <summary>The network, Flash player and clock of this computer.</summary>
    /// <param name="launcherScreen">The screen the launcher is on, which game windows fill.</param>
    public static IServiceCollection AddThisComputer(this IServiceCollection services, Func<AvailableScreenArea?> launcherScreen)
    {
        services.TryAddSingleton<HttpMessageHandler>(_ => new SocketsHttpHandler());
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton<FlashPlayer>(provider =>
        {
            var loggers = provider.GetRequiredService<ILoggerFactory>();
            return new FallbackFlashPlayer(
                new FlashProjectorPlayer(FlashProjectorPlayer.NextToApp(), launcherScreen, loggers.CreateLogger<FlashProjectorPlayer>()),
                new RuffleFlashPlayer(RuffleFlashPlayer.NextToApp(), launcherScreen, loggers.CreateLogger<RuffleFlashPlayer>()),
                loggers.CreateLogger<FallbackFlashPlayer>());
        });
        return services;
    }

    /// <summary>Builds the services, failing at once when one of them misses a dependency.</summary>
    public static ServiceProvider Build(this IServiceCollection services) =>
        services.BuildServiceProvider(new ServiceProviderOptions { ValidateOnBuild = true });
}
