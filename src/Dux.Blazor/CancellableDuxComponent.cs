namespace Dux.Blazor;

/// <summary>
/// Base component class that extends <see cref="DuxComponent"/> with automatic cancellation token management.
/// </summary>
/// <remarks>
/// Useful for components that don't already have a <see cref="CancellationToken"/> property, for the benefit of the <see cref="DuxComponent.Dispatcher"/>.
/// </remarks>
public abstract class CancellableDuxComponent : DuxComponent
{
    private CancellationTokenSource? _cts;

    /// <summary>
    /// Gets a <see cref="CancellationToken"/> that is automatically canceled when the component is disposed.
    /// </summary>
    protected CancellationToken CancellationToken => (_cts ??= new CancellationTokenSource()).Token;

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            if (_cts != null)
            {
                _cts.Cancel();
                _cts.Dispose();
                _cts = null;
            }
        }

        base.Dispose(disposing);
    }
}