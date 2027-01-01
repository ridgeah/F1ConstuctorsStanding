using Microsoft.JSInterop;

namespace F1Constructors.Web;

public sealed class MotionService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;
    private Task? _start;
    private string? _lastKey;

    public MotionService(IJSRuntime js)
    {
        _js = js;
    }

    public Task EnsureStartedAsync() => _start ??= StartAsync();

    public async Task SyncAsync(string key)
    {
        if (string.Equals(_lastKey, key, StringComparison.Ordinal))
        {
            return;
        }

        try
        {
            await EnsureStartedAsync();
            if (_module is null)
            {
                return;
            }

            _lastKey = key;
            await _module.InvokeVoidAsync("sync", key);
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task CaptureFlipAsync(string listId)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("captureFlip", listId);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task PlayFlipAsync(string listId)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("playFlip", listId);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task FocusSelectorAsync(string selector)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("focusSelector", selector);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task PlayExitAsync(string selector)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("playExit", selector);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.DisposeAsync();
        }
        catch (JSDisconnectedException)
        {
        }
        catch (InvalidOperationException)
        {
        }
    }

    private async Task StartAsync()
    {
        try
        {
            _module = await _js.InvokeAsync<IJSObjectReference>("import", "./js/gridline-motion.js");
            await _module.InvokeVoidAsync("start");
        }
        catch (JSDisconnectedException)
        {
            _module = null;
        }
        catch (JSException)
        {
            _module = null;
        }
        catch (InvalidOperationException)
        {
            _module = null;
        }
    }
}
