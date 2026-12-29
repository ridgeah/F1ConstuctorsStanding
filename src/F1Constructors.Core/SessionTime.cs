namespace F1Constructors.Core;

public sealed record SessionTime(
    string Name,
    DateOnly? Date,
    DateTimeOffset? StartUtc);
