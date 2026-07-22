namespace EdiX.Definition.Serialization;

/// <summary>
/// Extension methods for populating <see cref="EdiDefinitionRegistry"/> from an <see cref="IEdiDefinitionStore"/>.
/// </summary>
public static class EdiDefinitionRegistryExtensions
{
    /// <summary>
    /// Loads all definitions from the store and returns a new registry containing them.
    /// </summary>
    /// <param name="registry">The registry to extend.</param>
    /// <param name="store">The definition store to load from.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// A new <see cref="EdiDefinitionRegistry"/> that includes all definitions loaded from <paramref name="store"/>
    /// in addition to those already in <paramref name="registry"/>.
    /// </returns>
    public static async Task<EdiDefinitionRegistry> WithStoreAsync(
        this EdiDefinitionRegistry registry,
        IEdiDefinitionStore store,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(registry);
        ArgumentNullException.ThrowIfNull(store);

        IReadOnlyList<EdiTransactionDefinition> definitions =
            await store.LoadAllAsync(cancellationToken).ConfigureAwait(false);

        return registry.WithDefinitions(definitions);
    }
}
