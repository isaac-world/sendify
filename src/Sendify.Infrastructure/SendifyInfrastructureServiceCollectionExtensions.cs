using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Infrastructure.Persistence;
using Sendify.Infrastructure.Security;
using Sendify.Infrastructure.Time;

namespace Sendify.Infrastructure;

public static class SendifyInfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Registers PostgreSQL persistence, phone protection, the system clock, and JWT access tokens.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="connectionString">PostgreSQL connection string.</param>
    /// <param name="keys">32-byte keys for phone encryption, phone lookup, and JWT signing.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddSendifyInfrastructure(
        this IServiceCollection services,
        string connectionString,
        SendifyCryptoKeys keys)
    {
        services.AddSingleton(keys);
        services.AddSingleton<ISecretProtector, AesGcmSecretProtector>();
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IAccessTokenIssuer, JwtAccessTokenIssuer>();
        services.AddSingleton<SendifySaveChangesInterceptor>();
        services.AddDbContext<SendifyDbContext>((provider, options) =>
        {
            options.UseNpgsql(connectionString);
            options.AddInterceptors(provider.GetRequiredService<SendifySaveChangesInterceptor>());
        });
        services.AddScoped<IUserRepository, UserRepository>();
        services.AddScoped<IOtpChallengeRepository, OtpChallengeRepository>();
        services.AddScoped<ITripRepository, TripRepository>();
        services.AddScoped<ISendRequestRepository, SendRequestRepository>();
        services.AddScoped<IContactEventRepository, ContactEventRepository>();
        services.AddScoped<ICityAliasRepository, CityAliasRepository>();
        services.AddScoped<IRefreshTokenRepository, RefreshTokenRepository>();
        services.AddScoped<IUnitOfWork, EfUnitOfWork>();
        return services;
    }
}
