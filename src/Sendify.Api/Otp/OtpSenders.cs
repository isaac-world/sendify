using Microsoft.Extensions.Logging;

using Sendify.Application.Abstractions;
using Sendify.Domain.Common;
using Sendify.Domain.ValueObjects;

namespace Sendify.Api.Otp;

/// <summary>
/// Thrown when no SMS provider is registered. The message is an error code and never includes the OTP or the phone number.
/// </summary>
public sealed class OtpDeliveryUnavailableException : Exception
{
    public OtpDeliveryUnavailableException()
        : base(ErrorCodes.OtpDeliveryUnavailable)
    {
    }
}

/// <summary>
/// Writes the OTP to the log only when the host environment is Development.
/// A real SMS provider replaces this registration. See docs/architecture/adr-0001-otp-delivery.md.
/// </summary>
public sealed partial class DevelopmentOtpSender : IOtpSender
{
    private readonly IHostEnvironment _environment;
    private readonly ILogger _logger;

    public DevelopmentOtpSender(IHostEnvironment environment, ILogger<DevelopmentOtpSender> logger)
    {
        _environment = environment;
        _logger = logger;
    }

    public Task SendAsync(PhoneNumber phoneNumber, string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(phoneNumber);
        ArgumentException.ThrowIfNullOrEmpty(code);
        if (!_environment.IsDevelopment())
        {
            throw new OtpDeliveryUnavailableException();
        }

        WroteDevelopmentCode(_logger, phoneNumber.Last4, code);
        return Task.CompletedTask;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Development OTP for phone ending {Last4} is {Code}")]
    private static partial void WroteDevelopmentCode(ILogger logger, string last4, string code);
}

/// <summary>
/// Fails closed outside Development until a real <see cref="IOtpSender"/> is registered.
/// </summary>
public sealed class UnconfiguredOtpSender : IOtpSender
{
    public Task SendAsync(PhoneNumber phoneNumber, string code, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        ArgumentNullException.ThrowIfNull(phoneNumber);
        ArgumentException.ThrowIfNullOrEmpty(code);
        throw new OtpDeliveryUnavailableException();
    }
}
