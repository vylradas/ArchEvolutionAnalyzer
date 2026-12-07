using System;
using System.Collections.Generic;
using System.Linq;
using LibGit2Sharp;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Providers.Git
{
    public class GitHistoryReader
    {
        public List<CommitInfo> GetCommitHistory(string repositoryPath, int maxCommits)
        {
            if (string.IsNullOrWhiteSpace(repositoryPath))
            {
                throw new ArgumentException(
                    "Repository path cannot be empty.",
                    nameof(repositoryPath));
            }

            if (maxCommits <= 0)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(maxCommits),
                    "Maximum number of commits must be greater than zero.");
            }

            using (var repository = new Repository(repositoryPath))
            {
                var commits = new List<Commit>();

                Commit? currentCommit = repository.Head.Tip;

                if (currentCommit == null)
                {
                    throw new InvalidOperationException(
                        "The repository does not contain any commits.");
                }

                // Отримання історії за першим батьківським зв'язком.
                while (currentCommit != null && commits.Count < maxCommits)
                {
                    commits.Add(currentCommit);

                    currentCommit = currentCommit.Parents.FirstOrDefault();
                }

                // Перехід від найстарішого коміту до найновішого.
                commits.Reverse();

                var commitInfos = new List<CommitInfo>();

                for (int i = 0; i < commits.Count; i++)
                {
                    Commit commit = commits[i];

                    var changedFiles = new List<ChangedFileInfo>();

                    // Для першого коміту вибраного діапазону
                    // структурне порівняння не виконується.
                    if (i > 0)
                    {
                        Commit previousCommit = commits[i - 1];

                        TreeChanges changes = repository.Diff.Compare<TreeChanges>(
                            previousCommit.Tree,
                            commit.Tree);

                        foreach (TreeEntryChanges change in changes)
                        {
                            FileChangeType? changeType = MapChangeType(change.Status);

                            if (changeType.HasValue)
                            {
                                changedFiles.Add(new ChangedFileInfo
                                {
                                    FilePath = change.Path,
                                    ChangeType = changeType.Value
                                });
                            }
                        }
                    }

                    Commit? parentCommit = commit.Parents.FirstOrDefault();

                    var commitInfo = new CommitInfo
                    {
                        Sha = commit.Sha,
                        Date = commit.Committer.When.UtcDateTime,
                        Message = commit.Message,
                        ParentCommitSha = parentCommit?.Sha,
                        ChangedFiles = changedFiles
                    };

                    commitInfos.Add(commitInfo);
                }

                return commitInfos;
            }
        }

        private static FileChangeType? MapChangeType(ChangeKind changeKind)
        {
            switch (changeKind)
            {
                case ChangeKind.Added:
                case ChangeKind.Copied:
                    return FileChangeType.Added;

                case ChangeKind.Deleted:
                    return FileChangeType.Deleted;

                case ChangeKind.Modified:
                case ChangeKind.TypeChanged:
                    return FileChangeType.Modified;

                case ChangeKind.Renamed:
                    return FileChangeType.Renamed;

                default:
                    return null;
            }
        }
    }
}
