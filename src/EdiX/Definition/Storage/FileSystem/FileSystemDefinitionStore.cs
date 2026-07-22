using EdiX.Definition.Serialization;

namespace EdiX.Definition.Storage.FileSystem;

/// <summary>
/// An <see cref="IEdiDefinitionStore"/> that loads definitions from JSON files on the local filesystem.
/// </summary>
/// <remarks>
/// Definition files are expected at:
/// <c>{RootPath}/edi-definitions/{dialect}/{releaseVersion}/{transactionType}.json</c>
/// </remarks>
public sealed class FileSystemDefinitionStore : IEdiDefinitionStore
{
    private readonly FileSystemDefinitionStoreOptions _options;

    /// <summary>
    /// Initializes a new <see cref="FileSystemDefinitionStore"/> with the specified options.
    /// </summary>
    /// <param name="options">Store options, including the root directory path.</param>
    public FileSystemDefinitionStore(FileSystemDefinitionStoreOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
    }

    /// <inheritdoc />
    public async Task<EdiTransactionDefinition?> LoadAsync(
        EdiDefinitionKey key,
        CancellationToken cancellationToken = default)
    {
        string relativePath = EdiDefinitionPath.ForKey(key);
        string fullPath = Path.Combine(_options.RootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(fullPath))
        {
            return null;
        }

        await using FileStream stream = new(fullPath, FileMode.Open, FileAccess.Read, FileShare.Read,
            bufferSize: 4096, useAsync: true);
        return await EdiDefinitionSerializer.DeserializeFromStreamAsync(stream, cancellationToken)
            .ConfigureAwait(false);
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EdiTransactionDefinition>> LoadAllAsync(
        CancellationToken cancellationToken = default)
    {
        string searchRoot = Path.Combine(_options.RootPath, "edi-definitions");

        if (!Directory.Exists(searchRoot))
        {
            return Array.Empty<EdiTransactionDefinition>();
        }

        string[] files = Directory.GetFiles(searchRoot, "*.json", SearchOption.AllDirectories);
        var definitions = new List<EdiTransactionDefinition>(files.Length);

        foreach (string file in files)
        {
            cancellationToken.ThrowIfCancellationRequested();

            await using FileStream stream = new(file, FileMode.Open, FileAccess.Read, FileShare.Read,
                bufferSize: 4096, useAsync: true);

            EdiTransactionDefinition definition = await EdiDefinitionSerializer
                .DeserializeFromStreamAsync(stream, cancellationToken)
                .ConfigureAwait(false);

            definitions.Add(definition);
        }

        return definitions;
    }
}
