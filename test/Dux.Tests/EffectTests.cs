using Microsoft.Extensions.DependencyInjection;

namespace Dux.Tests;

public class EffectTests
{
    // Only reached when something hangs.
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(10);

    [Fact]
    public async Task DispatchAsync_WaitsForEffects_AndDispatchDoesNot()
    {
        var gate = new TaskCompletionSource();
        using var host = new TestHost(builder => builder.AddEffect<Add>((_, _, _) => new ValueTask(gate.Task)));

        host.Dispatcher.Dispatch(new Add());
        var task = host.Dispatcher.DispatchAsync(new Add());

        // Slow effects hold up neither the reducers of their own action nor those of later ones.
        Assert.Equal(2, host.Counter.Value.Value);
        Assert.False(task.IsCompleted);

        gate.SetResult();
        await task.WaitAsync(Timeout);
    }

    [Fact]
    public async Task Effects_RunAfterReducersAndSubscribers()
    {
        var order = new List<string>();
        using var host = new TestHost(builder => builder.AddEffect<Add>((services, _, _) =>
        {
            order.Add($"effect:{services.GetRequiredService<IDuxStore<Counter>>().Value.Value}");
            return default;
        }));
        host.Counter.StateChanged += (_, _) => order.Add("subscriber");

        await host.Dispatcher.DispatchAsync(new Add());

        Assert.Equal(["subscriber", "effect:1"], order);
    }

    [Fact]
    public async Task Effects_CanAwaitTheirOwnDispatches()
    {
        using var host = new TestHost(static builder =>
        {
            builder.AddEffect<Reset>(static async (services, _, token) =>
            {
                var dispatcher = services.GetRequiredService<IDuxDispatcher>();
                await dispatcher.DispatchAsync(new Add(1), token);
                await Task.Yield();
                await dispatcher.DispatchAsync(new Add(1), token);
            });
            builder.AddEffect<Add>(static async (_, _, _) => await Task.Yield());
        });

        await host.Dispatcher
            .DispatchAsync(new Reset())
            .WaitAsync(Timeout);

        Assert.Equal(2, host.Counter.Value.Value);
    }

    [Fact]
    public void Effects_SeeTheResultOfTheirOwnDispatches()
    {
        int? seen = null;
        using var host = new TestHost(builder => builder.AddEffect<Reset>((services, _, _) =>
        {
            services.GetRequiredService<IDuxDispatcher>().Dispatch(new Add(7));
            seen = services.GetRequiredService<IDuxStore<Counter>>().Value.Value;
            return default;
        }));

        host.Dispatcher.Dispatch(new Reset());

        Assert.Equal(7, seen);
    }

    [Fact]
    public async Task FailingEffects_AreAllReturnedToTheCaller_AndDoNotStopOthers()
    {
        var completed = false;
        using var host = new TestHost(builder =>
        {
            builder.AddEffect<Add>(static (_, _, _) => throw new InvalidOperationException("synchronous"));
            builder.AddEffect<Add>(static async (_, _, _) =>
            {
                await Task.Yield();
                throw new InvalidOperationException("asynchronous");
            });
            builder.AddEffect<Add>((_, _, _) =>
            {
                completed = true;
                return default;
            });
        });

        var task = host.Dispatcher.DispatchAsync(new Add());
        await Assert.ThrowsAsync<InvalidOperationException>(() => task);

        Assert.Equal(["synchronous", "asynchronous"], task.Exception!.InnerExceptions.Select(static x => x.Message));
        Assert.True(completed);
        Assert.Empty(host.ExceptionHandler.Handled);
    }

    [Fact]
    public void FailingEffect_OfADispatchNobodyAwaits_IsReported()
    {
        var failure = new InvalidOperationException("effect");
        using var host = new TestHost(builder => builder.AddEffect<Add>((_, _, _) => throw failure));

        host.Dispatcher.Dispatch(new Add());

        Assert.Same(failure, Assert.Single(host.ExceptionHandler.Handled).Exception);
    }

    [Fact]
    public async Task CancelingTheDispatch_CancelsItsEffects()
    {
        using var source = new CancellationTokenSource();
        using var host = new TestHost(static builder => builder.AddEffect<Add>(static (_, _, token) => new ValueTask(Task.Delay(-1, token))));
        host.Dispatcher.Dispatch(new Add(), source.Token);
        var task = host.Dispatcher.DispatchAsync(new Add(), source.Token);

        await source.CancelAsync();

        var exception = await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(Timeout));
        Assert.Equal(source.Token, exception.CancellationToken);
        Assert.True(task.IsCanceled);
        Assert.Empty(host.ExceptionHandler.Handled);
    }

    [Fact]
    public async Task CanceledToken_PreventsTheDispatch()
    {
        using var host = new TestHost();
        var canceled = new CancellationToken(canceled: true);

        Assert.ThrowsAny<OperationCanceledException>(() => host.Dispatcher.Dispatch(new Add(), canceled));
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => host.Dispatcher.DispatchAsync(new Add(), canceled));

        Assert.Equal(0, host.Counter.Value.Value);
    }

    [Fact]
    public async Task DisposingTheScope_CancelsEffects()
    {
        var host = new TestHost(static builder => builder.AddEffect<Add>(static (_, _, token) => new ValueTask(Task.Delay(-1, token))));
        using var source = new CancellationTokenSource();
        var tasks = new[]
        {
            host.Dispatcher.DispatchAsync(new Add(), CancellationToken.None),
            host.Dispatcher.DispatchAsync(new Add(), source.Token)
        };

        host.Dispose();

        foreach (var task in tasks)
        {
            await Assert.ThrowsAnyAsync<OperationCanceledException>(() => task.WaitAsync(Timeout));
        }
    }

    [Fact]
    public async Task EffectOutlivingItsScope_IsNotReportedForFindingItDisposed()
    {
        var gate = new TaskCompletionSource();
        var finished = new TaskCompletionSource();
        var host = new TestHost(builder => builder.AddEffect<Reset>(async (services, _, _) =>
        {
            var dispatcher = services.GetRequiredService<IDuxDispatcher>();
            await gate.Task;
            try
            {
                dispatcher.Dispatch(new Add());
            }
            finally
            {
                finished.SetResult();
            }
        }));
        host.Dispatcher.Dispatch(new Reset());

        host.Dispose();
        gate.SetResult();
        await finished.Task.WaitAsync(Timeout);

        Assert.Empty(host.ExceptionHandler.Handled);
    }
}
