using System.IO;
using System.Linq;
using System.Threading.Tasks;
using EdiX.Schema;
using NJsonSchema;
using NUnit.Framework;

namespace EdiX.Tests
{
    [TestFixture]
    public class SchemaJsonSchemaTests
    {
        // Arrange helper to build paths
        private static string BuildPath(params string[] parts) => Path.Combine(parts);

        [Test]
        public async Task TestParseX12Schema_WhenFileIsValid_ContainsElementAndSegmentDefinitions()
        {
            // Arrange
            var json = EdiSchema.JsonSchemas.X12;

            // Act
            var schemaDoc = await JsonSchema.FromJsonAsync(json);

            // Assert
            Assert.That(schemaDoc, Is.Not.Null);
            Assert.That(json.Contains("$defs"), Is.True, "Expected '$defs' to be present in X12 schema JSON");
        }

        [Test]
        public async Task TestParseEdifactSchema_WhenFileIsValid_ContainsElementAndSegmentDefinitions()
        {
            // Arrange
            var json = EdiSchema.JsonSchemas.Edifact;

            // Act
            var schemaDoc = await JsonSchema.FromJsonAsync(json);

            // Assert
            Assert.That(schemaDoc, Is.Not.Null);
            Assert.That(json.Contains("$defs"), Is.True, "Expected '$defs' to be present in EDIFACT schema JSON");
        }
    }
}
