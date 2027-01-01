using Microsoft.JSInterop;

namespace F1Constructors.Web;

public sealed class ChartService : IAsyncDisposable
{
    private readonly IJSRuntime _js;
    private IJSObjectReference? _module;
    private Task? _start;
    private bool _failed;

    public ChartService(IJSRuntime js)
    {
        _js = js;
    }

    public bool Failed => _failed;

    public Task EnsureStartedAsync() => _start ??= StartAsync();

    public async Task RetryAsync()
    {
        _failed = false;
        _start = null;
        if (_module is not null)
        {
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

            _module = null;
        }

        await EnsureStartedAsync();
    }

    public async Task<bool> RenderAsync(string canvasId, object payload)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is null)
            {
                _failed = true;
                return false;
            }

            await _module.InvokeVoidAsync("render", canvasId, payload);
            _failed = false;
            return true;
        }
        catch (JSDisconnectedException)
        {
            return false;
        }
        catch (JSException)
        {
            _failed = true;
            _start = null;
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
        }
    }

    public async Task ResizeAsync(string canvasId)
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("resize", canvasId);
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

    public async Task DestroyAsync(string canvasId)
    {
        if (_module is null)
        {
            return;
        }

        try
        {
            await _module.InvokeVoidAsync("destroy", canvasId);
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

    public async Task FocusAsync(string elementId)
    {
        try
        {
            await _js.InvokeVoidAsync("gridlineFocusById", elementId);
        }
        catch (JSException)
        {
        }
    }

    public async Task RevealAsync(string elementId, bool instant)
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is not null)
            {
                await _module.InvokeVoidAsync("reveal", elementId, instant);
            }
            else
            {
                await FocusAsync(elementId);
            }
        }
        catch (JSDisconnectedException)
        {
        }
        catch (JSException)
        {
            await FocusAsync(elementId);
        }
        catch (InvalidOperationException)
        {
        }
    }

    public async Task<bool> PrefersReducedMotionAsync()
    {
        try
        {
            await EnsureStartedAsync();
            if (_module is null)
            {
                return false;
            }

            return await _module.InvokeAsync<bool>("prefersReducedMotion");
        }
        catch (JSException)
        {
            return false;
        }
        catch (InvalidOperationException)
        {
            return false;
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
            await _module.InvokeVoidAsync("destroyAll");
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
            _module = await _js.InvokeAsync<IJSObjectReference>("import", "./js/gridline-charts.js");
            await _module.InvokeVoidAsync("start");
            _failed = false;
        }
        catch (JSDisconnectedException)
        {
            _module = null;
            _failed = true;
        }
        catch (JSException)
        {
            _module = null;
            _failed = true;
            _start = null;
        }
        catch (InvalidOperationException)
        {
            _module = null;
            _failed = true;
        }
    }
}
