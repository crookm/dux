# Dux

Redux/Flux-style state management for .NET and Blazor, wired up by a source generator.

## Install

```bash
dotnet add package Dux.Blazor   # Blazor
dotnet add package Dux          # anything else
```

Requires .NET 8 or later. Projects that only define states and actions can reference `Dux.Abstractions` instead.

## Setup

```csharp
builder.Services.AddDux();
```

This registers everything in the project, and in referenced projects that themselves reference `Dux` or `Dux.Blazor`.

State is scoped by default: one per circuit in Blazor Server, one per app in WebAssembly. To share one across the process, use this instead:

```csharp
builder.Services.AddDux(options => options.Lifetime = ServiceLifetime.Singleton);
```

## Usage

Define a state, actions, reducers and, optionally, effects:

```csharp
using System.Collections.Immutable;
using Dux;

public record TodoState : IDuxState
{
    public ImmutableList<string> Todos { get; init; } = [];
}

public record AddTodo(string Text) : IDuxAction;

public class TodoReducers : IDuxReducer
{
    public static TodoState Add(TodoState state, AddTodo action)
        => state with { Todos = state.Todos.Add(action.Text) };
}

public class TodoEffects(ILogger<TodoEffects> logger) : IDuxEffect
{
    public async Task OnAdd(AddTodo action, CancellationToken cancellationToken)
    {
        await Task.Delay(100, cancellationToken);
        logger.LogInformation("Added {Text}", action.Text);
    }
}
```

Use it in a component:

```razor
@using Dux
@using Dux.Blazor
@inherits DuxComponent
@inject IDuxStore<TodoState> TodoState

@foreach (var todo in TodoState.Value.Todos)
{
    <p>@todo</p>
}

<button @onclick="@(() => Dispatcher.Dispatch(new AddTodo("Milk")))">Add</button>
```

Outside components, inject `IDuxStore<TState>` and `IDuxDispatcher`.

## Reference

**States** are immutable classes or records with a parameterless constructor and no `required` members.

**Reducers** are methods that take a state and an action, and return the new state.

- Methods are matched by parameter types; names don't matter. They must be public or internal, and may be static.
- Return the same instance to signal that nothing changed.
- If a reducer throws, no state is updated for that action.
- A reducer for a base type or interface also handles derived actions.

**Effects** are methods that take an action and, optionally, a `CancellationToken`, and return `Task`, `ValueTask` or `void`.

- They run after the reducers, concurrently with each other.
- Constructor injection works, including `IDuxDispatcher` and `IDuxStore<TState>`.
- An effect for `IDuxAction` sees every action.

**Dispatching**

- `Dispatch` returns without waiting for effects. Exceptions are logged; register an `IDuxExceptionHandler` to change that.
- `DispatchAsync` waits for effects and throws their exceptions.
- Both accept a token that cancels the action's effects.
- Actions dispatched while another is being reduced are queued.

**Components**

- `DuxComponent` renders when a store injected into one of its properties changes. Pass any other store to `Observe(store)`.
- Override `RenderDelay` to render less often.
- `CancellableDuxComponent` adds a `CancellationToken` that is canceled when the component is disposed.

**Diagnostics**

| ID       | Severity | Meaning                                                      |
|----------|----------|--------------------------------------------------------------|
| `DUX001` | Error    | The initial value of a state cannot be created               |
| `DUX002` | Warning  | A type is ignored: generic, not a class, or not accessible   |
| `DUX003` | Warning  | A method looks like a reducer but is ignored                 |
| `DUX004` | Warning  | A method looks like an effect but is ignored                 |

Middleware and Redux DevTools are not supported.
