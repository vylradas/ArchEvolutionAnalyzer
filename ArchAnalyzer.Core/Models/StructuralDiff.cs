using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class StructuralDiff
    {
        public List<string> AddedTypes { get; set; } = new List<string>();
        public List<string> RemovedTypes { get; set; } = new List<string>();
        public List<string> ModifiedTypes { get; set; } = new List<string>();
        public List<string> AddedDependencies { get; set; } = new List<string>();
        public List<string> RemovedDependencies { get; set; } = new List<string>();
        public List<string> ModuleMembershipChanges { get; set; } = new List<string>();
    }
}
