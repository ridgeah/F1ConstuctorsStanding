namespace F1Constructors.Core;

public sealed class SessionGraphCache
{
    public static readonly TimeSpan HistoricalTtl = TimeSpan.FromDays(3650);
    public static readonly TimeSpan RecentTtl = TimeSpan.FromMinutes(10);
    public static readonly TimeSpan EmptyTtl = TimeSpan.FromMinutes(2);
    public const int MaxEntries = 40;
    public const int MaxBytes = 10 * 1024 * 1024;

    private readonly IClock _clock;
    private readonly object _gate = new();
    private readonly Dictionary<string, Entry> _entries = new(StringComparer.Ordinal);
    private readonly LinkedList<string> _lru = [];
    private int _bytes;

    public SessionGraphCache(IClock clock)
    {
        _clock = clock;
    }

    public bool TryGet<T>(string key, out T? value)
    {
        lock (_gate)
        {
            value = default;
            if (!_entries.TryGetValue(key, out var entry))
            {
                return false;
            }

            if (entry.ExpiresAt <= _clock.UtcNow)
            {
                Remove(key);
                return false;
            }

            Touch(key, entry);
            if (entry.Value is T typed)
            {
                value = typed;
                return true;
            }

            return false;
        }
    }

    public void Set<T>(string key, T value, TimeSpan ttl, int estimatedBytes)
    {
        lock (_gate)
        {
            if (_entries.ContainsKey(key))
            {
                Remove(key);
            }

            var bytes = Math.Max(1, estimatedBytes);
            var node = _lru.AddFirst(key);
            _entries[key] = new Entry(value!, _clock.UtcNow.Add(ttl), bytes, node);
            _bytes += bytes;
            Evict();
        }
    }

    public int Count
    {
        get
        {
            lock (_gate)
            {
                return _entries.Count;
            }
        }
    }

    private void Evict()
    {
        while ((_entries.Count > MaxEntries || _bytes > MaxBytes) && _lru.Last is not null)
        {
            Remove(_lru.Last.Value);
        }
    }

    private void Touch(string key, Entry entry)
    {
        _lru.Remove(entry.Node);
        var node = _lru.AddFirst(key);
        _entries[key] = entry with { Node = node };
    }

    private void Remove(string key)
    {
        if (!_entries.Remove(key, out var entry))
        {
            return;
        }

        _lru.Remove(entry.Node);
        _bytes = Math.Max(0, _bytes - entry.Bytes);
    }

    private sealed record Entry(object Value, DateTimeOffset ExpiresAt, int Bytes, LinkedListNode<string> Node);
}
