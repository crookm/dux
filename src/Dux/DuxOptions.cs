using Microsoft.Extensions.DependencyInjection;

namespace Dux;

/// <summary>
/// Configures Dux.
/// </summary>
public sealed class DuxOptions
{
    /// <summary>
    /// Gets or sets the lifetime of the dispatcher, stores, reducers and effects.
    /// </summary>
    /// <remarks>
    /// The default, <see cref="ServiceLifetime.Scoped"/>, gives every Blazor Server circuit its own state, and is
    /// equivalent to a singleton in Blazor WebAssembly. Use <see cref="ServiceLifetime.Singleton"/> to share a single
    /// state across the whole process. <see cref="ServiceLifetime.Transient"/> is not supported.
    /// </remarks>
    public ServiceLifetime Lifetime { get; set; } = ServiceLifetime.Scoped;
}
