using System;
using System.Collections.Generic;

namespace ArchAnalyzer.Core.Models
{
    public class CommitInfo
    {
        public string Sha { get; set; } = string.Empty;

        public DateTime Date { get; set; }

        public string Message { get; set; } = string.Empty;

        public string? ParentCommitSha { get; set; }

        public List<ChangedFileInfo> ChangedFiles { get; set; } = new List<ChangedFileInfo>();
    }
}

