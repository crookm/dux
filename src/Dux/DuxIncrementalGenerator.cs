using System.Collections.Immutable;
using System.Text;
using Dux.Models;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Dux;

[Generator]
public class DuxIncrementalGenerator : IIncrementalGenerator
{
    public void Initialize(IncrementalGeneratorInitializationContext context)
    {
        // Get all classes implementing IDuxState
        var stateTypes = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax or RecordDeclarationSyntax,
                transform: static (ctx, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) is INamedTypeSymbol type &&
                        type.AllInterfaces.Any(i => i.ToDisplayString() == "Dux.IDuxState"))
                    {
                        return type;
                    }
                    return null;
                })
            .Where(static type => type is not null)
            .Select(static (type, _) => type!);

        // Get all classes implementing IDuxReducer
        var reducerTypes = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) is INamedTypeSymbol type &&
                        type.AllInterfaces.Any(i => i.ToDisplayString() == "Dux.IDuxReducer"))
                    {
                        return type;
                    }
                    return null;
                })
            .Where(static type => type is not null)
            .Select(static (type, _) => type!);

        // Get all classes implementing IDuxEffect
        var effectTypes = context.SyntaxProvider
            .CreateSyntaxProvider(
                predicate: static (node, _) => node is ClassDeclarationSyntax,
                transform: static (ctx, ct) =>
                {
                    ct.ThrowIfCancellationRequested();
                    if (ctx.SemanticModel.GetDeclaredSymbol(ctx.Node) is INamedTypeSymbol type &&
                        type.AllInterfaces.Any(i => i.ToDisplayString() == "Dux.IDuxEffect"))
                    {
                        return type;
                    }
                    return null;
                })
            .Where(static type => type is not null)
            .Select(static (type, _) => type!);

        // Combine all information
        var statesAndReducers = stateTypes.Collect()
            .Combine(reducerTypes.Collect());
        
        var combined = statesAndReducers
            .Combine(effectTypes.Collect());

        // Generate the source code
        context.RegisterSourceOutput(combined,
            static (spc, source) => Execute(
                source.Left.Left,
                source.Left.Right,
                source.Right,
                spc));
    }

    private static void Execute(
        ImmutableArray<INamedTypeSymbol> states,
        ImmutableArray<INamedTypeSymbol> reducers,
        ImmutableArray<INamedTypeSymbol> effects,
        SourceProductionContext context)
    {
        if (states.IsDefaultOrEmpty)
        {
            return;
        }

        // Collect all state info
        var stateInfos = new List<StateInfo>();
        var actionHandlers = new Dictionary<INamedTypeSymbol, List<ActionHandlerInfo>>(SymbolEqualityComparer.Default);

        foreach (var state in states)
        {
            var stateInfo = new StateInfo(state);
            stateInfos.Add(stateInfo);
        }

        // Process reducers
        foreach (var reducer in reducers)
        {
            foreach (var method in reducer.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.Parameters.Length != 2)
                    continue;

                var stateParam = method.Parameters[0];
                var actionParam = method.Parameters[1];

                if (!IsStateType(stateParam.Type) || !IsActionType(actionParam.Type))
                    continue;

                var handlerInfo = new ActionHandlerInfo(
                    reducer,
                    method,
                    (INamedTypeSymbol)actionParam.Type,
                    false,
                    false,
                    (INamedTypeSymbol)stateParam.Type);

                var stateInfo = stateInfos.First(si => SymbolEqualityComparer.Default.Equals(si.Type, stateParam.Type));
                stateInfo.Reducers.Add(handlerInfo);

                if (!actionHandlers.TryGetValue(handlerInfo.ActionType, out var handlers))
                {
                    handlers = new List<ActionHandlerInfo>();
                    actionHandlers[handlerInfo.ActionType] = handlers;
                }
                handlers.Add(handlerInfo);
            }
        }

        // Process effects
        foreach (var effect in effects)
        {
            foreach (var method in effect.GetMembers().OfType<IMethodSymbol>())
            {
                if (method.Parameters.Length is not 1 and not 2)
                    continue;

                var actionParam = method.Parameters[0];
                if (!IsActionType(actionParam.Type))
                    continue;

                var hasCancellationToken = method.Parameters.Length == 2 &&
                    method.Parameters[1].Type.ToDisplayString() == "System.Threading.CancellationToken";

                var handlerInfo = new ActionHandlerInfo(
                    effect,
                    method,
                    (INamedTypeSymbol)actionParam.Type,
                    hasCancellationToken,
                    true);

                if (!actionHandlers.TryGetValue(handlerInfo.ActionType, out var handlers))
                {
                    handlers = new List<ActionHandlerInfo>();
                    actionHandlers[handlerInfo.ActionType] = handlers;
                }
                handlers.Add(handlerInfo);
            }
        }

        // Generate dispatcher
        GenerateDispatcher(context, actionHandlers);

        // Generate stores
        foreach (var stateInfo in stateInfos)
        {
            GenerateStore(context, stateInfo);
        }

        // Generate DI registration
        GenerateDependencyInjection(context, stateInfos, actionHandlers);
    }

    private static bool IsStateType(ITypeSymbol type) =>
        type.AllInterfaces.Any(i => i.ToDisplayString() == "Dux.IDuxState");

    private static bool IsActionType(ITypeSymbol type) =>
        type.AllInterfaces.Any(i => i.ToDisplayString() == "Dux.IDuxAction");

    private static string GetSafeTypeName(INamedTypeSymbol type)
    {
        var containingNamespace = type.ContainingNamespace.ToDisplayString();
        var typeName = type.Name;
        return $"Dux__{containingNamespace.Replace(".", "_")}_{typeName}";
    }

    private static void GenerateDispatcher(
        SourceProductionContext context,
        Dictionary<INamedTypeSymbol, List<ActionHandlerInfo>> actionHandlers)
    {
        var source = new StringBuilder(@"// <auto-generated/>

using System;
using System.Threading;
using System.Threading.Channels;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Dux;

#nullable enable
#pragma warning disable CS0067 // The event 'DuxDispatcher.StateChanged' is never used (entirely possible that a user has defined no reducers, and so it never gets fired)

internal partial class DuxDispatcher : IDuxDispatcher, IAsyncDisposable
{
    private readonly Channel<IActionDispatchInfo> _actionChannel;
    private readonly CancellationTokenSource _shutdownTokenSource;
    private readonly Task _processingLoop;
    private readonly IServiceProvider _serviceProvider;

    public DuxDispatcher(IServiceProvider serviceProvider)
    {
        _serviceProvider = serviceProvider;
        _actionChannel = Channel.CreateUnbounded<IActionDispatchInfo>(new UnboundedChannelOptions 
        { 
            SingleReader = true,
            SingleWriter = false
        });
        _shutdownTokenSource = new CancellationTokenSource();
        _processingLoop = ProcessActionsAsync(_shutdownTokenSource.Token);
    }

    public event EventHandler<DuxActionEventArgs>? StateChanged;

    public async ValueTask DispatchAsync<TAction>(TAction action, bool waitForCompletion = false, CancellationToken cancellationToken = default)
        where TAction : class, IDuxAction
    {
        var info = new ActionDispatchInfo<TAction>
        {
            Action = action,
            CancellationToken = cancellationToken,
            CompletionSource = new TaskCompletionSource<bool>()
        };

        await _actionChannel.Writer.WriteAsync(info, cancellationToken);
        if (waitForCompletion) await info.CompletionSource.Task;
    }

    public async ValueTask DisposeAsync()
    {
        _shutdownTokenSource.Cancel();
        await _processingLoop;
        _shutdownTokenSource.Dispose();
    }

    private async Task ProcessActionsAsync(CancellationToken cancellationToken)
    {
        try
        {
            await foreach (var action in _actionChannel.Reader.ReadAllAsync(cancellationToken))
            {
                try
                {
                    switch (action)
                    {
");

        // Generate switch cases for each action type
        foreach (var actionHandler in actionHandlers)
        {
            var actionType = actionHandler.Key;
            source.AppendLine($@"                        case ActionDispatchInfo<global::{actionType.ToDisplayString()}> info:
                            await ProcessActionCoreAsync(info, cancellationToken);
                            break;");
        }

        source.AppendLine(@"                        default:
                            throw new ArgumentException($""Unknown action type: {action.GetType()}"");
                    }
                    action.CompletionSource.SetResult(true);
                }
                catch (Exception ex)
                {
                    action.CompletionSource.SetException(ex);
                }
            }
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown
        }
    }

");

        // Declare partial methods for each action type
        foreach (var actionHandler in actionHandlers)
        {
            var actionType = actionHandler.Key;
            source.AppendLine($"    private partial ValueTask ProcessActionCoreAsync(ActionDispatchInfo<global::{actionType.ToDisplayString()}> actionInfo, CancellationToken cancellationToken);");
        }

        source.AppendLine(@"

    private interface IActionDispatchInfo
    {
        CancellationToken CancellationToken { get; }
        TaskCompletionSource<bool> CompletionSource { get; }
    }

    private sealed record ActionDispatchInfo<TAction> : IActionDispatchInfo 
        where TAction : class, IDuxAction
    {
        public required TAction Action { get; init; }
        public required CancellationToken CancellationToken { get; init; }
        public required TaskCompletionSource<bool> CompletionSource { get; init; }
    }
}");

        context.AddSource("DuxDispatcher.g.cs", source.ToString());

        // Generate individual handler files
        foreach (var actionHandler in actionHandlers)
        {
            var actionType = actionHandler.Key;
            var handlers = actionHandler.Value;

            // Group handlers by state
            var reducersByState = handlers
                .Where(h => !h.IsEffect)
                .GroupBy(h => h.StateType, SymbolEqualityComparer.Default)
                .ToList();

            var effects = handlers.Where(h => h.IsEffect).ToList();
            var hasEffects = effects.Any();

            var handlerSource = new StringBuilder($@"// <auto-generated/>

using System;
using System.Threading;
using System.Threading.Tasks;
using Microsoft.Extensions.DependencyInjection;

namespace Dux;

#nullable enable

internal partial class DuxDispatcher
{{
    private partial{(hasEffects ? " async" : "")} ValueTask ProcessActionCoreAsync(ActionDispatchInfo<global::{actionType.ToDisplayString()}> actionInfo, CancellationToken cancellationToken)
    {{
        using var scope = _serviceProvider.CreateScope();
        var eventArgs = new DuxActionEventArgs(actionInfo.Action, DateTimeOffset.UtcNow);
");

            // Handle reducers first, grouped by state
            foreach (var stateGroup in reducersByState)
            {
                var stateType = (INamedTypeSymbol)stateGroup.Key!;
                var safeStateTypeName = GetSafeTypeName(stateType);
                
                handlerSource.AppendLine($@"        var {safeStateTypeName.ToLowerInvariant()}Store = scope.ServiceProvider.GetRequiredService<IDuxStore<global::{stateType.ToDisplayString()}>>() as {safeStateTypeName}Store;
        var {safeStateTypeName.ToLowerInvariant()} = {safeStateTypeName.ToLowerInvariant()}Store!.Value;
");

                foreach (var reducer in stateGroup)
                {
                    handlerSource.AppendLine(reducer.IsStatic
                        ? $"        {safeStateTypeName.ToLowerInvariant()} = global::{reducer.ContainingType.ToDisplayString()}.{reducer.Method.Name}({safeStateTypeName.ToLowerInvariant()}, actionInfo.Action);"
                        : $"        {safeStateTypeName.ToLowerInvariant()} = scope.ServiceProvider.GetRequiredService<global::{reducer.ContainingType.ToDisplayString()}>().{reducer.Method.Name}({safeStateTypeName.ToLowerInvariant()}, actionInfo.Action);");
                }

                handlerSource.AppendLine($@"        {safeStateTypeName.ToLowerInvariant()}Store.UpdateState({safeStateTypeName.ToLowerInvariant()});
        {safeStateTypeName.ToLowerInvariant()}Store.RaiseStateChanged(eventArgs);
");
            }

            // Raise system-wide event if any reducers were called
            if (reducersByState.Any()) handlerSource.AppendLine("        StateChanged?.Invoke(this, eventArgs);");

            // Handle effects
            if (hasEffects)
            {
                handlerSource.AppendLine("\n        // Effects");
                handlerSource.AppendLine("        await Task.WhenAll(");

                for (var i = 0; i < effects.Count; i++)
                {
                    var effect = effects[i];
                    var isLast = i == effects.Count - 1;
                    
                    // Only append .AsTask() if the return type is ValueTask
                    var isValueTask = effect.Method.ReturnType.ToString().Contains("ValueTask");
                    
                    handlerSource.AppendLine($"            scope.ServiceProvider.GetRequiredService<global::{effect.ContainingType.ToDisplayString()}>().{effect.Method.Name}(actionInfo.Action{(effect.HasCancellationToken ? ", cancellationToken" : "")}){(isValueTask ? ".AsTask()" : "")}{(isLast ? "" : ",")}");
                }

                handlerSource.AppendLine("        );");
            }

            handlerSource.AppendLine(hasEffects ? "    }" : "\n        return ValueTask.CompletedTask;\n    }");
            handlerSource.AppendLine("}");

            context.AddSource($"Dux.DuxIncrementalGenerator.DispatchHandlers/{GetSafeTypeName(actionType)}Handler.g.cs", handlerSource.ToString());
        }
    }

    private static void GenerateStore(SourceProductionContext context, StateInfo stateInfo)
    {
        var safeTypeName = GetSafeTypeName(stateInfo.Type);
        var source = $@"// <auto-generated/>

using System;

namespace Dux;

#nullable enable

public class {safeTypeName}Store : IDuxStore<global::{stateInfo.Type.ToDisplayString()}>
{{
    private global::{stateInfo.Type.ToDisplayString()} _state;

    public {safeTypeName}Store()
    {{
        _state = new global::{stateInfo.Type.ToDisplayString()}();
    }}

    public global::{stateInfo.Type.ToDisplayString()} Value => _state;

    public event EventHandler<DuxActionEventArgs>? StateChanged;

    internal void UpdateState(global::{stateInfo.Type.ToDisplayString()} newState)
    {{
        _state = newState;
    }}

    internal void RaiseStateChanged(DuxActionEventArgs args)
    {{
        StateChanged?.Invoke(this, args);
    }}
}}";

        context.AddSource($"Dux.DuxIncrementalGenerator.StateStores/{safeTypeName}Store.g.cs", source);
    }

    private static void GenerateDependencyInjection(
        SourceProductionContext context,
        List<StateInfo> stateInfos,
        Dictionary<INamedTypeSymbol, List<ActionHandlerInfo>> actionHandlers)
    {
        var source = new StringBuilder(@"// <auto-generated/>

using Microsoft.Extensions.DependencyInjection;

namespace Dux;

public static class DuxServiceCollectionExtensions
{
    public static IServiceCollection AddDux(this IServiceCollection services)
    {
        services.AddSingleton<IDuxDispatcher, DuxDispatcher>();

");

        // Register stores only (not states)
        if (stateInfos.Any()) source.AppendLine("        // State stores");
        foreach (var stateInfo in stateInfos)
        {
            var safeTypeName = GetSafeTypeName(stateInfo.Type);
            source.AppendLine($"        services.AddSingleton<IDuxStore<global::{stateInfo.Type.ToDisplayString()}>, {safeTypeName}Store>();");
        }

        // Register reducers
        var reducers = actionHandlers.Values
            .SelectMany(h => h)
            .Where(h => !h.IsEffect)
            .GroupBy(h => h.ContainingType, SymbolEqualityComparer.Default)
            .Where(g => g.Any(h => !h.IsStatic)) // Only register types that have at least one non-static method
            .Select(g => g.Key)
            .ToList();

        if (reducers.Any()) source.AppendLine("\n        // Reducers (with non-static methods)");
        foreach (var reducer in reducers)
        {
            if (reducer is not null)
            {
                source.AppendLine($"        services.AddTransient<global::{reducer.ToDisplayString()}>();");
            }
        }

        // Register effects
        var effects = actionHandlers.Values
            .SelectMany(h => h)
            .Where(h => h.IsEffect)
            .Select(h => h.ContainingType)
            .Distinct(SymbolEqualityComparer.Default)
            .ToList();

        if (effects.Any()) source.AppendLine("\n        // Effects");
        foreach (var effect in effects)
        {
            if (effect is not null)
            {
                source.AppendLine($"        services.AddTransient<global::{effect.ToDisplayString()}>();");
            }
        }

        source.AppendLine(@"
        return services;
    }
}
");

        context.AddSource("DuxServiceCollectionExtensions.g.cs", source.ToString());
    }
} 