using Microsoft.Extensions.DependencyInjection;

namespace Dux.Internal;

internal sealed class DuxDispatcher : IDuxDispatcher, IDisposable
{
    private readonly IServiceProvider _services;
    private readonly DuxRegistry _registry;
    private readonly DuxStore[] _stores;
    private readonly Subscribers _subscribers = new();
    private readonly CancellationTokenSource _disposal = new();
    private readonly CancellationToken _disposalToken;

    // Guards the fields below. Never held while running user code.
    private readonly object _gate = new();
    private readonly Queue<WorkItem> _actions = new();
    private readonly Queue<WorkItem> _effects = new();
    private bool _isReducing;
    private bool _isDisposed;

    public DuxDispatcher(IServiceProvider services, DuxRegistry registry)
    {
        _services = services;
        _registry = registry;
        _stores = registry.CreateStores();
        _disposalToken = _disposal.Token;
    }

    public event EventHandler<DuxActionEventArgs>? StateChanged
    {
        add => _subscribers.Add(value);
        remove => _subscribers.Remove(value);
    }

    public DuxStore<TState> GetStore<TState>()
        where TState : class, IDuxState
        => (DuxStore<TState>)_stores[_registry.GetStoreIndex(typeof(TState))];

    public void Dispatch(IDuxAction action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        cancellationToken.ThrowIfCancellationRequested();

        Process(new WorkItem(action, _registry.GetPlan(action.GetType()), null, cancellationToken));
    }

    public Task DispatchAsync(IDuxAction action, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(action);
        if (cancellationToken.IsCancellationRequested) return Task.FromCanceled(cancellationToken);

        var completion = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        Process(new WorkItem(action, _registry.GetPlan(action.GetType()), completion, cancellationToken));
        return completion.Task;
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_isDisposed) return;
            _isDisposed = true;
        }

        _disposal.Cancel();
        _disposal.Dispose();
    }

    /// <summary>
    /// Queues an action, then works through the queues, unless a caller further up the stack or on another thread is
    /// already reducing and will get to it. Effects only start while nothing is being reduced, so that they observe the
    /// outcome of their own dispatches.
    /// </summary>
    private void Process(in WorkItem dispatched)
    {
        lock (_gate)
        {
            ObjectDisposedException.ThrowIf(_isDisposed, this);
            _actions.Enqueue(dispatched);
        }

        while (TryTakeNext(out var item, out var isEffect))
        {
            if (isEffect)
            {
                _ = RunEffectsAsync(item);
                continue;
            }

            var succeeded = Reduce(item);
            var hasEffects = succeeded && item.Plan.Effects.Length > 0;
            lock (_gate)
            {
                _isReducing = false;
                if (hasEffects) _effects.Enqueue(item);
            }

            if (succeeded && !hasEffects) item.Completion?.SetResult();
        }
    }

    private bool TryTakeNext(out WorkItem item, out bool isEffect)
    {
        lock (_gate)
        {
            isEffect = false;
            item = default;
            if (_isReducing) return false;

            if (_actions.TryDequeue(out item))
            {
                _isReducing = true;
                return true;
            }

            isEffect = true;
            return _effects.TryDequeue(out item);
        }
    }

    /// <summary>
    /// Runs all reducers before updating any store, so that a failing reducer leaves every state untouched.
    /// </summary>
    private bool Reduce(in WorkItem item)
    {
        var plan = item.Plan;
        try
        {
            for (var i = 0; i < plan.Reducers.Length; i++)
            {
                plan.Reducers[i].Reduce(_services, _stores[plan.ReducerStores[i]], item.Action);
            }
        }
        catch (Exception exception)
        {
            foreach (var index in plan.AffectedStores) _stores[index].Discard();
            if (item.Completion is null) Report(exception, item.Action);
            else item.Completion.SetException(exception);
            return false;
        }

        var changed = false;
        foreach (var index in plan.AffectedStores)
        {
            _stores[index].Commit();
            changed |= _stores[index].Changed;
        }

        if (changed) NotifyStateChanged(item);
        return true;
    }

    private void NotifyStateChanged(in WorkItem item)
    {
        DuxActionEventArgs? args = null;
        foreach (var index in item.Plan.AffectedStores)
        {
            var store = _stores[index];
            if (store.Changed) Notify(store, store.Subscribers, item.Action, ref args);
        }

        Notify(this, _subscribers, item.Action, ref args);
    }

    private void Notify(object sender, Subscribers subscribers, IDuxAction action, ref DuxActionEventArgs? args)
    {
        foreach (var handler in subscribers.Current)
        {
            args ??= new DuxActionEventArgs(action, DateTimeOffset.UtcNow);
            try
            {
                handler(sender, args);
            }
            catch (Exception exception)
            {
                Report(exception, action);
            }
        }
    }

    private async Task RunEffectsAsync(WorkItem item)
    {
        var effects = item.Plan.Effects;
        var running = new ValueTask[effects.Length];
        List<Exception>? exceptions = null;
        var canceled = false;

        using var linked = item.CancellationToken.CanBeCanceled
            ? CancellationTokenSource.CreateLinkedTokenSource(item.CancellationToken, _disposalToken)
            : null;
        var token = linked?.Token ?? _disposalToken;

        for (var i = 0; i < effects.Length; i++)
        {
            try
            {
                running[i] = effects[i].Run(_services, item.Action, token);
            }
            catch (Exception exception)
            {
                running[i] = ValueTask.FromException(exception);
            }
        }

        foreach (var effect in running)
        {
            try
            {
                await effect.ConfigureAwait(false);
            }
            catch (OperationCanceledException) when (token.IsCancellationRequested)
            {
                canceled = true;
            }
            catch (Exception exception)
            {
                (exceptions ??= []).Add(exception);
            }
        }

        if (item.Completion is { } completion)
        {
            if (exceptions is not null) completion.SetException(exceptions);
            else if (canceled) completion.SetCanceled(item.CancellationToken.IsCancellationRequested ? item.CancellationToken : _disposalToken);
            else completion.SetResult();
        }
        else if (exceptions is not null)
        {
            foreach (var exception in exceptions)
            {
                // An effect that outlives its scope finds everything disposed, which is not worth reporting.
                if (exception is ObjectDisposedException && _disposalToken.IsCancellationRequested) continue;
                Report(exception, item.Action);
            }
        }
    }

    private void Report(Exception exception, IDuxAction action)
    {
        try
        {
            _services.GetRequiredService<IDuxExceptionHandler>().Handle(exception, action);
        }
        catch (Exception handlerException)
        {
            Console.Error.WriteLine($"The Dux exception handler failed: {handlerException}{Environment.NewLine}While handling: {exception}");
        }
    }

    private readonly record struct WorkItem(
        IDuxAction Action,
        ActionPlan Plan,
        TaskCompletionSource? Completion,
        CancellationToken CancellationToken);
}
