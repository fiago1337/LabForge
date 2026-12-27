using Google.GenAI;
using Google.GenAI.Types;
using LabForge.Models;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using LabForge.Services.Interfaces;

namespace LabForge.Services
{
    public class GeminiService : IGeminiService
    {
        private readonly Client _client;
        private readonly string _model;

        public GeminiService(string apiKey, string model = ApiConfig.DefaultModel)
        {
            if (string.IsNullOrWhiteSpace(apiKey))
                throw new ArgumentException("API key must not be empty.", nameof(apiKey));

            _client = new Client(apiKey: apiKey);
            _model = model;
        }

        public async Task<string> GenerateTextAsync(string prompt, int maxTokens = 1024)
        {
            if (string.IsNullOrWhiteSpace(prompt))
                throw new ArgumentException("Prompt must not be empty.", nameof(prompt));

            var response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt,
                config: new GenerateContentConfig
                {
                    MaxOutputTokens = maxTokens
                });

            return response.Text ?? string.Empty;
        }

        public async Task<MethodologyAnalysis> AnalyzeMethodologyAsync(string methodologyText)
        {
            if (string.IsNullOrWhiteSpace(methodologyText))
                throw new ArgumentException("Methodology text must not be empty.");

            string prompt = $$"""
        Проанализируй следующую методичку лабораторной работы.

        Извлеки информацию и верни результат строго в формате JSON.

        Структура JSON:
        {
            "Title": "Название лабораторной работы",
            "Topic": "Тема работы",
            "Goal": "Цель работы",
            "Requirements": ["Требование 1", "Требование 2"],
            "Tasks": ["Задание 1", "Задание 2"],
            "ReportRequirements": ["Требование к отчёту 1"],
            "Sections": [
                {
                    "Heading": "Заголовок раздела",
                    "Content": "Содержание раздела"
                }
            ]
        }

        Правила:
        - Не придумывай отсутствующую информацию.
        - Если информация отсутствует, используй пустую строку или пустой массив.
        - Сохраняй технические требования и формулировки.
        - В Sections включи все содержательные разделы методички, сохраняя их заголовки и содержание.
        - Не пропускай стандарты, нормативные ссылки, исходные данные, формулы и требования к оформлению.
        - Не своди Sections к краткому пересказу и не исключай информацию, которая не попала в остальные поля.
        - Не добавляй Markdown и пояснения за пределами JSON.

        Текст методички:
        {{methodologyText}}
        """;

            var response = await _client.Models.GenerateContentAsync(
                model: _model,
                contents: prompt,
                config: new GenerateContentConfig
                {
                    MaxOutputTokens = 4096,
                    ResponseMimeType = "application/json"
                });

            string json = response.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Gemini returned an empty response.");

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };

            return JsonSerializer.Deserialize<MethodologyAnalysis>(json, options)
                ?? throw new InvalidOperationException("Failed to deserialize Gemini response.");
        }
        public async Task<LabWorkPlan> GenerateLabWorkPlanAsync(MethodologyAnalysis analysis)
        {
            ArgumentNullException.ThrowIfNull(analysis);
            string analysisJson = JsonSerializer.Serialize(analysis);
            string prompt = $$"""
        На основе анализа методички составь подробный пошаговый план
        выполнения лабораторной работы.

        Верни результат строго в формате JSON:

        {
            "Title": "Название плана",
            "Steps": [
                "Шаг 1",
                "Шаг 2",
                "Шаг 3"
            ]
        }

        Правила:
        - Соблюдай порядок заданий из методички.
        - Учитывай технические требования.
        - Не добавляй задания, отсутствующие в методичке.
        - Каждый шаг должен содержать конкретное действие.
        - Не пропускай важные этапы.
        - Не добавляй Markdown и пояснения за пределами JSON.

        Данные анализа:
        {{analysisJson}}
        """;

            var response = await _client.Models.GenerateContentAsync(model: _model, contents: prompt, config: new GenerateContentConfig
            {
                MaxOutputTokens = 4096,
                ResponseMimeType = "application/json"
            });
            string json = response.Text ?? string.Empty;

            if (string.IsNullOrWhiteSpace(json))
                throw new InvalidOperationException("Gemini returned an empty plan.");

            var options = new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            };
            return JsonSerializer.Deserialize<LabWorkPlan>(json, options)
                ?? throw new InvalidOperationException("Failed to deserialize Gemini plan.");
        }
    }
}
