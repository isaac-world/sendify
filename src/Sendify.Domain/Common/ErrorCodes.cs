namespace Sendify.Domain.Common;

public static class ErrorCodes
{
    public const string PhoneInvalid = "phone.invalid";
    public const string PhoneRequired = "phone.required";
    public const string UserDisplayNameInvalid = "user.display_name_invalid";
    public const string UserPhoneAlreadyRegistered = "user.phone_already_registered";
    public const string UserRequired = "user.required";
    public const string OtpExpired = "otp.expired";
    public const string OtpIncorrect = "otp.incorrect";
    public const string OtpLocked = "otp.locked";
    public const string OtpNotFound = "otp.not_found";
    public const string OtpRateLimited = "otp.rate_limited";
    public const string OtpAlreadyUsed = "otp.already_used";
    public const string OtpCodeInvalid = "otp.code_invalid";
    public const string TripFromCityRequired = "trip.from_city_required";
    public const string TripToCityRequired = "trip.to_city_required";
    public const string TripFromCountryRequired = "trip.from_country_required";
    public const string TripToCountryRequired = "trip.to_country_required";
    public const string TripCountryInvalid = "trip.country_invalid";
    public const string TripTravelDateRequired = "trip.travel_date_required";
    public const string TripTravelDateInPast = "trip.travel_date_in_past";
    public const string TripParcelTypesRequired = "trip.parcel_types_required";
    public const string TripParcelTypeInvalid = "trip.parcel_type_invalid";
    public const string TripWeightRequired = "trip.weight_required";
    public const string TripWeightInvalid = "trip.weight_invalid";
    public const string TripPriceRequired = "trip.price_required";
    public const string TripPriceInvalid = "trip.price_invalid";
    public const string TripCurrencyUnsupported = "trip.currency_unsupported";
    public const string TripContactChannelsRequired = "trip.contact_channels_required";
    public const string TripContactChannelInvalid = "trip.contact_channel_invalid";
    public const string TripEmailRequired = "trip.email_required";
    public const string TripNotesTooLong = "trip.notes_too_long";
    public const string TripTravelerRequired = "trip.traveler_required";
    public const string TripTravelerNotFound = "trip.traveler_not_found";
    public const string TripNotFound = "trip.not_found";
    public const string TripNotOwner = "trip.not_owner";
    public const string TripInvalidStatusTransition = "trip.invalid_status_transition";
    public const string TripStatusChangeInvalid = "trip.status_change_invalid";
    public const string SendRequestFromCityRequired = "send_request.from_city_required";
    public const string SendRequestToCityRequired = "send_request.to_city_required";
    public const string SendRequestFromCountryRequired = "send_request.from_country_required";
    public const string SendRequestToCountryRequired = "send_request.to_country_required";
    public const string SendRequestCountryInvalid = "send_request.country_invalid";
    public const string SendRequestDeadlineRequired = "send_request.deadline_required";
    public const string SendRequestDeadlineInPast = "send_request.deadline_in_past";
    public const string SendRequestParcelTypeRequired = "send_request.parcel_type_required";
    public const string SendRequestParcelTypeInvalid = "send_request.parcel_type_invalid";
    public const string SendRequestWeightRequired = "send_request.weight_required";
    public const string SendRequestWeightInvalid = "send_request.weight_invalid";
    public const string SendRequestDimensionsInvalid = "send_request.dimensions_invalid";
    public const string SendRequestNotesTooLong = "send_request.notes_too_long";
    public const string SendRequestSenderRequired = "send_request.sender_required";
    public const string SendRequestSenderNotFound = "send_request.sender_not_found";
    public const string SendRequestNotFound = "send_request.not_found";
    public const string SendRequestInvalidStatusTransition = "send_request.invalid_status_transition";
    public const string SendRequestNotOpen = "send_request.not_open";
    public const string ContactChannelInvalid = "contact.channel_invalid";
    public const string ContactChannelNotOffered = "contact.channel_not_offered";
    public const string ContactForbidden = "contact.forbidden";
    public const string ContactTripUnavailable = "contact.trip_unavailable";
    public const string ContactEmailMissing = "contact.email_missing";
    public const string ContactSenderRequired = "contact.sender_required";
    public const string ContactTravelerRequired = "contact.traveler_required";
    public const string ContactTripRequired = "contact.trip_required";
    public const string ContactSendRequestRequired = "contact.send_request_required";
    public const string CityRequired = "city.required";
    public const string CityTooLong = "city.too_long";
    public const string CityAliasIdentical = "city.alias_identical";
    public const string CityAliasConflict = "city.alias_conflict";
    public const string EmailInvalid = "email.invalid";
    public const string RefreshTokenRequired = "refresh_token.required";
    public const string RefreshTokenAlreadyRevoked = "refresh_token.already_revoked";
    public const string RefreshTokenInvalid = "refresh_token.invalid";
    public const string RefreshTokenExpired = "refresh_token.expired";
    public const string RefreshTokenReused = "refresh_token.reused";
    public const string SendRequestNotOwner = "send_request.not_owner";
    public const string OtpDeliveryUnavailable = "otp.delivery_unavailable";
    public const string AuthRequired = "auth.required";
    public const string RequestInvalid = "request.invalid";
    public const string Unexpected = "unexpected.error";
    public const string ApiNotConfigured = "api.not_configured";
    public const string TelegramInitDataRequired = "telegram.init_data_required";
    public const string TelegramInitDataMalformed = "telegram.init_data_malformed";
    public const string TelegramInitDataInvalid = "telegram.init_data_invalid";
    public const string TelegramInitDataExpired = "telegram.init_data_expired";
    public const string TelegramNotConfigured = "telegram.not_configured";
    public const string TelegramAlreadyLinked = "telegram.already_linked";
    public const string TelegramUserAlreadyLinked = "telegram.user_already_linked";
    public const string TelegramUserIdInvalid = "telegram.user_id_invalid";

