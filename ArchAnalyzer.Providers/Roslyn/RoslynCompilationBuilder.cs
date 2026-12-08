using System;
using System.Collections.Generic;
using System.IO;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;

namespace ArchAnalyzer.Providers.Roslyn
{
    public class RoslynCompilationBuilder
    {
        public CSharpCompilation CreateCompilation(
            Dictionary<string, string> sourceFiles)
        {
            if (sourceFiles == null)
            {
                throw new ArgumentNullException(nameof(sourceFiles));
            }

            var syntaxTrees = new List<SyntaxTree>();

            foreach (var sourceFile in sourceFiles)
            {
                SyntaxTree syntaxTree = CSharpSyntaxTree.ParseText(
                    sourceFile.Value,
                    path: sourceFile.Key);

                syntaxTrees.Add(syntaxTree);
            }

            var references = GetPlatformReferences();

            var compilation = CSharpCompilation.Create(
                assemblyName: "ArchAnalyzer_HistoricalSnapshot",
                syntaxTrees: syntaxTrees,
                references: references,
                options: new CSharpCompilationOptions(
                    OutputKind.DynamicallyLinkedLibrary));

            return compilation;
        }

        private static List<MetadataReference> GetPlatformReferences()
        {
            string? trustedAssemblies =
                AppContext.GetData("TRUSTED_PLATFORM_ASSEMBLIES") as string;

            if (string.IsNullOrWhiteSpace(trustedAssemblies))
            {
                throw new InvalidOperationException(
                    "Trusted platform assemblies could not be obtained.");
            }

            var references = new List<MetadataReference>();

            string[] assemblyPaths = trustedAssemblies.Split(
                Path.PathSeparator);

            foreach (string assemblyPath in assemblyPaths)
            {
                if (File.Exists(assemblyPath))
                {
                    references.Add(
                        MetadataReference.CreateFromFile(assemblyPath));
                }
            }

            return references;
        }
    }
}
