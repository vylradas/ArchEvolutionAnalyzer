using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Metrics
{
    public class ClassMetricsCalculator
    {
        public List<ClassMetrics> Calculate(
            IEnumerable<TypeStructure> types)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            var results = new List<ClassMetrics>();

            foreach (TypeStructure type in types)
            {
                int cbo = type.Dependencies
                    .Distinct(StringComparer.Ordinal)
                    .Count();

                int cc = 0;

                if (type.Methods.Count > 0)
                {
                    cc = type.Methods
                        .Max(method => 1 + method.DecisionPoints);
                }

                results.Add(new ClassMetrics
                {
                    ClassFullName = type.FullName,
                    CBO = cbo,
                    CC = cc
                });
            }

            return results;
        }
    }
}
