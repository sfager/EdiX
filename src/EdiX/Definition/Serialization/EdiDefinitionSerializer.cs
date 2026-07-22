using System.Collections.Immutable;
using System.Text.Json;
using EdiX.Definition.Serialization.Dto;

namespace EdiX.Definition.Serialization;

/// <summary>
/// Serializes and deserializes <see cref="EdiTransactionDefinition"/> to and from JSON.
/// </summary>
public static class EdiDefinitionSerializer
{
    private static readonly JsonSerializerOptions _options = new()
    {
        WriteIndented = true,
        PropertyNameCaseInsensitive = true
    };

    /// <summary>
    /// Serializes a definition to a JSON string.
    /// </summary>
    /// <param name="definition">The definition to serialize.</param>
    /// <returns>JSON string representation.</returns>
    public static string Serialize(EdiTransactionDefinition definition)
    {
        ArgumentNullException.ThrowIfNull(definition);
        EdiTransactionDefinitionDto dto = ToDto(definition);
        return JsonSerializer.Serialize(dto, _options);
    }

    /// <summary>
    /// Deserializes a definition from a JSON string.
    /// </summary>
    /// <param name="json">The JSON string.</param>
    /// <returns>The deserialized definition.</returns>
    /// <exception cref="JsonException">Thrown if the JSON is invalid or missing required fields.</exception>
    public static EdiTransactionDefinition Deserialize(string json)
    {
        ArgumentNullException.ThrowIfNull(json);
        EdiTransactionDefinitionDto? dto = JsonSerializer.Deserialize<EdiTransactionDefinitionDto>(json, _options);
        if (dto == null)
        {
            throw new JsonException("JSON deserialized to null — the input may be empty or 'null'.");
        }
        return FromDto(dto);
    }

    /// <summary>
    /// Asynchronously deserializes a definition from a stream.
    /// </summary>
    /// <param name="stream">The JSON stream.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The deserialized definition.</returns>
    /// <exception cref="JsonException">Thrown if the JSON is invalid or missing required fields.</exception>
    public static async Task<EdiTransactionDefinition> DeserializeFromStreamAsync(
        Stream stream,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(stream);
        EdiTransactionDefinitionDto? dto = await JsonSerializer
            .DeserializeAsync<EdiTransactionDefinitionDto>(stream, _options, cancellationToken)
            .ConfigureAwait(false);
        if (dto == null)
        {
            throw new JsonException("JSON stream deserialized to null — the input may be empty or 'null'.");
        }
        return FromDto(dto);
    }

    private static EdiTransactionDefinitionDto ToDto(EdiTransactionDefinition definition)
    {
        return new EdiTransactionDefinitionDto
        {
            Key = KeyToDto(definition.Key),
            Description = definition.Description,
            Loops = definition.Loops.Select(LoopToDto).ToList(),
            Segments = definition.Segments.Select(SegmentToDto).ToList()
        };
    }

    private static EdiDefinitionKeyDto KeyToDto(EdiDefinitionKey key)
    {
        return new EdiDefinitionKeyDto
        {
            Dialect = key.Dialect.ToString(),
            TransactionType = key.TransactionType,
            Version = key.Version,
            Release = key.Release,
            ControllingAgency = key.ControllingAgency,
            AssociationCode = key.AssociationCode
        };
    }

    private static EdiLoopDefinitionDto LoopToDto(EdiLoopDefinition loop)
    {
        return new EdiLoopDefinitionDto
        {
            LoopId = loop.LoopId,
            TriggerSegmentId = loop.TriggerSegmentId,
            MaxRepeat = loop.MaxRepeat,
            SegmentIds = loop.SegmentIds.ToList(),
            ChildLoops = loop.ChildLoops.Select(LoopToDto).ToList()
        };
    }

    private static EdiSegmentDefinitionDto SegmentToDto(EdiSegmentDefinition segment)
    {
        return new EdiSegmentDefinitionDto
        {
            Id = segment.Id,
            Description = segment.Description,
            Usage = segment.Usage.ToString(),
            MaxRepeat = segment.MaxRepeat,
            Elements = segment.Elements.Select(ElementToDto).ToList()
        };
    }

