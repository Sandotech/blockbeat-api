using BlockBeat.Application.Common.Interfaces;
using BlockBeat.Application.Services;
using Microsoft.Extensions.DependencyInjection;

namespace BlockBeat.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddApplication(this IServiceCollection services)
    {
        services.AddTransient<ICryptoMarketService, CryptoMarketService>();
        services.AddTransient<IPriceAlertService, PriceAlertService>();
        services.AddTransient<IPriceAlertProcessor, PriceAlertProcessor>();
        return services;
    }
}