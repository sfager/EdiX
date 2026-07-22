using System.Text.Json.Serialization;

namespace EdiX.Definition.Serialization.Dto;

/// <summary>
/// JSON DTO for EdiSegmentDefinition.
/// </summary>
public sealed class EdiSegmentDefinitionDto
{
    /// <summary>Segment identifier (e.g., "BEG", "REF").</summary>
    [JsonPropertyName("id")]
    public string Id { get; set; } = string.Empty;

    /// <summary>Human-readable description of the segment.</summary>
    [JsonPropertyName("description")]
    public string Description { get; set; } = string.Empty;

    /// <summary>Usage requirement: "Mandatory", "Optional", or "NotUsed".</summary>
    [JsonPropertyName("usage")]
    public string Usage { get; set; } = "Optional";

    /// <summary>Maximum number of times this segment can repeat.</summary>
    [JsonPropertyName("maxRepeat")]
    public int MaxRepeat { get; set; } = 1;

    /// <summary>Element definitions for this segment.</summary>
    [JsonPropertyName("elements")]
    public List<EdiElementDefinitionDto> Elements { get; set; } = new();
}
