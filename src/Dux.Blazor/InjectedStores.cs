using System.Collections.Concurrent;
using System.Diagnostics.CodeAnalysis;
using System.Reflection;
using Microsoft.AspNetCore.Components;

namespace Dux.Blazor;

/// <summary>
/// Finds the stores that Blazor injected into a component.
/// </summary>
internal static class InjectedStores
{
    private static readonly ConcurrentDictionary<Type, PropertyInfo[]> Properties = new();

    public static IEnumerable<IDuxStore> Get(IComponent component)
    {
        foreach (var property in Properties.GetOrAdd(component.GetType(), FindProperties))
        {
            if (property.GetValue(component) is IDuxStore store) yield return store;
        }
    }

    [UnconditionalSuppressMessage(
        "Trimming",
        "IL2070:DynamicallyAccessedMembers",
        Justification = "Blazor preserves the members of all component types, as it finds injected properties the same way.")]
    [UnconditionalSuppressMessage("Trimming", "IL2075:DynamicallyAccessedMembers", Justification = "See above.")]
    private static PropertyInfo[] FindProperties(Type componentType)
    {
        var properties = new List<PropertyInfo>();

        // Private properties of base classes are only found by going through each class separately.
        for (var type = componentType; type is not null && type != typeof(DuxComponent); type = type.BaseType)
        {
            properties.AddRange(type
                .GetProperties(BindingFlags.Instance | BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                .Where(static property => typeof(IDuxStore).IsAssignableFrom(property.PropertyType) && property.IsDefined(typeof(InjectAttribute))));
        }

        return [.. properties];
    }
}
