namespace Dux.Blazor;

internal sealed class StateChangeThrottler : IDisposable
{
    private readonly Action _action;
    private readonly TimeSpan _delay;

    private readonly object _lock = new();

    private readonly Timer _timer;

    private volatile bool _isPending;
    private volatile bool _isDisposed;

    private StateChangeThrottler(Action action, TimeSpan delay)
    {
        _action = action ?? throw new ArgumentNullException(nameof(action));
        _delay = delay;

        // Create a single timer that will be re-used.
        _timer = new Timer(OnTimerCallback, null, Timeout.InfiniteTimeSpan, Timeout.InfiniteTimeSpan);
    }

    /// <summary>
    /// Creates a new throttler instance.
    /// </summary>
    /// <param name="action">The action to throttle.</param>
    /// <param name="delay">The delay between action invocations.</param>
    public static StateChangeThrottler Create(Action action, TimeSpan delay) => new(action, delay);

    /// <summary>
    /// Triggers the throttled action.
    /// </summary>
    /// <remarks>
    /// If called multiple times within the delay window, only the last call will result in the action being executed.
    /// </remarks>
    public void Trigger()
    {
        if (_isDisposed) return;

        lock (_lock)
        {
            if (_isDisposed) return;

            // If we're not already pending, start the timer
            if (!_isPending)
            {
                _isPending = true;
                _timer.Change(_delay, Timeout.InfiniteTimeSpan);
            }

            // If we are pending, the existing timer will handle it.
            // This prevents creating multiple timers for rapid triggers.
        }
    }

    private void OnTimerCallback(object? state)
    {
        if (_isDisposed) return;

        lock (_lock)
        {
            if (_isDisposed) return;

            try
            {
                _action();
            }
            finally
            {
                _isPending = false;
            }
        }
    }

    /// <summary>
    /// Disposes the throttler and cancels any pending actions.
    /// </summary>
    public void Dispose()
    {
        lock (_lock)
        {
            if (_isDisposed) return;
            _isDisposed = true;

            _timer.Dispose();
        }
    }
}