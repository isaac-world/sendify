using FluentValidation;
using FluentValidation.Results;

using Sendify.Application.Localization;
using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.ValueObjects;
using Sendify.Shared;

namespace Sendify.Api.Validation;

internal static class RuleFailures
{
    public static ValidationFailure For(string property, string code, IErrorText text) =>
        new(property, text.For(code)) { ErrorCode = code };

    public static void Phone<T>(IRuleBuilder<T, string?> rule, IErrorText text, string property)
    {
        rule.Custom((phone, context) =>
        {
            var parsed = PhoneNumber.Parse(phone);
            if (parsed.IsSuccess)
            {
                return;
            }

            foreach (var error in parsed.Errors)
            {
                context.AddFailure(For(property, error.Code, text));
            }
        });
    }
}

internal sealed class SendOtpRequestValidator : AbstractValidator<SendOtpRequest>
{
    public SendOtpRequestValidator(IErrorText text)
    {
        RuleFailures.Phone(RuleFor(request => request.PhoneNumber), text, nameof(SendOtpRequest.PhoneNumber));
    }
}

internal sealed class VerifyOtpRequestValidator : AbstractValidator<VerifyOtpRequest>
{
    public VerifyOtpRequestValidator(IErrorText text)
    {
        RuleFailures.Phone(RuleFor(request => request.PhoneNumber), text, nameof(VerifyOtpRequest.PhoneNumber));
        RuleFor(request => request.Code)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.OtpCodeInvalid)
            .WithMessage(_ => text.For(ErrorCodes.OtpCodeInvalid))
            .Matches("^[0-9]{6}$")
            .WithErrorCode(ErrorCodes.OtpCodeInvalid)
            .WithMessage(_ => text.For(ErrorCodes.OtpCodeInvalid));
        RuleFor(request => request.InitData)
            .MaximumLength(4096)
            .WithErrorCode(ErrorCodes.TelegramInitDataMalformed)
            .WithMessage(_ => text.For(ErrorCodes.TelegramInitDataMalformed));
    }
}

internal sealed class TelegramAuthRequestValidator : AbstractValidator<TelegramAuthRequest>
{
    public TelegramAuthRequestValidator(IErrorText text)
    {
        RuleFor(request => request.InitData)
            .Cascade(CascadeMode.Stop)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.TelegramInitDataRequired)
            .WithMessage(_ => text.For(ErrorCodes.TelegramInitDataRequired))
            .MaximumLength(4096)
            .WithErrorCode(ErrorCodes.TelegramInitDataMalformed)
            .WithMessage(_ => text.For(ErrorCodes.TelegramInitDataMalformed));
    }
}

internal sealed class RefreshSessionRequestValidator : AbstractValidator<RefreshSessionRequest>
{
    public RefreshSessionRequestValidator(IErrorText text)
    {
        RuleFor(request => request.RefreshToken)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.RefreshTokenRequired)
            .WithMessage(_ => text.For(ErrorCodes.RefreshTokenRequired));
    }
}

