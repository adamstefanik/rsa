using System.Windows;
using RsaCipher.Wpf.ViewModels;

namespace RsaCipher.Wpf.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        DataContext = new MainViewModel();
    }
}
