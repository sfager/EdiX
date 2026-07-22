using System.Text.Json.Serialization;

namespace EdiX.Definition.Serialization.Dto;

/// <summary>
/// JSON DTO for EdiTransactionDefinition — the root object in each definition file.
/// </summary>
public sealed class EdiTransactionDefinitionDto
{
    /// <summary>Definition key identifying this transaction type.</summary>
    [JsonPropertyName("key")]
    public EdiDefinitionKeyDto Key { get; set; } = new();

    /// <summary>Human-readable description (e.g., "Purchase Order").</summary>
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Hierarchical loop definitions for this transaction.</summary>
    [JsonPropertyName("loops")]
    public List<EdiLoopDefinitionDto> Loops { get; set; } = new();

    /// <summary>Flat segment definitions for this transaction.</summary>
    [JsonPropertyName("segments")]
    public List<EdiSegmentDefinitionDto> Segments { get; set; } = new();
}
