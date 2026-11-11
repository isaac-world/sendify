using Microsoft.EntityFrameworkCore;

namespace Sendify.Infrastructure.Persistence;

/// <summary>
/// Persistence entry point. Entity sets are added with the domain schema.
/// </summary>
public sealed class SendifyDbContext : DbContext
{
    /// <summary>
    /// Creates a context for the Sendify database.
    /// </summary>
    /// <param name="options">Provider options, including the PostgreSQL connection.</param>
    public SendifyDbContext(DbContextOptions<SendifyDbContext> options)
        : base(options)
    {
    }
}
