using Azure;
using Azure.Storage.Blobs;
using Azure.Storage.Blobs.Models;
using EdiX.Definition.Serialization;

namespace EdiX.Definition.Storage.Azure;

/// <summary>
/// An <see cref="IEdiDefinitionStore"/> that loads definitions from JSON blobs in Azure Blob Storage.
/// </summary>
/// <remarks>
/// Blob paths follow the same convention as <see cref="EdiDefinitionPath"/>:
/// <c>{DefinitionPrefix}/{dialect}/{releaseVersion}/{transactionType}.json</c>
/// where the container is specified by <see cref="AzureBlobDefinitionStoreOptions.ContainerName"/>.
/// </remarks>
public sealed class AzureBlobDefinitionStore : IEdiDefinitionStore
{
    private readonly AzureBlobDefinitionStoreOptions _options;
    private readonly BlobContainerClient _containerClient;

    /// <summary>
    /// Initializes a new <see cref="AzureBlobDefinitionStore"/> with the specified options.
    /// </summary>
    /// <param name="options">Store options, including connection details and container name.</param>
    /// <exception cref="ArgumentException">
    /// Thrown when neither <see cref="AzureBlobDefinitionStoreOptions.ConnectionString"/> nor
    /// <see cref="AzureBlobDefinitionStoreOptions.ServiceUri"/> is configured.
    /// </exception>
    public AzureBlobDefinitionStore(AzureBlobDefinitionStoreOptions options)
        : this(options, containerClient: null)
    {
    }

    /// <summary>
    /// Initializes a new <see cref="AzureBlobDefinitionStore"/> with a pre-constructed container client.
    /// Intended for testing.
    /// </summary>
    /// <param name="options">Store options.</param>
    /// <param name="containerClient">A pre-constructed <see cref="BlobContainerClient"/>.</param>
    internal AzureBlobDefinitionStore(AzureBlobDefinitionStoreOptions options, BlobContainerClient? containerClient)
    {
        ArgumentNullException.ThrowIfNull(options);
        _options = options;
        _containerClient = containerClient ?? CreateContainerClient(options);
    }

    /// <inheritdoc />
    public async Task<EdiTransactionDefinition?> LoadAsync(
        EdiDefinitionKey key,
        CancellationToken cancellationToken = default)
    {
        string blobPath = BuildBlobPath(EdiDefinitionPath.ForKey(key));
        BlobClient blobClient = _containerClient.GetBlobClient(blobPath);

        try
        {
            Response<BlobDownloadStreamingResult> response =
                await blobClient.DownloadStreamingAsync(cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

            await using Stream stream = response.Value.Content;
            return await EdiDefinitionSerializer.DeserializeFromStreamAsync(stream, cancellationToken)
                .ConfigureAwait(false);
        }
        catch (RequestFailedException ex) when (ex.Status == 404)
        {
            return null;
        }
    }

    /// <inheritdoc />
    public async Task<IReadOnlyList<EdiTransactionDefinition>> LoadAllAsync(
        CancellationToken cancellationToken = default)
    {
        string prefix = string.IsNullOrEmpty(_options.DefinitionPrefix)
            ? string.Empty
            : _options.DefinitionPrefix.TrimEnd('/') + "/";

        var definitions = new List<EdiTransactionDefinition>();

        await foreach (BlobItem blobItem in _containerClient
            .GetBlobsAsync(prefix: prefix, cancellationToken: cancellationToken)
            .ConfigureAwait(false))
        {
            if (!blobItem.Name.EndsWith(".json", StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            BlobClient blobClient = _containerClient.GetBlobClient(blobItem.Name);
            Response<BlobDownloadStreamingResult> response =
                await blobClient.DownloadStreamingAsync(cancellationToken: cancellationToken)
                    .ConfigureAwait(false);

            await using Stream stream = response.Value.Content;
            EdiTransactionDefinition definition = await EdiDefinitionSerializer
                .DeserializeFromStreamAsync(stream, cancellationToken)
                .ConfigureAwait(false);

            definitions.Add(definition);
        }

        return definitions;
    }

    private string BuildBlobPath(string relativePath)
    {
        if (string.IsNullOrEmpty(_options.DefinitionPrefix))
        {
            // relativePath is already "edi-definitions/X12/004010/850.json";
            // strip the leading "edi-definitions/" folder since it's the container itself
            return relativePath;
        }

        // Replace the "edi-definitions" folder in the relative path with the configured prefix
        // to support custom prefix structures.
        string withoutRoot = relativePath.StartsWith("edi-definitions/", StringComparison.Ordinal)
            ? relativePath["edi-definitions/".Length..]
            : relativePath;

        return _options.DefinitionPrefix.TrimEnd('/') + "/" + withoutRoot;
    }

    private static BlobContainerClient CreateContainerClient(AzureBlobDefinitionStoreOptions options)
    {
        if (!string.IsNullOrEmpty(options.ConnectionString))
        {
            return new BlobContainerClient(options.ConnectionString, options.ContainerName);
        }

        if (options.ServiceUri != null && options.Credential != null)
        {
            var serviceClient = new BlobServiceClient(options.ServiceUri, options.Credential);
            return serviceClient.GetBlobContainerClient(options.ContainerName);
        }

        throw new ArgumentException(
            $"Either {nameof(AzureBlobDefinitionStoreOptions.ConnectionString)} or both " +
            $"{nameof(AzureBlobDefinitionStoreOptions.ServiceUri)} and " +
            $"{nameof(AzureBlobDefinitionStoreOptions.Credential)} must be configured.",
            nameof(options));
    }
}
