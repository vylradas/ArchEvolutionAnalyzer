using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class TypeStructure
    {
        public string Name { get; set; } = string.Empty;

        public string FullName { get; set; } = string.Empty;

        public string Namespace { get; set; } = string.Empty;

        public string ModuleName { get; set; } = string.Empty;

        public List<string> SourceFiles { get; set; } = new List<string>();

        public List<string> BaseTypes { get; set; } = new List<string>();

        public List<string> Dependencies { get; set; } = new List<string>();

        public List<MethodStructure> Methods { get; set; } = new List<MethodStructure>();
    }
}
