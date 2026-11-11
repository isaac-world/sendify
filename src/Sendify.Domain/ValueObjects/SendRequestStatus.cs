using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;

namespace Sendify.Domain.ValueObjects;

public sealed record SendRequestStatus
{
    private SendRequestStatus(SendRequestState value) => Value = value;

    public SendRequestState Value { get; }

    public bool IsOpen => Value == SendRequestState.Open;

    public static SendRequestStatus Open { get; } = new(SendRequestState.Open);

    public static SendRequestStatus Matched { get; } = new(SendRequestState.Matched);

    public static SendRequestStatus Closed { get; } = new(SendRequestState.Closed);

    public SendRequestStatus MarkMatched()
    {
        if (Value != SendRequestState.Open)
        {
            throw new InvalidSendRequestStatusTransitionException(Value, SendRequestState.Matched);
        }

        return Matched;
    }

    public SendRequestStatus Close()
    {
        if (Value is not (SendRequestState.Open or SendRequestState.Matched))
        {
            throw new InvalidSendRequestStatusTransitionException(Value, SendRequestState.Closed);
        }

        return Closed;
    }

    public static SendRequestStatus FromPersisted(string value)
    {
        if (!Enum.TryParse<SendRequestState>(value, ignoreCase: false, out var state) || !Enum.IsDefined(state))
        {
            throw new InvalidOperationException(ErrorCodes.SendRequestInvalidStatusTransition);
        }

        return state switch
        {
            SendRequestState.Open => Open,
            SendRequestState.Matched => Matched,
            SendRequestState.Closed => Closed,
            _ => throw new InvalidOperationException(ErrorCodes.SendRequestInvalidStatusTransition),
        };
    }
}
