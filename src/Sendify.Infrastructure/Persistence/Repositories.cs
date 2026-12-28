using Microsoft.EntityFrameworkCore;

using Npgsql;

using Sendify.Application.Abstractions;
using Sendify.Domain.Entities;
using Sendify.Domain.Exceptions;
using Sendify.Domain.ValueObjects;
using Sendify.Infrastructure.Security;

namespace Sendify.Infrastructure.Persistence;

public sealed class UserRepository : IUserRepository
{
    private readonly SendifyDbContext _context;
    private readonly ISecretProtector _protector;

    public UserRepository(SendifyDbContext context, ISecretProtector protector)
    {
        _context = context;
        _protector = protector;
    }

    public Task<User?> FindByPhoneAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        var hmac = _protector.LookupHmac(phoneNumber.Value, SecretPurpose.PhoneLookup);
        return _context.Users.SingleOrDefaultAsync(
            user => EF.Property<byte[]>(user, "PhoneLookupHmac") == hmac,
            cancellationToken);
    }

    public Task<User?> FindByTelegramUserIdAsync(long telegramUserId, CancellationToken cancellationToken) =>
        _context.Users.SingleOrDefaultAsync(user => user.TelegramUserId == telegramUserId, cancellationToken);

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.Users.SingleOrDefaultAsync(user => user.Id == id, cancellationToken);

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.Users.Add(user);
        return Task.CompletedTask;
    }
}

public sealed class OtpChallengeRepository : IOtpChallengeRepository
{
    private readonly SendifyDbContext _context;
    private readonly ISecretProtector _protector;

    public OtpChallengeRepository(SendifyDbContext context, ISecretProtector protector)
    {
        _context = context;
        _protector = protector;
    }

    public Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.OtpChallenges.Add(challenge);
        return Task.CompletedTask;
    }

    public Task<OtpChallenge?> FindLatestAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        var hmac = _protector.LookupHmac(phoneNumber.Value, SecretPurpose.PhoneLookup);
        return _context.OtpChallenges
            .Where(challenge => EF.Property<byte[]>(challenge, "PhoneLookupHmac") == hmac)
            .OrderByDescending(challenge => challenge.CreatedAt)
            .ThenByDescending(challenge => challenge.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public Task<int> CountCreatedSinceAsync(
        PhoneNumber phoneNumber,
        DateTimeOffset since,
        CancellationToken cancellationToken)
    {
        var hmac = _protector.LookupHmac(phoneNumber.Value, SecretPurpose.PhoneLookup);
        return _context.OtpChallenges.CountAsync(
            challenge => EF.Property<byte[]>(challenge, "PhoneLookupHmac") == hmac && challenge.CreatedAt > since,
            cancellationToken);
    }
}

public sealed class TripRepository : ITripRepository
{
    private readonly SendifyDbContext _context;

    public TripRepository(SendifyDbContext context) => _context = context;

    public Task AddAsync(Trip trip, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.Trips.Add(trip);
        return Task.CompletedTask;
    }

    public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.Trips.SingleOrDefaultAsync(trip => trip.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Trip>> ListMatchCandidatesAsync(DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        var trips = await _context.Trips
            .AsNoTracking()
            .Where(trip => trip.ExpiresAtUtc > utcNow)
            .ToListAsync(cancellationToken);
        return trips.Where(trip => trip.Status.IsActive).ToArray();
    }

    public async Task<IReadOnlyList<Trip>> ListByTravelerAsync(Guid travelerId, CancellationToken cancellationToken)
    {
        var trips = await _context.Trips
            .AsNoTracking()
            .Where(trip => trip.TravelerId == travelerId)
            .ToListAsync(cancellationToken);
        return trips
            .OrderByDescending(trip => trip.TravelDate)
            .ThenBy(trip => trip.Id)
            .ToArray();
    }
}

public sealed class SendRequestRepository : ISendRequestRepository
{
    private readonly SendifyDbContext _context;

    public SendRequestRepository(SendifyDbContext context) => _context = context;

