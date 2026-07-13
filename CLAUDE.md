# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project overview

EdiX is a .NET 8 library for parsing, generating, and validating **X12** and **EDIFACT** EDI documents. It is explicitly marked "For Educational Purposes" in the README. Package ID is `EdiX` (namespace `EdiX`).

## Commands

Build and test via the solution file (`EdiX.slnx`):

```bash
dotnet build EdiX.slnx
dotnet test tests/EdiX.Tests/EdiX.Tests.csproj
```

Run a single test (NUnit):

```bash
dotnet test tests/EdiX.Tests/EdiX.Tests.csproj --filter "FullyQualifiedName~EdiDocumentTests.MethodName"
```

Azure Blob Storage-backed schema store tests require a running Azurite emulator or real Azure Storage account, set via env var before running `dotnet test`:

```bash
export EDIX_AZURE_STORAGE_CONNECTION_STRING="UseDevelopmentStorage=true"
npx azurite --silent --location /tmp/azurite   # or: docker run -p 10000:10000 -p 10001:10001 mcr.microsoft.com/azure-storage/azurite
```

If the env var is unset, those tests are skipped via `Assert.Ignore` rather than failing.

Note: `EdiX.csproj` has `TreatWarningsAsErrors = true`, so any new compiler warning will break the build.

## Architecture

### Document object model (immutable)

`EdiDocument` (src/EdiX/EdiDocument.cs) is the root, thread-safe, and fully immutable — it wraps an `EdiInterchange`, which contains `EdiFunctionalGroup`s (X12-style grouping) and/or ungrouped `EdiTransaction`s (EDIFACT can skip functional groups). Each `EdiTransaction` holds header/trailer `EdiSegment`s, an `ImmutableArray<EdiSegment>` body, and materialized `EdiLoop`s. `EdiSegment` holds an ordered `ImmutableArray<EdiElement>`, and elements can themselves be composite (sub-components).

All mutation methods on `EdiDocument` (`EditSegment`, `EditInterchangeHeader`, `InsertSegmentBefore/After`, `RemoveSegment`) are "surgical edits": they never mutate in place. Instead they resolve the target via a `SegmentAddress` (group index / transaction index / segment position — group index `-1` means an EDIFACT ungrouped transaction), rebuild only the affected `EdiTransaction`/`EdiFunctionalGroup`/`EdiInterchange` using `ImmutableArray.SetItem`/`Insert`/`RemoveAt`, and return a brand-new `EdiDocument`. Insert/remove operations also renumber segment positions afterward (`RenumberSegments`). When adding new edit operations, follow this same resolve → rebuild-innermost-outward → wrap pattern rather than mutating existing nodes.

`EdiDocument.AreEquivalent` performs deep structural equality (dialect, segments, elements, composite components) — use it in tests instead of reference/default equality, since documents are rebuilt (not mutated) on every edit.

### Parsing

`EdiDocument.Parse`/`TryParse` auto-detect dialect by sniffing the leading segment tag (`ISA` → X12, `UNA`/`UNB` → EDIFACT) unless `EdiParseOptions.DialectHint` is set, then dispatch to `Parsing/Internal/X12Parser.cs` or `EdifactParser.cs`. `DelimiterDetector` infers element/segment/component delimiters from the interchange header rather than assuming fixed positions. `LoopMaterializer` turns the flat segment array into the nested `EdiLoop` structure post-parse. `TryParse` never throws — parse failures become a minimal empty document plus an `EdiParseError` list; `Parse` throws `EdiParseException` in strict mode.

### Generation

Fluent builder chain: `EdiDocument.CreateBuilder(dialect, options)` → `EdiInterchangeBuilder` → `.AddGroup(...)`/`.AddTransaction(...)` → `EdiGroupBuilder`/`EdiTransactionBuilder`/`EdiLoopBuilder`/`EdiSegmentBuilder`. `IControlNumberProvider` (default: `DefaultControlNumberProvider`) generates ISA/GS/ST or UNB/UNH control numbers during `Build()`. Writing back to text/stream goes through `Generation/EdiWriter.cs`, which is delimiter-aware (`EdiWriteOptions`) and mirrors the interchange → group → transaction → segment traversal used by `EdiDocument.WriteToAsync`.

