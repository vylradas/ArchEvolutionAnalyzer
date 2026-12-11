using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Recommendations
{
    public class RecommendationGenerator
    {
        public List<string> Generate(
            IEnumerable<string> signals,
            IEnumerable<RollbackCandidate> rollbackCandidates)
        {
            if (signals == null)
            {
                throw new ArgumentNullException(nameof(signals));
            }

            if (rollbackCandidates == null)
            {
                throw new ArgumentNullException(nameof(rollbackCandidates));
            }

            List<string> signalList = signals.ToList();
            List<RollbackCandidate> candidates =
                rollbackCandidates.ToList();

            if (signalList.Any(string.IsNullOrWhiteSpace))
            {
                throw new ArgumentException(
                    "Signals cannot contain empty values.",
                    nameof(signals));
            }

            if (candidates.Any(candidate => candidate == null))
            {
                throw new ArgumentException(
                    "Rollback candidates cannot contain null values.",
                    nameof(rollbackCandidates));
            }

            var recommendations = new List<string>();

            // Загальна рекомендація за результатами аналізу сигналів.
            if (signalList.Count > 0)
            {
                recommendations.Add(
                    $"The analysis detected {signalList.Count} architectural signals. " +
                    "Review the corresponding structural and metric changes " +
                    "to determine whether they are justified by current requirements.");
            }
            else
            {
                recommendations.Add(
                    "No architectural signals requiring additional attention " +
                    "were detected by the implemented checks. " +
                    "This does not guarantee the absence of architectural problems.");
            }

            // Рекомендації щодо потенційних точок відновлення.
            if (candidates.Count == 0)
            {
                recommendations.Add(
                    "There are not enough historical commits to compare " +
                    "potential rollback candidates.");
            }
            else
            {
                recommendations.Add(
                    $"The analysis identified {candidates.Count} historical " +
                    "states that can be considered as potential rollback candidates.");

                foreach (RollbackCandidate candidate in candidates)
                {
                    AddCandidateRecommendation(
                        candidate,
                        recommendations);
                }
            }

            recommendations.Add(
                "The identified signals and rollback candidates are intended " +
                "to support developer review. They do not determine an " +
                "automatically optimal architectural state.");

            return recommendations;
        }

        private static void AddCandidateRecommendation(
            RollbackCandidate candidate,
            List<string> recommendations)
        {
            string commitDate = candidate.CommitDate.ToString(
                "yyyy-MM-dd",
                CultureInfo.InvariantCulture);

            recommendations.Add(
                $"Review potential rollback candidate {candidate.CommitSha} " +
                $"({commitDate}). It retains " +
                $"{candidate.RetainedClassesPercent.ToString("F2", CultureInfo.InvariantCulture)}% " +
                "of the classes present in the current state.");

            foreach (string advantage in candidate.Advantages)
            {
                recommendations.Add(
                    $"Potential advantage of {candidate.CommitSha}: {advantage}");
            }

            foreach (string risk in candidate.Risks)
            {
                recommendations.Add(
                    $"Risk of considering {candidate.CommitSha}: {risk}");
            }

            if (candidate.Profile.MessageCheck != null)
            {
                recommendations.Add(
                    $"Commit message context for {candidate.CommitSha}: " +
                    $"{candidate.Profile.MessageCheck.Status}. " +
                    candidate.Profile.MessageCheck.Explanation);
            }
        }
    }
}