    public static IReadOnlyList<string> Localized { get; } =
    [
        PhoneInvalid,
        PhoneRequired,
        UserDisplayNameInvalid,
        UserPhoneAlreadyRegistered,
        UserRequired,
        OtpExpired,
        OtpIncorrect,
        OtpLocked,
        OtpNotFound,
        OtpRateLimited,
        OtpAlreadyUsed,
        OtpCodeInvalid,
        TripFromCityRequired,
        TripToCityRequired,
        TripFromCountryRequired,
        TripToCountryRequired,
        TripCountryInvalid,
        TripTravelDateRequired,
        TripTravelDateInPast,
        TripParcelTypesRequired,
        TripParcelTypeInvalid,
        TripWeightRequired,
        TripWeightInvalid,
        TripPriceRequired,
        TripPriceInvalid,
        TripCurrencyUnsupported,
        TripContactChannelsRequired,
        TripContactChannelInvalid,
        TripEmailRequired,
        TripNotesTooLong,
        TripTravelerRequired,
        TripTravelerNotFound,
        TripNotFound,
        TripNotOwner,
        TripInvalidStatusTransition,
        TripStatusChangeInvalid,
        SendRequestFromCityRequired,
        SendRequestToCityRequired,
        SendRequestFromCountryRequired,
        SendRequestToCountryRequired,
        SendRequestCountryInvalid,
        SendRequestDeadlineRequired,
        SendRequestDeadlineInPast,
        SendRequestParcelTypeRequired,
        SendRequestParcelTypeInvalid,
        SendRequestWeightRequired,
        SendRequestWeightInvalid,
        SendRequestDimensionsInvalid,
        SendRequestNotesTooLong,
        SendRequestSenderRequired,
        SendRequestSenderNotFound,
        SendRequestNotFound,
        SendRequestInvalidStatusTransition,
        SendRequestNotOpen,
        ContactChannelInvalid,
        ContactChannelNotOffered,
        ContactForbidden,
        ContactTripUnavailable,
        ContactEmailMissing,
        ContactSenderRequired,
        ContactTravelerRequired,
        ContactTripRequired,
        ContactSendRequestRequired,
        CityRequired,
        CityTooLong,
        CityAliasIdentical,
        CityAliasConflict,
        EmailInvalid,
        RefreshTokenRequired,
        RefreshTokenAlreadyRevoked,
        RefreshTokenInvalid,
        RefreshTokenExpired,
        RefreshTokenReused,
        SendRequestNotOwner,
        OtpDeliveryUnavailable,
        AuthRequired,
        RequestInvalid,
        Unexpected,
        ApiNotConfigured,
        TelegramInitDataRequired,
        TelegramInitDataMalformed,
        TelegramInitDataInvalid,
        TelegramInitDataExpired,
        TelegramNotConfigured,
        TelegramAlreadyLinked,
        TelegramUserAlreadyLinked,
        TelegramUserIdInvalid,
    ];
}
