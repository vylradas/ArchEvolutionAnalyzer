using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class AnalysisResult
    {
        public string RepositoryPath { get; set; } = string.Empty;

        public int MaxCommits { get; set; }

        public List<CommitProfile> CommitProfiles { get; set; } =
            new List<CommitProfile>();

        public Dictionary<string, double> ChangeFrequencies { get; set; } =
            new Dictionary<string, double>();

        public List<string> Signals { get; set; } =
            new List<string>();

        public List<string> Recommendations { get; set; } =
            new List<string>();

        public List<RollbackCandidate> RollbackCandidates { get; set; } =
            new List<RollbackCandidate>();
    }
}
