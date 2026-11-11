namespace Sendify.Domain.Common;

public static class BakuTime
{
    public static readonly TimeSpan Offset = TimeSpan.FromHours(4);

    public static DateOnly Today(DateTimeOffset utcNow) =>
        DateOnly.FromDateTime(utcNow.ToOffset(Offset).DateTime);
}
