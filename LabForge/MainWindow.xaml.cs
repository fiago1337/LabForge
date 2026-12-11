using System;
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

            var button = (Button)sender;
            button.IsEnabled = false; // защита от повторных нажатий во время запроса
            _analysis = null;
            AnalysisText.Text = "Анализ выполняется...";
            StatusText.Text = "Анализ документа...";

            try
            {
                MethodologyAnalysis analysis = await GetGeminiService().AnalyzeMethodologyAsync(_documentText);
                _analysis = analysis;
                AnalysisText.Text = $"НАЗВАНИЕ:\n{analysis.Title}\n\n" +
                                    $"ТЕМА:\n{analysis.Topic}\n\n" +
                                    $"ЦЕЛЬ:\n{analysis.Goal}\n\n" +
                                    $"ТРЕБОВАНИЯ:\n{string.Join("\n", analysis.Requirements)}\n\n" +
                                    $"ЗАДАНИЯ:\n{string.Join("\n", analysis.Tasks)}\n\n" +
                                    $"ТРЕБОВАНИЯ К ОТЧЁТУ:\n{string.Join("\n", analysis.ReportRequirements)}";
                StatusText.Text = "Анализ завершён.";
            }
            catch (Exception ex)
            {
                ShowMessage(
                    "Произошла ошибка при анализе документа:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxImage.Error);
                StatusText.Text = "Ошибка при анализе документа.";
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private async void SelectFileButton_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new OpenFileDialog
            {
                Title = "Выберите файл с методичкой",
                Filter = "Документы (*.docx;*.pdf)|*.docx;*.pdf"
            };

            if (dialog.ShowDialog() != true)
            {
                return;
            }

            var button = (Button)sender;
            button.IsEnabled = false;

            string path = dialog.FileName;
            _analysis = null;
            _plan = null;
            PlanText.Text = "Здесь появится план выполнения лабораторной работы.";
            AnalysisText.Text = "Здесь появятся результаты анализа.";
            SelectedFileText.Text = "Выбран файл: " + Path.GetFileName(path);
            DocumentText.Text = "Загрузка текста...";
            StatusText.Text = "Чтение документа...";

            try
            {
                // Чтение файла — в фоновом потоке, чтобы окно не зависало на больших документах.
                string text = await Task.Run(() => ReadDocument(path));

                if (string.IsNullOrWhiteSpace(text))
                {
                    _documentText = string.Empty;
                    DocumentText.Text = "В документе не найдено текста.";
                    StatusText.Text = "Текст не найден.";
                }
                else
                {
                    _documentText = text;
                    DocumentText.Text = text;
                    StatusText.Text = "Документ успешно прочитан.";
                }
            }
            catch (Exception ex)
            {
                _documentText = string.Empty;
                DocumentText.Text = PlaceholderText;
                ShowMessage(
                    "Не удалось прочитать документ:\n" + ex.Message,
                    "Ошибка",
                    MessageBoxImage.Error);
                StatusText.Text = "Ошибка при чтении документа.";
            }
            finally
            {
                button.IsEnabled = true;
            }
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
                $"Подтвердить результат анализа «{analysis.Title}»?",
                "Подтверждение анализа",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);

            if (result == MessageBoxResult.Yes)
            {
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
            _analysis = null;
            _plan = null;
            PlanText.Text = "Здесь появится план выполнения лабораторной работы.";
            SelectedFileText.Text = NoFileText;
            DocumentText.Text = PlaceholderText;
            AnalysisText.Text = "Здесь появятся результаты анализа.";
            StatusText.Text = IdleStatus;
        }

        private void ShowMessage(string message, string title, MessageBoxImage icon)
        {
            MessageBox.Show(this, message, title, MessageBoxButton.OK, icon);
        }

        private async void GeneratePlanButton_Click(object sender, RoutedEventArgs e)
        {
            MethodologyAnalysis? analysis = _analysis;

            if (analysis is null)
            {
                ShowMessage("Сначала выполните и подтвердите анализ методички.", "Нет анализа", MessageBoxImage.Warning);
                return;
            }
            var button = (Button)sender;
            button.IsEnabled = false;

            _plan = null;
            PlanText.Text = "Генерация плана...";
            StatusText.Text = "Создание плана лабораторной работы...";

            try
            {
                LabWorkPlan plan = await GetGeminiService().GenerateLabWorkPlanAsync(analysis);
                _plan = plan;
                PlanText.Text = $"НАЗВАНИЕ ПЛАНА:\n{plan.Title}\n\n" +
                        string.Join("\n\n",
                            plan.Steps.Select((step, index) => $"{index + 1}. {step}"));
                StatusText.Text = "План успешно создан.";
            }
            catch (Exception ex)
            {
                ShowMessage("Не удалось создать план:\n" + ex.Message, "Ошибка генерации", MessageBoxImage.Error);
                StatusText.Text = "Ошибка генерации плана.";
            }
            finally
            {
                button.IsEnabled = true;
            }
        }

        private void ConfirmPlanButton_Click(object sender, RoutedEventArgs e)
        {
            LabWorkPlan? plan = _plan;

            if (plan is null)
            {
                ShowMessage(" Сначала сгенерируйте план лабораторной работы.", "Нет плана", MessageBoxImage.Warning);
                return;
            }
            MessageBoxResult result = MessageBox.Show(
                this,
                $"Подтвердить план «{plan.Title}»?",
                "Подтверждение плана",
                MessageBoxButton.YesNo,
                MessageBoxImage.Question);
            
            if(result == MessageBoxResult.Yes)
            {
                StatusText.Text = "План лабораторной работы подтверждён.";
            }
        }
    }
}