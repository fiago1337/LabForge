using System;
using System.Windows;
using Microsoft.Extensions.DependencyInjection;
using LabForge.View;
using LabForge.ViewModel;
using LabForge.Services;
using LabForge.Services.Interfaces;

namespace LabForge;

public partial class App : Application
{
    private ServiceProvider? _serviceProvider;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        ServiceCollection services = new();

        // Configuration
        services.AddSingleton<ApiConfigLoader>();

        // Document reading
        services.AddSingleton<MethodologyReader>();
        services.AddSingleton<PdfReaderService>();
        services.AddSingleton<IDocumentReader, DocumentReader>();
        services.AddSingleton<IReportGenerator, ReportGenerator>();

        // Gemini
        services.AddSingleton<IGeminiService>(provider =>
        {
            ApiConfig config = provider
                .GetRequiredService<ApiConfigLoader>()
                .Load();

            return new GeminiService(config.ApiKey, config.Model);
        });

        // Dialogs
        services.AddSingleton<DialogService>();

        services.AddSingleton<IFileDialogService>(
            provider => provider.GetRequiredService<DialogService>());

        services.AddSingleton<IMessageService>(
            provider => provider.GetRequiredService<DialogService>());

        // Application
        services.AddTransient<MainViewModel>();
        services.AddTransient<MainWindow>();

        _serviceProvider = services.BuildServiceProvider();

        MainWindow mainWindow =
            _serviceProvider.GetRequiredService<MainWindow>();

        mainWindow.Show();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _serviceProvider?.Dispose();
        base.OnExit(e);
    }
}