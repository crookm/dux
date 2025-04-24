using Microsoft.CodeAnalysis;

namespace Dux.Models;

/// <summary>
/// Represents information about a state type.
/// </summary>
internal sealed class StateInfo
{
    public StateInfo(INamedTypeSymbol type)
    {
        Type = type;
        Reducers = new List<ActionHandlerInfo>();
    }

    public INamedTypeSymbol Type { get; }
    public List<ActionHandlerInfo> Reducers { get; }
} 