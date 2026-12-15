using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using LabForge.Services;
using Microsoft.Win32;
using LabForge.Models;

namespace LabForge
{
    public partial class MainWindow : Window
    {
        private const string NoFileText = "Методичка не выбрана";
        private const string PlaceholderText = "Здесь появится содержимое документа.";
        private const string IdleStatus = "Ожидание выбора методички";

        private string _documentText = string.Empty;
        private MethodologyAnalysis? _analysis;
        private LabWorkPlan? _plan;
        private bool _isAnalysisConfirmed;
        private bool _isPlanConfirmed;


        // Сервис создаётся один раз при первом использовании.
        private GeminiService? _geminiService;

        public MainWindow()
        {
            InitializeComponent();
            ResetUi();
        }

        private async void AnalyzeButton_Click(object sender, RoutedEventArgs e)
        {
            if (string.IsNullOrWhiteSpace(_documentText))
            {
                ShowMessage(
                    "Пожалуйста, выберите методичку и убедитесь, что текст документа загружен.",
                    "Нет данных",
                    MessageBoxImage.Warning);
                return;
            }
            await RunBusyAsync(AnalyzeDocumentAsync);
        }

        private async void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл с методичкой",
                Filter = "Документы (*.docx;*.pdf)|*.docx;*.pdf"
            };

            if (dialog.ShowDialog() != true)
                return;

