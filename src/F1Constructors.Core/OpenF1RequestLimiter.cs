namespace F1Constructors.Core;

public sealed class OpenF1RequestLimiter
{
    public static readonly TimeSpan MinimumSpacing = TimeSpan.FromMilliseconds(500);
    public const int MaxRequestsPerMinute = 28;

    private readonly IClock _clock;
    private readonly IDelay _delay;
    private readonly object _gate = new();
    private readonly List<WorkItem> _queue = [];
    private readonly Queue<DateTimeOffset> _starts = new();
    private readonly SemaphoreSlim _signal = new(0);
    private bool _pumping;
    private DateTimeOffset _pausedUntil;
    private DateTimeOffset? _lastStart;
    private int _waiting;

    public OpenF1RequestLimiter(IClock clock, IDelay delay)
    {
        _clock = clock;
        _delay = delay;
    }

    public event Action? WaitingChanged;

    public bool IsWaiting
    {
        get
        {
            lock (_gate)
            {
                return _waiting > 0 || _pausedUntil > _clock.UtcNow;
            }
        }
    }

    public void Pause(TimeSpan duration)
    {
        lock (_gate)
        {
            var until = _clock.UtcNow.Add(duration);
            if (until > _pausedUntil)
            {
                _pausedUntil = until;
            }
        }

        WaitingChanged?.Invoke();
        _signal.Release();
    }

    public Task<T> EnqueueAsync<T>(
        Func<CancellationToken, Task<T>> send,
        OpenF1RequestPriority priority,
        CancellationToken cancellationToken)
    {
        var item = new WorkItem<T>(send, priority, cancellationToken);
        lock (_gate)
        {
            _queue.Add(item);
            _waiting++;
        }

        WaitingChanged?.Invoke();
        EnsurePump();
        _signal.Release();
        cancellationToken.Register(() =>
        {
            item.TryCancel();
            _signal.Release();
        });
        return item.Task;
    }

    private void EnsurePump()
    {
        lock (_gate)
        {
            if (_pumping)
            {
                return;
            }

            _pumping = true;
        }

        _ = PumpAsync();
    }

    private async Task PumpAsync()
    {
        try
        {
            while (true)
            {
                WorkItem? next;
                TimeSpan wait;
                lock (_gate)
                {
                    DropCancelled();
                    next = DequeueNext();
                    wait = next is null ? Timeout.InfiniteTimeSpan : WaitBeforeStart();
                    if (next is not null && wait <= TimeSpan.Zero)
                    {
                        RecordStart();
                    }
                    else if (next is not null)
                    {
                        _queue.Insert(0, next);
                        next = null;
                    }
                }

                if (next is null)
                {
                    if (wait == Timeout.InfiniteTimeSpan)
                    {
                        await _signal.WaitAsync().ConfigureAwait(false);
                        lock (_gate)
                        {
                            if (_queue.Count == 0)
                            {
                                _pumping = false;
                                if (_queue.Count == 0)
                                {
                                    return;
                                }

                                _pumping = true;
                            }
                        }

                        continue;
                    }

                    await _delay.DelayAsync(wait).ConfigureAwait(false);
                    continue;
                }

                try
                {
                    await next.RunAsync().ConfigureAwait(false);
                }
                finally
                {
                    lock (_gate)
                    {
                        _waiting = Math.Max(0, _waiting - 1);
                    }

                    WaitingChanged?.Invoke();
                }
            }
        }
        catch (Exception)
        {
            lock (_gate)
            {
                _pumping = false;
            }
        }
    }

    private TimeSpan WaitBeforeStart()
    {
        var now = _clock.UtcNow;
        var wait = TimeSpan.Zero;
        if (_pausedUntil > now)
        {
            wait = _pausedUntil - now;
        }

        if (_lastStart is not null)
        {
            var spacing = MinimumSpacing - (now - _lastStart.Value);
            if (spacing > wait)
            {
                wait = spacing;
            }
        }

        while (_starts.Count > 0 && now - _starts.Peek() >= TimeSpan.FromMinutes(1))
        {
            _starts.Dequeue();
        }

        if (_starts.Count >= MaxRequestsPerMinute)
        {
            var until = _starts.Peek().AddMinutes(1) - now;
            if (until > wait)
            {
                wait = until;
            }
        }

        return wait < TimeSpan.Zero ? TimeSpan.Zero : wait;
    }

    private void RecordStart()
    {
        var now = _clock.UtcNow;
        _lastStart = now;
        _starts.Enqueue(now);
        while (_starts.Count > 0 && now - _starts.Peek() >= TimeSpan.FromMinutes(1))
        {
            _starts.Dequeue();
        }
    }

    private void DropCancelled()
    {
        for (var i = _queue.Count - 1; i >= 0; i--)
        {
            if (_queue[i].IsCancelled)
            {
                var item = _queue[i];
                _queue.RemoveAt(i);
                item.TryCancel();
                _waiting = Math.Max(0, _waiting - 1);
            }
        }
    }

    private WorkItem? DequeueNext()
    {
        if (_queue.Count == 0)
        {
            return null;
        }

        var index = 0;
        for (var i = 1; i < _queue.Count; i++)
        {
            if (_queue[i].Priority > _queue[index].Priority)
            {
                index = i;
            }
        }

        var item = _queue[index];
        _queue.RemoveAt(index);
        return item;
    }

    private abstract class WorkItem
    {
        public abstract OpenF1RequestPriority Priority { get; }
        public abstract bool IsCancelled { get; }
        public abstract void TryCancel();
        public abstract Task RunAsync();
    }

    private sealed class WorkItem<T> : WorkItem
    {
        private readonly Func<CancellationToken, Task<T>> _send;
        private readonly CancellationToken _cancellationToken;
        private readonly TaskCompletionSource<T> _completion = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public WorkItem(Func<CancellationToken, Task<T>> send, OpenF1RequestPriority priority, CancellationToken cancellationToken)
        {
            _send = send;
            Priority = priority;
            _cancellationToken = cancellationToken;
        }

        public override OpenF1RequestPriority Priority { get; }

        public Task<T> Task => _completion.Task;

        public override bool IsCancelled => _cancellationToken.IsCancellationRequested || _completion.Task.IsCompleted;

        public override void TryCancel() => _completion.TrySetCanceled(_cancellationToken);

        public override async Task RunAsync()
        {
            if (_cancellationToken.IsCancellationRequested)
            {
                _completion.TrySetCanceled(_cancellationToken);
                return;
            }

            try
            {
                var result = await _send(_cancellationToken).ConfigureAwait(false);
                _completion.TrySetResult(result);
            }
            catch (OperationCanceledException ex)
            {
                _completion.TrySetCanceled(ex.CancellationToken);
            }
            catch (Exception ex)
            {
                _completion.TrySetException(ex);
            }
        }
    }
}
