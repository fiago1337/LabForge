namespace LabForge.Services;


public sealed class ApiConfig
{
    public const string SectionName = "Gemini";
    public const string DefaultModel = "gemini-3.5-flash-lite";

    public string ApiKey { get; init; } = string.Empty;

    public string Model { get; init; } = DefaultModel;
}