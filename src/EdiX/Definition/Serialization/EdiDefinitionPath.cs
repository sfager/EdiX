namespace EdiX.Definition.Serialization;

/// <summary>
/// Computes the canonical file path for an EDI definition based on its key.
/// </summary>
/// <remarks>
/// <para>Path conventions:</para>
/// <list type="bullet">
///   <item>X12: <c>edi-definitions/X12/{version}{release}/{transactionType}.json</c></item>
///   <item>EDIFACT: <c>edi-definitions/EDIFACT/{version}{release}/{messageType}.json</c></item>
/// </list>
/// <para>Examples:</para>
/// <list type="bullet">
///   <item>X12 850 v004010 → <c>edi-definitions/X12/004010/850.json</c></item>
///   <item>EDIFACT ORDERS D96A → <c>edi-definitions/EDIFACT/D96A/ORDERS.json</c></item>
/// </list>
/// </remarks>
public static class EdiDefinitionPath
{
    private const string RootFolder = "edi-definitions";

    /// <summary>
    /// Returns the relative path (using forward slashes) for the given definition key.
    /// </summary>
    /// <param name="key">The definition key.</param>
    /// <returns>A relative path such as <c>edi-definitions/X12/004010/850.json</c>.</returns>
    public static string ForKey(EdiDefinitionKey key)
    {
        string dialectFolder = key.Dialect == EdiDialect.X12 ? "X12" : "EDIFACT";
        string releaseVersion = key.Version + key.Release;
        string fileName = $"{key.TransactionType}.json";
        return $"{RootFolder}/{dialectFolder}/{releaseVersion}/{fileName}";
    }

    /// <summary>
    /// Returns the release-version segment of the path for the given definition key
    /// (e.g., <c>004010</c> for X12 v004010 or <c>D96A</c> for EDIFACT D.96A).
    /// </summary>
    /// <param name="key">The definition key.</param>
    /// <returns>The release-version string.</returns>
    public static string ReleaseVersion(EdiDefinitionKey key) => key.Version + key.Release;
}
