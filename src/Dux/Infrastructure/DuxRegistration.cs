using System.ComponentModel;
using Dux.Internal;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Dux.Infrastructure;

/// <summary>
/// The implementation behind the generated <c>AddDux</c> extension method.
/// </summary>
[EditorBrowsable(EditorBrowsableState.Never)]
public static class DuxRegistration
{
    /// <summary>
    /// Registers Dux and the given modules. May be called repeatedly: known modules are skipped, new ones are added.
    /// </summary>
    /// <param name="services">The service collection to add to.</param>
    /// <param name="configure">Configures the options.</param>
    /// <param name="modules">The modules to register.</param>
    public static IServiceCollection AddDux(IServiceCollection services, Action<DuxOptions>? configure, params IDuxModule[] modules)
    {
        ArgumentNullException.ThrowIfNull(services);

        var builder = GetOrAddBuilder(services, configure);
        builder.AddModules(services, modules);
        return services;
    }

    private static DuxModuleBuilder GetOrAddBuilder(IServiceCollection services, Action<DuxOptions>? configure)
    {
        var existing = services
            .FirstOrDefault(static descriptor => descriptor.ServiceType == typeof(DuxModuleBuilder))?
            .ImplementationInstance as DuxModuleBuilder;

        var options = new DuxOptions { Lifetime = existing?.Lifetime ?? ServiceLifetime.Scoped };
        configure?.Invoke(options);

        if (options.Lifetime is not (ServiceLifetime.Scoped or ServiceLifetime.Singleton))
        {
            throw new ArgumentException($"Dux does not support the {options.Lifetime} lifetime.", nameof(configure));
        }

        if (existing is not null)
        {
            return options.Lifetime == existing.Lifetime
                ? existing
                : throw new InvalidOperationException(
                    $"Dux was already added with the {existing.Lifetime} lifetime, and cannot be added again as {options.Lifetime}.");
        }

        var builder = new DuxModuleBuilder(options.Lifetime);
        services.AddSingleton(builder);
        services.AddSingleton(static provider => provider.GetRequiredService<DuxModuleBuilder>().Build());
        services.Add(new ServiceDescriptor(typeof(DuxDispatcher), typeof(DuxDispatcher), options.Lifetime));
        services.Add(new ServiceDescriptor(
            typeof(IDuxDispatcher),
            static provider => provider.GetRequiredService<DuxDispatcher>(),
            options.Lifetime));
        services.TryAdd(new ServiceDescriptor(typeof(IDuxExceptionHandler), typeof(LoggingExceptionHandler), options.Lifetime));
        return builder;
    }
}