internal sealed class PostTripBodyValidator : AbstractValidator<PostTripBody>
{
    public PostTripBodyValidator(IErrorText text)
    {
        RuleFor(request => request.FromCity).Custom((value, context) =>
            City(context, value, nameof(PostTripBody.FromCity), ErrorCodes.TripFromCityRequired, text));
        RuleFor(request => request.ToCity).Custom((value, context) =>
            City(context, value, nameof(PostTripBody.ToCity), ErrorCodes.TripToCityRequired, text));
        RuleFor(request => request.FromCountry).Custom((value, context) =>
            Country(context, value, nameof(PostTripBody.FromCountry), ErrorCodes.TripFromCountryRequired, ErrorCodes.TripCountryInvalid, text));
        RuleFor(request => request.ToCountry).Custom((value, context) =>
            Country(context, value, nameof(PostTripBody.ToCountry), ErrorCodes.TripToCountryRequired, ErrorCodes.TripCountryInvalid, text));
        RuleFor(request => request.TravelDate)
            .NotNull()
            .WithErrorCode(ErrorCodes.TripTravelDateRequired)
            .WithMessage(_ => text.For(ErrorCodes.TripTravelDateRequired));
        RuleFor(request => request.AcceptedParcelTypes).Custom((values, context) =>
            Many<ParcelType>(context, values, nameof(PostTripBody.AcceptedParcelTypes), ErrorCodes.TripParcelTypesRequired, ErrorCodes.TripParcelTypeInvalid, text));
        RuleFor(request => request.MaxWeightKg)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode(ErrorCodes.TripWeightRequired)
            .WithMessage(_ => text.For(ErrorCodes.TripWeightRequired))
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.TripWeightInvalid)
            .WithMessage(_ => text.For(ErrorCodes.TripWeightInvalid));
        When(request => !request.PriceNegotiable, () =>
        {
            RuleFor(request => request.PriceAmount)
                .NotNull()
                .WithErrorCode(ErrorCodes.TripPriceRequired)
                .WithMessage(_ => text.For(ErrorCodes.TripPriceRequired));
        });
        RuleFor(request => request.ContactChannels).Custom((values, context) =>
            Many<ContactChannel>(context, values, nameof(PostTripBody.ContactChannels), ErrorCodes.TripContactChannelsRequired, ErrorCodes.TripContactChannelInvalid, text));
        RuleFor(request => request).Custom((request, context) =>
        {
            var offersEmail = request.ContactChannels?.Any(channel =>
                string.Equals(channel?.Trim(), nameof(ContactChannel.Email), StringComparison.OrdinalIgnoreCase)) == true;
            if (offersEmail && string.IsNullOrWhiteSpace(request.Email))
            {
                context.AddFailure(RuleFailures.For(nameof(PostTripBody.Email), ErrorCodes.TripEmailRequired, text));
            }
        });
    }

    private static void City<T>(ValidationContext<T> context, string? value, string property, string requiredCode, IErrorText text)
    {
        var parsed = CityName.Create(value);
        if (parsed.IsSuccess)
        {
            return;
        }

        foreach (var error in parsed.Errors)
        {
            var code = error.Code == ErrorCodes.CityRequired ? requiredCode : error.Code;
            context.AddFailure(RuleFailures.For(property, code, text));
        }
    }

    private static void Country<T>(
        ValidationContext<T> context,
        string? value,
        string property,
        string requiredCode,
        string invalidCode,
        IErrorText text)
    {
        var parsed = CountryCode.Create(value, requiredCode, invalidCode);
        if (parsed.IsFailure)
        {
            foreach (var error in parsed.Errors)
            {
                context.AddFailure(RuleFailures.For(property, error.Code, text));
            }
        }
    }

    private static void Many<TEnum>(
        ValidationContext<PostTripBody> context,
        IReadOnlyList<string>? values,
        string property,
        string requiredCode,
        string invalidCode,
        IErrorText text)
        where TEnum : struct, Enum
    {
        if (values is null || values.Count == 0)
        {
            context.AddFailure(RuleFailures.For(property, requiredCode, text));
            return;
        }

        if (values.Any(value => !DomainEnum.TryParse<TEnum>(value, out _)))
        {
            context.AddFailure(RuleFailures.For(property, invalidCode, text));
        }
    }
}

internal sealed class ChangeTripStatusRequestValidator : AbstractValidator<ChangeTripStatusRequest>
{
    public ChangeTripStatusRequestValidator(IErrorText text)
    {
        RuleFor(request => request.Status)
            .Must(status => DomainEnum.TryParse<TripState>(status, out _))
            .WithErrorCode(ErrorCodes.TripStatusChangeInvalid)
            .WithMessage(_ => text.For(ErrorCodes.TripStatusChangeInvalid));
    }
}

