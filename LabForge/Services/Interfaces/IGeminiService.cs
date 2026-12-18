using LabForge.Models;

namespace LabForge.Services.Interfaces;

public interface IGeminiService
{
    Task<string> GenerateTextAsync(string prompt, int maxTokens = 1024);

    Task<MethodologyAnalysis> AnalyzeMethodologyAsync(string methodologyText);

    Task<LabWorkPlan> GenerateLabWorkPlanAsync(MethodologyAnalysis analysis);
}