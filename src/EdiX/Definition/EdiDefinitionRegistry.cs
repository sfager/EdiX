using System.Collections.Immutable;

namespace EdiX.Definition;

/// <summary>
/// Registry for looking up transaction definitions by key.
/// </summary>
public sealed class EdiDefinitionRegistry
{
    private static readonly object _defaultLock = new();
    private static EdiDefinitionRegistry? _defaultInstance;
    private static readonly List<EdiTransactionDefinition> _builtInDefinitions = new();
    
    private readonly ImmutableDictionary<EdiDefinitionKey, EdiTransactionDefinition> _definitions;

    /// <summary>
    /// Gets the default global definition registry.
    /// </summary>
    public static EdiDefinitionRegistry Default
    {
        get
        {
            if (_defaultInstance == null)
            {
                lock (_defaultLock)
                {
                    if (_defaultInstance == null)
                    {
                        // Build default instance with all registered built-in definitions
                        var registry = new EdiDefinitionRegistry();
                        foreach (var definition in _builtInDefinitions)
                        {
                            registry = registry.WithDefinition(definition);
                        }
                        _defaultInstance = registry;
                    }
                }
            }
            return _defaultInstance;
        }
    }

    /// <summary>
    /// Gets the strategy used to resolve definitions when exact matches are not found.
    /// </summary>
    public DefinitionResolutionStrategy ResolutionStrategy { get; init; }

    /// <summary>
    /// Gets the collection of registered definition keys.
    /// </summary>
    public IReadOnlyCollection<EdiDefinitionKey> RegisteredKeys => _definitions.Keys.ToList();

    /// <summary>
    /// Initializes a new empty registry.
    /// </summary>
    public EdiDefinitionRegistry()
        : this(ImmutableDictionary<EdiDefinitionKey, EdiTransactionDefinition>.Empty, DefinitionResolutionStrategy.ExactOnly)
    {
    }

    private EdiDefinitionRegistry(
        ImmutableDictionary<EdiDefinitionKey, EdiTransactionDefinition> definitions,
        DefinitionResolutionStrategy resolutionStrategy)
    {
        _definitions = definitions;
        ResolutionStrategy = resolutionStrategy;
    }

    /// <summary>
    /// Gets a definition by key, applying the configured resolution strategy.
    /// </summary>
    /// <param name="key">The definition key.</param>
    /// <returns>The definition if found; otherwise null.</returns>
    public EdiTransactionDefinition? GetDefinition(EdiDefinitionKey key)
    {
        // Try exact match first
        if (_definitions.TryGetValue(key, out var definition))
        {
            return definition;
        }

        // Apply resolution strategy
        return ResolutionStrategy switch
        {
            DefinitionResolutionStrategy.ExactOnly => null,
            DefinitionResolutionStrategy.LatestMatchingVersion => GetLatestMatchingVersion(key),
            DefinitionResolutionStrategy.AnyVersion => GetAnyVersion(key),
            _ => null
        };
    }

    /// <summary>
    /// Gets a definition by individual components.
    /// </summary>
    /// <param name="transactionType">The transaction type.</param>
    /// <param name="dialect">The EDI dialect.</param>
    /// <param name="version">The version.</param>
    /// <param name="release">The release.</param>
    /// <param name="associationCode">Optional association code (EDIFACT only).</param>
    /// <returns>The definition if found; otherwise null.</returns>
    public EdiTransactionDefinition? GetDefinition(
        string transactionType,
        EdiDialect dialect,
        string version,
        string release,
        string? associationCode = null)
    {
        var key = dialect == EdiDialect.X12
            ? EdiDefinitionKey.ForX12(transactionType, version, release)
            : EdiDefinitionKey.ForEdifact(transactionType, version, release, "UN", associationCode);

        return GetDefinition(key);
    }

    /// <summary>
    /// Returns a new registry with the specified definition added.
    /// </summary>
    /// <param name="definition">The definition to add.</param>
    /// <returns>A new registry instance.</returns>
    public EdiDefinitionRegistry WithDefinition(EdiTransactionDefinition definition)
    {
        return new EdiDefinitionRegistry(
            _definitions.SetItem(definition.Key, definition),
            ResolutionStrategy);
    }

    /// <summary>
    /// Returns a new registry with the specified definitions added.
    /// </summary>
    /// <param name="definitions">The definitions to add.</param>
    /// <returns>A new registry instance.</returns>
    public EdiDefinitionRegistry WithDefinitions(IEnumerable<EdiTransactionDefinition> definitions)
    {
        var builder = _definitions.ToBuilder();
        foreach (var definition in definitions)
        {
            builder[definition.Key] = definition;
        }
        return new EdiDefinitionRegistry(builder.ToImmutable(), ResolutionStrategy);
    }

    /// <summary>
    /// Returns a new registry with the specified resolution strategy.
    /// </summary>
    /// <param name="strategy">The resolution strategy.</param>
    /// <returns>A new registry instance.</returns>
    public EdiDefinitionRegistry WithResolutionStrategy(DefinitionResolutionStrategy strategy)
    {
        return new EdiDefinitionRegistry(_definitions, strategy);
    }

    private EdiTransactionDefinition? GetLatestMatchingVersion(EdiDefinitionKey key)
    {
        // Find all keys with matching TransactionType, Dialect, and Version
        // Return the one with lexicographically largest Release
        var matches = _definitions
            .Where(kvp =>
                kvp.Key.TransactionType == key.TransactionType &&
                kvp.Key.Dialect == key.Dialect &&
                kvp.Key.Version == key.Version)
            .OrderByDescending(kvp => kvp.Key.Release, StringComparer.Ordinal)
            .ToList();

        return matches.FirstOrDefault().Value;
    }

    private EdiTransactionDefinition? GetAnyVersion(EdiDefinitionKey key)
    {
        // Find any definition with matching TransactionType and Dialect
        var match = _definitions
            .FirstOrDefault(kvp =>
                kvp.Key.TransactionType == key.TransactionType &&
                kvp.Key.Dialect == key.Dialect);

        return match.Value;
    }

    /// <summary>
    /// Registers a built-in definition with the default registry.
    /// Called by module initializers in definition packages.
    /// Must be called before the default registry is first accessed.
    /// </summary>
    /// <param name="definition">The definition to register.</param>
    internal static void RegisterBuiltIn(EdiTransactionDefinition definition)
    {
        lock (_defaultLock)
        {
            if (_defaultInstance != null)
            {
                throw new InvalidOperationException(
                    "Built-in definitions must be registered via [ModuleInitializer] before first access to EdiDefinitionRegistry.Default.");
            }
            _builtInDefinitions.Add(definition);
        }
    }
}