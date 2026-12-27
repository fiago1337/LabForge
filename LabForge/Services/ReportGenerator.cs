using System;
using System.Collections.Generic;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;
using LabForge.Models;
using LabForge.Services.Interfaces;

namespace LabForge.Services;

public sealed class ReportGenerator : IReportGenerator
{
    public void Generate(
        string filePath,
        MethodologyAnalysis analysis,
        LabWorkPlan plan,
        string methodologyText)
    {
        // Создаём новый DOCX-файл.
        using WordprocessingDocument document =
            WordprocessingDocument.Create(
                filePath,
                WordprocessingDocumentType.Document);

        // Создаём основную часть документа.
        MainDocumentPart mainPart = document.AddMainDocumentPart();

        // Создаём тело документа.
        Body body = new();
        mainPart.Document = new Document(body);

        // Настраиваем стили и параметры страницы.
        CreateStyles(mainPart);

        // Титульная страница.
        AddParagraph(body, "ОТЧЁТ", true, JustificationValues.Center, false);
        AddParagraph(body, "ПО ЛАБОРАТОРНОЙ РАБОТЕ", true, JustificationValues.Center, false);

        AddParagraph(body, analysis.Title, true, JustificationValues.Center, false);

        AddParagraph(body, $"Тема: {analysis.Topic}", false, JustificationValues.Center, false);

        // Переход на следующую страницу.
        body.Append(new Paragraph(
            new Run(new Break { Type = BreakValues.Page })));

        // Основная часть отчёта.
        AddHeading(body, "1. Цель работы");
        AddParagraph(body, analysis.Goal, false, JustificationValues.Both);

        AddHeading(body, "2. Требования");
        AddList(body, analysis.Requirements);

        AddHeading(body, "3. Задания");
        AddList(body, analysis.Tasks);

        AddHeading(body, "4. Требования к отчёту");
        AddList(body, analysis.ReportRequirements);

        AddHeading(body, "5. План выполнения работы");
        AddParagraph(body, plan.Title, true, JustificationValues.Left);

        AddNumberedList(body, plan.Steps);

        if (!string.IsNullOrWhiteSpace(methodologyText))
        {
            body.Append(new Paragraph(new Run(new Break { Type = BreakValues.Page })));

            AddHeading(body, "Приложение. Исходный текст методички");

            string[] lines = methodologyText.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);

            foreach (string line in lines)
            {
                AddParagraph(
                    body,
                    line.Replace("\t", " | "),
                    false,
                    JustificationValues.Both);
            }
        }

        // Параметры страницы A4 и поля.
        body.Append(new SectionProperties(
            new PageSize
            {
                Width = 11906,
                Height = 16838
            },
            new PageMargin
            {
                Top = 1134,
                Bottom = 1134,
                Left = 1134,
                Right = 1134,
                Header = 0,
                Footer = 0,
                Gutter = 0
            }));

        mainPart.Document.Save();
    }

    private static void CreateStyles(MainDocumentPart mainPart)
    {
        // Создаём часть документа, отвечающую за стили.
        StyleDefinitionsPart stylesPart =
            mainPart.AddNewPart<StyleDefinitionsPart>();

        stylesPart.Styles = new Styles(
            new DocDefaults(
                new RunPropertiesDefault(
                    new RunProperties(
                        new RunFonts
                        {
                            Ascii = "Times New Roman",
                            HighAnsi = "Times New Roman",
                            EastAsia = "Times New Roman"
                        },
                        new FontSize { Val = "28" }
                    )
                ),
                new ParagraphPropertiesDefault(
                    new ParagraphProperties(
                        new SpacingBetweenLines
                        {
                            After = "0",
                            Line = "360",
                            LineRule = LineSpacingRuleValues.Auto
                        }
                    )
                )
            )
        );

        stylesPart.Styles.Save();
    }

    private static void AddHeading(Body body, string text)
    {
        AddParagraph(
            body,
            text,
            true,
            JustificationValues.Left,
            false);
    }

    private static void AddParagraph(
        Body body,
        string text,
        bool bold,
        JustificationValues alignment,
        bool firstLineIndent = true)
    {
        // Создаём свойства абзаца.
        ParagraphProperties properties = new();

        properties.Append(new SpacingBetweenLines
        {
            After = "0",
            Line = "360",
            LineRule = LineSpacingRuleValues.Auto
        });

        // Красная строка — отступ первой строки.
        if (firstLineIndent)
        {
            properties.Append(new Indentation
            {
                FirstLine = "709"
            });
        }

        properties.Append(new Justification
        {
            Val = alignment
        });

        // Создаём текстовый фрагмент.
        RunProperties runProperties = new()
        {
            RunFonts = new RunFonts
            {
                Ascii = "Times New Roman",
                HighAnsi = "Times New Roman",
                EastAsia = "Times New Roman"
            },
            Bold = bold ? new Bold() : null,
            FontSize = new FontSize { Val = "28" }
        };

        Run run = new(
            runProperties,
            new Text(text)
            {
                Space = SpaceProcessingModeValues.Preserve
            });

        body.Append(new Paragraph(properties, run));
    }

    private static void AddList(Body body, List<string> items)
    {
        foreach (string item in items)
        {
            AddParagraph(
                body,
                "- " + item,
                false,
                JustificationValues.Both);
        }
    }

    private static void AddNumberedList(Body body, List<string> items)
    {
        for (int i = 0; i < items.Count; i++)
        {
            AddParagraph(
                body,
                $"{i + 1}. {items[i]}",
                false,
                JustificationValues.Both);
        }
    }
}