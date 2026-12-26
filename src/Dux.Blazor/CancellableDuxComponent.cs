namespace Dux.Blazor;

/// <summary>
/// A <see cref="DuxComponent"/> with a token that is canceled when the component is disposed. Pass it when dispatching to
/// cancel effects once the user navigates away.
/// </summary>
public abstract class CancellableDuxComponent : DuxComponent
{
    private CancellationTokenSource? _cancellation;
    private bool _isDisposed;

    /// <summary>
    /// Gets a token that is canceled when the component is disposed.
    /// </summary>
    protected CancellationToken CancellationToken
        => _isDisposed ? new CancellationToken(canceled: true) : (_cancellation ??= new CancellationTokenSource()).Token;

    /// <inheritdoc />
    protected override void Dispose(bool disposing)
    {
        if (disposing && !_isDisposed)
        {
            _isDisposed = true;
            _cancellation?.Cancel();
            _cancellation?.Dispose();
        }

        base.Dispose(disposing);
    }
}
