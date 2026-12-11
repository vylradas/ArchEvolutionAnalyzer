using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Cli.Reporting
{
    public class ConsoleReportWriter
    {
        public void Write(AnalysisResult result)
        {
            if (result == null)
            {
                throw new ArgumentNullException(nameof(result));
            }

            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("          ArchAnalyzer Report");
            Console.WriteLine("========================================");

            Console.WriteLine();
            Console.WriteLine("=== Analysis Summary ===");
            Console.WriteLine($"Repository: {result.RepositoryPath}");
            Console.WriteLine($"Commits analyzed: {result.CommitProfiles.Count}");
            Console.WriteLine($"Maximum commits: {result.MaxCommits}");
            Console.WriteLine($"Classes with CP: {result.ChangeFrequencies.Count}");
            Console.WriteLine($"Architectural signals: {result.Signals.Count}");
            Console.WriteLine($"Rollback candidates: {result.RollbackCandidates.Count}");

            WriteCommitProfiles(result.CommitProfiles);
            WriteChangeFrequencies(result.ChangeFrequencies);
            WriteSignals(result.Signals);
            WriteRollbackCandidates(result.RollbackCandidates);
            WriteRecommendations(result.Recommendations);

            Console.WriteLine();
            Console.WriteLine("========================================");
            Console.WriteLine("          End of Report");
            Console.WriteLine("========================================");
        }

        private static void WriteCommitProfiles(
            IEnumerable<CommitProfile> commitProfiles)
        {
            Console.WriteLine();
            Console.WriteLine("=== Commit Analysis ===");

            foreach (CommitProfile profile in commitProfiles)
            {
                Console.WriteLine();
                Console.WriteLine("----------------------------------------");
                Console.WriteLine($"Commit: {profile.Commit.Sha}");
                Console.WriteLine(
                    $"Date: {profile.Commit.Date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");
                Console.WriteLine($"Message: {profile.Commit.Message}");
                Console.WriteLine(
                    $"Changed files: {profile.Commit.ChangedFiles.Count}");

                WriteClassMetrics(profile.ClassMetrics);
                WriteModuleMetrics(profile.ModuleMetrics);
                WriteStructuralDiff(profile.StructuralDiff);

                if (profile.MessageCheck != null)
                {
                    Console.WriteLine();
                    Console.WriteLine("Commit Message Context:");
                    Console.WriteLine(
                        $"Status: {profile.MessageCheck.Status}");
                    Console.WriteLine(
                        $"Explanation: {profile.MessageCheck.Explanation}");
                }

                Console.WriteLine(
                    $"Locality Score (LS): {FormatNullable(profile.LocalityScore)}");
            }
        }

        private static void WriteClassMetrics(
            IEnumerable<ClassMetrics> metrics)
        {
            Console.WriteLine();
            Console.WriteLine("Class Metrics:");

            foreach (ClassMetrics metric in metrics)
            {
                Console.WriteLine(
                    $"  {metric.ClassFullName}: " +
                    $"CBO = {metric.CBO}, CC = {metric.CC}");
            }
        }

        private static void WriteModuleMetrics(
            IEnumerable<ModuleMetrics> metrics)
        {
            Console.WriteLine();
            Console.WriteLine("Module Metrics:");

            foreach (ModuleMetrics metric in metrics)
            {
                Console.WriteLine(
                    $"  {metric.ModuleName}: " +
                    $"Ca = {metric.Ca}, " +
                    $"Ce = {metric.Ce}, " +
                    $"Instability = {metric.Instability.ToString("F2", CultureInfo.InvariantCulture)}");
            }
        }

        private static void WriteStructuralDiff(
            StructuralDiff? diff)
        {
            Console.WriteLine();
            Console.WriteLine("Structural Changes:");

            if (diff == null)
            {
                Console.WriteLine("  No previous state available for comparison.");
                return;
            }

            WriteStringList("Added types", diff.AddedTypes);
            WriteStringList("Removed types", diff.RemovedTypes);
            WriteStringList("Modified types", diff.ModifiedTypes);
            WriteStringList("Added dependencies", diff.AddedDependencies);
            WriteStringList("Removed dependencies", diff.RemovedDependencies);
            WriteStringList(
                "Module membership changes",
                diff.ModuleMembershipChanges);
        }

        private static void WriteChangeFrequencies(
            Dictionary<string, double> changeFrequencies)
        {
            Console.WriteLine();
            Console.WriteLine("=== Class Change Frequencies (CP) ===");

            if (changeFrequencies.Count == 0)
            {
                Console.WriteLine("No class change frequency data available.");
                return;
            }

            foreach (var item in changeFrequencies.OrderByDescending(
                item => item.Value))
            {
                Console.WriteLine(
                    $"  {item.Key}: {item.Value.ToString("F3", CultureInfo.InvariantCulture)}");
            }
        }

        private static void WriteSignals(IEnumerable<string> signals)
        {
            Console.WriteLine();
            Console.WriteLine("=== Architectural Signals ===");

            WriteStringList("Signals", signals);
        }

        private static void WriteRollbackCandidates(
            IEnumerable<RollbackCandidate> candidates)
        {
            Console.WriteLine();
            Console.WriteLine("=== Potential Rollback Candidates ===");

            foreach (RollbackCandidate candidate in candidates)
            {
                Console.WriteLine();
                Console.WriteLine("----------------------------------------");
                Console.WriteLine($"Commit: {candidate.CommitSha}");
                Console.WriteLine(
                    $"Date: {candidate.CommitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");
                Console.WriteLine(
                    $"Retained classes: {candidate.RetainedClassesPercent.ToString("F2", CultureInfo.InvariantCulture)}%");

                WriteStringList(
                    "Metric comparisons",
                    candidate.MetricComparisons);

                WriteStringList(
                    "Potential advantages",
                    candidate.Advantages);

                WriteStringList(
                    "Risks",
                    candidate.Risks);
            }

            if (!candidates.Any())
            {
                Console.WriteLine("No rollback candidates available.");
            }
        }

        private static void WriteRecommendations(
            IEnumerable<string> recommendations)
        {
            Console.WriteLine();
            Console.WriteLine("=== Recommendations ===");

            WriteStringList("Recommendations", recommendations);
        }

        private static void WriteStringList(
            string title,
            IEnumerable<string> items)
        {
            Console.WriteLine($"  {title}:");

            bool hasItems = false;

            foreach (string item in items)
            {
                Console.WriteLine($"    - {item}");
                hasItems = true;
            }

            if (!hasItems)
            {
                Console.WriteLine("    None.");
            }
        }

        private static string FormatNullable(double? value)
        {
            return value.HasValue
                ? value.Value.ToString("F3", CultureInfo.InvariantCulture)
                : "N/A";
        }
    }
}
