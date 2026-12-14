using ArchAnalyzer.Cli.Reporting;
using ArchAnalyzer.Core.Analysis;
using ArchAnalyzer.Core.Metrics;
using ArchAnalyzer.Core.Models;
using ArchAnalyzer.Core.Recommendations;
using ArchAnalyzer.Providers.Git;
using ArchAnalyzer.Providers.Roslyn;
using Microsoft.CodeAnalysis;
using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace ArchAnalyzer.Cli
{
    internal class Program
    {
        private static int Main(string[] args)
        {
            if (!TryParseArguments(
                args,
                out string repositoryPath,
                out int maxCommits))
            {
                PrintUsage();
                return 1;
            }

            try
            {
                AnalysisResult result = RunAnalysis(
                    repositoryPath,
                    maxCommits);

                var consoleReportWriter = new ConsoleReportWriter();
                consoleReportWriter.Write(result);

                var jsonReportWriter = new JsonReportWriter();
                jsonReportWriter.Write(
                    result,
                    "Reports/analysis-report.json");

                var markdownReportWriter = new MarkdownReportWriter();
                markdownReportWriter.Write(
                    result,
                    "Reports/analysis-report.md");

                return 0;
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine(
                    $"Analysis failed: {exception.Message}");

                return 1;
            }
        }

        private static bool TryParseArguments(
            string[] args,
            out string repositoryPath,
            out int maxCommits)
        {
            repositoryPath = string.Empty;
            maxCommits = 0;

            if (args == null || args.Length == 0 || args.Length % 2 != 0)
            {
                return false;
            }

            for (int i = 0; i < args.Length; i += 2)
            {
                string argument = args[i];
                string value = args[i + 1];

                if (argument == "--repo")
                {
                    repositoryPath = value;
                }
                else if (argument == "--max-commits")
                {
                    if (!int.TryParse(value, out maxCommits))
                    {
                        return false;
                    }
                }
                else
                {
                    return false;
                }
            }

            return !string.IsNullOrWhiteSpace(repositoryPath) &&
                   Directory.Exists(repositoryPath) &&
                   maxCommits > 0;
        }

        private static AnalysisResult RunAnalysis(
            string repositoryPath,
            int maxCommits)
        {
            var historyReader = new GitHistoryReader();
            var sourceReader = new GitSourceReader();
            var compilationBuilder = new RoslynCompilationBuilder();
            var structureReader = new RoslynStructureReader();

            var profileBuilder = new CommitProfileBuilder();
            var localityCalculator = new LocalityScoreCalculator();

            var commits = historyReader.GetCommitHistory(
                repositoryPath,
                maxCommits);

            var commitProfiles = new List<CommitProfile>();

            List<TypeStructure>? previousTypes = null;

            foreach (CommitInfo commit in commits)
            {
                bool requiresStructuralAnalysis =
                    previousTypes == null ||
                    commit.ChangedFiles.Any(file =>
                        file.FilePath.EndsWith(
                            ".cs",
                            StringComparison.OrdinalIgnoreCase) ||
                        file.FilePath.EndsWith(
                            ".csproj",
                            StringComparison.OrdinalIgnoreCase));

                List<TypeStructure> currentTypes;

                if (requiresStructuralAnalysis)
                {
                    Dictionary<string, string> sourceFiles =
                        sourceReader.GetCSharpFiles(
                            repositoryPath,
                            commit.Sha);

                    List<string> projectFilePaths =
                        sourceReader.GetProjectFilePaths(
                            repositoryPath,
                            commit.Sha);

                    var compilation = compilationBuilder.CreateCompilation(
    sourceFiles);

                    // Тимчасова діагностика Roslyn.
                    var diagnostics = compilation.GetDiagnostics();

                    var errors = diagnostics
                        .Where(diagnostic =>
                            diagnostic.Severity == DiagnosticSeverity.Error)
                        .ToList();

                    if (errors.Count > 0)
                    {
                        Console.WriteLine();
                        Console.WriteLine(
                            $"Roslyn compilation errors in commit {commit.Sha}:");

                        foreach (var error in errors)
                        {
                            Console.WriteLine(error);
                        }
                    }

                    currentTypes = structureReader.ReadTypes(
                        compilation,
                        projectFilePaths);
                }
                else
                {
                    // Якщо C#-код і структура проєктів не змінилися,
                    // використовуємо попередню структурну модель.
                    currentTypes = previousTypes!;
                }

                CommitProfile profile = profileBuilder.Build(
                    commit,
                    currentTypes,
                    previousTypes);

                if (previousTypes != null)
                {
                    profile.LocalityScore = localityCalculator.Calculate(
                        profile.StructuralDiff,
                        previousTypes,
                        currentTypes);
                }

                commitProfiles.Add(profile);

                previousTypes = currentTypes;
            }

            // Розрахунок частоти змін класів (CP).
            var frequencyCalculator = new ChangeFrequencyCalculator();

            Dictionary<string, double> changeFrequencies =
                frequencyCalculator.Calculate(commitProfiles);

            // Виявлення архітектурних сигналів.
            var signalAnalyzer = new ArchitecturalSignalAnalyzer();

            List<string> signals = signalAnalyzer.Analyze(
                commitProfiles);

            // Оцінювання потенційних точок відновлення.
            var rollbackAnalyzer = new RollbackCandidateAnalyzer();

            List<RollbackCandidate> rollbackCandidates =
                rollbackAnalyzer.Analyze(commitProfiles);

            // Формування рекомендацій.
            var recommendationGenerator = new RecommendationGenerator();

            List<string> recommendations =
                recommendationGenerator.Generate(
                    signals,
                    rollbackCandidates);

            return new AnalysisResult
            {
                RepositoryPath = repositoryPath,
                MaxCommits = maxCommits,
                CommitProfiles = commitProfiles,
                ChangeFrequencies = changeFrequencies,
                Signals = signals,
                Recommendations = recommendations,
                RollbackCandidates = rollbackCandidates
            };
        }

        private static void PrintUsage()
        {
            Console.WriteLine("Usage:");
            Console.WriteLine(
                "ArchAnalyzer.Cli.exe --repo \"D:\\Projects\\MyApp\" --max-commits 30");
        }
    }
}
