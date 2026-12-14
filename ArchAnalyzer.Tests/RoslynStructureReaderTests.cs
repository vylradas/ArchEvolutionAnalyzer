using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Metrics;
using ArchAnalyzer.Providers.Roslyn;
using Xunit;

namespace ArchAnalyzer.Tests
{
    public class RoslynStructureReaderTests
    {
        [Fact]
        public void ReadTypes_AddsDependenciesBetweenSourceTypesAndModules()
        {
            var compilationBuilder = new RoslynCompilationBuilder();
            var structureReader = new RoslynStructureReader();
            var sourceFiles = new Dictionary<string, string>
            {
                ["App\\A.cs"] =
                    "namespace App { public class A { public Core.B Create() => new Core.B(); } }",
                ["Core\\B.cs"] =
                    "namespace Core { public class B { } }"
            };

            var compilation = compilationBuilder.CreateCompilation(sourceFiles);
            var types = structureReader.ReadTypes(
                compilation,
                new[] { "App\\App.csproj", "Core\\Core.csproj" });

            var typeA = types.Single(type => type.FullName == "App.A");
            var classMetric = new ClassMetricsCalculator()
                .Calculate(types)
                .Single(metric => metric.ClassFullName == "App.A");
            var moduleMetrics = new ModuleMetricsCalculator()
                .Calculate(types);

            Assert.Contains("Core.B", typeA.Dependencies);
            Assert.Equal(1, classMetric.CBO);
            Assert.Equal(1, moduleMetrics.Single(
                metric => metric.ModuleName == "App").Ce);
            Assert.Equal(1, moduleMetrics.Single(
                metric => metric.ModuleName == "Core").Ca);
        }
    }
}
