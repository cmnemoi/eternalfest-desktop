using EternalfestDesktop.Application;
using Microsoft.Extensions.DependencyInjection;

namespace EternalfestDesktop.Tests.Support;

/// <summary>What tests put in place of the network and the Flash player of this computer.</summary>
internal static class FakeServices
{
    public static IServiceCollection AddFakes(this IServiceCollection services, FakeEternalfestServer eternalfest, FakeFlashPlayer flashPlayer) =>
        services
            .AddSingleton<HttpMessageHandler>(eternalfest)
            .AddSingleton<FlashPlayer>(flashPlayer)
            .AddSingleton(TimeProvider.System);
}
