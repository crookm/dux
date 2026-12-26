using Dux.Infrastructure;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Dux.Tests;

public class RegistrationTests
{
    [Fact]
    public void ByDefault_EveryScopeHasItsOwnState()
    {
        using var provider = Build(static services => DuxRegistration.AddDux(services, null, new CounterModule()));
        using var first = provider.CreateScope();
        using var second = provider.CreateScope();

        Dispatch(first.ServiceProvider);

        Assert.Equal(1, GetCount(first.ServiceProvider));
        Assert.Equal(0, GetCount(second.ServiceProvider));
    }

    [Fact]
    public void AsSingleton_StateIsShared()
    {
        using var provider = Build(static services => DuxRegistration.AddDux(services, UseSingleton, new CounterModule()));
        using var scope = provider.CreateScope();

        Dispatch(scope.ServiceProvider);

        Assert.Equal(1, GetCount(provider));
    }

    [Fact]
    public void AsTransient_IsRejected()
        => Assert.Throws<ArgumentException>(() => DuxRegistration.AddDux(
            new ServiceCollection(),
            static options => options.Lifetime = ServiceLifetime.Transient));

    [Fact]
    public void AddingAgain_SkipsKnownModulesAndAddsNewOnes()
    {
        using var provider = Build(static services =>
        {
            DuxRegistration.AddDux(services, null, new CounterModule());
            DuxRegistration.AddDux(services, null, new CounterModule(), new HistoryModule());
        });
        using var scope = provider.CreateScope();

        Dispatch(scope.ServiceProvider);

        Assert.Equal(1, GetCount(scope.ServiceProvider));
        Assert.Equal("added", scope.ServiceProvider.GetRequiredService<IDuxStore<History>>().Value.Entries);
        Assert.Single(scope.ServiceProvider.GetServices<IDuxDispatcher>());
        Assert.Single(scope.ServiceProvider.GetServices<IDuxStore<Counter>>());
    }

    [Fact]
    public void AddingAgain_KeepsTheLifetimeUnlessItConflicts()
    {
        var services = new ServiceCollection();
        DuxRegistration.AddDux(services, UseSingleton, new CounterModule());

        DuxRegistration.AddDux(services, null);

        Assert.Throws<InvalidOperationException>(() => DuxRegistration.AddDux(services, static options => options.Lifetime = ServiceLifetime.Scoped));
    }

    [Fact]
    public void Handlers_ShareTheScopeOfTheDispatcher()
    {
        using var provider = Build(static services =>
        {
            services.AddScoped<ScopedDependency>();
            DuxRegistration.AddDux(services, null, new CounterModule(), new TestModule(static builder =>
            {
                builder.AddHandler<Handler>();
                builder.AddReducer<Counter, Reset>(static (services, state, _) => services.GetRequiredService<Handler>().Reset(state));
            }));
        });
        using var scope = provider.CreateScope();
        scope.ServiceProvider.GetRequiredService<ScopedDependency>().InitialValue = 42;

        scope.ServiceProvider.GetRequiredService<IDuxDispatcher>().Dispatch(new Reset());

        Assert.Equal(42, GetCount(scope.ServiceProvider));
    }

    [Fact]
    public void ReducerWithoutState_FailsWithAClearMessage()
    {
        using var provider = Build(static services => DuxRegistration.AddDux(services, null, new HistoryModule(addState: false)));
        using var scope = provider.CreateScope();

        var exception = Assert.Throws<InvalidOperationException>(() => scope.ServiceProvider.GetRequiredService<IDuxDispatcher>());

        Assert.Contains(typeof(History).FullName!, exception.Message);
    }

    [Fact]
    public void ByDefault_UnhandledExceptionsAreLogged()
    {
        var logs = new RecordingLoggerProvider();
        using var provider = Build(services =>
        {
            services.AddLogging(builder => builder.AddProvider(logs));
            DuxRegistration.AddDux(services, null, new CounterModule(), new TestModule(static builder =>
                builder.AddReducer<Counter, Reset>(static (_, _, _) => throw new InvalidOperationException("logged"))));
        });
        using var scope = provider.CreateScope();

        scope.ServiceProvider.GetRequiredService<IDuxDispatcher>().Dispatch(new Reset());

        var (level, message, exception) = Assert.Single(logs.Entries);
        Assert.Equal(LogLevel.Error, level);
        Assert.Contains(nameof(Reset), message);
        Assert.Equal("logged", exception?.Message);
    }

    private static ServiceProvider Build(Action<IServiceCollection> configure)
    {
        var services = new ServiceCollection();
        configure(services);
        return services.BuildServiceProvider(new ServiceProviderOptions { ValidateScopes = true, ValidateOnBuild = true });
    }

    private static void UseSingleton(DuxOptions options) => options.Lifetime = ServiceLifetime.Singleton;

    private static void Dispatch(IServiceProvider services) => services.GetRequiredService<IDuxDispatcher>().Dispatch(new Add());

    private static int GetCount(IServiceProvider services) => services.GetRequiredService<IDuxStore<Counter>>().Value.Value;

    private sealed class CounterModule : IDuxModule
    {
        public void Register(DuxModuleBuilder builder)
        {
            builder.AddState(static () => new Counter());
            builder.AddReducer<Counter, Add>(static (_, state, action) => new Counter(state.Value + action.Amount));
        }
    }

    private sealed class HistoryModule(bool addState = true) : IDuxModule
    {
        public void Register(DuxModuleBuilder builder)
        {
            if (addState) builder.AddState(static () => new History());
            builder.AddReducer<History, Add>(static (_, _, _) => new History("added"));
        }
    }

    private sealed class ScopedDependency
    {
        public int InitialValue { get; set; }
    }

    private sealed class Handler(ScopedDependency dependency)
    {
        public Counter Reset(Counter state) => state with { Value = dependency.InitialValue };
    }

    private sealed class RecordingLoggerProvider : ILoggerProvider, ILogger
    {
        public List<(LogLevel Level, string Message, Exception? Exception)> Entries { get; } = [];

        public ILogger CreateLogger(string categoryName) => this;

        public IDisposable? BeginScope<TState>(TState state)
            where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => true;

        public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
            => Entries.Add((logLevel, formatter(state, exception), exception));

        public void Dispose()
        {
        }
    }
}
