using System;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace LabForge.Services;

public sealed class ReportGenerator
{
    public void Generate(string filePath)
    {
        // Создаем новый .docx
        using WordprocessingDocument document = WordprocessingDocument.Create(filePath, WordprocessingDocumentType.Document);

        // Основная часть документа
        MainDocumentPart mainPart = document.AddMainDocumentPart();

        // Тело документа
        mainPart.Document = new Document(new Body());

        CreateStyles(mainPart);

        mainPart.Document.Save();
    }

    private static void CreateStyles(MainDocumentPart mainPart)
    {
        // Часть отвечающая за стили
        StyleDefinitionsPart stylesPart = mainPart.AddNewPart<StyleDefinitionsPart>();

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
}
