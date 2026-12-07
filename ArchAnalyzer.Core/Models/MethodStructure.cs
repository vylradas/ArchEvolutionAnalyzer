using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class MethodStructure
    {
        public string Name { get; set; } = string.Empty;
        public int CyclomaticComplexity { get; set; }
    }
}
