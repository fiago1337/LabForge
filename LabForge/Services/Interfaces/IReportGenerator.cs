using LabForge.Models;

namespace LabForge.Services.Interfaces;

public interface IReportGenerator
{
    void Generate(string filePath, MethodologyAnalysis analysis, LabWorkPlan plan, string methodologyText);
}