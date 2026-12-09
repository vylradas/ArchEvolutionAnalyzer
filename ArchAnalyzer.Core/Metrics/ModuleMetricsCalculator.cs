using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Metrics
{
    public class ModuleMetricsCalculator
    {
        public List<ModuleMetrics> Calculate(
            IEnumerable<TypeStructure> types)
        {
            if (types == null)
            {
                throw new ArgumentNullException(nameof(types));
            }

            var typeList = types.ToList();

            var moduleNames = new HashSet<string>(
                typeList.Select(type => type.ModuleName),
                StringComparer.Ordinal);

            var moduleByType = new Dictionary<string, string>(
                StringComparer.Ordinal);

            foreach (TypeStructure type in typeList)
            {
                moduleByType[type.FullName] = type.ModuleName;
            }

            var outgoingDependencies =
                new Dictionary<string, HashSet<string>>(
                    StringComparer.Ordinal);

            var incomingDependencies =
                new Dictionary<string, HashSet<string>>(
                    StringComparer.Ordinal);

            foreach (string moduleName in moduleNames)
            {
                outgoingDependencies[moduleName] =
                    new HashSet<string>(StringComparer.Ordinal);

                incomingDependencies[moduleName] =
                    new HashSet<string>(StringComparer.Ordinal);
            }

            foreach (TypeStructure type in typeList)
            {
                string sourceModule = type.ModuleName;

                foreach (string dependency in type.Dependencies)
                {
                    if (!moduleByType.TryGetValue(
                            dependency,
                            out string? targetModule))
                    {
                        continue;
                    }

                    if (sourceModule == targetModule)
                    {
                        continue;
                    }

                    outgoingDependencies[sourceModule].Add(targetModule);

                    incomingDependencies[targetModule].Add(sourceModule);
                }
            }

            var results = new List<ModuleMetrics>();

            foreach (string moduleName in moduleNames)
            {
                int ca = incomingDependencies[moduleName].Count;
                int ce = outgoingDependencies[moduleName].Count;

                double instability = ca + ce == 0
                    ? 0
                    : (double)ce / (ca + ce);

                results.Add(new ModuleMetrics
                {
                    ModuleName = moduleName,
                    Ca = ca,
                    Ce = ce,
                    Instability = instability
                });
            }

            return results;
        }
    }
}
