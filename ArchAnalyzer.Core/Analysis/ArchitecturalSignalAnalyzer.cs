using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;
using ArchAnalyzer.Core.Metrics;

namespace ArchAnalyzer.Core.Analysis
{
    public class ArchitecturalSignalAnalyzer
    {
        public List<string> Analyze(
            IEnumerable<CommitProfile> commitProfiles)
        {
            if (commitProfiles == null)
            {
                throw new ArgumentNullException(nameof(commitProfiles));
            }

            List<CommitProfile> profiles = commitProfiles.ToList();

            if (profiles.Any(profile => profile == null))
            {
                throw new ArgumentException(
                    "Commit profiles cannot contain null values.",
                    nameof(commitProfiles));
            }

            var signals = new List<string>();

            if (profiles.Count == 0)
            {
                return signals;
            }

            var metricAnalyzer = new MetricChangeAnalyzer();

            // Аналіз змін між послідовними комітами.
            for (int i = 1; i < profiles.Count; i++)
            {
                CommitProfile previousProfile = profiles[i - 1];
                CommitProfile currentProfile = profiles[i];

                // Повторне використання аналізатора змін метрик.
                signals.AddRange(
                    metricAnalyzer.Analyze(
                        previousProfile,
                        currentProfile));

                AnalyzeNewInterModuleDependencies(
                    currentProfile.StructuralDiff,
                    signals);

                AnalyzeChangesAcrossModules(
                    currentProfile.StructuralDiff,
                    signals);
            }

            // Аналіз повторних змін тих самих класів.
            AnalyzeRepeatedClassChanges(profiles, signals);

            return signals;
        }

        private static void AnalyzeNewInterModuleDependencies(
            StructuralDiff? structuralDiff,
            List<string> signals)
        {
            if (structuralDiff == null)
            {
                return;
            }

            foreach (string dependency in structuralDiff.AddedDependencies)
            {
                int arrowIndex = dependency.IndexOf(
                    " -> ",
                    StringComparison.Ordinal);

                if (arrowIndex < 0)
                {
                    continue;
                }

                string source = dependency.Substring(0, arrowIndex);
                string target = dependency.Substring(arrowIndex + 4);

                string sourceModule = GetModuleName(source);
                string targetModule = GetModuleName(target);

                if (!string.IsNullOrEmpty(sourceModule) &&
                    !string.IsNullOrEmpty(targetModule) &&
                    sourceModule != targetModule)
                {
                    signals.Add(
                        $"New inter-module dependency: {dependency}.");
                }
            }
        }

        private static void AnalyzeChangesAcrossModules(
            StructuralDiff? structuralDiff,
            List<string> signals)
        {
            if (structuralDiff == null)
            {
                return;
            }

            var touchedModules = new HashSet<string>(
                StringComparer.Ordinal);

            AddModules(
                structuralDiff.AddedTypes,
                touchedModules);

            AddModules(
                structuralDiff.RemovedTypes,
                touchedModules);

            AddModules(
                structuralDiff.ModifiedTypes,
                touchedModules);

            AddModules(
                structuralDiff.ModuleMembershipChanges,
                touchedModules);

            foreach (string dependency in structuralDiff.AddedDependencies)
            {
                AddModulesFromDependency(
                    dependency,
                    touchedModules);
            }

            foreach (string dependency in structuralDiff.RemovedDependencies)
            {
                AddModulesFromDependency(
                    dependency,
                    touchedModules);
            }

            if (touchedModules.Count > 1)
            {
                signals.Add(
                    $"Structural changes affected {touchedModules.Count} modules.");
            }
        }

        private static void AnalyzeRepeatedClassChanges(
            List<CommitProfile> profiles,
            List<string> signals)
        {
            var calculator = new ChangeFrequencyCalculator();

            Dictionary<string, double> frequencies =
                calculator.Calculate(profiles);

            int totalCommits = profiles.Count;

            foreach (var frequency in frequencies)
            {
                // CP > 1 / N означає, що клас змінювався
                // більше ніж в одному коміті.
                if (frequency.Value > 1.0 / totalCommits)
                {
                    signals.Add(
                        $"Repeated changes detected for {frequency.Key}.");
                }
            }
        }

        private static void AddModules(
            IEnumerable<string> identifiers,
            HashSet<string> modules)
        {
            foreach (string identifier in identifiers)
            {
                string moduleName = GetModuleName(identifier);

                if (!string.IsNullOrEmpty(moduleName))
                {
                    modules.Add(moduleName);
                }
            }
        }

        private static void AddModulesFromDependency(
            string dependency,
            HashSet<string> modules)
        {
            int arrowIndex = dependency.IndexOf(
                " -> ",
                StringComparison.Ordinal);

            if (arrowIndex < 0)
            {
                return;
            }

            string source = dependency.Substring(0, arrowIndex);
            string target = dependency.Substring(arrowIndex + 4);

            AddModuleFromIdentifier(source, modules);
            AddModuleFromIdentifier(target, modules);
        }

        private static void AddModuleFromIdentifier(
            string identifier,
            HashSet<string> modules)
        {
            string moduleName = GetModuleName(identifier);

            if (!string.IsNullOrEmpty(moduleName))
            {
                modules.Add(moduleName);
            }
        }

        private static string GetModuleName(string identifier)
        {
            int openingBracket = identifier.LastIndexOf('[');
            int closingBracket = identifier.LastIndexOf(']');

            if (openingBracket < 0 ||
                closingBracket <= openingBracket)
            {
                return string.Empty;
            }

            return identifier.Substring(
                openingBracket + 1,
                closingBracket - openingBracket - 1);
        }
    }
}
