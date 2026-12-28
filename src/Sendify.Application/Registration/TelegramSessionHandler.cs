using Sendify.Application.Abstractions;
using Sendify.Application.Common;
using Sendify.Application.Telegram;

namespace Sendify.Application.Registration;

public sealed record TelegramSessionCommand(string? InitData);

public sealed record TelegramSessionResult(bool Linked, RegistrationSession? Session);

public sealed class TelegramSessionHandler
{
    private readonly ITelegramInitDataVerifier _verifier;
    private readonly IUserRepository _users;
    private readonly SessionIssuer _sessions;

    public TelegramSessionHandler(
        ITelegramInitDataVerifier verifier,
        IUserRepository users,
        SessionIssuer sessions)
    {
        _verifier = verifier;
        _users = users;
        _sessions = sessions;
    }

    /// <summary>
    /// Verifies Mini App initData and issues a Sendify session when that Telegram user is already linked.
    /// </summary>
    /// <param name="command">The raw initData string from Telegram. A client-supplied user id is ignored.</param>
    /// <param name="cancellationToken">Token that cancels the operation.</param>
    /// <returns>A session when the Telegram user is linked. An unlinked verified user returns Linked false. Missing, malformed, tampered, or expired initData returns an error.</returns>
    public async Task<AppResult<TelegramSessionResult>> Handle(
        TelegramSessionCommand command,
        CancellationToken cancellationToken)
    {
        var verified = _verifier.Verify(command.InitData);
        if (verified.IsFailure)
        {
            return AppResult<TelegramSessionResult>.Fail(verified.Errors);
        }

        var user = await _users.FindByTelegramUserIdAsync(verified.Value.TelegramUserId, cancellationToken);
        if (user is null)
        {
            return AppResult<TelegramSessionResult>.Ok(new TelegramSessionResult(false, null));
        }

        var session = await _sessions.IssueAsync(user, cancellationToken);
        return AppResult<TelegramSessionResult>.Ok(new TelegramSessionResult(true, session));
    }
}
