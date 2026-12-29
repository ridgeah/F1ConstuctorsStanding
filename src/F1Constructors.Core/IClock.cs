namespace F1Constructors.Core;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
}
