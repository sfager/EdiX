namespace EdiX.Definition.Serialization;

/// <summary>
/// Abstraction for loading EDI definitions from an external storage source.
/// </summary>
public interface IEdiDefinitionStore
{
    /// <summary>
    /// Loads a single definition by its key.
    /// </summary>
    /// <param name="key">The definition key to look up.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>
    /// The definition if found; <see langword="null"/> if no file exists for the given key.
    /// </returns>
    Task<EdiTransactionDefinition?> LoadAsync(
        EdiDefinitionKey key,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Loads all definitions available in this store.
    /// </summary>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>All definitions that could be successfully loaded.</returns>
    Task<IReadOnlyList<EdiTransactionDefinition>> LoadAllAsync(
        CancellationToken cancellationToken = default);
}
