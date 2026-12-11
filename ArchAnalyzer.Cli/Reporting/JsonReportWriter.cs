using System;
using System.IO;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Cli.Reporting
{
    public class JsonReportWriter
    {
        public void Write(
            AnalysisResult result,
            string outputPath)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            if (string.IsNullOrWhiteSpace(outputPath))
            {
                throw new ArgumentException(
                    "Output path cannot be empty.",
                    nameof(outputPath));
            }

            string fullPath = Path.GetFullPath(outputPath);

            string? directoryPath = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            var options = new JsonSerializerOptions
            {
                WriteIndented = true
            };

            options.Converters.Add(
                new JsonStringEnumConverter());

            string json = JsonSerializer.Serialize(
                result,
                options);

            File.WriteAllText(
                fullPath,
                json,
                new UTF8Encoding(false));
        }
    }
}
