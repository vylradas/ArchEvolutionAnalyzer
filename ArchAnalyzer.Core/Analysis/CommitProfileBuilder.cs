using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;
using ArchAnalyzer.Core.Metrics;

namespace ArchAnalyzer.Core.Analysis
{
    public class CommitProfileBuilder
    {
        private readonly ClassMetricsCalculator _classMetricsCalculator =
            new ClassMetricsCalculator();

        private readonly ModuleMetricsCalculator _moduleMetricsCalculator =
            new ModuleMetricsCalculator();

        private readonly StructuralDiffCalculator _structuralDiffCalculator =
            new StructuralDiffCalculator();

        private readonly CommitMessageChecker _commitMessageChecker =
            new CommitMessageChecker();

        public CommitProfile Build(
            CommitInfo commit,
            IEnumerable<TypeStructure> types,
            IEnumerable<TypeStructure>? previousTypes = null)
        {
            if (commit == null)
            {
                throw new ArgumentNullException(nameof(commit));
            }

            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            List<TypeStructure> currentTypes = types.ToList();

            var profile = new CommitProfile
            {
                Commit = commit,
                Types = currentTypes,

                ClassMetrics = _classMetricsCalculator.Calculate(
                    currentTypes),

                ModuleMetrics = _moduleMetricsCalculator.Calculate(
                    currentTypes),

                MessageCheck = _commitMessageChecker.Check(commit)
            };

            // Структурне порівняння виконується лише за наявності попереднього історичного стану.
            if (previousTypes != null)
            {
                List<TypeStructure> previousTypesList =
                    previousTypes.ToList();

                profile.StructuralDiff =
                    _structuralDiffCalculator.Calculate(
                        previousTypesList,
                        currentTypes);
            }

            return profile;
        }
    }
}
