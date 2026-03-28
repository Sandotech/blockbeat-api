using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Infrastructure.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlockBeat.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(this IServiceCollection services)
    {
        services.AddHttpClient("CoinCap", client =>
        {
            client.BaseAddress = new Uri("https://api.coincap.io/v2/");
            client.DefaultRequestHeaders.UserAgent.ParseAdd("BlockBeat/1.0");
        });

        services.AddTransient<ICryptoMarketDataProvider, CoinCapMarketDataProvider>();
        services.AddSingleton<IPriceAlertRepository, InMemoryPriceAlertRepository>();

        return services;
    }
}