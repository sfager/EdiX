using EdiX.Definition;

namespace EdiX.Validation.Internal;

/// <summary>
/// Validates structural conformance to registered schemas.
/// </summary>
internal static class StructuralValidator
{
    public static IEnumerable<EdiValidationError> Validate(
        EdiDocument document,
        EdiDefinitionRegistry registry)
    {
        var definitionKey = document.Interchange.Transactions.FirstOrDefault()?.DefinitionKey 
                     ?? document.Interchange.Groups.FirstOrDefault()?.Transactions.FirstOrDefault()?.DefinitionKey;
        
        // DEFINITION-001: No definition registered - skip structural validation with warning
        if (definitionKey == null)
        {
            yield return new EdiValidationError(
                EdiValidationLayer.Structural,
                EdiValidationSeverity.Warning,
                "DEFINITION-001",
                "No definition registered - structural validation skipped",
                new EdiPosition { SegmentIndex = 0 },
                segmentId: document.Interchange.HeaderSegment.Id);
            yield break;
        }

        var definition = registry.GetDefinition((EdiDefinitionKey)definitionKey);
        if (definition == null)
        {
            yield return new EdiValidationError(
                EdiValidationLayer.Structural,
                EdiValidationSeverity.Warning,
                "DEFINITION-002",
                "No definition registered - structural validation skipped",
                new EdiPosition { SegmentIndex = 0 },
                segmentId: document.Interchange.HeaderSegment.Id);
            yield break;
        }

        // Validate each transaction
        foreach (var group in document.Interchange.Groups)
        {
            foreach (var transaction in group.Transactions)
            {
                foreach (var error in ValidateTransaction(transaction, definition))
                    yield return error;
            }
        }

        // Validate ungrouped transactions (EDIFACT)
        foreach (var transaction in document.Interchange.Transactions)
        {
            foreach (var error in ValidateTransaction(transaction, definition))
                yield return error;
        }
    }

    private static IEnumerable<EdiValidationError> ValidateTransaction(
        EdiTransaction transaction,
        EdiTransactionDefinition definition)
    {
        var presentSegments = new HashSet<string>(
            transaction.Segments.Select(s => s.Id),
            StringComparer.OrdinalIgnoreCase);

        // Check mandatory segments
        foreach (var segmentDefinition in definition.Segments)
        {
            if (segmentDefinition.Usage == EdiUsage.Mandatory && !presentSegments.Contains(segmentDefinition.Id))
            {
                // SCHEMA-002: Mandatory segment absent
                yield return new EdiValidationError(
                    EdiValidationLayer.Structural,
                    EdiValidationSeverity.Error,
                    "DEFINITION-002",
                    $"Mandatory segment '{segmentDefinition.Id}' is missing",
                    new EdiPosition { SegmentIndex = 0 },
                    segmentId: segmentDefinition.Id);
            }
        }

        // Additional structural validations can be added here:
        // - Segment order validation
        // - MaxOccurs validation
        // - Loop structure validation
    }
}
