# Dux

A source-generated Redux/Flux state management framework for .NET.

## Features

- Fully source-generated implementation
- Convention-based reducers and effects
- Strong typing throughout
- Dependency injection integration
- Support for both class and record types
- Minimal boilerplate
- Efficient runtime performance

## Installation

```bash
dotnet add package Dux
dotnet add package Dux.Abstractions
```

## Usage

### 1. Define your state

```csharp
public record TodoState : IDuxState
{
    public ImmutableList<Todo> Todos { get; init; } = ImmutableList<Todo>.Empty;
}
```

### 2. Define actions

```csharp
public record AddTodoAction(Todo Todo) : IDuxAction;
public record RemoveTodoAction(Guid TodoId) : IDuxAction;
```

### 3. Create reducers

```csharp
public class TodoReducer : IDuxReducer
{
    // Methods are discovered by parameter types
    public TodoState HandleAddTodo(TodoState state, AddTodoAction action)
    {
        return state with { Todos = state.Todos.Add(action.Todo) };
    }

    public TodoState HandleRemoveTodo(TodoState state, RemoveTodoAction action)
    {
        return state with { 
            Todos = state.Todos.Remove(
                state.Todos.First(t => t.Id == action.TodoId)
            )
        };
    }
}
```

### 4. Create effects (optional)

```csharp
public class TodoEffect : IDuxEffect
{
    private readonly ILogger<TodoEffect> _logger;
    
    public TodoEffect(ILogger<TodoEffect> logger)
    {
        _logger = logger;
    }

    // Methods are discovered by parameter types
    // CancellationToken is optional
    public async ValueTask HandleAddTodo(AddTodoAction action, CancellationToken cancellationToken)
    {
        await _logger.LogInformationAsync($"Todo added: {action.Todo.Title}");
    }
}
```

### 5. Register services

```csharp
services.AddDuxServices(); // Registers everything automatically
```

### 6. Use in your application

```csharp
public class TodoComponent
{
    private readonly IDuxDispatcher _dispatcher;
    private readonly IDuxStore<TodoState> _todoStore;

    public TodoComponent(
        IDuxDispatcher dispatcher,
        IDuxStore<TodoState> todoStore)
    {
        _dispatcher = dispatcher;
        _todoStore = todoStore;
    }

    public async ValueTask AddTodo(Todo todo)
    {
        await _dispatcher.DispatchAsync(new AddTodoAction(todo));
        // State is now updated in _todoStore.Value
    }
}
```

## How It Works

Dux uses source generators to:
1. Find all states, actions, reducers, and effects in your codebase
2. Generate a strongly-typed dispatcher that handles all actions
3. Generate store implementations for each state
4. Generate dependency injection registration

The source generator:
- Discovers reducers and effects by analyzing method parameter types
- Generates explicit calls to all relevant reducers and effects for each action
- Handles dependency injection registration automatically
- Ensures type safety throughout

## Best Practices

1. Use records for states and actions (immutability by default)
2. Keep states focused and minimal
3. Make reducers pure functions
4. Use effects for side effects only
5. Follow naming conventions for clarity

## License

MIT