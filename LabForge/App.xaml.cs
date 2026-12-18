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

        services.AddSingleton<DialogService>();

        services.AddSingleton<IFileDialogService>(
            provider => provider.GetRequiredService<DialogService>());

        services.AddSingleton<IMessageService>(
            provider => provider.GetRequiredService<DialogService>());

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