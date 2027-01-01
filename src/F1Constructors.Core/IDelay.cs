namespace F1Constructors.Core;

public interface IDelay
{
    Task DelayAsync(TimeSpan delay, CancellationToken cancellationToken = default);
}
