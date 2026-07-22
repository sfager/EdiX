# EdiX

EdiX is a .NET 8 library for parsing, generating, and validating **X12** and **EDIFACT** EDI documents. It features an immutable document object model, a flexible definition registry, pluggable storage backends (local filesystem and Azure Blob Storage), and first-class dependency injection support.

> **For Educational Purposes.**

---

## Table of Contents

- [Features](#features)
- [Installation](#installation)
- [Parsing EDI Documents](#parsing-edi-documents)
- [Generating EDI Documents](#generating-edi-documents)
- [Editing Documents](#editing-documents)
- [Validating Documents](#validating-documents)
- [Definition Serialization](#schema-serialization)
  - [Saving and Loading via the Local Filesystem](#saving-and-loading-via-the-local-filesystem)
  - [Saving and Loading via Azure Blob Storage](#saving-and-loading-via-azure-blob-storage)
- [Dependency Injection Extensions](#dependency-injection-extensions)
- [Running Tests](#running-tests)

---

## Features

- **Parsing** — auto-detects X12 and EDIFACT dialects; supports strict and lenient modes, synchronous and async APIs.
- **Generation** — fluent builder API for constructing interchange, functional group, and transaction segments from scratch.
- **Editing** — immutable surgical edits (edit/insert/remove segments) that leave the original document unchanged.
- **Validation** — layered validation (syntactic, structural, semantic) with pluggable custom rules.
- **Definition registry** — built-in definitions for common X12 and EDIFACT transaction sets; extensible with custom definitions.
- **Schema storage** — save/load definitions as JSON to a local filesystem or Azure Blob Storage via `IEdiDefinitionStore`.
- **Dependency injection** — extension methods for `IServiceCollection` to wire up all services with minimal boilerplate.

---

## Installation

```xml
<PackageReference Include="EdiX" Version="1.0.0" />
```

Azure Blob Storage support requires:

```xml
<PackageReference Include="Azure.Storage.Blobs" Version="12.22.0" />
```

---

## Parsing EDI Documents

EdiX auto-detects whether a document is X12 or EDIFACT.

```csharp
using EdiX;

// Parse from a string
EdiDocument doc = EdiDocument.Parse(ediText);

// Parse from a stream (sync)
using var stream = File.OpenRead("invoice.edi");
EdiDocument doc = EdiDocument.Parse(stream);

// Parse from a file asynchronously
EdiDocument doc = await EdiDocument.ParseFileAsync("invoice.edi");

// Parse without throwing — inspect errors instead
EdiParseResult result = EdiDocument.TryParse(ediText);
if (result.HasErrors)
{
    foreach (var error in result.Errors)
        Console.WriteLine($"[{error.Code}] {error.Message}");
}
EdiDocument doc = result.Document;
```

Access document data:

```csharp
var dialect = doc.Interchange.Dialect;              // EdiDialect.X12 or EdiDialect.Edifact
var firstGroup = doc.Interchange.Groups[0];
var firstTx = firstGroup.Transactions[0];
var segmentValue = firstTx.Segments[0].ElementValue(1);
```

---

## Generating EDI Documents

Use the fluent builder API via `EdiDocument.CreateBuilder`.

**X12 Purchase Order (850):**

```csharp
using EdiX;
using EdiX.Generation;

var builder = EdiDocument.CreateBuilder(EdiDialect.X12, new EdiInterchangeOptions
{
    Dialect = EdiDialect.X12,
    SenderIdentification = "SENDERID",
    RecipientIdentification = "RECEIVERID"
});

builder.AddGroup("PO", "SENDER", "RECEIVER", group => group
    .AddTransaction("850", tx => tx
        .AddSegment("BEG", "00", "SA", "PO123")
        .AddSegment("REF", "IA", "12345")));

EdiDocument doc = builder.Build();

// Write to EDI string
string ediText = doc.ToEdiString();

// Write to stream
using var outStream = File.Create("output.edi");
await doc.WriteToAsync(outStream);
```

**EDIFACT ORDERS:**

```csharp
var builder = EdiDocument.CreateBuilder(EdiDialect.Edifact, new EdiInterchangeOptions
{
    Dialect = EdiDialect.Edifact,
    SenderIdentification = "SENDER",
    RecipientIdentification = "RECEIVER"
});

builder.AddTransaction("ORDERS:D:96A:UN", tx => tx
    .AddSegment("BGM", "220", "PO123", "9"));

EdiDocument doc = builder.Build();
```

---

## Editing Documents

`EdiDocument` is immutable. All edit operations return a new document instance.

```csharp
// Edit a segment element
var updated = doc.EditSegment(
    new SegmentAddress(groupIndex: 0, transactionIndex: 0, segmentPosition: 0),
    editor => editor.SetElement(1, "ZZ"));

// Insert a segment before position 1
var withInsert = doc.InsertSegmentBefore(
    new SegmentAddress(0, 0, 1),
    segmentToInsert);

// Remove a segment
var withRemoval = doc.RemoveSegment(new SegmentAddress(0, 0, 2));

// Edit X12 interchange header
var rerouted = doc.EditInterchangeHeader(
    (X12InterchangeHeaderEditor e) => e.SetSenderId("NEWSENDER"));
```

---

## Validating Documents

```csharp
using EdiX.Validation;

var validator = EdiValidator.Create(new EdiValidatorOptions
{
    Layers = EdiValidationLayer.Syntactic | EdiValidationLayer.Structural,
    DefinitionRegistry = EdiDefinitionRegistry.Default
});

EdiValidationResult result = validator.Validate(doc);

if (!result.IsValid)
{
    foreach (var error in result.Errors)
        Console.WriteLine($"[{error.Severity}] {error.Code}: {error.Message}");
}

// Async variant
EdiValidationResult result = await validator.ValidateAsync(doc);

// Validate a single transaction against a specific definition
var schemaKey = EdiDefinitionKey.ForX12("850", "004010");
EdiValidationResult txResult = validator.ValidateTransaction(transaction, schemaKey);
```

---

## Definition Serialization

Definitions are serialized to/from JSON using `EdiDefinitionSerializer`. The path convention is:

```
{root}/edi-definitions/{Dialect}/{Version}/{TransactionType}.json
```

For example, X12 850 v004010 resolves to `edi-definitions/X12/004010/850.json`.

### Saving and Loading via the Local Filesystem

```csharp
using EdiX.Definition;
using EdiX.Definition.Serialization;
using EdiX.Definition.Storage.FileSystem;

var schema = EdiDefinitionRegistry.Default.GetDefinition(EdiDefinitionKey.ForX12("850", "004010"))!;

// --- Save ---
var store = new FileSystemDefinitionStore(new FileSystemDefinitionStoreOptions
{
    RootPath = "/var/edi"
    // Saves to: /var/edi/edi-definitions/X12/004010/850.json
});

var relativePath = EdiDefinitionPath.ForKey(schema.Key);
var fullPath = Path.Combine("/var/edi", relativePath);
Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!);
await File.WriteAllTextAsync(fullPath, EdiDefinitionSerializer.Serialize(schema));

// --- Load a single definition ---
EdiTransactionDefinition? loaded = await store.LoadAsync(EdiDefinitionKey.ForX12("850", "004010"));

// --- Load all definitions under the root ---
IReadOnlyList<EdiTransactionDefinition> all = await store.LoadAllAsync();
```

### Saving and Loading via Azure Blob Storage

```csharp
using Azure.Storage.Blobs;
using EdiX.Definition.Serialization;
using EdiX.Definition.Storage.Azure;

var connectionString = Environment.GetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING");
var containerName = "edi-definitions";

// --- Save ---
var containerClient = new BlobContainerClient(connectionString, containerName);
await containerClient.CreateIfNotExistsAsync();

var schema = EdiDefinitionRegistry.Default.GetDefinition(EdiDefinitionKey.ForX12("850", "004010"))!;
var blobPath = EdiDefinitionPath.ForKey(schema.Key);       // "edi-definitions/X12/004010/850.json"
var blobClient = containerClient.GetBlobClient(blobPath);
var json = EdiDefinitionSerializer.Serialize(schema);

using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
await blobClient.UploadAsync(stream, overwrite: true);

// --- Load a single definition ---
var store = new AzureBlobDefinitionStore(new AzureBlobDefinitionStoreOptions
{
    ConnectionString = connectionString,
    ContainerName = containerName,
    DefinitionPrefix = "edi-definitions"
});

EdiTransactionDefinition? loaded = await store.LoadAsync(EdiDefinitionKey.ForX12("850", "004010"));

// --- Load all definitions in the container ---
IReadOnlyList<EdiTransactionDefinition> all = await store.LoadAllAsync();
```

**Managed identity / passwordless authentication:**

```csharp
using Azure.Identity;

var store = new AzureBlobDefinitionStore(new AzureBlobDefinitionStoreOptions
{
    ServiceUri = new Uri("https://<account>.blob.core.windows.net"),
    Credential  = new DefaultAzureCredential(),
    ContainerName = "edi-definitions"
});
```

---

## Dependency Injection Extensions

EdiX ships `IServiceCollection` extension methods in the `EdiX.Extensions.DependencyInjection` namespace.

### Register core EDI services

```csharp
services.AddEdi(options =>
{
    options.DefinitionRegistry = EdiDefinitionRegistry.Default;
});
```

### Register validation

```csharp
services.AddEdiValidation(options =>
{
    options.Layers = EdiValidationLayer.Syntactic | EdiValidationLayer.Structural;
    options.MaxErrors = 100;
});
```

### Register a custom definition registry

```csharp
services.AddEdiDefinitionRegistry(registry =>
{
    registry.Register(MyCustomDefinitions.X12_810);
});
```

### Register the filesystem definition store

```csharp
services.AddEdiFileSystemDefinitionStore(options =>
{
    options.RootPath = "/var/edi";
});

// Resolves as IEdiDefinitionStore
```

### Register the Azure Blob Storage definition store

```csharp
// Connection string
services.AddEdiAzureBlobDefinitionStore(options =>
{
    options.ConnectionString = configuration["AzureStorage:ConnectionString"];
    options.ContainerName    = "edi-definitions";
    options.DefinitionPrefix     = "edi-definitions";
});

// Managed identity
services.AddEdiAzureBlobDefinitionStore(options =>
{
    options.ServiceUri  = new Uri("https://<account>.blob.core.windows.net");
    options.Credential  = new DefaultAzureCredential();
    options.ContainerName = "edi-definitions";
});
```

### Full example (`Program.cs`)

```csharp
using EdiX.Extensions.DependencyInjection;
using EdiX.Validation;

var builder = WebApplication.CreateBuilder(args);

builder.Services
    .AddEdi()
    .AddEdiValidation(opt => opt.Layers = EdiValidationLayer.Syntactic | EdiValidationLayer.Structural)
    .AddEdiAzureBlobDefinitionStore(opt =>
    {
        opt.ConnectionString = builder.Configuration["AzureStorage:ConnectionString"];
        opt.ContainerName    = "edi-definitions";
    });

var app = builder.Build();
```

Inject into your services:

```csharp
public class EdiService(EdiValidator validator, IEdiDefinitionStore definitionStore)
{
    public async Task ProcessAsync(string ediText)
    {
        var doc = EdiDocument.Parse(ediText);
        var result = await validator.ValidateAsync(doc);
        // ...
    }
}
```

---

## Running Tests

The test project uses [NUnit](https://nunit.org/). Run all tests with:

```bash
dotnet test tests/EdiX.Tests/EdiX.Tests.csproj
```

**Azure Blob Storage tests** require a running Azurite emulator or a real Azure Storage account. Set the connection string before running:

```bash
# Using Azurite (local emulator)
export EDIX_AZURE_STORAGE_CONNECTION_STRING="UseDevelopmentStorage=true"

# Using a real Azure Storage account
export EDIX_AZURE_STORAGE_CONNECTION_STRING="DefaultEndpointsProtocol=https;AccountName=...;AccountKey=...;EndpointSuffix=core.windows.net"

dotnet test tests/EdiX.Tests/EdiX.Tests.csproj
```

If the environment variable is not set, Azure-backed definition store tests are automatically skipped with `Assert.Ignore`.

Start Azurite locally with:

```bash
# via npm
npx azurite --silent --location /tmp/azurite

# or via Docker
docker run -p 10000:10000 -p 10001:10001 mcr.microsoft.com/azure-storage/azurite
```

