using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Validation;
using DocumentFormat.OpenXml.Wordprocessing;
using LabForge.Models;
using LabForge.Services;

namespace LabForge.Tests;

public sealed class ReportGeneratorTests : IDisposable
{
    private readonly ReportGenerator _generator = new();

    private readonly string _filePath = Path.Combine(Path.GetTempPath(), $"{Guid.NewGuid():N}.docx");

    private readonly MethodologyAnalysis _analysis = new()
    {
        Title = "Лабораторная работа №1",
        Topic = "Закон Ома",
        Goal = "Исследовать зависимость силы тока от напряжения",
        Requirements = ["Использовать систему СИ"],
        Tasks = ["Измерить напряжение", "Измерить силу тока"],
        ReportRequirements = ["Построить график"]
    };

    private readonly LabWorkPlan _plan = new()
    {
        Title = "План эксперимента",
        Steps =
        [
            "Собрать электрическую цепь",
            "Выполнить измерения",
            "Построить график зависимости"
        ]
    };
    private static Body GetBody(WordprocessingDocument document)
    {
        Body? body = document.MainDocumentPart?.Document?.Body;

        Assert.NotNull(body);
        return body;
    }
    [Fact]
    public void Generate_WithValidData_CreatesValidDocx()
    {
        // Arrange
        string methodologyText = "Исходный текст методички.";
        // Act
        _generator.Generate(_filePath, _analysis, _plan, methodologyText);
        // Assert
        Assert.True(File.Exists(_filePath));

        using WordprocessingDocument document = WordprocessingDocument.Open(_filePath, false);

        GetBody(document);

        OpenXmlValidator validator = new();

        var errors = validator.Validate(document).ToList();

        Assert.Empty(errors);
    }

    [Fact]
    public void Generate_WithValidData_ContainsAnalysisAndPlan()
    {
        // Arrange
        string methodologyText = "Исходный текст методички.";

        // Act
        _generator.Generate(_filePath, _analysis, _plan, methodologyText);

        // Assert
        using WordprocessingDocument document = WordprocessingDocument.Open(_filePath, false);

        Body body = GetBody(document);

        List<string> paragraphs = body
            .Descendants<Paragraph>()
            .Select(paragraph => paragraph.InnerText)
            .ToList();

        Assert.Contains(_analysis.Title, paragraphs);
        Assert.Contains($"Тема: {_analysis.Topic}", paragraphs);
        Assert.Contains(_analysis.Goal, paragraphs);

        foreach (string requirement in _analysis.Requirements)
        {
            Assert.Contains($"- {requirement}", paragraphs);
        }
        foreach (string task in _analysis.Tasks)
        {
            Assert.Contains($"- {task}", paragraphs);
        }
        foreach (string requirement in _analysis.ReportRequirements)
        {
            Assert.Contains($"- {requirement}", paragraphs);
        }
        Assert.Contains(_plan.Title, paragraphs);

        for (int i = 0; i < _plan.Steps.Count; i++)
        {
            Assert.Contains($"{i + 1}. {_plan.Steps[i]}", paragraphs);
        }

    }

    [Fact]
    public void Generate_WithMethodologyText_ContainsAppendix()
    {
        // Arrange
        string methodologyText = "Первая строка\r\n\r\n  Вторая строка  \nТок\tНапряжение";

        // Act
        _generator.Generate(_filePath, _analysis, _plan, methodologyText);

        // Assert
        using WordprocessingDocument document = WordprocessingDocument.Open(_filePath, false);

        Body body = GetBody(document);

        List<string> paragraphs = body
            .Descendants<Paragraph>()
            .Select(paragraph => paragraph.InnerText)
            .ToList();

        string appendixTitle = "Приложение. Исходный текст методички";

        Assert.Contains(appendixTitle, paragraphs);

        int appendixIndex = paragraphs.IndexOf(appendixTitle);

        Assert.Equal(
            new[] { "Первая строка", "Вторая строка", "Ток | Напряжение" },
            paragraphs.Skip(appendixIndex + 1));
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public void Generate_WithoutMethodologyText_DoesNotContainAppendix(string methodologyText)
    {
        // Act
        _generator.Generate(_filePath, _analysis, _plan, methodologyText);

        // Assert
        using WordprocessingDocument document = WordprocessingDocument.Open(_filePath, false);

        Body body = GetBody(document);

        List<string> paragraphs = body
            .Descendants<Paragraph>()
            .Select(paragraph => paragraph.InnerText)
            .ToList();

        Assert.DoesNotContain("Приложение. Исходный текст методички", paragraphs);
    }

    public void Dispose()
    {
        File.Delete(_filePath);
    }
}