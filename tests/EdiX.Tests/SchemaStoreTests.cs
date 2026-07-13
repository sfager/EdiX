using System.Text;
using Azure.Storage.Blobs;
using EdiX.Schema;
using EdiX.Schema.Serialization;
using EdiX.Schema.Storage.Azure;
using EdiX.Schema.Storage.FileSystem;
using EdiX.Schemas.Edifact;
using EdiX.Schemas.X12;

namespace EdiX.Tests;

[TestFixture]
public class SchemaStoreTests
{
    [OneTimeSetUp]
    public void OneTimeSetup()
    {
        //Environment.SetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING", "UseDevelopmentStorage=true");    
    }

    [OneTimeTearDown]
    public void OneTimeTearDown()
    {
        //Environment.SetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING", null);
    }
    
    [Test]
    public async Task TestLoadAsync_WhenUsingFileSystemSchemaStore_LoadsSchemaSavedToDisk()
    {
        // Arrange
        var schema = X12_850_004010.Schema;
        var rootPath = CreateTempDirectory();

        try
        {
            // Act
            await SaveSchemaToFileSystemAsync(rootPath, schema);
            var store = new FileSystemSchemaStore(new FileSystemSchemaStoreOptions { RootPath = rootPath });

            var loaded = await store.LoadAsync(schema.Key);

            // Assert
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded!.Key, Is.EqualTo(schema.Key));
            Assert.That(loaded.Description, Is.EqualTo(schema.Description));
            Assert.That(loaded.Loops.Length, Is.EqualTo(schema.Loops.Length));
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Test]
    public async Task TestLoadAllAsync_WhenUsingFileSystemSchemaStore_LoadsAllSavedSchemas()
    {
        // Arrange
        var x12Schema = X12_850_004010.Schema;
        var edifactSchema = EDIFACT_ORDERS_D96A.Schema;
        var rootPath = CreateTempDirectory();

        try
        {
            // Act
            await SaveSchemaToFileSystemAsync(rootPath, x12Schema);
            await SaveSchemaToFileSystemAsync(rootPath, edifactSchema);

            var store = new FileSystemSchemaStore(new FileSystemSchemaStoreOptions { RootPath = rootPath });
            var loaded = await store.LoadAllAsync();

            // Assert
            Assert.That(loaded.Select(s => s.Key), Does.Contain(x12Schema.Key));
            Assert.That(loaded.Select(s => s.Key), Does.Contain(edifactSchema.Key));
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Test]
    public async Task TestLoadAsync_WhenUsingAzureBlobSchemaStore_LoadsSchemaSavedToBlob()
    {
        // Arrange
        var connectionString = Environment.GetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set EDIX_AZURE_STORAGE_CONNECTION_STRING or AZURE_STORAGE_CONNECTION_STRING to run Azure Blob schema store tests.");
        }

        var schema = X12_850_004010.Schema;
        var containerName = CreateUniqueContainerName();
        var containerClient = new BlobContainerClient(connectionString, containerName);

        try
        {
            // Act
            await containerClient.CreateIfNotExistsAsync();
            await SaveSchemaToBlobAsync(containerClient, schema);

            var store = new AzureBlobSchemaStore(new AzureBlobSchemaStoreOptions
            {
                ConnectionString = connectionString,
                ContainerName = containerName,
                SchemaPrefix = "edi-schemas"
            });

            var loaded = await store.LoadAsync(schema.Key);

            // Assert
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded!.Key, Is.EqualTo(schema.Key));
            Assert.That(loaded.Description, Is.EqualTo(schema.Description));
        }
        finally
        {
            await containerClient.DeleteIfExistsAsync();
        }
    }

    [Test]
    public async Task TestLoadAllAsync_WhenUsingAzureBlobSchemaStore_LoadsAllSavedSchemas()
    {
        // Arrange
        var connectionString = Environment.GetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set EDIX_AZURE_STORAGE_CONNECTION_STRING or AZURE_STORAGE_CONNECTION_STRING to run Azure Blob schema store tests.");
        }

        var x12Schema = X12_850_004010.Schema;
        var edifactSchema = EDIFACT_ORDERS_D96A.Schema;
        var containerName = CreateUniqueContainerName();
        var containerClient = new BlobContainerClient(connectionString, containerName);

        try
        {
            // Act
            await containerClient.CreateIfNotExistsAsync();
            await SaveSchemaToBlobAsync(containerClient, x12Schema);
            await SaveSchemaToBlobAsync(containerClient, edifactSchema);

            var store = new AzureBlobSchemaStore(new AzureBlobSchemaStoreOptions
            {
                ConnectionString = connectionString,
                ContainerName = containerName,
                SchemaPrefix = "edi-schemas"
            });

            var loaded = await store.LoadAllAsync();

            // Assert
            Assert.That(loaded.Select(s => s.Key), Does.Contain(x12Schema.Key));
            Assert.That(loaded.Select(s => s.Key), Does.Contain(edifactSchema.Key));
        }
        finally
        {
            await containerClient.DeleteIfExistsAsync();
        }
    }

    private static async Task SaveSchemaToFileSystemAsync(string rootPath, EdiTransactionSchema schema)
    {
        var relativePath = EdiSchemaPath.ForKey(schema.Key);
        var fullPath = Path.Combine(rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var json = EdiSchemaSerializer.Serialize(schema);
        await File.WriteAllTextAsync(fullPath, json, Encoding.UTF8);
    }

    private static async Task SaveSchemaToBlobAsync(BlobContainerClient containerClient, EdiTransactionSchema schema)
    {
        var blobPath = EdiSchemaPath.ForKey(schema.Key);
        var blobClient = containerClient.GetBlobClient(blobPath);
        var json = EdiSchemaSerializer.Serialize(schema);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        await blobClient.UploadAsync(stream, overwrite: true);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "edix-schema-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string CreateUniqueContainerName() =>
        "edixschematests" + Guid.NewGuid().ToString("N")[..16];
}
