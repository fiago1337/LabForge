
using System;
using System.IO;
using System.Linq;
using System.Collections.Generic;
using System.Threading.Tasks;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LabForge.Models;
using LabForge.Services;
using LabForge.Services.Interfaces;

namespace LabForge.ViewModel;

public partial class MainViewModel : ObservableObject
{
    private readonly IFileDialogService _fileDialogService;
    private readonly IMessageService _messageService;

    private readonly IGeminiService _geminiService;
    private readonly IDocumentReader _documentReader;

    private readonly IReportGenerator _reportGenerator;

    public MainViewModel(
        IFileDialogService fileDialogService,
        IMessageService messageService,
        IGeminiService geminiService,
        IDocumentReader documentReader,
        IReportGenerator reportGenerator)
    {
        _fileDialogService = fileDialogService;
        _messageService = messageService;
        _geminiService = geminiService;
        _documentReader = documentReader;
        _reportGenerator = reportGenerator;
    }

    [ObservableProperty]
    private string _selectedFileText = "Методичка не выбрана";

    [ObservableProperty]
    private int _selectedTabIndex;

    [ObservableProperty]
    private string _statusText = "Ожидание выбора методички";

    [ObservableProperty]
    private string _documentText = "Здесь появится содержимое документа.";

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(AnalyzeDocumentCommand))]
    private string _documentContent = string.Empty;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmAnalysisCommand))]
    [NotifyCanExecuteChangedFor(nameof(GeneratePlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(GenerateReportCommand))]
    private MethodologyAnalysis? _analysis;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(ConfirmPlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(GenerateReportCommand))]
    private LabWorkPlan? _plan;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GeneratePlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(ConfirmPlanCommand))]
    [NotifyCanExecuteChangedFor(nameof(GenerateReportCommand))]
    private bool _isAnalysisConfirmed;

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(GenerateReportCommand))]
    private bool _isPlanConfirmed;

    [ObservableProperty]
    private string _title = string.Empty;

    [ObservableProperty]
    private string _topic = string.Empty;

    [ObservableProperty]
    private string _goal = string.Empty;

    [ObservableProperty]
    private string _requirements = string.Empty;

    [ObservableProperty]
    private string _tasks = string.Empty;

    [ObservableProperty]
    private string _reportRequirements = string.Empty;

    [ObservableProperty]
    private string _planTitle = string.Empty;

    [ObservableProperty]
    private string _planSteps = string.Empty;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsNotBusy))]
    private bool _isBusy;

    public bool IsNotBusy => !IsBusy;

    private void InvalidateAnalysis()
    {
        if (!IsAnalysisConfirmed)
            return;

        IsAnalysisConfirmed = false;
        ResetPlan();

        StatusText = "Анализ изменён. Подтвердите его повторно.";
    }

    private void InvalidatePlan()
    {
        if (!IsPlanConfirmed)
            return;

        IsPlanConfirmed = false;
        StatusText = "План изменён. Подтвердите его повторно.";
    }
    partial void OnTitleChanged(string value) => InvalidateAnalysis();
    partial void OnTopicChanged(string value) => InvalidateAnalysis();
    partial void OnGoalChanged(string value) => InvalidateAnalysis();
    partial void OnRequirementsChanged(string value) => InvalidateAnalysis();
    partial void OnTasksChanged(string value) => InvalidateAnalysis();
    partial void OnReportRequirementsChanged(string value) => InvalidateAnalysis();

    partial void OnPlanTitleChanged(string value) => InvalidatePlan();
    partial void OnPlanStepsChanged(string value) => InvalidatePlan();

    private bool CanConfirmAnalysis() => !IsBusy && Analysis is not null;
    private bool CanConfirmPlan() => !IsBusy && Plan is not null && IsAnalysisConfirmed;
    private bool CanExecute() => !IsBusy;
    private bool CanGeneratePlan() => !IsBusy && Analysis is not null && IsAnalysisConfirmed;
    private bool CanAnalyzeDocument() => !IsBusy && !string.IsNullOrWhiteSpace(DocumentContent);
    private bool CanGenerateReport() => !IsBusy && Analysis is not null && Plan is not null && IsAnalysisConfirmed && IsPlanConfirmed;

    partial void OnIsBusyChanged(bool value)
    {
        SelectFileCommand.NotifyCanExecuteChanged();
        AnalyzeDocumentCommand.NotifyCanExecuteChanged();
        ConfirmAnalysisCommand.NotifyCanExecuteChanged();
        GeneratePlanCommand.NotifyCanExecuteChanged();
        ConfirmPlanCommand.NotifyCanExecuteChanged();
        GenerateReportCommand.NotifyCanExecuteChanged();
        ClearCommand.NotifyCanExecuteChanged();
    }

    // Выбор методички.
    [RelayCommand(CanExecute = nameof(CanExecute))]
    private async Task SelectFileAsync()
    {
        string? path = _fileDialogService.OpenMethodologyFile();

        if (string.IsNullOrWhiteSpace(path))
            return;

        await LoadDocumentAsync(path);
    }

    // Чтение DOCX и PDF.
    private async Task LoadDocumentAsync(string path)
    {
        await ExecuteBusyAsync(async () =>
        {
            DocumentContent = string.Empty;
            ResetAnalysis();

            SelectedFileText = "Выбран файл: " + Path.GetFileName(path);
            DocumentText = "Загрузка текста...";
            StatusText = "Чтение документа...";

            string text = await Task.Run(() => _documentReader.ReadDocument(path));

            if (string.IsNullOrWhiteSpace(text))
            {
                DocumentText = "В документе не найдено текста.";
                StatusText = "Текст не найден.";
                return;
            }

            DocumentContent = text;
            DocumentText = text;
            StatusText = "Документ успешно прочитан.";

        }, "Ошибка при чтении документа.");
    }

    // Анализ методички.
    [RelayCommand(CanExecute = nameof(CanAnalyzeDocument))]
    private async Task AnalyzeDocumentAsync()
    {
        if (string.IsNullOrWhiteSpace(DocumentContent))
        {
            _messageService.ShowWarning(
                "Сначала выберите методичку.",
                "Нет документа");
            return;
        }

        await ExecuteBusyAsync(async () =>
        {
            ResetAnalysis();
            StatusText = "Анализ документа...";

            MethodologyAnalysis analysis =
                await _geminiService.AnalyzeMethodologyAsync(DocumentContent);

            Analysis = analysis;

            Title = analysis.Title;
            Topic = analysis.Topic;
            Goal = analysis.Goal;
            Requirements = string.Join(Environment.NewLine, analysis.Requirements);
            Tasks = string.Join(Environment.NewLine, analysis.Tasks);
            ReportRequirements = string.Join(
                Environment.NewLine,
                analysis.ReportRequirements);

            StatusText = "Анализ завершён. Проверьте результаты.";
            SelectedTabIndex = 1;

        }, "Ошибка при анализе документа.");
    }

    // Подтверждение анализа.
    [RelayCommand(CanExecute = nameof(CanConfirmAnalysis))]
    private void ConfirmAnalysis()
    {
        if (Analysis is null)
        {
            _messageService.ShowWarning(
                "Сначала выполните анализ методички.",
                "Нет результатов");
            return;
        }

        if (!_messageService.Confirm(
            $"Подтвердить результат анализа «{Title}»?",
            "Подтверждение анализа"))
            return;

        Analysis.Title = Title;
        Analysis.Topic = Topic;
        Analysis.Goal = Goal;
        Analysis.Requirements = SplitLines(Requirements);
        Analysis.Tasks = SplitLines(Tasks);
        Analysis.ReportRequirements = SplitLines(ReportRequirements);

        ResetPlan();

        IsAnalysisConfirmed = true;
        StatusText = "Результат анализа подтверждён.";
    }

    // Генерация плана.
    [RelayCommand(CanExecute = nameof(CanGeneratePlan))]
    private async Task GeneratePlanAsync()
    {
        if (Analysis is null || !IsAnalysisConfirmed)
        {
            _messageService.ShowWarning(
                "Сначала выполните и подтвердите анализ методички.",
                "Анализ не подтверждён");
            return;
        }

        await ExecuteBusyAsync(async () =>
        {
            StatusText = "Создание плана лабораторной работы...";

            LabWorkPlan plan =
                await _geminiService.GenerateLabWorkPlanAsync(Analysis);

            Plan = plan;
            IsPlanConfirmed = false;
            PlanTitle = plan.Title;
            PlanSteps = string.Join(Environment.NewLine, plan.Steps);

            StatusText = "План успешно создан. Проверьте его.";
            SelectedTabIndex = 2;

        }, "Ошибка генерации плана.");
    }

    // Подтверждение плана.
    [RelayCommand(CanExecute = nameof(CanConfirmPlan))]
    private void ConfirmPlan()
    {
        if (Plan is null)
        {
            _messageService.ShowWarning(
                "Сначала сгенерируйте план лабораторной работы.",
                "Нет плана");
            return;
        }

        if (!IsAnalysisConfirmed)
        {
            _messageService.ShowWarning(
                "Сначала подтвердите анализ методички.",
                "Анализ не подтверждён");
            return;
        }

        if (!_messageService.Confirm(
            $"Подтвердить план «{PlanTitle}»?",
            "Подтверждение плана"))
            return;

        Plan.Title = PlanTitle;
        Plan.Steps = SplitLines(PlanSteps);

        IsPlanConfirmed = true;
        StatusText = "План лабораторной работы подтверждён.";
    }

    // Генерация DOCX-отчёта.
    [RelayCommand(CanExecute = nameof(CanGenerateReport))]
    private async Task GenerateReportAsync()
    {
        if (Analysis is null || Plan is null ||
            !IsAnalysisConfirmed || !IsPlanConfirmed)
        {
            _messageService.ShowWarning(
                "Сначала выполните и подтвердите анализ и план лабораторной работы.",
                "Данные не подтверждены");
            return;
        }

        string? filePath = _fileDialogService.SaveReportFile();

        if (string.IsNullOrWhiteSpace(filePath))
            return;

        await ExecuteBusyAsync(async () =>
        {
            await Task.Run(() =>
            {
                _reportGenerator.Generate(filePath, Analysis, Plan, DocumentContent);
            });

            StatusText = "Отчёт успешно создан.";

            _messageService.ShowInformation(
                "DOCX-отчёт успешно сохранён.",
                "Готово");

        }, "Ошибка создания отчёта.");
    }

    // Очистка интерфейса.
    [RelayCommand(CanExecute = nameof(CanExecute))]
    private void Clear()
    {
        ResetUi();
    }

    public void ResetUi()
    {
        SelectedTabIndex = 0;
        DocumentContent = string.Empty;
        ResetAnalysis();

        SelectedFileText = "Методичка не выбрана";
        DocumentText = "Здесь появится содержимое документа.";
        StatusText = "Ожидание выбора методички";
    }

    public void ResetAnalysis()
    {
        Analysis = null;
        IsAnalysisConfirmed = false;

        Title = string.Empty;
        Topic = string.Empty;
        Goal = string.Empty;
        Requirements = string.Empty;
        Tasks = string.Empty;
        ReportRequirements = string.Empty;

        ResetPlan();
    }

    public void ResetPlan()
    {
        Plan = null;
        IsPlanConfirmed = false;

        PlanTitle = string.Empty;
        PlanSteps = string.Empty;
    }

    // Единая обработка ошибок и состояния занятости.
    private async Task ExecuteBusyAsync(
        Func<Task> operation,
        string errorMessage)
    {
        if (IsBusy)
            return;

        IsBusy = true;

        try
        {
            await operation();
        }
        catch (Exception ex)
        {
            StatusText = errorMessage;

            _messageService.ShowError(
                $"{errorMessage}\n\n{ex.Message}",
                "Ошибка");
        }
        finally
        {
            IsBusy = false;
        }
    }

    private static List<string> SplitLines(string value)
    {
        return value
            .Split(
                ['\r', '\n'],
                StringSplitOptions.RemoveEmptyEntries |
                StringSplitOptions.TrimEntries)
            .ToList();
    }
}
