using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Analysis
{
    public class MetricChangeAnalyzer
    {
        public List<string> Analyze(
            CommitProfile previousProfile,
            CommitProfile currentProfile)
        {
            if (previousProfile == null)
            {
                throw new ArgumentNullException(nameof(previousProfile));
            }

            if (currentProfile == null)
            {
                throw new ArgumentNullException(nameof(currentProfile));
            }

            var changes = new List<string>();

            CompareClassMetrics(
                previousProfile.ClassMetrics,
                currentProfile.ClassMetrics,
                changes);

            CompareModuleMetrics(
                previousProfile.ModuleMetrics,
                currentProfile.ModuleMetrics,
                changes);

            return changes;
        }

        private static void CompareClassMetrics(
            IEnumerable<ClassMetrics> previousMetrics,
            IEnumerable<ClassMetrics> currentMetrics,
            List<string> changes)
        {
            var previousByClass = previousMetrics
                .GroupBy(metric => metric.ClassFullName)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.Ordinal);

            foreach (ClassMetrics current in currentMetrics)
            {
                if (!previousByClass.TryGetValue(
                    current.ClassFullName,
                    out ClassMetrics? previous))
                {
                    continue;
                }

                AddChange(
                    changes,
                    "CBO",
                    current.ClassFullName,
                    previous.CBO,
                    current.CBO);

                AddChange(
                    changes,
                    "CC",
                    current.ClassFullName,
                    previous.CC,
                    current.CC);
            }
        }

        private static void CompareModuleMetrics(
            IEnumerable<ModuleMetrics> previousMetrics,
            IEnumerable<ModuleMetrics> currentMetrics,
            List<string> changes)
        {
            var previousByModule = previousMetrics
                .ToDictionary(
                    metric => metric.ModuleName,
                    StringComparer.Ordinal);

            foreach (ModuleMetrics current in currentMetrics)
            {
                if (!previousByModule.TryGetValue(
                    current.ModuleName,
                    out ModuleMetrics? previous))
                {
                    continue;
                }

                AddChange(
                    changes,
                    "Ca",
                    current.ModuleName,
                    previous.Ca,
                    current.Ca);

                AddChange(
                    changes,
                    "Ce",
                    current.ModuleName,
                    previous.Ce,
                    current.Ce);

                AddChange(
                    changes,
                    "Instability",
                    current.ModuleName,
                    previous.Instability,
                    current.Instability);
            }
        }

        private static void AddChange(
            List<string> changes,
            string metricName,
            string elementName,
            double previousValue,
            double currentValue)
        {
            double delta = currentValue - previousValue;

            if (delta == 0)
            {
                return;
            }

            string direction = delta > 0
                ? "increased"
                : "decreased";

            changes.Add(
                $"{metricName} {direction} for {elementName}: " +
                $"{previousValue} -> {currentValue} " +
                $"(Delta: {delta:+0.###;-0.###;0})");
        }
    }
}
