using System.Windows;
using LabForge.Services.Interfaces;
using Microsoft.Win32;

namespace LabForge.Services;

public sealed class DialogService : IFileDialogService, IMessageService
{
    public string? OpenMethodologyFile()
    {
        OpenFileDialog dialog = new()
        {
            Title = "Выберите файл с методичкой",
            Filter = "Документы (*.docx;*.pdf)|*.docx;*.pdf"
        };

        return dialog.ShowDialog() == true
            ? dialog.FileName
            : null;
    }

    public string? SaveReportFile()
    {
        SaveFileDialog dialog = new()
        {
            Title = "Сохранить отчёт",
            Filter = "Документ Word (*.docx)|*.docx",
            DefaultExt = ".docx",
            AddExtension = true,
            FileName = "Лабораторная работа.docx"
        };

        return dialog.ShowDialog() == true
            ? dialog.FileName
            : null;
    }

    public void ShowInformation(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
    }

    public void ShowWarning(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Warning);
    }

    public void ShowError(string message, string title)
    {
        MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
    }

    public bool Confirm(string message, string title)
    {
        return MessageBox.Show(
            message,
            title,
            MessageBoxButton.YesNo,
            MessageBoxImage.Question) == MessageBoxResult.Yes;
    }
}