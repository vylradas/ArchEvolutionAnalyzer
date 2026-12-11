using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Cli.Reporting
{
    public class MarkdownReportWriter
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

            var report = new StringBuilder();

            report.AppendLine("# ArchAnalyzer Report");
            report.AppendLine();

            WriteSummary(result, report);
            WriteCommitProfiles(result.CommitProfiles, report);
            WriteChangeFrequencies(result.ChangeFrequencies, report);
            WriteSignals(result.Signals, report);
            WriteRollbackCandidates(result.RollbackCandidates, report);
            WriteRecommendations(result.Recommendations, report);

            string fullPath = Path.GetFullPath(outputPath);

            string? directoryPath = Path.GetDirectoryName(fullPath);

            if (!string.IsNullOrEmpty(directoryPath))
            {
                Directory.CreateDirectory(directoryPath);
            }

            File.WriteAllText(
                fullPath,
                report.ToString(),
                new UTF8Encoding(false));
        }

        private static void WriteSummary(
            AnalysisResult result,
            StringBuilder report)
        {
            report.AppendLine("## Analysis Summary");
            report.AppendLine();

            report.AppendLine(
                $"- **Repository:** {result.RepositoryPath}");

            report.AppendLine(
                $"- **Commits analyzed:** {result.CommitProfiles.Count}");

            report.AppendLine(
                $"- **Maximum commits:** {result.MaxCommits}");

            report.AppendLine(
                $"- **Classes with CP:** {result.ChangeFrequencies.Count}");

            report.AppendLine(
                $"- **Architectural signals:** {result.Signals.Count}");

            report.AppendLine(
                $"- **Rollback candidates:** {result.RollbackCandidates.Count}");

            report.AppendLine();
        }

        private static void WriteCommitProfiles(
            IEnumerable<CommitProfile> commitProfiles,
            StringBuilder report)
        {
            report.AppendLine("## Commit Analysis");
            report.AppendLine();

            foreach (CommitProfile profile in commitProfiles)
            {
                report.AppendLine(
                    $"### Commit: `{profile.Commit.Sha}`");

                report.AppendLine();

                report.AppendLine(
                    $"- **Date:** {profile.Commit.Date.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture)}");

                report.AppendLine(
                    $"- **Message:** {profile.Commit.Message}");

                report.AppendLine(
                    $"- **Changed files:** {profile.Commit.ChangedFiles.Count}");

                report.AppendLine();

                WriteClassMetrics(profile.ClassMetrics, report);
                WriteModuleMetrics(profile.ModuleMetrics, report);
                WriteStructuralDiff(profile.StructuralDiff, report);

                if (profile.MessageCheck != null)
                {
                    report.AppendLine("#### Commit Message Context");
                    report.AppendLine();

                    report.AppendLine(
                        $"- **Status:** {profile.MessageCheck.Status}");

                    report.AppendLine(
                        $"- **Explanation:** {profile.MessageCheck.Explanation}");

                    report.AppendLine();
                }

                report.AppendLine(
                    $"- **Locality Score (LS):** {FormatNullable(profile.LocalityScore)}");

                report.AppendLine();
                report.AppendLine("---");
                report.AppendLine();
            }
        }

        private static void WriteClassMetrics(
            IEnumerable<ClassMetrics> metrics,
            StringBuilder report)
        {
            report.AppendLine("#### Class Metrics");
            report.AppendLine();

            report.AppendLine("| Class | CBO | CC |");
            report.AppendLine("|---|---:|---:|");

            bool hasItems = false;

            foreach (ClassMetrics metric in metrics)
            {
                report.AppendLine(
                    $"| {metric.ClassFullName} | {metric.CBO} | {metric.CC} |");

                hasItems = true;
            }

            if (!hasItems)
            {
                report.AppendLine("| No data | - | - |");
            }

            report.AppendLine();
        }

        private static void WriteModuleMetrics(
            IEnumerable<ModuleMetrics> metrics,
            StringBuilder report)
        {
            report.AppendLine("#### Module Metrics");
            report.AppendLine();

            report.AppendLine(
                "| Module | Ca | Ce | Instability |");

            report.AppendLine(
                "|---|---:|---:|---:|");

            bool hasItems = false;

            foreach (ModuleMetrics metric in metrics)
            {
                report.AppendLine(
                    $"| {metric.ModuleName} | " +
                    $"{metric.Ca} | " +
                    $"{metric.Ce} | " +
                    $"{metric.Instability.ToString("F3", CultureInfo.InvariantCulture)} |");

                hasItems = true;
            }

            if (!hasItems)
            {
                report.AppendLine("| No data | - | - | - |");
            }

            report.AppendLine();
        }

        private static void WriteStructuralDiff(
            StructuralDiff? diff,
            StringBuilder report)
        {
            report.AppendLine("#### Structural Changes");
            report.AppendLine();

            if (diff == null)
            {
                report.AppendLine(
                    "No previous state available for comparison.");

                report.AppendLine();
                return;
            }

            WriteStringList("Added types", diff.AddedTypes, report);
            WriteStringList("Removed types", diff.RemovedTypes, report);
            WriteStringList("Modified types", diff.ModifiedTypes, report);
            WriteStringList("Added dependencies", diff.AddedDependencies, report);
            WriteStringList("Removed dependencies", diff.RemovedDependencies, report);

            WriteStringList(
                "Module membership changes",
                diff.ModuleMembershipChanges,
                report);
        }

        private static void WriteChangeFrequencies(
            Dictionary<string, double> changeFrequencies,
            StringBuilder report)
        {
            report.AppendLine("## Class Change Frequencies (CP)");
            report.AppendLine();

            if (changeFrequencies.Count == 0)
            {
                report.AppendLine("No class change frequency data available.");
                report.AppendLine();
                return;
            }

            report.AppendLine("| Class | CP |");
            report.AppendLine("|---|---:|");

            foreach (var item in changeFrequencies.OrderByDescending(
                item => item.Value))
            {
                report.AppendLine(
                    $"| {item.Key} | " +
                    $"{item.Value.ToString("F3", CultureInfo.InvariantCulture)} |");
            }

            report.AppendLine();
        }

        private static void WriteSignals(
            IEnumerable<string> signals,
            StringBuilder report)
        {
            report.AppendLine("## Architectural Signals");
            report.AppendLine();

            WriteStringList("Detected signals", signals, report);
        }

        private static void WriteRollbackCandidates(
            IEnumerable<RollbackCandidate> candidates,
            StringBuilder report)
        {
            report.AppendLine("## Potential Rollback Candidates");
            report.AppendLine();

            bool hasCandidates = false;

            foreach (RollbackCandidate candidate in candidates)
            {
                hasCandidates = true;

                report.AppendLine(
                    $"### Commit: `{candidate.CommitSha}`");

                report.AppendLine();

                report.AppendLine(
                    $"- **Date:** {candidate.CommitDate.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture)}");

                report.AppendLine(
                    $"- **Retained classes:** {candidate.RetainedClassesPercent.ToString("F2", CultureInfo.InvariantCulture)}%");

                report.AppendLine();

                WriteStringList(
                    "Metric comparisons",
                    candidate.MetricComparisons,
                    report);

                if (candidate.DifferencesFromCurrent != null)
                {
                    WriteStructuralDiff(
                        candidate.DifferencesFromCurrent,
                        report);
                }

                WriteStringList(
                    "Potential advantages",
                    candidate.Advantages,
                    report);

                WriteStringList(
                    "Risks",
                    candidate.Risks,
                    report);

                report.AppendLine("---");
                report.AppendLine();
            }

            if (!hasCandidates)
            {
                report.AppendLine("No rollback candidates available.");
                report.AppendLine();
            }
        }

        private static void WriteRecommendations(
            IEnumerable<string> recommendations,
            StringBuilder report)
        {
            report.AppendLine("## Recommendations");
            report.AppendLine();

            WriteStringList(
                "Recommendations",
                recommendations,
                report);
        }

        private static void WriteStringList(
            string title,
            IEnumerable<string> items,
            StringBuilder report)
        {
            report.AppendLine($"**{title}:**");

            bool hasItems = false;

            foreach (string item in items)
            {
                report.AppendLine($"- {item}");
                hasItems = true;
            }

            if (!hasItems)
            {
                report.AppendLine("- None.");
            }

            report.AppendLine();
        }

        private static string FormatNullable(double? value)
        {
            return value.HasValue
                ? value.Value.ToString("F3", CultureInfo.InvariantCulture)
                : "N/A";
        }
    }
}
