using System.Windows;
using LabForge.ViewModel;

namespace LabForge.View;

public partial class MainWindow : Window
{
    public MainWindow(MainViewModel viewModel)
    {
        InitializeComponent();
        DataContext = viewModel;
    }
}