using Sendify.Domain.Common;
using Sendify.Domain.Enums;

namespace Sendify.Domain.Entities;

public sealed class ContactEvent
{
    private ContactEvent()
    {
    }

    private ContactEvent(
        Guid id,
        Guid senderId,
        Guid travelerId,
        Guid tripId,
        Guid sendRequestId,
        ContactChannel channel,
        DateTimeOffset occurredAt)
    {
        Id = id;
        SenderId = senderId;
        TravelerId = travelerId;
        TripId = tripId;
        SendRequestId = sendRequestId;
        Channel = channel;
        OccurredAt = occurredAt;
    }

    public Guid Id { get; private set; }

    public Guid SenderId { get; private set; }

    public Guid TravelerId { get; private set; }

    public Guid TripId { get; private set; }

    public Guid SendRequestId { get; private set; }

    public ContactChannel Channel { get; private set; }

    public DateTimeOffset OccurredAt { get; private set; }

    public static Result<ContactEvent> Record(
        Guid senderId,
        Guid travelerId,
        Guid tripId,
        Guid sendRequestId,
        ContactChannel channel,
        DateTimeOffset occurredAt)
    {
        var errors = new List<string>();
        if (senderId == Guid.Empty)
        {
            errors.Add(ErrorCodes.ContactSenderRequired);
        }

        if (travelerId == Guid.Empty)
        {
            errors.Add(ErrorCodes.ContactTravelerRequired);
        }

        if (tripId == Guid.Empty)
        {
            errors.Add(ErrorCodes.ContactTripRequired);
        }

        if (sendRequestId == Guid.Empty)
        {
            errors.Add(ErrorCodes.ContactSendRequestRequired);
        }

        if (errors.Count > 0)
        {
            return Result<ContactEvent>.Fail([.. errors]);
        }

        return Result<ContactEvent>.Ok(new ContactEvent(
            Guid.CreateVersion7(),
            senderId,
            travelerId,
            tripId,
            sendRequestId,
            channel,
            occurredAt));
    }
}