            await RunBusyAsync(() => LoadDocumentAsync(dialog.FileName));
        }

        private void ClearButton_Click(object sender, RoutedEventArgs e)
        {
            ResetUi();
        }

        private void ConfirmAnalysisButton_Click(object sender, RoutedEventArgs e)
        {
            MethodologyAnalysis? analysis = _analysis;
            if (analysis is null)
            {
                ShowMessage(
                    "Сначала выполните анализ методички.",
                    "Нет результатов",
                    MessageBoxImage.Warning);
                return;
            }

            MessageBoxResult result = MessageBox.Show(
                this,
                $"Подтвердить результат анализа «{TitleInput.Text}»?",
                "Подтверждение анализа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                analysis.Title = TitleInput.Text;
                analysis.Topic = TopicInput.Text;
                analysis.Goal = GoalInput.Text;

                analysis.Requirements = SplitLines(RequirementsInput.Text);
                analysis.Tasks = SplitLines(TasksInput.Text);
                analysis.ReportRequirements = SplitLines(ReportRequirementsInput.Text);

                ResetPlan();
                _isAnalysisConfirmed = true;


                StatusText.Text = "Результат анализа подтверждён.";
            }
        }

        private static string ReadDocument(string path)
        {
            string extension = Path.GetExtension(path);

            if (extension.Equals(".docx", StringComparison.OrdinalIgnoreCase))
            {
                return new MethodologyReader().ReadWordDocument(path);
            }

            if (extension.Equals(".pdf", StringComparison.OrdinalIgnoreCase))
            {
                return new PdfReaderService().ReadPdfDocument(path);
            }

            throw new NotSupportedException($"Формат \"{extension}\" не поддерживается.");
        }

        private GeminiService GetGeminiService()
        {
            if (_geminiService is null)
            {
                // Ключ берётся из api.json / переменных окружения, а не из кода.
                ApiConfig config = new ApiConfigLoader().Load();
                _geminiService = new GeminiService(config.ApiKey, config.Model);
            }

            return _geminiService;
        }

        private void ResetUi()
        {
            _documentText = string.Empty;

            ResetAnalysis();

            SelectedFileText.Text = NoFileText;
            DocumentText.Text = PlaceholderText;
            StatusText.Text = IdleStatus;
        }

        private void ShowMessage(string message, string title, MessageBoxImage icon)
        {
            MessageBox.Show(this, message, title, MessageBoxButton.OK, icon);
        }

        private async void GeneratePlanButton_Click(object sender, RoutedEventArgs e)
        {
            MethodologyAnalysis? analysis = _analysis;

            if (analysis is null || !_isAnalysisConfirmed)
            {
                ShowMessage("Сначала выполните и подтвердите анализ методички.", "Нет анализа", MessageBoxImage.Warning);
                return;
            }
            await RunBusyAsync(GeneratePlanAsync);
        }

        private void ConfirmPlanButton_Click(object sender, RoutedEventArgs e)
        {
            LabWorkPlan? plan = _plan;

            if (plan is null)
            {
                ShowMessage(" Сначала сгенерируйте план лабораторной работы.", "Нет плана", MessageBoxImage.Warning);
                return;
            }
            if (!_isAnalysisConfirmed)
            {
                ShowMessage("Сначала подтвердите анализ методички.", "Нет подтверждённого анализа", MessageBoxImage.Warning);
                return;
            }
            MessageBoxResult result = MessageBox.Show(
                this,
                $"Подтвердить план «{PlanTitleInput.Text}»?",
                "Подтверждение плана",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
                plan.Title = PlanTitleInput.Text;
                plan.Steps = SplitLines(PlanStepsInput.Text);

                _isPlanConfirmed = true;
                StatusText.Text = "План лабораторной работы подтверждён.";
            }
        }
        private bool CanGenerateReport()
        {
            if (_analysis is null || !_isAnalysisConfirmed)
            {
                ShowMessage("Сначала выполните и подтвердите анализ методички.", "Анализ не подтверждён", MessageBoxImage.Warning);
                return false;
            }
            if (_plan is null || !_isPlanConfirmed)
            {
                ShowMessage("Сначала сгенерируйте и подтвердите план лабораторной работы.", "План не подтверждён", MessageBoxImage.Warning);
                return false;
            }
            return true;
        }
        private static List<string> SplitLines(string value)
        {
            return value.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
        }

        private async Task RunBusyAsync(Func<Task> action)
        {
            RootGrid.IsEnabled = false;

            try
            {
                await action();
            }
            finally
            {
                RootGrid.IsEnabled = true;
            }
        }

        private async Task AnalyzeDocumentAsync()
        {
            ResetAnalysis();

            StatusText.Text = "Анализ документа...";

            try
            {
                MethodologyAnalysis analysis = await GetGeminiService().AnalyzeMethodologyAsync(_documentText);

                _analysis = analysis;

                TitleInput.Text = analysis.Title;
                TopicInput.Text = analysis.Topic;
                GoalInput.Text = analysis.Goal;

                RequirementsInput.Text = string.Join(Environment.NewLine, analysis.Requirements);
                TasksInput.Text = string.Join(Environment.NewLine, analysis.Tasks);
                ReportRequirementsInput.Text = string.Join(Environment.NewLine, analysis.ReportRequirements);

                StatusText.Text = "Анализ завершён. Проверьте результаты.";
            }
            catch (Exception ex)
            {
                ShowMessage("Произошла ошибка при анализе документа:\n" + ex.Message, "Ошибка", MessageBoxImage.Error);
                StatusText.Text = "Ошибка при анализе документа.";
            }
        }

        private async Task LoadDocumentAsync(string path)
        {
            _documentText = string.Empty;
            ResetAnalysis();

            SelectedFileText.Text = "Выбран файл: " + Path.GetFileName(path);
            DocumentText.Text = "Загрузка текста...";
            StatusText.Text = "Чтение документа...";

            try
            {
                string text = await Task.Run(() => ReadDocument(path));

                if (string.IsNullOrWhiteSpace(text))
                {
                    DocumentText.Text = "В документе не найдено текста.";
                    StatusText.Text = "Текст не найден.";
                    return;
                }
                _documentText = text;
                DocumentText.Text = text;
                StatusText.Text = "Документ успешно прочитан.";
            }
            catch (Exception ex)
            {
                DocumentText.Text = PlaceholderText;

                ShowMessage(
                    "Не удалось прочитать документ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxImage.Error);

                StatusText.Text = "Ошибка при чтении документа.";
            }
        }

        private async Task GeneratePlanAsync()
        {
            StatusText.Text = "Создание плана лабораторной работы...";

            try
            {
                LabWorkPlan plan =
                    await GetGeminiService().GenerateLabWorkPlanAsync(_analysis!);

                _plan = plan;
                _isPlanConfirmed = false;

                PlanTitleInput.Text = plan.Title;
                PlanStepsInput.Text = string.Join(
                    Environment.NewLine,
                    plan.Steps);

                StatusText.Text = "План успешно создан. Проверьте его.";
            }
            catch (Exception ex)
            {
                ShowMessage(
                    "Не удалось создать план:\n" + ex.Message,
                    "Ошибка генерации",
                    MessageBoxImage.Error);

                StatusText.Text = "Ошибка генерации плана.";
            }
        }
        private Task GenerateReportAsync(string filePath)
        {
            try
            {
                ReportGenerator generator = new();

                generator.Generate(filePath, _analysis!, _plan!);

                StatusText.Text = "Отчёт успешно создан";
                ShowMessage("DOCX-отчёт успешно сохранён.", "Готово", MessageBoxImage.Information);
            }
            catch (Exception ex)
            {
                StatusText.Text = "Ошибка создания отчёта.";
                ShowMessage("Не удалось создать отчёт:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxImage.Error);
            }

            return Task.CompletedTask;
        }
        private async void GenerateReportButton_Click(object sender, RoutedEventArgs e)
        {
            if (!CanGenerateReport())
                return;

            SaveFileDialog dialog = new()
            {
                Title = "Сохранить отчёт",
                Filter = "Документ Word (*.docx)|*.docx",
                DefaultExt = ".docx",
                AddExtension = true,
                FileName = "Лабораторная работа.docx"
            };

            if (dialog.ShowDialog() != true)
                return;

            await RunBusyAsync(() => GenerateReportAsync(dialog.FileName));
        }

        private void AnalysisInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            _isAnalysisConfirmed = false;
            ResetPlan();
        }

        private void PlanInput_TextChanged(object sender, TextChangedEventArgs e)
        {
            _isPlanConfirmed = false;
        }

        private void ResetPlan()
        {
            _plan = null;
            _isPlanConfirmed = false;

            PlanTitleInput.Clear();
            PlanStepsInput.Clear();
        }

        private void ResetAnalysis()
        {
            _analysis = null;
            _isAnalysisConfirmed = false;

            TitleInput.Clear();
            TopicInput.Clear();
            GoalInput.Clear();
            RequirementsInput.Clear();
            TasksInput.Clear();
            ReportRequirementsInput.Clear();

            ResetPlan();
        }
    }
}