### Schema system

Schemas describe transaction structure (`EdiTransactionSchema` → `EdiSegmentSchema` → `EdiElementSchema`/`EdiLoopSchema`, with `EdiUsage` mandatory/optional and `EdiConditionRule`/`EdiConditionType` for conditional requirements) and are keyed by `EdiSchemaKey` (dialect + transaction type + version/release, plus EDIFACT association code).

Built-in schemas (e.g. `Schemas/X12/X12_850_004010.cs`, `Schemas/Edifact/EDIFACT_ORDERS_D96A.cs`) self-register into `EdiSchemaRegistry.Default` via a `[ModuleInitializer]` in their module class (`X12SchemaModule`, `EdifactSchemaModule`) calling `EdiSchemaRegistry.RegisterBuiltIn`. **Built-in schemas must register before `EdiSchemaRegistry.Default` is first accessed** — the registry throws `InvalidOperationException` if `RegisterBuiltIn` is called after the default instance is materialized. When adding a new built-in transaction schema, add both the schema class and a module initializer that registers it, following the existing X12/EDIFACT module pattern.

`EdiSchemaRegistry` itself is immutable (`WithSchema`/`WithSchemas`/`WithResolutionStrategy` return new instances). `SchemaResolutionStrategy` controls fallback when an exact key match isn't registered (`ExactOnly`, `LatestMatchingVersion`, `AnyVersion`).

Schema (de)serialization lives in `Schema/Serialization/` — DTOs in `Schema/Serialization/Dto/` mirror the schema types for JSON round-tripping via `EdiSchemaSerializer`. `IEdiSchemaStore` abstracts persistence; `EdiSchemaPath.ForKey` defines the canonical relative path convention `{root}/edi-schemas/{Dialect}/{Version}/{TransactionType}.json`, implemented by `Schema/Storage/FileSystem/FileSystemSchemaStore.cs` and `Schema/Storage/Azure/AzureBlobSchemaStore.cs` (the latter supports both connection-string and `DefaultAzureCredential`/managed-identity auth).

### Validation

`EdiValidator` (Validation/EdiValidator.cs) orchestrates three independently-toggleable layers via `EdiValidatorOptions.Layers` (`EdiValidationLayer` flags: Syntactic | Structural | Semantic):

- **Syntactic** (`Validation/Internal/SyntacticValidator.cs`) — structure-agnostic checks (delimiter/segment well-formedness).
- **Structural** (`Validation/Internal/StructuralValidator.cs`) — checks segments/elements against the `EdiSchemaRegistry`-resolved schema (mandatory segments present, element counts, etc.).
- **Semantic** — runs custom `IEdiValidationRule` implementations (from `EdiValidatorOptions.Rules`) against every transaction, filtered by the rule's `Dialect`/`TransactionType` if set. Rules receive an `EdiValidationContext` carrying the resolved `EdiSchemaKey` and the parent `EdiInterchange`.

Results accumulate into a flat `List<EdiValidationError>` and are truncated at `EdiValidatorOptions.MaxErrors`. Errors carry an `EdiValidationLayer`, `EdiValidationSeverity`, a string code (e.g. `SCHEMA-002`, `SEG-001`), a message, an `EdiPosition`, and an optional segment ID — follow this shape for any new validation error.

### Dependency injection

`Extensions/DependencyInjection/EdiServiceCollectionExtensions.cs` provides chainable `IServiceCollection` extensions: `AddEdi`, `AddEdiValidation`, `AddEdiSchemaRegistry`, `AddEdiFileSystemSchemaStore`, `AddEdiAzureBlobSchemaStore`. These are the intended integration surface for ASP.NET apps — note `EdiX.csproj` has a `FrameworkReference` to `Microsoft.AspNetCore.App`.

### Observability

`Observability/EdiMetrics.cs` and `EdiTelemetry.cs` provide instrumentation hooks (metrics/tracing) used across parsing/validation/generation — check these when adding new operations that should be observable.
