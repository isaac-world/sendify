using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Sendify.Infrastructure.Persistence;

public static class SendifyDatabaseMigrator
{
    /// <summary>
    /// Applies pending EF Core migrations to the configured PostgreSQL database.
    /// </summary>
    /// <param name="services">The host service provider.</param>
    /// <param name="cancellationToken">Token that cancels the migration.</param>
    /// <returns>A task that completes when the schema is current.</returns>
    public static async Task ApplyAsync(IServiceProvider services, CancellationToken cancellationToken = default)
    {
        await using var scope = services.CreateAsyncScope();
        var database = scope.ServiceProvider.GetRequiredService<SendifyDbContext>();
        await database.Database.MigrateAsync(cancellationToken);
    }
}
