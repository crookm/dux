using Microsoft.CodeAnalysis;

namespace Dux.Models;

/// <summary>
/// Represents information about a method that handles an action.
/// </summary>
internal sealed class ActionHandlerInfo
{
    public ActionHandlerInfo(
        INamedTypeSymbol containingType,
        IMethodSymbol method,
        INamedTypeSymbol actionType,
        bool hasCancellationToken,
        bool isEffect,
        INamedTypeSymbol? stateType = null)
    {
        ContainingType = containingType;
        Method = method;
        ActionType = actionType;
        HasCancellationToken = hasCancellationToken;
        IsEffect = isEffect;
        StateType = stateType;
        IsStatic = method.IsStatic;
    }

    public INamedTypeSymbol ContainingType { get; }
    public IMethodSymbol Method { get; }
    public INamedTypeSymbol ActionType { get; }
    public bool HasCancellationToken { get; }
    public bool IsEffect { get; }
    public INamedTypeSymbol? StateType { get; }
    public bool IsStatic { get; }
} 