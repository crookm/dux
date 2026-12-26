namespace Dux.Generator.Models;

/// <summary>
/// What one type contributes to the module. All type names are fully qualified.
/// </summary>
/// <param name="Name">The type.</param>
/// <param name="NeedsInstance">Whether any handler is an instance method, so that the type needs to be a service.</param>
/// <param name="States">The states to register: the type itself, or states from other assemblies that it reduces.</param>
internal sealed record TypeModel(
    string Name,
    bool NeedsInstance,
    EquatableArray<string> States,
    EquatableArray<ReducerModel> Reducers,
    EquatableArray<EffectModel> Effects);

/// <param name="Target">The type declaring the method.</param>
internal sealed record ReducerModel(string Target, string Method, bool IsStatic, string State, string Action);

/// <param name="Target">The type declaring the method.</param>
internal sealed record EffectModel(string Target, string Method, bool IsStatic, string Action, bool AcceptsToken, EffectResult Result);

internal enum EffectResult
{
    Void,
    Task,
    ValueTask,
    GenericValueTask
}
