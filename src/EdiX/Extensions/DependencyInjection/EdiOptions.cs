using EdiX.Parsing;
using EdiX.Definition;

namespace EdiX.Extensions.DependencyInjection;

/// <summary>
/// Configuration options for EDI services.
/// </summary>
public sealed class EdiOptions
{
    /// <summary>
    /// Gets or sets the default parse options.
    /// </summary>
    public EdiParseOptions ParseOptions { get; set; } = new();

    /// <summary>
    /// Gets or sets the definition registry to use.
    /// Defaults to EdiDefinitionRegistry.Default which includes built-in definitions.
    /// </summary>
    public EdiDefinitionRegistry DefinitionRegistry { get; set; } = EdiDefinitionRegistry.Default;
}
