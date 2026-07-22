using EdiX.Definition;

namespace EdiX.Definitions.Edifact;

/// <summary>
/// EDIFACT ORDERS Purchase Order (D.96A) definition.
/// </summary>
public static class EDIFACT_ORDERS_D96A
{
    /// <summary>Gets the transaction definition for EDIFACT ORDERS D.96A.</summary>
    public static EdiTransactionDefinition Definition => BuildDefinition();

    private static EdiTransactionDefinition BuildDefinition()
    {
        var key = EdiDefinitionKey.ForEdifact("ORDERS", "D", "96A", "UN");
        
        // Minimal definition for testing - in real use this would be fully populated
        return new EdiTransactionDefinition(
            key,
            "Purchase Order",
            [],
            []
        );
    }
}
