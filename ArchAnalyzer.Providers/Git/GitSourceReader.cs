using System;
using System.Collections.Generic;
using System.IO;
using LibGit2Sharp;

namespace ArchAnalyzer.Providers.Git
{
    public class GitSourceReader
    {
        public Dictionary<string, string> GetCSharpFiles(
            string repositoryPath,
            string commitSha)
        {
            if (string.IsNullOrWhiteSpace(repositoryPath))
            {
                throw new ArgumentException(
                    "Repository path cannot be empty.",
                    nameof(repositoryPath));
            }

            if (string.IsNullOrWhiteSpace(commitSha))
            {
                throw new ArgumentException(
                    "Commit SHA cannot be empty.",
                    nameof(commitSha));
            }

            using (var repository = new Repository(repositoryPath))
            {
                Commit? commit = repository.Lookup<Commit>(commitSha);

                if (commit == null)
                {
                    throw new ArgumentException(
                        "The specified commit was not found in the repository.",
                        nameof(commitSha));
                }

                var sourceFiles = new Dictionary<string, string>();

                ReadTree(commit.Tree, string.Empty, sourceFiles);

                return sourceFiles;
            }
        }

        private static void ReadTree(
            Tree tree,
            string currentPath,
            Dictionary<string, string> sourceFiles)
        {
            foreach (TreeEntry entry in tree)
            {
                string entryPath = string.IsNullOrEmpty(currentPath)
                    ? entry.Name
                    : Path.Combine(currentPath, entry.Name);

                if (entry.Target is Tree subTree)
                {
                    ReadTree(subTree, entryPath, sourceFiles);
                }
                else if (entry.Target is Blob blob &&
                         entryPath.EndsWith(
                             ".cs",
                             StringComparison.OrdinalIgnoreCase))
                {
                    sourceFiles[entryPath] = blob.GetContentText();
                }
            }
        }
    }
}
