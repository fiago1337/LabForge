using System;
using System.Collections.Generic;
using System.Text;

namespace LabForge.Models
{
    public sealed class MethodologyAnalysis
    {
        public string Title { get; init; } = string.Empty;
        public string Topic { get; init; } = string.Empty;
        public string Goal { get; init; } = string.Empty;
        public List<string> Requirements { get; init; } = [];
        public List<string> Tasks { get; init; } = [];
        public List<string> ReportRequirements { get; init; } = [];
    }
}
