using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;

using Sendify.Domain.Entities;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Persistence;

public sealed class SendifySaveChangesInterceptor : SaveChangesInterceptor
{
    private readonly ISecretProtector _protector;

    public SendifySaveChangesInterceptor(ISecretProtector protector) => _protector = protector;

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Stamp(eventData.Context);
        return base.SavingChanges(eventData, result);
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData,
        InterceptionResult<int> result,
        CancellationToken cancellationToken = default)
    {
        Stamp(eventData.Context);
        return base.SavingChangesAsync(eventData, result, cancellationToken);
    }

    private void Stamp(DbContext? context)
    {
        if (context is null)
        {
            return;
        }

        foreach (var entry in context.ChangeTracker.Entries<User>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property<byte[]>("PhoneLookupHmac").CurrentValue =
                    _protector.LookupHmac(entry.Entity.PhoneNumber.Value, SecretPurpose.PhoneLookup);
                entry.Property<string>("StoredPhoneLast4").CurrentValue = entry.Entity.PhoneNumber.Last4;
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<OtpChallenge>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property<byte[]>("PhoneLookupHmac").CurrentValue =
                    _protector.LookupHmac(entry.Entity.PhoneNumber.Value, SecretPurpose.PhoneLookup);
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<Trip>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property<string>("FromCitySearchKey").CurrentValue = entry.Entity.FromCity.SearchKey;
                entry.Property<string>("ToCitySearchKey").CurrentValue = entry.Entity.ToCity.SearchKey;
            }
        }

        foreach (var entry in context.ChangeTracker.Entries<SendRequest>())
        {
            if (entry.State is EntityState.Added or EntityState.Modified)
            {
                entry.Property<string>("FromCitySearchKey").CurrentValue = entry.Entity.FromCity.SearchKey;
                entry.Property<string>("ToCitySearchKey").CurrentValue = entry.Entity.ToCity.SearchKey;
            }
        }
    }
}
