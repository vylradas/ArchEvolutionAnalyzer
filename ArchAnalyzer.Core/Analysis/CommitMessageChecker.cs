using System;
using System.Collections.Generic;
using ArchAnalyzer.Core.Models;

namespace ArchAnalyzer.Core.Analysis
{
    public class CommitMessageChecker
    {
        private static readonly HashSet<string> NoContextMessages =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "update",
                "updated",
                "changes",
                "change",
                "fix",
                "fixed",
                "wip",
                "test",
                "tests",
                "initial commit",
                "misc",
                "stuff"
            };

        private static readonly HashSet<string> LimitedContextMessages =
            new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "update code",
                "update files",
                "fix bug",
                "fix bugs",
                "bug fixes",
                "minor fixes",
                "minor changes",
                "code cleanup",
                "refactoring"
            };

        public CommitMessageCheck Check(CommitInfo commit)
        {
            if (commit == null)
            {
                throw new ArgumentNullException(nameof(commit));
            }

            string message = commit.Message?.Trim() ?? string.Empty;

            // Порожнє повідомлення не містить контексту.
            if (string.IsNullOrWhiteSpace(message))
            {
                return CreateResult(
                    commit.Sha,
                    CommitMessageStatus.NoContext,
                    "Повідомлення коміту відсутнє.");
            }

            // Для перевірки використовуємо перший рядок повідомлення.
            string firstLine = message
                .Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0]
                .Trim()
                .TrimEnd('.', '!', '?', ':', ';');

            string normalizedMessage = string.Join(
                " ",
                firstLine.Split(
                    new[] { ' ', '\t' },
                    StringSplitOptions.RemoveEmptyEntries));

            if (NoContextMessages.Contains(normalizedMessage))
            {
                return CreateResult(
                    commit.Sha,
                    CommitMessageStatus.NoContext,
                    "Повідомлення є надто загальним і не пояснює призначення змін.");
            }

            if (LimitedContextMessages.Contains(normalizedMessage))
            {
                return CreateResult(
                    commit.Sha,
                    CommitMessageStatus.LimitedContext,
                    "Повідомлення вказує на загальний характер змін, але не розкриває їх конкретної мети.");
            }

            return CreateResult(
                commit.Sha,
                CommitMessageStatus.HasContext,
                "Повідомлення містить опис змін, який може надати контекст для аналізу коміту.");
        }

        private static CommitMessageCheck CreateResult(
            string commitSha,
            CommitMessageStatus status,
            string explanation)
        {
            return new CommitMessageCheck
            {
                CommitSha = commitSha,
                Status = status,
                Explanation = explanation
            };
        }
    }
}
