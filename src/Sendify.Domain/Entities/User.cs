using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;

namespace Sendify.Domain.Entities;

public sealed class User
{
    private User()
    {
        PhoneNumber = null!;
        DisplayName = string.Empty;
        Locale = Locales.English;
        TimeZone = TimeZones.AsiaBaku;
    }

    private User(Guid id, PhoneNumber phoneNumber, string displayName, DateTimeOffset createdAt)
    {
        Id = id;
        PhoneNumber = phoneNumber;
        DisplayName = displayName;
        CreatedAt = createdAt;
        Locale = Locales.English;
        TimeZone = TimeZones.AsiaBaku;
    }

    public Guid Id { get; private set; }

    public PhoneNumber PhoneNumber { get; private set; }

    public string DisplayName { get; private set; }

    public EmailAddress? Email { get; private set; }

    public string Locale { get; private set; }

    public string TimeZone { get; private set; }

    public DateTimeOffset CreatedAt { get; private set; }

    public long? TelegramUserId { get; private set; }

    public string PhoneLast4 => PhoneNumber.Last4;

    public static Result<User> Register(PhoneNumber phoneNumber, DateTimeOffset createdAt, string? displayName = null)
    {
        var name = NormalizeDisplayName(displayName);
        if (name.IsFailure)
        {
            return Result<User>.Fail(name.Errors);
        }

        return Result<User>.Ok(new User(Guid.CreateVersion7(), phoneNumber, name.Value, createdAt));
    }

    public Result<bool> LinkTelegram(long telegramUserId)
    {
        if (telegramUserId <= 0)
        {
            return Result<bool>.Fail(ErrorCodes.TelegramUserIdInvalid);
        }

        if (TelegramUserId is long existing && existing != telegramUserId)
        {
            return Result<bool>.Fail(ErrorCodes.TelegramUserAlreadyLinked);
        }

        TelegramUserId = telegramUserId;
        return Result<bool>.Ok(true);
    }

    public Result<EmailAddress> SetEmail(string email)
    {
        var parsed = EmailAddress.Create(email);
        if (parsed.IsSuccess)
        {
            Email = parsed.Value;
        }

        return parsed;
    }

    public static Result<string> NormalizeDisplayName(string? displayName)
    {
        if (string.IsNullOrWhiteSpace(displayName))
        {
            return Result<string>.Ok(string.Empty);
        }

        var trimmed = displayName.Trim();
        if (trimmed.Length > FieldLimits.DisplayNameMaxLength || trimmed.Any(char.IsControl))
        {
            return Result<string>.Fail(ErrorCodes.UserDisplayNameInvalid);
        }

        return Result<string>.Ok(trimmed);
    }
}
