using LabForge.Services.Interfaces;
using System.IO;

namespace LabForge.Services;



public class DocumentReader : IDocumentReader
{
    private readonly MethodologyReader _wordReader;
    private readonly PdfReaderService _pdfReader;

    public DocumentReader(MethodologyReader wordReader, PdfReaderService pdfReader)
    {
        _wordReader = wordReader;
        _pdfReader = pdfReader;
    }

    public string ReadDocument(string filePath)
    {
        string extension = Path.GetExtension(filePath);

        return extension.ToLowerInvariant() switch
        {
            ".docx" => _wordReader.ReadWordDocument(filePath),
            ".pdf" => _pdfReader.ReadPdfDocument(filePath),
            _ => throw new NotSupportedException($"Формат \"{extension}\" не поддерживается.")
        };
    }
}