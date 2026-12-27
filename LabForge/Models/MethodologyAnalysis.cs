using System;
using System.Collections.Generic;
using System.Text;

namespace LabForge.Models
{
    public sealed class MethodologyAnalysis
    {
        public string Title { get; set; } = string.Empty;
        public string Topic { get; set; } = string.Empty;
        public string Goal { get; set; } = string.Empty;
        public List<string> Requirements { get; set; } = [];
        public List<string> Tasks { get; set; } = [];
        public List<string> ReportRequirements { get; set; } = [];
        public List<MethodologySection> Sections { get; set; } = [];
    }
}
