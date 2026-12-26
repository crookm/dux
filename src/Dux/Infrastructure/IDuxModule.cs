using System.ComponentModel;

namespace Dux.Infrastructure;

/// <summary>
/// Registers the states, reducers and effects of one assembly. Implemented by generated code.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public interface IDuxModule
{
    /// <summary>
    /// Adds the contents of this module to the builder.
    /// </summary>
    /// <param name="builder">The builder to add to.</param>
    void Register(DuxModuleBuilder builder);
}
