using LabForge.Models;
using LabForge.Services.Interfaces;
using LabForge.ViewModel;

namespace LabForge.Tests;

public class MainViewModelTests
{
    private readonly FakeFileDialogService _fileDialog = new();
    private readonly FakeMessageService _message = new();
    private readonly FakeGeminiService _gemini = new();
    private readonly FakeDocumentReader _documentReader = new();

    private MainViewModel CreateViewModel()
    {
        return new MainViewModel(
            _fileDialog,
            _message,
            _gemini,
            _documentReader,
            new FakeReportGenerator());
    }

    private async Task<MainViewModel> CreateViewModelWithCurrentWorkAsync()
    {
        MainViewModel viewModel = CreateViewModel();

        _fileDialog.OpenFilePath = "first.docx";
        _documentReader.DocumentText = "Текст первой методички";

        await viewModel.SelectFileCommand.ExecuteAsync(null);

        viewModel.Analysis = new MethodologyAnalysis
        {
            Title = "Закон Ома"
        };

        viewModel.Title = "Закон Ома";
        viewModel.IsAnalysisConfirmed = true;

        viewModel.Plan = new LabWorkPlan
        {
            Title = "План эксперимента",
            Steps = ["Собрать электрическую цепь"]
        };

        viewModel.PlanTitle = "План эксперимента";
        viewModel.PlanSteps = "Собрать электрическую цепь";
        viewModel.IsPlanConfirmed = true;

        return viewModel;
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

    [Fact]
    public async Task SelectFile_WhenReadingFails_PreservesCurrentWork()
    {
        // Arrange
        MainViewModel viewModel = await CreateViewModelWithCurrentWorkAsync();

        MethodologyAnalysis? previousAnalysis = viewModel.Analysis;
        LabWorkPlan? previousPlan = viewModel.Plan;

        _fileDialog.OpenFilePath = "damaged.docx";
        _documentReader.ReadException = new IOException("Документ повреждён");

        // Act
        await viewModel.SelectFileCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("Выбран файл: first.docx", viewModel.SelectedFileText);
        Assert.Equal("Текст первой методички", viewModel.DocumentContent);
        Assert.Equal("Текст первой методички", viewModel.DocumentText);

        Assert.Same(previousAnalysis, viewModel.Analysis);
        Assert.Same(previousPlan, viewModel.Plan);

        Assert.Equal("Закон Ома", viewModel.Title);
        Assert.Equal("План эксперимента", viewModel.PlanTitle);
        Assert.Equal("Собрать электрическую цепь", viewModel.PlanSteps);

        Assert.True(viewModel.IsAnalysisConfirmed);
        Assert.True(viewModel.IsPlanConfirmed);
        Assert.False(viewModel.IsBusy);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("\r\n\t")]
    public async Task SelectFile_WhenDocumentEmpty_PreservesCurrentWork(string documentText)
    {
        // Arrange
        MainViewModel viewModel = await CreateViewModelWithCurrentWorkAsync();

        MethodologyAnalysis? previousAnalysis = viewModel.Analysis;
        LabWorkPlan? previousPlan = viewModel.Plan;

        _fileDialog.OpenFilePath = "empty.docx";
        _documentReader.DocumentText = documentText;

        // Act
        await viewModel.SelectFileCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("Выбран файл: first.docx", viewModel.SelectedFileText);
        Assert.Equal("Текст первой методички", viewModel.DocumentContent);
        Assert.Equal("Текст первой методички", viewModel.DocumentText);

        Assert.Same(previousAnalysis, viewModel.Analysis);
        Assert.Same(previousPlan, viewModel.Plan);

        Assert.Equal("Закон Ома", viewModel.Title);
        Assert.Equal("План эксперимента", viewModel.PlanTitle);
        Assert.Equal("Собрать электрическую цепь", viewModel.PlanSteps);

        Assert.True(viewModel.IsAnalysisConfirmed);
        Assert.True(viewModel.IsPlanConfirmed);
        Assert.False(viewModel.IsBusy);

        Assert.Equal("В документе не найдено текста.", viewModel.StatusText);
    }

    [Fact]
    public async Task SelectFile_WhenDocumentIsValid_ReplacesCurrentWork()
    {
        // Arrange
        MainViewModel viewModel = await CreateViewModelWithCurrentWorkAsync();

        _fileDialog.OpenFilePath = "second.docx";
        _documentReader.DocumentText = "Текст второй методички";

        // Act
        await viewModel.SelectFileCommand.ExecuteAsync(null);

        // Assert
        Assert.Equal("Выбран файл: second.docx", viewModel.SelectedFileText);
        Assert.Equal("Текст второй методички", viewModel.DocumentContent);
        Assert.Equal("Текст второй методички", viewModel.DocumentText);

        Assert.Null(viewModel.Analysis);
        Assert.Null(viewModel.Plan);

        Assert.Empty(viewModel.Title);
        Assert.Empty(viewModel.PlanTitle);
        Assert.Empty(viewModel.PlanSteps);

        Assert.False(viewModel.IsAnalysisConfirmed);
        Assert.False(viewModel.IsPlanConfirmed);
        Assert.False(viewModel.IsBusy);

        Assert.Equal("Документ успешно прочитан.", viewModel.StatusText);
    }
}

// Test doubles

internal sealed class FakeFileDialogService : IFileDialogService
{
    public string? OpenFilePath { get; set; }
    public string? SaveFilePath { get; set; }

    public string? OpenMethodologyFile() => OpenFilePath;
    public string? SaveReportFile() => SaveFilePath;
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
    public string DocumentText { get; set; } = string.Empty;
    public Exception? ReadException { get; set; }

    public string ReadDocument(string filePath)
    {
        if (ReadException is not null)
            throw ReadException;

        return DocumentText;
    }
}

internal sealed class FakeReportGenerator : IReportGenerator
{
    public void Generate(string filePath, MethodologyAnalysis analysis, LabWorkPlan plan, string methodologyText)
    {
        throw new NotImplementedException();
    }
}