internal sealed class PostSendRequestBodyValidator : AbstractValidator<PostSendRequestBody>
{
    public PostSendRequestBodyValidator(IErrorText text)
    {
        RuleFor(request => request.FromCity).Custom((value, context) =>
            AddCity(context, value, nameof(PostSendRequestBody.FromCity), ErrorCodes.SendRequestFromCityRequired, text));
        RuleFor(request => request.ToCity).Custom((value, context) =>
            AddCity(context, value, nameof(PostSendRequestBody.ToCity), ErrorCodes.SendRequestToCityRequired, text));
        RuleFor(request => request.FromCountry).Custom((value, context) =>
            AddCountry(context, value, nameof(PostSendRequestBody.FromCountry), ErrorCodes.SendRequestFromCountryRequired, text));
        RuleFor(request => request.ToCountry).Custom((value, context) =>
            AddCountry(context, value, nameof(PostSendRequestBody.ToCountry), ErrorCodes.SendRequestToCountryRequired, text));
        RuleFor(request => request.Deadline)
            .NotNull()
            .WithErrorCode(ErrorCodes.SendRequestDeadlineRequired)
            .WithMessage(_ => text.For(ErrorCodes.SendRequestDeadlineRequired));
        RuleFor(request => request.ParcelType).Custom((value, context) =>
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                context.AddFailure(RuleFailures.For(nameof(PostSendRequestBody.ParcelType), ErrorCodes.SendRequestParcelTypeRequired, text));
            }
            else if (!DomainEnum.TryParse<ParcelType>(value, out _))
            {
                context.AddFailure(RuleFailures.For(nameof(PostSendRequestBody.ParcelType), ErrorCodes.SendRequestParcelTypeInvalid, text));
            }
        });
        RuleFor(request => request.WeightKg)
            .Cascade(CascadeMode.Stop)
            .NotNull()
            .WithErrorCode(ErrorCodes.SendRequestWeightRequired)
            .WithMessage(_ => text.For(ErrorCodes.SendRequestWeightRequired))
            .GreaterThan(0)
            .WithErrorCode(ErrorCodes.SendRequestWeightInvalid)
            .WithMessage(_ => text.For(ErrorCodes.SendRequestWeightInvalid));
    }

    private static void AddCity(
        ValidationContext<PostSendRequestBody> context,
        string? value,
        string property,
        string requiredCode,
        IErrorText text)
    {
        var parsed = CityName.Create(value);
        if (parsed.IsSuccess)
        {
            return;
        }

        foreach (var error in parsed.Errors)
        {
            var code = error.Code == ErrorCodes.CityRequired ? requiredCode : error.Code;
            context.AddFailure(RuleFailures.For(property, code, text));
        }
    }

    private static void AddCountry(
        ValidationContext<PostSendRequestBody> context,
        string? value,
        string property,
        string requiredCode,
        IErrorText text)
    {
        var parsed = CountryCode.Create(value, requiredCode, ErrorCodes.SendRequestCountryInvalid);
        if (parsed.IsFailure)
        {
            foreach (var error in parsed.Errors)
            {
                context.AddFailure(RuleFailures.For(property, error.Code, text));
            }
        }
    }
}

internal sealed class ChangeSendRequestStatusRequestValidator : AbstractValidator<ChangeSendRequestStatusRequest>
{
    public ChangeSendRequestStatusRequestValidator(IErrorText text)
    {
        RuleFor(request => request.Status)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.SendRequestInvalidStatusTransition)
            .WithMessage(_ => text.For(ErrorCodes.SendRequestInvalidStatusTransition));
    }
}

internal sealed class CreateContactEventRequestValidator : AbstractValidator<CreateContactEventRequest>
{
    public CreateContactEventRequestValidator(IErrorText text)
    {
        RuleFor(request => request.TripId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.ContactTripRequired)
            .WithMessage(_ => text.For(ErrorCodes.ContactTripRequired));
        RuleFor(request => request.SendRequestId)
            .NotEmpty()
            .WithErrorCode(ErrorCodes.ContactSendRequestRequired)
            .WithMessage(_ => text.For(ErrorCodes.ContactSendRequestRequired));
        RuleFor(request => request.Channel)
            .Must(channel => DomainEnum.TryParse<ContactChannel>(channel, out _))
            .WithErrorCode(ErrorCodes.ContactChannelInvalid)
            .WithMessage(_ => text.For(ErrorCodes.ContactChannelInvalid));
    }
}
