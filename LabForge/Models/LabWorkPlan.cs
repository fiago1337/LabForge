using System;
using System.Collections.Generic;
using System.Text;

namespace LabForge.Models;

public sealed class LabWorkPlan
{
    public string Title { get; set; } = string.Empty;
    public List<String> Steps { get; init; } = [];
}