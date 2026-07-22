using EdiX.Definition;

namespace EdiX.Definitions.X12;

/// <summary>
/// X12 850 Purchase Order (version 004010) definition.
/// </summary>
public static class X12_850_004010
{
    /// <summary>Gets the transaction definition for X12 850 v004010.</summary>
    public static EdiTransactionDefinition Definition => BuildDefinition();

    private static EdiTransactionDefinition BuildDefinition()
    {
        var key = EdiDefinitionKey.ForX12("850", "004", "010");
        
        // Minimal definition for testing - in real use this would be fully populated
        return new EdiTransactionDefinition(
            key,
            "Purchase Order",
            [],
            []
        );
    }
}
