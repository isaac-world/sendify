using Sendify.Application.Abstractions;
using Sendify.Application.Contact;
using Sendify.Application.Localization;
using Sendify.Application.Matching;
using Sendify.Application.Registration;
using Sendify.Application.SendRequests;
using Sendify.Application.Telegram;
using Sendify.Application.Trips;
using Sendify.Domain.Cities;
using Sendify.Domain.Common;
using Sendify.Domain.Entities;
using Sendify.Domain.Exceptions;
using Sendify.Domain.Services;
using Sendify.Domain.ValueObjects;

namespace Sendify.Application.Tests.Support;

public sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 11, 11, 9, 0, 0, TimeSpan.Zero);
}

public sealed class RecordingOtpSender : IOtpSender
{
    public List<(string Phone, string Code)> Sent { get; } = [];

    public string? LastCode => Sent.Count == 0 ? null : Sent[^1].Code;

    public Task SendAsync(PhoneNumber phoneNumber, string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        Sent.Add((phoneNumber.Value, code));
        return Task.CompletedTask;
    }
}

public sealed class TestAccessTokenIssuer : IAccessTokenIssuer
{
    public string Issue(Guid userId, string phoneLast4, DateTimeOffset issuedAt, DateTimeOffset expiresAt) =>
        $"access.{userId:N}.{phoneLast4}.{expiresAt.ToUnixTimeSeconds()}";
}

public sealed class InMemoryDatabase : IUnitOfWork
{
    public List<User> Users { get; } = [];

    public List<Trip> Trips { get; } = [];

    public List<SendRequest> SendRequests { get; } = [];

    public List<ContactEvent> ContactEvents { get; } = [];

    public List<OtpChallenge> OtpChallenges { get; } = [];

    public List<RefreshToken> RefreshTokens { get; } = [];

    public List<CityAlias> CityAliases { get; } = [.. CityAliasSeed.All];

    public Task SaveChangesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.CompletedTask;
    }
}

public sealed class InMemoryUserRepository(InMemoryDatabase database) : IUserRepository
{
    public Task<User?> FindByPhoneAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.Users.SingleOrDefault(user => user.PhoneNumber == phoneNumber));
    }

    public Task<User?> FindByTelegramUserIdAsync(long telegramUserId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.Users.SingleOrDefault(user => user.TelegramUserId == telegramUserId));
    }

    public Task<User?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.Users.SingleOrDefault(user => user.Id == id));
    }

    public Task AddAsync(User user, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (database.Users.Any(existing => existing.PhoneNumber == user.PhoneNumber))
        {
            throw new DuplicatePhoneException();
        }

        database.Users.Add(user);
        return Task.CompletedTask;
    }
}

public sealed class InMemoryOtpChallengeRepository(InMemoryDatabase database) : IOtpChallengeRepository
{
    public Task AddAsync(OtpChallenge challenge, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        database.OtpChallenges.Add(challenge);
        return Task.CompletedTask;
    }

    public Task<OtpChallenge?> FindLatestAsync(PhoneNumber phoneNumber, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        // Equal CreatedAt values are common while the fake clock is still. A version-7 id
        // is not ordered inside one millisecond, so the later list entry is the latest.
        OtpChallenge? latest = null;
        foreach (var challenge in database.OtpChallenges)
        {
            if (challenge.PhoneNumber != phoneNumber)
            {
                continue;
            }

            if (latest is null || challenge.CreatedAt >= latest.CreatedAt)
            {
                latest = challenge;
            }
        }

        return Task.FromResult(latest);
    }

    public Task<int> CountCreatedSinceAsync(PhoneNumber phoneNumber, DateTimeOffset since, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var count = database.OtpChallenges.Count(challenge => challenge.PhoneNumber == phoneNumber && challenge.CreatedAt > since);
        return Task.FromResult(count);
    }
}

public sealed class InMemoryTripRepository(InMemoryDatabase database) : ITripRepository
{
    public Task AddAsync(Trip trip, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        database.Trips.Add(trip);
        return Task.CompletedTask;
    }

    public Task<Trip?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.Trips.SingleOrDefault(trip => trip.Id == id));
    }

    public Task<IReadOnlyList<Trip>> ListMatchCandidatesAsync(DateTimeOffset utcNow, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<Trip> trips = database.Trips
            .Where(trip => trip.Status.IsActive && trip.ExpiresAtUtc > utcNow)
            .ToArray();
        return Task.FromResult(trips);
    }

    public Task<IReadOnlyList<Trip>> ListByTravelerAsync(Guid travelerId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<Trip> trips = database.Trips
            .Where(trip => trip.TravelerId == travelerId)
            .OrderByDescending(trip => trip.TravelDate)
            .ThenBy(trip => trip.Id)
            .ToArray();
        return Task.FromResult(trips);
    }
}

public sealed class InMemorySendRequestRepository(InMemoryDatabase database) : ISendRequestRepository
{
    public Task AddAsync(SendRequest sendRequest, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        database.SendRequests.Add(sendRequest);
        return Task.CompletedTask;
    }

    public Task<SendRequest?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.SendRequests.SingleOrDefault(request => request.Id == id));
    }

    public Task<IReadOnlyList<SendRequest>> ListMatchCandidatesAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<SendRequest> requests = database.SendRequests.Where(request => request.Status.IsOpen).ToArray();
        return Task.FromResult(requests);
    }

    public Task<IReadOnlyList<SendRequest>> ListBySenderAsync(Guid senderId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<SendRequest> requests = database.SendRequests
            .Where(request => request.SenderId == senderId)
            .OrderByDescending(request => request.Deadline)
            .ThenBy(request => request.Id)
            .ToArray();
        return Task.FromResult(requests);
    }
}

