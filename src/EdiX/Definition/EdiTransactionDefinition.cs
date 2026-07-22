using System.Collections.Immutable;

namespace EdiX.Definition;

/// <summary>
/// Represents the definition for a complete EDI transaction set or message.
/// </summary>
public sealed class EdiTransactionDefinition
{
    /// <summary>
    /// Gets the unique definition key identifying this transaction definition.
    /// </summary>
    public EdiDefinitionKey Key { get; }
    
    /// <summary>
    /// Gets the human-readable description of this transaction type.
    /// </summary>
    public string Description { get; }
    
    /// <summary>
    /// Gets the hierarchical loop definitions for this transaction.
    /// </summary>
    public ImmutableArray<EdiLoopDefinition> Loops { get; }
    
    /// <summary>
    /// Gets the flat segment definitions for this transaction.
    /// </summary>
    public ImmutableArray<EdiSegmentDefinition> Segments { get; }

    /// <summary>
    /// Initializes a new transaction definition.
    /// </summary>
    /// <param name="key">The definition key.</param>
    /// <param name="description">The description.</param>
    /// <param name="loops">The loop definitions.</param>
    /// <param name="segments">The segment definitions.</param>
    public EdiTransactionDefinition(
        EdiDefinitionKey key,
        string description,
        ImmutableArray<EdiLoopDefinition> loops,
        ImmutableArray<EdiSegmentDefinition> segments)
    {
        Key = key;
        Description = description;
        Loops = loops;
        Segments = segments;
    }
}