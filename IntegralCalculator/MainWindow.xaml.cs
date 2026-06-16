using System.Windows;
using IntegralCalculator.ViewModels;

namespace IntegralCalculator
{
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel();
        }
    }
}