using System.Windows;

namespace WeatherApp;

/// <summary>All behavior lives in MainViewModel; this file only starts the window.</summary>
public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Loaded += (_, _) => SearchBox.Focus();
    }
}
