namespace EdiX.Definition.Storage.FileSystem;

/// <summary>
/// Configuration options for <see cref="FileSystemDefinitionStore"/>.
/// </summary>
public sealed class FileSystemDefinitionStoreOptions
{
    /// <summary>
    /// Gets or sets the root directory under which definition files are located.
    /// The store looks for files at: <c>{RootPath}/edi-definitions/{dialect}/{releaseVersion}/{transactionType}.json</c>
    /// </summary>
    /// <example>
    /// Setting <see cref="RootPath"/> to <c>/var/edi</c> will load X12 850 v004010 from
    /// <c>/var/edi/edi-definitions/X12/004010/850.json</c>.
    /// </example>
    public string RootPath { get; set; } = Directory.GetCurrentDirectory();
}
