using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure;

/// <summary>
/// Registers infrastructure services.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Adds persistence. When the default connection string or the phone and JWT keys are empty,
    /// the database is not registered and the host can start before PostgreSQL is configured.
    /// </summary>
    /// <param name="services">The application service collection.</param>
    /// <param name="configuration">Configuration that may contain <c>ConnectionStrings:Default</c> and the three base64 keys.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString("Default");
        string? phoneKey = configuration["SENDIFY_PHONE_ENCRYPTION_KEY"];
        string? lookupKey = configuration["SENDIFY_PHONE_LOOKUP_KEY"];
        string? jwtKey = configuration["SENDIFY_JWT_SIGNING_KEY"];
        if (string.IsNullOrWhiteSpace(connectionString)
            || string.IsNullOrWhiteSpace(phoneKey)
            || string.IsNullOrWhiteSpace(lookupKey)
            || string.IsNullOrWhiteSpace(jwtKey))
        {
            return services;
        }

        return services.AddSendifyInfrastructure(
            connectionString,
            SendifyCryptoKeys.FromBase64(phoneKey, lookupKey, jwtKey));
    }
}
