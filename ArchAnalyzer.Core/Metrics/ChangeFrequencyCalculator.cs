using System;
using System.Collections.Generic;
using System.Linq;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Metrics
{
    public class ChangeFrequencyCalculator
    {
        public Dictionary<string, double> Calculate(
            IEnumerable<CommitProfile> commitProfiles)
        {
            if (commitProfiles == null)
            {
                throw new ArgumentNullException(nameof(commitProfiles));
            }

            List<CommitProfile> profiles = commitProfiles.ToList();

            var allTypeKeys = new HashSet<string>(
                StringComparer.Ordinal);

            var changeCounts = new Dictionary<string, int>(
                StringComparer.Ordinal);

            // Збираємо всі класи, які зустрічаються
            // в аналізованій послідовності станів.
            foreach (CommitProfile profile in profiles)
            {
                if (profile == null)
                {
                    throw new ArgumentException(
                        "Commit profiles cannot contain null values.",
                        nameof(commitProfiles));
                }

                if (profile.Types == null)
                {
                    continue;
                }

                foreach (TypeStructure type in profile.Types)
                {
                    if (type == null)
                    {
                        continue;
                    }

                    string typeKey = GetTypeIdentifier(type);

                    allTypeKeys.Add(typeKey);

                    if (!changeCounts.ContainsKey(typeKey))
                    {
                        changeCounts[typeKey] = 0;
                    }
                }
            }

            int totalCommits = profiles.Count;

            // Перший коміт є початковим станом,
            // тому порівняння починаємо з другого.
            for (int i = 1; i < profiles.Count; i++)
            {
                CommitProfile previousProfile = profiles[i - 1];
                CommitProfile currentProfile = profiles[i];

                if (currentProfile.Commit == null ||
                    currentProfile.Commit.ChangedFiles == null)
                {
                    continue;
                }

                var changedFilePaths = new HashSet<string>(
                    StringComparer.Ordinal);

                foreach (ChangedFileInfo changedFile
                         in currentProfile.Commit.ChangedFiles)
                {
                    if (changedFile == null ||
                        string.IsNullOrWhiteSpace(changedFile.FilePath))
                    {
                        continue;
                    }

                    string filePath = NormalizePath(
                        changedFile.FilePath);

                    if (filePath.EndsWith(
                        ".cs",
                        StringComparison.OrdinalIgnoreCase))
                    {
                        changedFilePaths.Add(filePath);
                    }
                }

                if (changedFilePaths.Count == 0)
                {
                    continue;
                }

                // Один клас може бути представлений декількома
                // файлами, але враховується лише один раз за коміт.
                var changedTypeKeys = new HashSet<string>(
                    StringComparer.Ordinal);

                // Перевіряємо попередній і поточний стани,
                // щоб врахувати як видалені, так і додані класи.
                IEnumerable<TypeStructure> affectedTypes =
                    (previousProfile.Types ??
                     new List<TypeStructure>())
                    .Concat(
                        currentProfile.Types ??
                        new List<TypeStructure>());

                foreach (TypeStructure type in affectedTypes)
                {
                    if (type == null || type.SourceFiles == null)
                    {
                        continue;
                    }

                    bool typeChanged = type.SourceFiles.Any(
                        sourceFile =>
                            changedFilePaths.Contains(
                                NormalizePath(sourceFile)));

                    if (typeChanged)
                    {
                        changedTypeKeys.Add(
                            GetTypeIdentifier(type));
                    }
                }

                foreach (string typeKey in changedTypeKeys)
                {
                    if (!changeCounts.ContainsKey(typeKey))
                    {
                        changeCounts[typeKey] = 0;
                    }

                    changeCounts[typeKey]++;
                }
            }

            var results = new Dictionary<string, double>(
                StringComparer.Ordinal);

            if (totalCommits == 0)
            {
                return results;
            }

            foreach (string typeKey in allTypeKeys)
            {
                results[typeKey] =
                    (double)changeCounts[typeKey] / totalCommits;
            }

            return results;
        }

        private static string GetTypeIdentifier(TypeStructure type)
        {
            return $"{type.FullName} [{type.ModuleName}]";
        }

        private static string NormalizePath(string path)
        {
            return path.Replace('\\', '/');
        }
    }
}
