using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Metrics
{
    public class LocalityScoreCalculator
    {
        public double? Calculate(
            StructuralDiff? structuralDiff,
            IEnumerable<TypeStructure> previousTypes,
            IEnumerable<TypeStructure> currentTypes)
        {
            if (previousTypes == null)
            {
                throw new ArgumentNullException(nameof(previousTypes));
            }

            if (currentTypes == null)
            {
                throw new ArgumentNullException(nameof(currentTypes));
            }

            if (structuralDiff == null)
            {
                return null;
            }

            bool hasStructuralChanges =
                structuralDiff.AddedTypes.Count > 0 ||
                structuralDiff.RemovedTypes.Count > 0 ||
                structuralDiff.ModifiedTypes.Count > 0 ||
                structuralDiff.AddedDependencies.Count > 0 ||
                structuralDiff.RemovedDependencies.Count > 0 ||
                structuralDiff.ModuleMembershipChanges.Count > 0;

            if (!hasStructuralChanges)
            {
                return null;
            }

            var changedTypeIdentifiers = new HashSet<string>(
                StringComparer.Ordinal);

            AddIdentifiers(
                structuralDiff.AddedTypes,
                changedTypeIdentifiers);

            AddIdentifiers(
                structuralDiff.RemovedTypes,
                changedTypeIdentifiers);

            AddIdentifiers(
                structuralDiff.ModifiedTypes,
                changedTypeIdentifiers);

            AddIdentifiers(
                structuralDiff.ModuleMembershipChanges,
                changedTypeIdentifiers);

            AddDependencyOwners(
                structuralDiff.AddedDependencies,
                changedTypeIdentifiers);

            AddDependencyOwners(
                structuralDiff.RemovedDependencies,
                changedTypeIdentifiers);

            var touchedModules = new HashSet<string>(
                StringComparer.Ordinal);

            IEnumerable<TypeStructure> allTypes =
                previousTypes.Concat(currentTypes);

            foreach (TypeStructure type in allTypes)
            {
                if (type == null)
                {
                    continue;
                }

                string typeIdentifier = GetTypeIdentifier(type);

                if (changedTypeIdentifiers.Contains(typeIdentifier))
                {
                    touchedModules.Add(type.ModuleName);
                }
            }

            if (touchedModules.Count == 0)
            {
                return null;
            }

            return 1.0 / touchedModules.Count;
        }

        private static void AddIdentifiers(
            IEnumerable<string> identifiers,
            HashSet<string> result)
        {
            foreach (string identifier in identifiers)
            {
                if (!string.IsNullOrWhiteSpace(identifier))
                {
                    result.Add(identifier);
                }
            }
        }

        private static void AddDependencyOwners(
            IEnumerable<string> dependencies,
            HashSet<string> result)
        {
            foreach (string dependency in dependencies)
            {
                if (string.IsNullOrWhiteSpace(dependency))
                {
                    continue;
                }

                int separatorIndex = dependency.IndexOf(
                    " -> ",
                    StringComparison.Ordinal);

                if (separatorIndex > 0)
                {
                    string ownerIdentifier = dependency.Substring(
                        0,
                        separatorIndex);

                    result.Add(ownerIdentifier);
                }
            }
        }

        private static string GetTypeIdentifier(TypeStructure type)
        {
            return $"{type.FullName} [{type.ModuleName}]";
        }
    }
}
