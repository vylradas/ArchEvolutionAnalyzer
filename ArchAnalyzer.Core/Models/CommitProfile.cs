using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class CommitProfile
    {
        public CommitInfo Commit { get; set; } = new CommitInfo();

        public List<TypeStructure> Types { get; set; } = new List<TypeStructure>();

        public List<ClassMetrics> ClassMetrics { get; set; } = new List<ClassMetrics>();

        public List<ModuleMetrics> ModuleMetrics { get; set; } = new List<ModuleMetrics>();

        public StructuralDiff? StructuralDiff { get; set; }

        public CommitMessageCheck? MessageCheck { get; set; }

        public double? LocalityScore { get; set; }
    }
}