public sealed class InMemoryContactEventRepository(InMemoryDatabase database) : IContactEventRepository
{
    public Task AddAsync(ContactEvent contactEvent, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        database.ContactEvents.Add(contactEvent);
        return Task.CompletedTask;
    }

    public Task<IReadOnlyList<ContactEvent>> ListForTripAsync(Guid tripId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<ContactEvent> matches = database.ContactEvents.Where(contactEvent => contactEvent.TripId == tripId).ToList();
        return Task.FromResult(matches);
    }
}

public sealed class InMemoryCityAliasRepository(InMemoryDatabase database) : ICityAliasRepository
{
    public Task<IReadOnlyList<CityAlias>> ListAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult<IReadOnlyList<CityAlias>>(database.CityAliases);
    }
}

public sealed class InMemoryRefreshTokenRepository(InMemoryDatabase database) : IRefreshTokenRepository
{
    public Task AddAsync(RefreshToken refreshToken, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        database.RefreshTokens.Add(refreshToken);
        return Task.CompletedTask;
    }

    public Task<RefreshToken?> FindByHashAsync(string tokenHash, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        return Task.FromResult(database.RefreshTokens.SingleOrDefault(token => token.TokenHash == tokenHash));
    }

    public Task<IReadOnlyList<RefreshToken>> ListForUserAsync(Guid userId, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        IReadOnlyList<RefreshToken> tokens = database.RefreshTokens.Where(token => token.UserId == userId).ToArray();
        return Task.FromResult(tokens);
    }
}

public sealed class AppHarness
{
    public AppHarness()
    {
        Database = new InMemoryDatabase();
        Clock = new FakeClock();
        OtpSender = new RecordingOtpSender();
        Users = new InMemoryUserRepository(Database);
        Challenges = new InMemoryOtpChallengeRepository(Database);
        Trips = new InMemoryTripRepository(Database);
        SendRequests = new InMemorySendRequestRepository(Database);
        ContactEvents = new InMemoryContactEventRepository(Database);
        Aliases = new InMemoryCityAliasRepository(Database);
        RefreshTokens = new InMemoryRefreshTokenRepository(Database);
        var text = new ErrorText();
        var issuer = new OtpIssuer();
        var matching = new MatchingService();
        RequestOtp = new RequestRegistrationOtpHandler(Challenges, OtpSender, Database, Clock, text, issuer);
        var telegram = new TelegramInitDataVerifier(
            Clock,
            new TelegramAuthSettings(TelegramInitDataFactory.BotToken, TelegramAuthSettings.DefaultInitDataMaxAge),
            text);
        Telegram = telegram;
        VerifyOtp = new VerifyRegistrationOtpHandler(Users, Challenges, RefreshTokens, new TestAccessTokenIssuer(), Database, Clock, text, telegram);
        TelegramSession = new TelegramSessionHandler(telegram, Users, new SessionIssuer(RefreshTokens, new TestAccessTokenIssuer(), Database, Clock));
        PostTrip = new PostTripHandler(Users, Trips, Database, Clock, text);
        ChangeTripStatus = new ChangeTripStatusHandler(Trips, Database, text);
        PostSendRequest = new PostSendRequestHandler(Users, SendRequests, Database, Clock, text);
        EvaluateMatch = new EvaluateMatchHandler(Aliases, matching);
        InitiateContact = new InitiateContactHandler(Users, Trips, SendRequests, ContactEvents, Aliases, Database, Clock, text, matching);
    }

    public InMemoryDatabase Database { get; }

    public FakeClock Clock { get; }

    public RecordingOtpSender OtpSender { get; }

    public InMemoryUserRepository Users { get; }

    public InMemoryOtpChallengeRepository Challenges { get; }

    public InMemoryTripRepository Trips { get; }

    public InMemorySendRequestRepository SendRequests { get; }

    public InMemoryContactEventRepository ContactEvents { get; }

    public InMemoryCityAliasRepository Aliases { get; }

    public InMemoryRefreshTokenRepository RefreshTokens { get; }

    public RequestRegistrationOtpHandler RequestOtp { get; }

    public VerifyRegistrationOtpHandler VerifyOtp { get; }

    public ITelegramInitDataVerifier Telegram { get; }

    public TelegramSessionHandler TelegramSession { get; }

    public PostTripHandler PostTrip { get; }

    public ChangeTripStatusHandler ChangeTripStatus { get; }

    public PostSendRequestHandler PostSendRequest { get; }

    public EvaluateMatchHandler EvaluateMatch { get; }

    public InitiateContactHandler InitiateContact { get; }

    public string? Phone { get; set; }

    public User? Traveler { get; set; }

    public User? Sender { get; set; }

    public Trip? Trip { get; set; }

    public SendRequest? SendRequest { get; set; }

    public string? ResolvedLeft { get; set; }

    public string? ResolvedRight { get; set; }

    public AppResultHolder Results { get; } = new();

    public async Task<User> AddUserAsync(string phone)
    {
        var parsed = PhoneNumber.Parse(phone);
        parsed.IsSuccess.Should().BeTrue();
        var user = User.Register(parsed.Value, Clock.UtcNow);
        user.IsSuccess.Should().BeTrue();
        await Users.AddAsync(user.Value, CancellationToken.None);
        return user.Value;
    }
}

public sealed class AppResultHolder
{
    public Common.AppResult<OtpRequestReceipt>? Otp { get; set; }

    public Common.AppResult<RegistrationSession>? Registration { get; set; }

    public Common.AppResult<TelegramSessionResult>? Telegram { get; set; }

    public Common.AppResult<Trip>? Trip { get; set; }

    public Common.AppResult<SendRequest>? SendRequest { get; set; }

    public Common.AppResult<MatchDecision>? Match { get; set; }

    public Common.AppResult<ContactSession>? Contact { get; set; }
}
