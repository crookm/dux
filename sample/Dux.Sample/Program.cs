using Dux;
using Dux.Sample.UseCases.CounterUseCase;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

// Setup DI
var services = new ServiceCollection()
    .AddLogging(logging => logging.AddConsole())
    .AddDuxServices()
    .BuildServiceProvider();

// Get required services
var dispatcher = services.GetRequiredService<IDuxDispatcher>();
var store = services.GetRequiredService<IDuxStore<CounterState>>();

// Exercise the store
await dispatcher.DispatchAsync(new IncrementAction(), waitForCompletion: true);
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

await dispatcher.DispatchAsync(new IncrementAction(), waitForCompletion: true);
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

await dispatcher.DispatchAsync(new SetValueAction(10), waitForCompletion: true);
Console.WriteLine($"The value of the counter is: {store.Value.Value}");

await dispatcher.DispatchAsync(new DecrementAction(), waitForCompletion: true);
Console.WriteLine($"The value of the counter is: {store.Value.Value}");
