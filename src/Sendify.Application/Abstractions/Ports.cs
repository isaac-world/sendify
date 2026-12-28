using Sendify.Domain.Entities;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Abstractions;

public interface IUserRepository
{
    Task<User?> FindByPhoneAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken);

    Task<User?> FindByTelegramUserIdAsync(long telegramUserId, CancellationToken cancellationToken);

    Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Stages a user. Throws <see cref="Sendify.Domain.Exceptions.DuplicatePhoneException"/> when the phone is already stored.
    /// </summary>
    Task AddAsync(User user, CancellationToken cancellationToken);
}

public interface IOtpChallengeRepository
{
    Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken);

    Task<OtpChallenge?> FindLatestAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken);

    Task<int> CountCreatedSinceAsync(PhoneNumber phoneNumber, DateTimeOffset since, CancellationToken cancellationToken);
}

public interface ITripRepository
{
    Task AddAsync(Trip trip, CancellationToken cancellationToken);

    Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    /// <summary>
    /// Active trips whose stored expiry is still after <paramref name="utcNow"/>.
    /// </summary>
    Task<IReadOnlyList<Trip>> ListMatchCandidatesAsync(DateTimeOffset utcNow, CancellationToken cancellationToken);

    /// <summary>
    /// Every trip owned by <paramref name="travelerId"/>, including occupied, cancelled, and expired trips.
    /// Ordered by travel date descending, then id ascending.
    /// </summary>
    Task<IReadOnlyList<Trip>> ListByTravelerAsync(Guid travelerId, CancellationToken cancellationToken);
}

public interface ISendRequestRepository
{
    Task AddAsync(SendRequest sendRequest, CancellationToken cancellationToken);

    Task<SendRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<IReadOnlyList<SendRequest>> ListMatchCandidatesAsync(CancellationToken cancellationToken);

    /// <summary>
    /// Every send request owned by <paramref name="senderId"/>, including matched and closed requests.
    /// Ordered by deadline descending, then id ascending.
    /// </summary>
    Task<IReadOnlyList<SendRequest>> ListBySenderAsync(Guid senderId, CancellationToken cancellationToken);
}

public interface IContactEventRepository
{
    Task AddAsync(ContactEvent contactEvent, CancellationToken cancellationToken);

    Task<IReadOnlyList<ContactEvent>> ListForTripAsync(Guid tripId, CancellationToken cancellationToken);
}

public interface ICityAliasRepository
{
    Task<IReadOnlyList<CityAlias>> ListAsync(CancellationToken cancellationToken);
}

public interface IRefreshTokenRepository
{
    Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken);

    Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<RefreshToken>> ListForUserAsync(Guid userId, CancellationToken cancellationToken);
}

public interface IUnitOfWork
{
    Task SaveChangesAsync(CancellationToken cancellationToken);
}

public interface IOtpSender
{
    Task SendAsync(PhoneNumber phoneNumber, string code, CancellationToken cancellationToken);
}

public interface IAccessTokenIssuer
{
    string Issue(Guid userId, string phoneLast4, DateTimeOffset issuedAt, DateTimeOffset expiresAt);
}
