using EternalfestDesktop.Application;
using EternalfestDesktop.Infrastructure;
using EternalfestDesktop.Infrastructure.LocalServer;
using EternalfestDesktop.Tests.Support;
using Microsoft.Extensions.DependencyInjection;

namespace EternalfestDesktop.Tests.Infrastructure;

public sealed class EternalfestServicesTest
{
    [Fact]
    public void Refuses_to_start_without_a_flash_player_instead_of_opening_the_real_one()
    {
        var services = Eternalfest().AddSingleton(TimeProvider.System);

        var error = Assert.Throws<AggregateException>(() => services.Build());

        Assert.Contains(nameof(FlashPlayer), error.Message, StringComparison.Ordinal);
    }

    [Fact]
    public void Plays_in_the_fake_flash_player_when_the_tests_provide_it()
    {
        using var eternalfest = new FakeEternalfestServer();
        var flashPlayer = new FakeFlashPlayer();

        using var services = Eternalfest().AddFakes(eternalfest, flashPlayer).Build();

        Assert.NotNull(services.GetRequiredService<PlayGame>());
        Assert.Same(flashPlayer, services.GetRequiredService<FlashPlayer>());
    }

    [Fact]
    public void Plays_in_the_bundled_flash_players_on_this_computer()
    {
        using var services = Eternalfest().AddThisComputer(() => null).Build();

        Assert.IsType<FallbackFlashPlayer>(services.GetRequiredService<FlashPlayer>());
    }

    private static IServiceCollection Eternalfest() => new ServiceCollection().AddEternalfest("cache", "catalog.json");
}
