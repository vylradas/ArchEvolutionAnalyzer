using System;
using System.Collections.Generic;
using System.Text;

namespace ArchAnalyzer.Core.Models
{
    public class ChangedFileInfo
    {
        public string FilePath { get; set; } = string.Empty;
        public FileChangeType ChangeType { get; set; }
    }
}
