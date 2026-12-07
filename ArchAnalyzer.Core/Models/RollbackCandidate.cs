using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class RollbackCandidate
    {
        public string CommitSha { get; set; } = string.Empty;
        public DateTime CommitDate { get; set; }
        public CommitProfile Profile { get; set; } = new CommitProfile();
        public StructuralDiff? DifferencesFromCurrent { get; set; }
        public List<string> MetricComparisons { get; set; } = new List<string>();
        public double RetainedClassesPercent { get; set; }
        public List<string> Advantages { get; set; } = new List<string>();
        public List<string> Risks { get; set; } = new List<string>();
    }
}



