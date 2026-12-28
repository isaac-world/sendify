using Sendify.Domain.Common;
using Sendify.Domain.Enums;

namespace Sendify.Domain.Exceptions;

public sealed class InvalidTripStatusTransitionException : Exception
{
    public InvalidTripStatusTransitionException(TripState from, TripState to)
        : base(ErrorCodes.TripInvalidStatusTransition)
    {
        From = from;
        To = to;
    }

    public TripState From { get; }

    public TripState To { get; }
}

public sealed class TripNotOwnerException : Exception
{
    public TripNotOwnerException()
        : base(ErrorCodes.TripNotOwner)
    {
    }
}

public sealed class InvalidSendRequestStatusTransitionException : Exception
{
    public InvalidSendRequestStatusTransitionException(SendRequestState from, SendRequestState to)
        : base(ErrorCodes.SendRequestInvalidStatusTransition)
    {
        From = from;
        To = to;
    }

    public SendRequestState From { get; }

    public SendRequestState To { get; }
}

public sealed class DuplicatePhoneException : Exception
{
    public DuplicatePhoneException()
        : base(ErrorCodes.UserPhoneAlreadyRegistered)
    {
    }
}

public sealed class DuplicateTelegramUserException : Exception
{
    public DuplicateTelegramUserException()
        : base(ErrorCodes.TelegramAlreadyLinked)
    {
    }
}
