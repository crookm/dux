using System.Collections.Concurrent;

namespace Dux.Internal;

/// <summary>
/// Everything that was registered. Immutable, and shared by all dispatchers of a service provider.
/// </summary>
internal sealed class DuxRegistry
{
    private readonly Dictionary<Type, StateDefinition> _states;
    private readonly ReducerDefinition[] _reducers;
    private readonly EffectDefinition[] _effects;

    private readonly ConcurrentDictionary<Type, ActionPlan> _plans = new();
    private readonly Func<Type, ActionPlan> _createPlan;

    public DuxRegistry(IReadOnlyDictionary<Type, StateDefinition> states, ReducerDefinition[] reducers, EffectDefinition[] effects)
    {
        _states = new Dictionary<Type, StateDefinition>(states);
        _reducers = reducers;
        _effects = effects;
        _createPlan = CreatePlan;

        foreach (var reducer in reducers)
        {
            if (!_states.ContainsKey(reducer.StateType))
            {
                throw new InvalidOperationException($"{reducer.StateType} has reducers, but was not registered as a state.");
            }
        }
    }

    public int GetStoreIndex(Type stateType) => _states[stateType].Index;

    public DuxStore[] CreateStores()
    {
        var stores = new DuxStore[_states.Count];
        foreach (var state in _states.Values) stores[state.Index] = state.CreateStore();
        return stores;
    }

    /// <summary>
    /// Gets what needs to happen for an action type.
    /// </summary>
    public ActionPlan GetPlan(Type actionType)
        => _plans.TryGetValue(actionType, out var plan) ? plan : _plans.GetOrAdd(actionType, _createPlan);

    private ActionPlan CreatePlan(Type actionType)
    {
        var reducers = Array.FindAll(_reducers, reducer => reducer.ActionType.IsAssignableFrom(actionType));
        var storeIndexes = Array.ConvertAll(reducers, reducer => GetStoreIndex(reducer.StateType));

        return new ActionPlan(
            reducers,
            storeIndexes,
            [.. storeIndexes.Distinct()],
            Array.FindAll(_effects, effect => effect.ActionType.IsAssignableFrom(actionType)));
    }
}

/// <summary>
/// The reducers and effects that handle an action type.
/// </summary>
/// <param name="Reducers">The reducers to run, in order.</param>
/// <param name="ReducerStores">The store of each reducer.</param>
/// <param name="AffectedStores">The distinct values of <paramref name="ReducerStores"/>.</param>
/// <param name="Effects">The effects to run.</param>
internal sealed record ActionPlan(
    ReducerDefinition[] Reducers,
    int[] ReducerStores,
    int[] AffectedStores,
    EffectDefinition[] Effects);
