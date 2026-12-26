namespace Dux.Internal;

/// <summary>
/// Backs a <c>StateChanged</c> event. Unlike a delegate, it can be enumerated without allocating, which allows every
/// subscriber to be isolated from exceptions thrown by the others.
/// </summary>
internal sealed class Subscribers
{
    private readonly object _gate = new();
    private volatile EventHandler<DuxActionEventArgs>[] _handlers = [];

    /// <summary>
    /// Gets a snapshot of the current subscribers.
    /// </summary>
    public EventHandler<DuxActionEventArgs>[] Current => _handlers;

    public void Add(EventHandler<DuxActionEventArgs>? handler)
    {
        if (handler is null) return;
        lock (_gate) _handlers = [.. _handlers, handler];
    }

    public void Remove(EventHandler<DuxActionEventArgs>? handler)
    {
        lock (_gate)
        {
            var index = Array.LastIndexOf(_handlers, handler);
            if (index >= 0) _handlers = [.. _handlers.AsSpan(0, index), .. _handlers.AsSpan(index + 1)];
        }
    }
}
