using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

using Sendify.Infrastructure.Persistence;

namespace Sendify.Infrastructure;

/// <summary>
/// Registers infrastructure services.
/// </summary>
public static class InfrastructureServiceCollectionExtensions
{
    /// <summary>
    /// Adds persistence. When the default connection string is empty, the database is not registered
    /// and the host can start before PostgreSQL is configured.
    /// </summary>
    /// <param name="services">The application service collection.</param>
    /// <param name="configuration">Configuration that may contain <c>ConnectionStrings:Default</c>.</param>
    /// <returns>The same service collection.</returns>
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configuration);

        string? connectionString = configuration.GetConnectionString("Default");
        if (string.IsNullOrWhiteSpace(connectionString))
        {
            return services;
        }

        services.AddDbContext<SendifyDbContext>(options => options.UseNpgsql(connectionString));

        return services;
    }
}
