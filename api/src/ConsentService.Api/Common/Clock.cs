namespace ConsentService.Api.Common;

/// <summary>Inject this instead of calling DateTimeOffset.UtcNow so time-based rules can be tested.</summary>
public interface IClock
{
    DateTimeOffset UtcNow { get; }
}

public sealed class SystemClock : IClock
{
    public DateTimeOffset UtcNow => DateTimeOffset.UtcNow;
}
