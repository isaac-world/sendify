using Sendify.Domain.Common;

namespace Sendify.Domain.Services;

/// <summary>
/// A trip expires 24 hours after the travel date ends in Asia/Baku (UTC+4, no DST).
/// A travel date of 15 June expires at 17 June 00:00 Asia/Baku, which is 16 June 20:00 UTC.
/// </summary>
public static class TripExpiry
{
    public static DateTimeOffset Compute(DateOnly travelDate)
    {
        var startOfDayAfterTravel = new DateTimeOffset(
            travelDate.AddDays(1).ToDateTime(TimeOnly.MinValue),
            BakuTime.Offset);
        return startOfDayAfterTravel.AddHours(24).ToUniversalTime();
    }
}
