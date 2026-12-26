using System.ComponentModel;
using System.Diagnostics.CodeAnalysis;
using Dux.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dux.Infrastructure;

/// <summary>
/// Collects the states, reducers and effects of all modules. Called by generated code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class DuxModuleBuilder
{
    private readonly HashSet<Type> _modules = [];
    private readonly Dictionary<Type, StateDefinition> _states = [];
    private readonly List<ReducerDefinition> _reducers = [];
    private readonly List<EffectDefinition> _effects = [];

    internal DuxModuleBuilder(ServiceLifetime lifetime) => Lifetime = lifetime;

    internal ServiceLifetime Lifetime { get; }

    // Only set while modules are being added; the builder itself outlives the service collection.
    private IServiceCollection? Services { get; set; }

    internal void AddModules(IServiceCollection services, ReadOnlySpan<IDuxModule> modules)
    {
        Services = services;
        foreach (var module in modules)
        {
            if (_modules.Add(module.GetType())) module.Register(this);
        }

        Services = null;
    }

    /// <summary>
    /// Adds a state. Adding the same state more than once has no effect.
    /// </summary>
    /// <param name="createInitialState">Creates the initial state.</param>
    public void AddState<TState>(Func<TState> createInitialState)
        where TState : class, IDuxState
    {
        if (!_states.TryAdd(typeof(TState), new StateDefinition<TState>(_states.Count, createInitialState))) return;

        Services!.Add(new ServiceDescriptor(
            typeof(IDuxStore<TState>),
            static services => services.GetRequiredService<DuxDispatcher>().GetStore<TState>(),
            Lifetime));
    }

    /// <summary>
    /// Adds a class with instance methods to the service collection.
    /// </summary>
    public void AddHandler<[DynamicallyAccessedMembers(DynamicallyAccessedMemberTypes.PublicConstructors)] THandler>()
        where THandler : class
        => Services!.TryAdd(new ServiceDescriptor(typeof(THandler), typeof(THandler), Lifetime));

    /// <summary>
    /// Adds a reducer.
    /// </summary>
    /// <param name="reduce">Creates the new state.</param>
    public void AddReducer<TState, TAction>(Func<IServiceProvider, TState, TAction, TState> reduce)
        where TState : class, IDuxState
        where TAction : IDuxAction
        => _reducers.Add(new ReducerDefinition<TState, TAction>(reduce));

    /// <summary>
    /// Adds an effect.
    /// </summary>
    /// <param name="run">Starts the effect.</param>
    public void AddEffect<TAction>(Func<IServiceProvider, TAction, CancellationToken, ValueTask> run)
        where TAction : IDuxAction
        => _effects.Add(new EffectDefinition<TAction>(run));

    internal DuxRegistry Build() => new(_states, [.. _reducers], [.. _effects]);
}
