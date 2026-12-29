namespace F1Constructors.Core;

public sealed record CachedResult<T>(T Value, bool IsStale, DateTimeOffset FetchedAt);
