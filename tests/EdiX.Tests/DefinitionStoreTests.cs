using System.Text;
using Azure.Storage.Blobs;
using EdiX.Definition;
using EdiX.Definition.Serialization;
using EdiX.Definition.Storage.Azure;
using EdiX.Definition.Storage.FileSystem;
using EdiX.Definitions.Edifact;
using EdiX.Definitions.X12;

namespace EdiX.Tests;

[TestFixture]
public class DefinitionStoreTests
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
    public async Task TestLoadAsync_WhenUsingFileSystemDefinitionStore_LoadsDefinitionSavedToDisk()
    {
        // Arrange
        var definition = X12_850_004010.Definition;
        var rootPath = CreateTempDirectory();

        try
        {
            // Act
            await SaveDefinitionToFileSystemAsync(rootPath, definition);
            var store = new FileSystemDefinitionStore(new FileSystemDefinitionStoreOptions { RootPath = rootPath });

            var loaded = await store.LoadAsync(definition.Key);

            // Assert
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded!.Key, Is.EqualTo(definition.Key));
            Assert.That(loaded.Description, Is.EqualTo(definition.Description));
            Assert.That(loaded.Loops.Length, Is.EqualTo(definition.Loops.Length));
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Test]
    public async Task TestLoadAllAsync_WhenUsingFileSystemDefinitionStore_LoadsAllSavedDefinitions()
    {
        // Arrange
        var x12Definition = X12_850_004010.Definition;
        var edifactDefinition = EDIFACT_ORDERS_D96A.Definition;
        var rootPath = CreateTempDirectory();

        try
        {
            // Act
            await SaveDefinitionToFileSystemAsync(rootPath, x12Definition);
            await SaveDefinitionToFileSystemAsync(rootPath, edifactDefinition);

            var store = new FileSystemDefinitionStore(new FileSystemDefinitionStoreOptions { RootPath = rootPath });
            var loaded = await store.LoadAllAsync();

            // Assert
            Assert.That(loaded.Select(d => d.Key), Does.Contain(x12Definition.Key));
            Assert.That(loaded.Select(d => d.Key), Does.Contain(edifactDefinition.Key));
        }
        finally
        {
            Directory.Delete(rootPath, recursive: true);
        }
    }

    [Test]
    public async Task TestLoadAsync_WhenUsingAzureBlobDefinitionStore_LoadsDefinitionSavedToBlob()
    {
        // Arrange
        var connectionString = Environment.GetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set EDIX_AZURE_STORAGE_CONNECTION_STRING or AZURE_STORAGE_CONNECTION_STRING to run Azure Blob definition store tests.");
        }

        var definition = X12_850_004010.Definition;
        var containerName = CreateUniqueContainerName();
        var containerClient = new BlobContainerClient(connectionString, containerName);

        try
        {
            // Act
            await containerClient.CreateIfNotExistsAsync();
            await SaveDefinitionToBlobAsync(containerClient, definition);

            var store = new AzureBlobDefinitionStore(new AzureBlobDefinitionStoreOptions
            {
                ConnectionString = connectionString,
                ContainerName = containerName,
                DefinitionPrefix = "edi-definitions"
            });

            var loaded = await store.LoadAsync(definition.Key);

            // Assert
            Assert.That(loaded, Is.Not.Null);
            Assert.That(loaded!.Key, Is.EqualTo(definition.Key));
            Assert.That(loaded.Description, Is.EqualTo(definition.Description));
        }
        finally
        {
            await containerClient.DeleteIfExistsAsync();
        }
    }

    [Test]
    public async Task TestLoadAllAsync_WhenUsingAzureBlobDefinitionStore_LoadsAllSavedDefinitions()
    {
        // Arrange
        var connectionString = Environment.GetEnvironmentVariable("EDIX_AZURE_STORAGE_CONNECTION_STRING")
            ?? Environment.GetEnvironmentVariable("AZURE_STORAGE_CONNECTION_STRING");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            Assert.Ignore("Set EDIX_AZURE_STORAGE_CONNECTION_STRING or AZURE_STORAGE_CONNECTION_STRING to run Azure Blob definition store tests.");
        }

        var x12Definition = X12_850_004010.Definition;
        var edifactDefinition = EDIFACT_ORDERS_D96A.Definition;
        var containerName = CreateUniqueContainerName();
        var containerClient = new BlobContainerClient(connectionString, containerName);

        try
        {
            // Act
            await containerClient.CreateIfNotExistsAsync();
            await SaveDefinitionToBlobAsync(containerClient, x12Definition);
            await SaveDefinitionToBlobAsync(containerClient, edifactDefinition);

            var store = new AzureBlobDefinitionStore(new AzureBlobDefinitionStoreOptions
            {
                ConnectionString = connectionString,
                ContainerName = containerName,
                DefinitionPrefix = "edi-definitions"
            });

            var loaded = await store.LoadAllAsync();

            // Assert
            Assert.That(loaded.Select(d => d.Key), Does.Contain(x12Definition.Key));
            Assert.That(loaded.Select(d => d.Key), Does.Contain(edifactDefinition.Key));
        }
        finally
        {
            await containerClient.DeleteIfExistsAsync();
        }
    }

    private static async Task SaveDefinitionToFileSystemAsync(string rootPath, EdiTransactionDefinition definition)
    {
        var relativePath = EdiDefinitionPath.ForKey(definition.Key);
        var fullPath = Path.Combine(rootPath, relativePath.Replace('/', Path.DirectorySeparatorChar));
        var directory = Path.GetDirectoryName(fullPath)!;
        Directory.CreateDirectory(directory);
        var json = EdiDefinitionSerializer.Serialize(definition);
        await File.WriteAllTextAsync(fullPath, json, Encoding.UTF8);
    }

    private static async Task SaveDefinitionToBlobAsync(BlobContainerClient containerClient, EdiTransactionDefinition definition)
    {
        var blobPath = EdiDefinitionPath.ForKey(definition.Key);
        var blobClient = containerClient.GetBlobClient(blobPath);
        var json = EdiDefinitionSerializer.Serialize(definition);
        using var stream = new MemoryStream(Encoding.UTF8.GetBytes(json));
        await blobClient.UploadAsync(stream, overwrite: true);
    }

    private static string CreateTempDirectory()
    {
        var path = Path.Combine(Path.GetTempPath(), "edix-definition-tests-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    private static string CreateUniqueContainerName() =>
        "edixdefinitiontests" + Guid.NewGuid().ToString("N")[..16];
}
