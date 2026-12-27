
using LabForge.Models;
using LabForge.Services.Interfaces;
using LabForge.ViewModel;

namespace LabForge.Tests;

public class MainViewModelTests
{
    private readonly FakeFileDialogService _fileDialog = new();
    private readonly FakeMessageService _message = new();
    private readonly FakeGeminiService _gemini = new();

    private MainViewModel CreateViewModel()
    {
        return new MainViewModel(
            _fileDialog,
            _message,
            _gemini,
            new FakeDocumentReader(),
            new FakeReportGenerator());
    }

    [Fact]
    public async Task AnalyzeDocument_WithoutDocument_ShowsWarning()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel();

        // Act
        await viewModel.AnalyzeDocumentCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, _message.WarningCount);
        Assert.Equal(0, _gemini.AnalyzeCallCount);
    }

    [Fact]
    public async Task GeneratePlan_WithoutConfirmedAnalysis_ShowsWarning()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel();

        // Act
        await viewModel.GeneratePlanCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal(1, _message.WarningCount);
        Assert.Equal(0, _gemini.GeneratePlanCallCount);
    }

    [Fact]
    public void ConfirmAnalysis_WithoutAnalysis_ShowsWarning()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel();

        // Act
        viewModel.ConfirmAnalysisCommand.Execute(null);

        // Assert
        Assert.Equal(1, _message.WarningCount);
        Assert.Equal(0, _message.ConfirmCount);
    }

    [Fact]
    public void ChangingAnalysisField_InvalidatesConfirmation()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel();

        viewModel.IsAnalysisConfirmed = true;
        viewModel.IsPlanConfirmed = true;

        // Act
        viewModel.Title = "Новое название";

        // Assert
        Assert.False(viewModel.IsAnalysisConfirmed);
        Assert.False(viewModel.IsPlanConfirmed);
        Assert.Equal("Анализ изменён. Подтвердите его повторно.",
            viewModel.StatusText);
    }

    [Fact]
    public void ChangingPlanField_InvalidatesPlanConfirmation()
    {
        // Arrange
        MainViewModel viewModel = CreateViewModel();
        viewModel.IsPlanConfirmed = true;

        // Act
        viewModel.PlanTitle = "Новый план";

        // Assert
        Assert.False(viewModel.IsPlanConfirmed);
        Assert.Equal("План изменён. Подтвердите его повторно.",
            viewModel.StatusText);
    }
}

// Test doubles

internal sealed class FakeFileDialogService : IFileDialogService
{
    public string? OpenMethodologyFile() => null;
    public string? SaveReportFile() => null;
}

internal sealed class FakeMessageService : IMessageService
{
    public int WarningCount { get; private set; }
    public int ConfirmCount { get; private set; }

    public void ShowInformation(string message, string title) { }

    public void ShowWarning(string message, string title)
    {
        WarningCount++;
    }

    public void ShowError(string message, string title) { }

    public bool Confirm(string message, string title)
    {
        ConfirmCount++;
        return true;
    }
}

internal sealed class FakeGeminiService : IGeminiService
{
    public int AnalyzeCallCount { get; private set; }
    public int GeneratePlanCallCount { get; private set; }

    public Task<string> GenerateTextAsync(string prompt, int maxTokens = 1024)
    {
        throw new NotImplementedException();
    }

    public Task<MethodologyAnalysis> AnalyzeMethodologyAsync(string methodologyText)
    {
        AnalyzeCallCount++;
        throw new NotImplementedException();
    }

    public Task<LabWorkPlan> GenerateLabWorkPlanAsync(MethodologyAnalysis analysis)
    {
        GeneratePlanCallCount++;
        throw new NotImplementedException();
    }
}

internal sealed class FakeDocumentReader : IDocumentReader
{
    public string ReadDocument(string filePath)
    {
        throw new NotImplementedException();
    }
}

internal sealed class FakeReportGenerator : IReportGenerator
{
    public void Generate(string filePath,MethodologyAnalysis analysis,LabWorkPlan plan, string methodologyText)
    {
        throw new NotImplementedException();
    }
}
