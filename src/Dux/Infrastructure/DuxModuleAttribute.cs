using System.ComponentModel;

namespace Dux.Infrastructure;

/// <summary>
/// Points to the module of an assembly, so that assemblies referencing it can find it. Applied by generated code.
/// </summary>
/// <param name="moduleType">The type implementing <see cref="IDuxModule"/>.</param>
[AttributeUsage(AttributeTargets.Assembly)]
[EditorBrowsable(EditorBrowsableState.Never)]
public sealed class DuxModuleAttribute(Type moduleType) : Attribute
{
    /// <summary>
    /// Gets the type implementing <see cref="IDuxModule"/>.
    /// </summary>
    public Type ModuleType { get; } = moduleType;
}
