namespace F1Constructors.Core;

public interface IResponseCache
{
    Task<CachedResult<T>> GetOrCreateAsync<T>(
        string key,
        TimeSpan timeToLive,
        Func<CancellationToken, Task<T>> factory,
        CancellationToken cancellationToken = default);
}
