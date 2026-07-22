using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

using EdiX.Definition;
using EdiX.Definition.Serialization;
using EdiX.Definition.Storage.Azure;
using EdiX.Definition.Storage.FileSystem;
using EdiX.Validation;

namespace EdiX.Extensions.DependencyInjection;

/// <summary>
/// Extension methods for registering EDI services with dependency injection.
/// </summary>
public static class EdiServiceCollectionExtensions
{
    /// <summary>
    /// Adds EDI services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEdi(
        this IServiceCollection services,
        Action<EdiOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Register options
        if (configure != null)
        {
            services.Configure(configure);
        }
        else
        {
            services.Configure<EdiOptions>(_ => { });
        }

        // Register definition registry as singleton
        services.TryAddSingleton(sp =>
        {
            var options = sp.GetRequiredService<IOptions<EdiOptions>>();
            return options.Value.DefinitionRegistry;
        });

        return services;
    }

    /// <summary>
    /// Adds EDI validation services to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration action.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEdiValidation(
        this IServiceCollection services,
        Action<EdiValidatorOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        // Ensure base EDI services are registered
        services.AddEdi();

        // Register validator options
        if (configure != null)
        {
            services.Configure(configure);
        }
        else
        {
            services.Configure<EdiValidatorOptions>(_ => { });
        }

        // Register validator as singleton
        services.TryAddSingleton<EdiValidator>(sp =>
        {
            var options = sp.GetRequiredService<IOptions<EdiValidatorOptions>>();
            return EdiValidator.Create(options.Value);
        });

        return services;
    }

    /// <summary>
    /// Adds a custom definition registry to the service collection.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Configuration action to build the registry.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEdiDefinitionRegistry(
        this IServiceCollection services,
        Action<EdiDefinitionRegistry> configure)
    {
        ArgumentNullException.ThrowIfNull(services);
        ArgumentNullException.ThrowIfNull(configure);

        // Start with default registry and apply configuration
        var registry = EdiDefinitionRegistry.Default;
        configure(registry);

        services.TryAddSingleton(registry);

        return services;
    }

    /// <summary>
    /// Adds a filesystem-backed definition store and registers it as <see cref="IEdiDefinitionStore"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration for filesystem definition store options.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEdiFileSystemDefinitionStore(
        this IServiceCollection services,
        Action<FileSystemDefinitionStoreOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new FileSystemDefinitionStoreOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton<FileSystemDefinitionStore>();
        services.TryAddSingleton<IEdiDefinitionStore>(sp => sp.GetRequiredService<FileSystemDefinitionStore>());

        return services;
    }

    /// <summary>
    /// Adds an Azure Blob Storage-backed definition store and registers it as <see cref="IEdiDefinitionStore"/>.
    /// </summary>
    /// <param name="services">The service collection.</param>
    /// <param name="configure">Optional configuration for Azure blob definition store options.</param>
    /// <returns>The service collection for chaining.</returns>
    public static IServiceCollection AddEdiAzureBlobDefinitionStore(
        this IServiceCollection services,
        Action<AzureBlobDefinitionStoreOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(services);

        var options = new AzureBlobDefinitionStoreOptions();
        configure?.Invoke(options);

        services.TryAddSingleton(options);
        services.TryAddSingleton<AzureBlobDefinitionStore>();
        services.TryAddSingleton<IEdiDefinitionStore>(sp => sp.GetRequiredService<AzureBlobDefinitionStore>());

        return services;
    }
}
