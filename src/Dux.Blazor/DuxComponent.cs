using Microsoft.AspNetCore.Components;

namespace Dux.Blazor;

/// <summary>
/// Base class for components that render again when a store they use changes.
/// </summary>
/// <remarks>
/// Every <see cref="IDuxStore{TState}"/> injected into a property is observed automatically. Stores obtained in any other
/// way need to be passed to <see cref="Observe"/>. Changes to other stores do not cause the component to render.
/// </remarks>
public abstract class DuxComponent : ComponentBase, IDisposable
{
    private readonly List<IDuxStore> _observedStores = [];
    private bool _isInitialized;
    private bool _isDisposed;
    private int _isRenderQueued;

    /// <summary>
    /// Gets the dispatcher.
    /// </summary>
    [Inject] protected IDuxDispatcher Dispatcher { get; private set; } = null!;

    /// <summary>
    /// Gets how long to wait for further changes before rendering. By default, the component renders as soon as the
    /// current work yields, so that dispatching many actions in a row renders once. Increase this for state that
    /// changes continuously.
    /// </summary>
    protected virtual TimeSpan RenderDelay => TimeSpan.Zero;

    /// <summary>
    /// Renders the component whenever the store changes, until it is disposed.
    /// </summary>
    /// <param name="store">The store to observe. Has no effect if it is observed already.</param>
    protected void Observe(IDuxStore store)
    {
        ArgumentNullException.ThrowIfNull(store);
        if (_isDisposed || _observedStores.Contains(store)) return;

        _observedStores.Add(store);
        store.StateChanged += OnStateChanged;
    }

    /// <inheritdoc />
    /// <remarks>Subscribes here so that components may override OnInitialized without calling the base method.</remarks>
    public override Task SetParametersAsync(ParameterView parameters)
    {
        if (!_isInitialized)
        {
            _isInitialized = true;
            foreach (var store in InjectedStores.Get(this)) Observe(store);
        }

        return base.SetParametersAsync(parameters);
    }

    private void OnStateChanged(object? sender, DuxActionEventArgs args)
    {
        // Can be called from any thread.
        if (Interlocked.Exchange(ref _isRenderQueued, 1) == 0) _ = InvokeAsync(RenderAsync);
    }

    private async Task RenderAsync()
    {
        if (RenderDelay > TimeSpan.Zero) await Task.Delay(RenderDelay);
        else await Task.Yield();

        // Reset first: a change during rendering needs another render.
        Volatile.Write(ref _isRenderQueued, 0);
        if (!_isDisposed) StateHasChanged();
    }

    /// <summary>
    /// Releases the resources of the component. Overrides must call the base method.
    /// </summary>
    /// <param name="disposing">Whether the method was called from <see cref="Dispose()"/>.</param>
    protected virtual void Dispose(bool disposing)
    {
        if (_isDisposed) return;
        _isDisposed = true;
        if (!disposing) return;

        foreach (var store in _observedStores) store.StateChanged -= OnStateChanged;
        _observedStores.Clear();
    }

    /// <inheritdoc />
    public void Dispose()
    {
        Dispose(true);
        GC.SuppressFinalize(this);
    }
}
