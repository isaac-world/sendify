namespace Sendify.Domain.Common;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
