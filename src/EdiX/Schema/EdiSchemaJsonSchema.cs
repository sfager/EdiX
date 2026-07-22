using System.Reflection;
using System.Text;

namespace EdiX.Schema;

/// <summary>
/// 
/// </summary>
public static class EdiSchema
{
    /// <summary>
    /// 
    /// </summary>
    public static class JsonSchemas
    {
        private const string X12_FILENAME = "edi-schema-x12-2020-12.json";
        private const string EDIFACT_FILENAME = "edi-schema-edifact-2020-12.json";

        /// <summary>
        /// Gets the JSON schema for the X12 standard.
        /// </summary>
        /// <remarks>
        /// This property retrieves the content of the X12 JSON schema file embedded as a resource
        /// in the assembly. The schema file is used to validate or process X12 EDI messages.
        /// </remarks>
        /// <returns>
        /// A <see cref="string"/> containing the JSON schema for the X12 standard.
        /// </returns>
        /// <exception cref="NullReferenceException">
        /// Thrown if the embedded resource stream for the X12 schema cannot be found.
        /// </exception>
        /// <exception cref="IOException">
        /// Thrown if an I/O error occurs while reading the schema file.
        /// </exception>
        public static string X12
        {
            get
            {
                var info = Assembly.GetExecutingAssembly().GetName();
                var name = info.Name;
                using var stream = Assembly
                    .GetExecutingAssembly()
                    .GetManifestResourceStream($"{name}.Schema.JsonSchemas.{X12_FILENAME}")!;
                using var streamReader = new StreamReader(stream, Encoding.UTF8);
                return streamReader.ReadToEnd();
            }
        }
        
        /// <summary>
        /// Gets the JSON schema for EDIFACT.
        /// </summary>
        /// <remarks>
        /// The schema is embedded as a resource in the assembly and is read from the file
        /// specified by <see cref="EDIFACT_FILENAME"/>.
        /// </remarks>
        /// <returns>
        /// A <see cref="string"/> containing the JSON schema for EDIFACT.
        /// </returns>
        /// <exception cref="NullReferenceException">
        /// Thrown if the embedded resource stream for the EDIFACT schema cannot be found.
        /// </exception>
        /// <exception cref="IOException">
        /// Thrown if an I/O error occurs while reading the schema file.
        /// </exception>
        public static string Edifact
        {
            get
            {
                var info = Assembly.GetExecutingAssembly().GetName();
                var name = info.Name;
                using var stream = Assembly.GetExecutingAssembly()
                    .GetManifestResourceStream($"{name}.Schema.JsonSchemas.{EDIFACT_FILENAME}")!;
                using var streamReader = new StreamReader(stream, Encoding.UTF8);
                return streamReader.ReadToEnd();
            }
        }
    }
}