using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Analysis
{
    public class StructuralDiffCalculator
    {
        public StructuralDiff Calculate(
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

            var previousList = previousTypes.ToList();
            var currentList = currentTypes.ToList();

            var previousByKey = previousList.ToDictionary(
                type => (type.FullName, type.ModuleName));

            var currentByKey = currentList.ToDictionary(
                type => (type.FullName, type.ModuleName));

            var diff = new StructuralDiff();

            var previousKeys = new HashSet<(string, string)>(
                previousByKey.Keys);

            var currentKeys = new HashSet<(string, string)>(
                currentByKey.Keys);

            // Визначення доданих типів.
            foreach (var key in currentKeys.Except(previousKeys))
            {
                diff.AddedTypes.Add(
                    FormatTypeIdentifier(key.Item1, key.Item2));
            }

            // Визначення видалених типів.
            foreach (var key in previousKeys.Except(currentKeys))
            {
                diff.RemovedTypes.Add(
                    FormatTypeIdentifier(key.Item1, key.Item2));
            }

            // Порівняння типів, які зберегли ідентичність.
            foreach (var key in previousKeys.Intersect(currentKeys))
            {
                TypeStructure previousType = previousByKey[key];
                TypeStructure currentType = currentByKey[key];

                bool baseTypesChanged = !previousType.BaseTypes
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .SequenceEqual(
                        currentType.BaseTypes.OrderBy(
                            value => value,
                            StringComparer.Ordinal));

                bool dependenciesChanged = !previousType.Dependencies
                    .OrderBy(value => value, StringComparer.Ordinal)
                    .SequenceEqual(
                        currentType.Dependencies.OrderBy(
                            value => value,
                            StringComparer.Ordinal));

                bool methodsChanged = !GetMethodDescriptions(previousType)
                    .SequenceEqual(GetMethodDescriptions(currentType));

                if (baseTypesChanged ||
                    dependenciesChanged ||
                    methodsChanged)
                {
                    diff.ModifiedTypes.Add(
                        FormatTypeIdentifier(
                            key.Item1,
                            key.Item2));
                }
            }

            // Порівняння всіх залежностей між двома станами.
            var previousDependencies =
                GetDependencyDescriptions(previousList);

            var currentDependencies =
                GetDependencyDescriptions(currentList);

            foreach (string dependency in currentDependencies
                         .Except(
                             previousDependencies,
                             StringComparer.Ordinal)
                         .OrderBy(value => value, StringComparer.Ordinal))
            {
                diff.AddedDependencies.Add(dependency);
            }

            foreach (string dependency in previousDependencies
                         .Except(
                             currentDependencies,
                             StringComparer.Ordinal)
                         .OrderBy(value => value, StringComparer.Ordinal))
            {
                diff.RemovedDependencies.Add(dependency);
            }

            // Визначення зміни модуля для типів з однаковим FullName.
            var previousByFullName = previousList
                .GroupBy(type => type.FullName)
                .Where(group => group.Count() == 1)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.Ordinal);

            var currentByFullName = currentList
                .GroupBy(type => type.FullName)
                .Where(group => group.Count() == 1)
                .ToDictionary(
                    group => group.Key,
                    group => group.First(),
                    StringComparer.Ordinal);

            foreach (string fullName in previousByFullName.Keys
                         .Intersect(
                             currentByFullName.Keys,
                             StringComparer.Ordinal))
            {
                TypeStructure previousType =
                    previousByFullName[fullName];

                TypeStructure currentType =
                    currentByFullName[fullName];

                if (!string.Equals(
                        previousType.ModuleName,
                        currentType.ModuleName,
                        StringComparison.Ordinal))
                {
                    diff.ModuleMembershipChanges.Add(
                        $"{fullName}: {previousType.ModuleName} -> " +
                        $"{currentType.ModuleName}");
                }
            }

            return diff;
        }

        private static HashSet<string> GetDependencyDescriptions(
            IEnumerable<TypeStructure> types)
        {
            var dependencies = new HashSet<string>(
                StringComparer.Ordinal);

            foreach (TypeStructure type in types)
            {
                foreach (string dependency in type.Dependencies)
                {
                    dependencies.Add(
                        FormatDependency(type, dependency));
                }
            }

            return dependencies;
        }

        private static List<string> GetMethodDescriptions(
            TypeStructure type)
        {
            return type.Methods
                .Select(method =>
                    $"{method.Name}:{method.DecisionPoints}")
                .OrderBy(value => value, StringComparer.Ordinal)
                .ToList();
        }

        private static string FormatTypeIdentifier(
            string fullName,
            string moduleName)
        {
            return $"{fullName} [{moduleName}]";
        }

        private static string FormatDependency(
            TypeStructure type,
            string dependency)
        {
            return $"{type.FullName} [{type.ModuleName}] -> {dependency}";
        }
    }
}
