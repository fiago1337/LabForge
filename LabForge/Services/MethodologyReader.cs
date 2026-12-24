using System.Text;
using System.Linq;
using DocumentFormat.OpenXml;
using DocumentFormat.OpenXml.Packaging;
using DocumentFormat.OpenXml.Wordprocessing;

namespace LabForge.Services;

public class MethodologyReader
{
    public string ReadWordDocument(string filePath)
    {
        using WordprocessingDocument document =
            WordprocessingDocument.Open(filePath, false);

        Body? body = document.MainDocumentPart?.Document?.Body;

        if (body == null)
        {
            return string.Empty;
        }

        var result = new StringBuilder();

        foreach(OpenXmlElement element in body.ChildElements)
        {
            if(element is Paragraph paragraph)
            {
                string paragraphText = paragraph.InnerText.Trim();

                if (!string.IsNullOrWhiteSpace(paragraphText))
                {
                    result.AppendLine(paragraphText);
                }
            }
            else if(element is Table table)
            {
                foreach(TableRow row in table.Elements<TableRow>())
                {
                    var cells = row.Elements<TableCell>().Select(cell => cell.InnerText.Trim());

                    result.AppendLine(string.Join("\t", cells));
                }
                result.AppendLine();
            }
        }
        return result.ToString().Trim();
    }
}