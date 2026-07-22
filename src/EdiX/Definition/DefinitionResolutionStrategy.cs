namespace EdiX.Definition;

/// <summary>
/// Defines strategies for resolving definition keys when exact matches are not found.
/// </summary>
public enum DefinitionResolutionStrategy
{
    /// <summary>
    /// Only return definitions with exact key matches.
    /// </summary>
    ExactOnly,
    
    /// <summary>
    /// If exact match fails, find the latest release matching the transaction type, dialect, and version.
    /// </summary>
    LatestMatchingVersion,
    
    /// <summary>
    /// Match any version/release for the transaction type and dialect.
    /// </summary>
    AnyVersion
}