using Microsoft.AspNetCore.Components;

namespace Dux.Blazor;

/// <summary>
/// Base component class that provides automatic state change handling for Dux-enabled Blazor components.
/// </summary>
public abstract class DuxComponent : ComponentBase, IDisposable
{
    private const int DefaultThrottleMs = 50;
    private bool _disposed;

    private StateChangeThrottler? _throttler;

    [Inject] protected IDuxDispatcher Dispatcher { get; set; } = null!;

    protected override void OnInitialized()
    {
        base.OnInitialized();

        // Set up throttled state change handling
        _throttler = StateChangeThrottler.Create(
            () => InvokeAsync(StateHasChanged),
            TimeSpan.FromMilliseconds(DefaultThrottleMs));

        // Subscribe to state changes
        Dispatcher.StateChanged += OnStateChangedInternal;
    }

    private void OnStateChangedInternal(object? sender, DuxActionEventArgs e)
    {
        if (!_disposed)
        {
            _throttler?.Trigger();
        }
    }

    protected virtual void Dispose(bool disposing)
    {
        if (!_disposed)
        {
            if (disposing)
            {
                Dispatcher.StateChanged -= OnStateChangedInternal;
                _throttler?.Dispose();
            }

            _disposed = true;
        }
    }

    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}