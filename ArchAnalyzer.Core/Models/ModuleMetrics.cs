using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class ModuleMetrics
    {
        public string ModuleName { get; set; } = string.Empty;
        public int Ca { get; set; }
        public int Ce { get; set; }
        public double Instability { get; set; }
    }
}
