using Avalonia;
using Avalonia.Controls;
using Avalonia.Markup.Xaml;
using FranchaisDesktop.ViewModels;

namespace FranchaisDesktop.Views
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainWindowViewModel();
        }
    }
}