    public Task AddAsync(SendRequest sendRequest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.SendRequests.Add(sendRequest);
        return Task.CompletedTask;
    }

    public Task<SendRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        _context.SendRequests.SingleOrDefaultAsync(request => request.Id == id, cancellationToken);

    public async Task<IReadOnlyList<SendRequest>> ListMatchCandidatesAsync(CancellationToken cancellationToken)
    {
        var requests = await _context.SendRequests.AsNoTracking().ToListAsync(cancellationToken);
        return requests.Where(request => request.Status.IsOpen).ToArray();
    }

    public async Task<IReadOnlyList<SendRequest>> ListBySenderAsync(Guid senderId, CancellationToken cancellationToken)
    {
        var requests = await _context.SendRequests
            .AsNoTracking()
            .Where(request => request.SenderId == senderId)
            .ToListAsync(cancellationToken);
        return requests
            .OrderByDescending(request => request.Deadline)
            .ThenBy(request => request.Id)
            .ToArray();
    }
}

public sealed class ContactEventRepository : IContactEventRepository
{
    private readonly SendifyDbContext _context;

    public ContactEventRepository(SendifyDbContext context) => _context = context;

    public Task AddAsync(ContactEvent contactEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.ContactEvents.Add(contactEvent);
        return Task.CompletedTask;
    }

    public async Task<IReadOnlyList<ContactEvent>> ListForTripAsync(Guid tripId, CancellationToken cancellationToken) =>
        await _context.ContactEvents
            .Where(contactEvent => contactEvent.TripId == tripId)
            .OrderBy(contactEvent => contactEvent.OccurredAt)
            .ToListAsync(cancellationToken);
}

public sealed class CityAliasRepository : ICityAliasRepository
{
    private readonly SendifyDbContext _context;

    public CityAliasRepository(SendifyDbContext context) => _context = context;

    public async Task<IReadOnlyList<CityAlias>> ListAsync(CancellationToken cancellationToken) =>
        await _context.CityAliases.OrderBy(alias => alias.Canonical).ThenBy(alias => alias.Alias).ToListAsync(cancellationToken);
}

public sealed class RefreshTokenRepository : IRefreshTokenRepository
{
    private readonly SendifyDbContext _context;

    public RefreshTokenRepository(SendifyDbContext context) => _context = context;

    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        _context.RefreshTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken) =>
        _context.RefreshTokens.SingleOrDefaultAsync(token => token.TokenHash == tokenHash, cancellationToken);

    public async Task<IReadOnlyList<RefreshToken>> ListForUserAsync(Guid userId, CancellationToken cancellationToken) =>
        await _context.RefreshTokens.Where(token => token.UserId == userId).ToListAsync(cancellationToken);
}

public sealed class EfUnitOfWork : IUnitOfWork
{
    private readonly SendifyDbContext _context;

    public EfUnitOfWork(SendifyDbContext context) => _context = context;

    public async Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        try
        {
            await _context.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException exception) when (IsDuplicatePhone(exception))
        {
            // The failed insert stays Added. Detach it so this request can save a different row.
            foreach (var entry in _context.ChangeTracker.Entries().ToList())
            {
                if (entry.State == EntityState.Added)
                {
                    entry.State = EntityState.Detached;
                }
            }

            throw new DuplicatePhoneException();
        }
        catch (DbUpdateException exception) when (IsDuplicateTelegramUser(exception))
        {
            throw new DuplicateTelegramUserException();
        }
    }

    private static bool IsDuplicatePhone(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgres
        && postgres.SqlState == PostgresErrorCodes.UniqueViolation
        && postgres.ConstraintName == "ux_users_phone_lookup_hmac";

    private static bool IsDuplicateTelegramUser(DbUpdateException exception) =>
        exception.InnerException is PostgresException postgres
        && postgres.SqlState == PostgresErrorCodes.UniqueViolation
        && postgres.ConstraintName == "ux_users_telegram_user_id";
}
