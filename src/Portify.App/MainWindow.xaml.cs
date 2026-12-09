using System.Windows;
using Portify.App.ViewModels;

namespace Portify.App;

/// <summary>
/// Finestra principale: navigazione laterale + ContentControl che mostra la pagina corrente.
/// Tutto il binding è verso <see cref="MainViewModel"/>.
/// </summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel(App.Services);
    }
}
