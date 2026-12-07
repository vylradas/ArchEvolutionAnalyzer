using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class CommitMessageCheck
    {
        public string CommitSha { get; set; } = string.Empty;
        public CommitMessageStatus Status { get; set; }
        public string Explanation { get; set; } = string.Empty;
    }
}
