using Sendify.Domain.Common;
using Sendify.Domain.Enums;
using Sendify.Domain.Exceptions;

namespace Sendify.Domain.ValueObjects;

public sealed record TripStatus
{
    private TripStatus(TripState value) => Value = value;

    public TripState Value { get; }

    public bool IsActive => Value == TripState.Active;

    public static TripStatus Active { get; } = new(TripState.Active);

    public static TripStatus Occupied { get; } = new(TripState.Occupied);

    public static TripStatus Cancelled { get; } = new(TripState.Cancelled);

    public static bool CanTransition(TripState from, TripState to) => (from, to) switch
    {
        (TripState.Active, TripState.Occupied) => true,
        (TripState.Active, TripState.Cancelled) => true,
        (TripState.Occupied, TripState.Active) => true,
        (TripState.Occupied, TripState.Cancelled) => true,
        _ => false,
    };

    public TripStatus TransitionTo(TripState next)
    {
        if (!CanTransition(Value, next))
        {
            throw new InvalidTripStatusTransitionException(Value, next);
        }

        return FromState(next);
    }

    public static TripStatus FromPersisted(string value)
    {
        if (!Enum.TryParse<TripState>(value, ignoreCase: false, out var state) || !Enum.IsDefined(state))
        {
            throw new InvalidOperationException(ErrorCodes.TripInvalidStatusTransition);
        }

        return FromState(state);
    }

    private static TripStatus FromState(TripState state) => state switch
    {
        TripState.Active => Active,
        TripState.Occupied => Occupied,
        TripState.Cancelled => Cancelled,
        _ => throw new InvalidOperationException(ErrorCodes.TripInvalidStatusTransition),
    };
}
