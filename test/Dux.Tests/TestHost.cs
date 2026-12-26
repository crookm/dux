using Dux.Infrastructure;
using Microsoft.Extensions.DependencyInjection;

namespace Dux.Tests;

public sealed record Counter(int Value = 0) : IDuxState;

public sealed record History(string Entries = "") : IDuxState;

public abstract record CounterAction : IDuxAction;

public sealed record Add(int Amount = 1) : CounterAction;

public sealed record Reset : CounterAction;

public sealed record Unhandled : IDuxAction;

/// <summary>
/// Registers handlers by hand, in place of generated code.
/// </summary>
internal sealed class TestModule(Action<DuxModuleBuilder> register) : IDuxModule
{
    public void Register(DuxModuleBuilder builder) => register(builder);
}

internal sealed class RecordingExceptionHandler : IDuxExceptionHandler
{
    public List<(Exception Exception, IDuxAction Action)> Handled { get; } = [];

    public void Handle(Exception exception, IDuxAction action) => Handled.Add((exception, action));
}

/// <summary>
/// A service provider with a <see cref="Counter"/> that handles <see cref="Add"/>, and whatever a test adds to it.
/// </summary>
internal sealed class TestHost : IDisposable
{
    private readonly ServiceProvider _provider;
    private readonly IServiceScope _scope;

    public TestHost(Action<DuxModuleBuilder>? register = null)
    {
        var services = new ServiceCollection();
        services.AddSingleton<IDuxExceptionHandler>(ExceptionHandler);
        DuxRegistration.AddDux(services, null, new TestModule(builder =>
        {
            builder.AddState(static () => new Counter());
            builder.AddState(static () => new History());
            builder.AddReducer<Counter, Add>(static (_, state, action) => state with { Value = state.Value + action.Amount });
            register?.Invoke(builder);
        }));

        _provider = services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
        _scope = _provider.CreateScope();
    }

    public RecordingExceptionHandler ExceptionHandler { get; } = new();

    public IDuxDispatcher Dispatcher => _scope.ServiceProvider.GetRequiredService<IDuxDispatcher>();

    public IDuxStore<Counter> Counter => _scope.ServiceProvider.GetRequiredService<IDuxStore<Counter>>();

    public IDuxStore<History> History => _scope.ServiceProvider.GetRequiredService<IDuxStore<History>>();

    public void Dispose()
    {
        _scope.Dispose();
        _provider.Dispose();
    }
}
