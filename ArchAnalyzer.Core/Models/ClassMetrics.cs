using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class ClassMetrics
    {
        public string ClassFullName { get; set; } = string.Empty;
        public int CBO { get; set; }
        public int CC { get; set; }
    }
}
