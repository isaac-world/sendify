using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

using Sendify.Domain.Entities;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Persistence;

public sealed class SendifyDbContext : DbContext
{
    private readonly ISecretProtector _protector;

    public SendifyDbContext(DbContextOptions<SendifyDbContext> options, ISecretProtector protector)
        : base(options)
    {
        _protector = protector;
    }

    public DbSet<User> Users => Set<User>();

    public DbSet<Trip> Trips => Set<Trip>();

    public DbSet<SendRequest> SendRequests => Set<SendRequest>();

    public DbSet<ContactEvent> ContactEvents => Set<ContactEvent>();

    public DbSet<CityAlias> CityAliases => Set<CityAlias>();

    public DbSet<OtpChallenge> OtpChallenges => Set<OtpChallenge>();

    public DbSet<RefreshToken> RefreshTokens => Set<RefreshToken>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        new UserConfiguration(_protector).Configure(modelBuilder.Entity<User>());
        new OtpChallengeConfiguration(_protector).Configure(modelBuilder.Entity<OtpChallenge>());
        new TripConfiguration().Configure(modelBuilder.Entity<Trip>());
        new SendRequestConfiguration().Configure(modelBuilder.Entity<SendRequest>());
        new ContactEventConfiguration().Configure(modelBuilder.Entity<ContactEvent>());
        new CityAliasConfiguration().Configure(modelBuilder.Entity<CityAlias>());
        new RefreshTokenConfiguration().Configure(modelBuilder.Entity<RefreshToken>());
    }
}

public sealed class SendifyDbContextFactory : IDesignTimeDbContextFactory<SendifyDbContext>
{
    public SendifyDbContext CreateDbContext(string[] args)
    {
        var connectionString = FirstNonEmpty(
            Environment.GetEnvironmentVariable("SENDIFY_CONNECTION_STRING"),
            Environment.GetEnvironmentVariable("ConnectionStrings__Default"))
            ?? "Host=localhost;Port=5432;Database=sendify;Username=sendify;Password=sendify";
        var protector = new AesGcmSecretProtector(DesignTimeCryptoKeys.Create());
        var options = new DbContextOptionsBuilder<SendifyDbContext>()
            .UseNpgsql(connectionString)
            .AddInterceptors(new SendifySaveChangesInterceptor(protector))
            .Options;
        return new SendifyDbContext(options, protector);
    }

    private static string? FirstNonEmpty(params string?[] values)
    {
        foreach (var value in values)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                return value;
            }
        }

        return null;
    }
}