    private static EdiElementDefinitionDto ElementToDto(EdiElementDefinition element)
    {
        return new EdiElementDefinitionDto
        {
            Position = element.Position,
            Name = element.Name,
            Usage = element.Usage.ToString(),
            DataType = element.DataType.ToString(),
            MinLength = element.MinLength,
            MaxLength = element.MaxLength,
            AllowedValues = element.AllowedValues?.ToList(),
            Conditions = element.Conditions?.Select(ConditionToDto).ToList()
        };
    }

    private static EdiConditionRuleDto ConditionToDto(EdiConditionRule rule)
    {
        return new EdiConditionRuleDto
        {
            ConditionType = rule.Type.ToString(),
            Positions = rule.ElementPositions.ToList()
        };
    }

    private static EdiTransactionDefinition FromDto(EdiTransactionDefinitionDto dto)
    {
        return new EdiTransactionDefinition(
            key: KeyFromDto(dto.Key),
            description: dto.Description,
            loops: dto.Loops.Select(LoopFromDto).ToImmutableArray(),
            segments: dto.Segments.Select(SegmentFromDto).ToImmutableArray());
    }

    private static EdiDefinitionKey KeyFromDto(EdiDefinitionKeyDto dto)
    {
        if (!Enum.TryParse<EdiDialect>(dto.Dialect, ignoreCase: true, out var dialect))
        {
            throw new JsonException($"Unknown dialect '{dto.Dialect}'. Expected 'X12' or 'Edifact'.");
        }

        return dialect == EdiDialect.X12
            ? EdiDefinitionKey.ForX12(dto.TransactionType, dto.Version, dto.Release)
            : EdiDefinitionKey.ForEdifact(
                dto.TransactionType,
                dto.Version,
                dto.Release,
                dto.ControllingAgency ?? "UN",
                dto.AssociationCode);
    }

    private static EdiLoopDefinition LoopFromDto(EdiLoopDefinitionDto dto)
    {
        return new EdiLoopDefinition(
            loopId: dto.LoopId,
            triggerSegmentId: dto.TriggerSegmentId,
            maxRepeat: dto.MaxRepeat,
            segmentIds: dto.SegmentIds.ToImmutableArray(),
            childLoops: dto.ChildLoops.Select(LoopFromDto).ToImmutableArray());
    }

    private static EdiSegmentDefinition SegmentFromDto(EdiSegmentDefinitionDto dto)
    {
        return new EdiSegmentDefinition(
            id: dto.Id,
            description: dto.Description,
            usage: ParseEnum<EdiUsage>(dto.Usage, "usage"),
            maxRepeat: dto.MaxRepeat,
            elements: dto.Elements.Select(ElementFromDto).ToImmutableArray());
    }

    private static EdiElementDefinition ElementFromDto(EdiElementDefinitionDto dto)
    {
        return new EdiElementDefinition(
            position: dto.Position,
            name: dto.Name,
            usage: ParseEnum<EdiUsage>(dto.Usage, "usage"),
            dataType: ParseEnum<EdiElementType>(dto.DataType, "dataType"),
            minLength: dto.MinLength,
            maxLength: dto.MaxLength,
            allowedValues: dto.AllowedValues != null
                ? dto.AllowedValues.ToImmutableArray()
                : null,
            conditions: dto.Conditions != null
                ? dto.Conditions.Select(ConditionFromDto).ToImmutableArray()
                : null);
    }

    private static EdiConditionRule ConditionFromDto(EdiConditionRuleDto dto)
    {
        return new EdiConditionRule(
            type: ParseEnum<EdiConditionType>(dto.ConditionType, "conditionType"),
            elementPositions: dto.Positions.ToImmutableArray());
    }

    private static T ParseEnum<T>(string value, string fieldName) where T : struct, Enum
    {
        if (!Enum.TryParse<T>(value, ignoreCase: true, out var result))
        {
            throw new JsonException(
                $"Unknown {fieldName} value '{value}' for type {typeof(T).Name}.");
        }
        return result;
    }
}
