using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ArchAnalyzer.Core.Analysis;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Recommendations
{
    public class RollbackCandidateAnalyzer
    {
        public List<RollbackCandidate> Analyze(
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

            var candidates = new List<RollbackCandidate>();

            if (profiles.Count < 2)
            {
                return candidates;
            }

            CommitProfile currentProfile = profiles[profiles.Count - 1];

            var structuralDiffCalculator =
                new StructuralDiffCalculator();

            var metricChangeAnalyzer =
                new MetricChangeAnalyzer();

            // Кожен попередній стан розглядається
            // як потенційний кандидат на відновлення.
            for (int i = 0; i < profiles.Count - 1; i++)
            {
                CommitProfile candidateProfile = profiles[i];

                StructuralDiff differences =
                    structuralDiffCalculator.Calculate(
                        candidateProfile.Types,
                        currentProfile.Types);

                var candidate = new RollbackCandidate
                {
                    CommitSha = candidateProfile.Commit.Sha,
                    CommitDate = candidateProfile.Commit.Date,
                    Profile = candidateProfile,
                    DifferencesFromCurrent = differences,
                    RetainedClassesPercent = CalculateRetainedClassesPercent(
                        currentProfile.Types,
                        candidateProfile.Types)
                };

                // Порівняння метрик кандидата з поточним станом.
                candidate.MetricComparisons.AddRange(
                    metricChangeAnalyzer.Analyze(
                        candidateProfile,
                        currentProfile));

                AddMetricSummary(
                    candidateProfile,
                    currentProfile,
                    candidate.MetricComparisons);

                AnalyzeAdvantagesAndRisks(
                    candidateProfile,
                    currentProfile,
                    candidate);

                candidates.Add(candidate);
            }

            return candidates;
        }

        private static double CalculateRetainedClassesPercent(
            IEnumerable<TypeStructure> currentTypes,
            IEnumerable<TypeStructure> candidateTypes)
        {
            var currentClassIdentifiers = new HashSet<string>(
                currentTypes.Select(GetTypeIdentifier),
                StringComparer.Ordinal);

            var candidateClassIdentifiers = new HashSet<string>(
                candidateTypes.Select(GetTypeIdentifier),
                StringComparer.Ordinal);

            if (currentClassIdentifiers.Count == 0)
            {
                return 0;
            }

            int retainedClasses = currentClassIdentifiers.Count(
                candidateClassIdentifiers.Contains);

            return (double)retainedClasses /
                   currentClassIdentifiers.Count * 100.0;
        }

        private static void AddMetricSummary(
            CommitProfile candidateProfile,
            CommitProfile currentProfile,
            List<string> comparisons)
        {
            AddAverageComparison(
                "Average CBO",
                candidateProfile.ClassMetrics.Select(metric => metric.CBO),
                currentProfile.ClassMetrics.Select(metric => metric.CBO),
                comparisons);

            AddAverageComparison(
                "Average CC",
                candidateProfile.ClassMetrics.Select(metric => metric.CC),
                currentProfile.ClassMetrics.Select(metric => metric.CC),
                comparisons);

            int candidateCe = candidateProfile.ModuleMetrics.Sum(
                metric => metric.Ce);

            int currentCe = currentProfile.ModuleMetrics.Sum(
                metric => metric.Ce);

            comparisons.Add(
                $"Total module Ce: {candidateCe} -> {currentCe}.");
        }

        private static void AddAverageComparison(
            string metricName,
            IEnumerable<int> candidateValues,
            IEnumerable<int> currentValues,
            List<string> comparisons)
        {
            List<int> candidateList = candidateValues.ToList();
            List<int> currentList = currentValues.ToList();

            if (candidateList.Count == 0 || currentList.Count == 0)
            {
                return;
            }

            double candidateAverage = candidateList.Average();
            double currentAverage = currentList.Average();

            comparisons.Add(
                $"{metricName}: " +
                $"{candidateAverage.ToString("F2", CultureInfo.InvariantCulture)} -> " +
                $"{currentAverage.ToString("F2", CultureInfo.InvariantCulture)}.");
        }

        private static void AnalyzeAdvantagesAndRisks(
            CommitProfile candidateProfile,
            CommitProfile currentProfile,
            RollbackCandidate candidate)
        {
            double candidateAverageCbo = GetAverageCbo(candidateProfile);
            double currentAverageCbo = GetAverageCbo(currentProfile);

            if (candidateAverageCbo < currentAverageCbo)
            {
                candidate.Advantages.Add(
                    "The candidate has a lower average CBO.");
            }

            double candidateAverageCc = GetAverageCc(candidateProfile);
            double currentAverageCc = GetAverageCc(currentProfile);

            if (candidateAverageCc < currentAverageCc)
            {
                candidate.Advantages.Add(
                    "The candidate has a lower average CC.");
            }

            int candidateCe = candidateProfile.ModuleMetrics.Sum(
                metric => metric.Ce);

            int currentCe = currentProfile.ModuleMetrics.Sum(
                metric => metric.Ce);

            if (candidateCe < currentCe)
            {
                candidate.Advantages.Add(
                    "The candidate has fewer total outgoing inter-module dependencies.");
            }

            if (candidate.RetainedClassesPercent < 100.0)
            {
                candidate.Risks.Add(
                    "The candidate does not contain all classes present in the current state.");
            }

            if (candidateProfile.MessageCheck != null &&
                candidateProfile.MessageCheck.Status !=
                    CommitMessageStatus.HasContext)
            {
                candidate.Risks.Add(
                    "The candidate commit message provides limited or no context.");
            }

            if (candidate.Advantages.Count == 0)
            {
                candidate.Advantages.Add(
                    "No potential structural advantages were identified by the implemented comparisons.");
            }

            if (candidate.Risks.Count == 0)
            {
                candidate.Risks.Add(
                    "No specific risks were identified by the implemented checks. Functional compatibility has not been verified.");
            }
        }

        private static double GetAverageCbo(CommitProfile profile)
        {
            return profile.ClassMetrics.Count == 0
                ? 0
                : profile.ClassMetrics.Average(metric => metric.CBO);
        }

        private static double GetAverageCc(CommitProfile profile)
        {
            return profile.ClassMetrics.Count == 0
                ? 0
                : profile.ClassMetrics.Average(metric => metric.CC);
        }

        private static string GetTypeIdentifier(TypeStructure type)
        {
            return $"{type.FullName} [{type.ModuleName}]";
        }
    }
}
