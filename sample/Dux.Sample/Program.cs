using Dux;
using Dux.Sample.UseCases.CounterUseCase;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Setup DI. A console app has no scopes, so share a single state.
await using var services = new ServiceCollection()
    .AddLogging(logging => logging.AddConsole())
    .AddDux(options => options.Lifetime = ServiceLifetime.Singleton)
    .BuildServiceProvider();

// Get required services
var dispatcher = services.GetRequiredService<IDuxDispatcher>();
var store = services.GetRequiredService<IDuxStore<CounterState>>();

// Exercise the store
dispatcher.Dispatch(new IncrementAction());
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

dispatcher.Dispatch(new SetValueAction(10));
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

dispatcher.Dispatch(new DecrementAction());
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

// Also wait for the effect, which dispatches another action
await dispatcher.DispatchAsync(new LoadValueAction());
Console.WriteLine($"The value of the counter is: {store.Value.Value}");
