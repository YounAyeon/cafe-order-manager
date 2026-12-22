using System.Windows;
using CafeOrderManager.ViewModels;

namespace CafeOrderManager.Views
{
    /// <summary>
    /// InitializeComponent()와 DataContext 설정만 한다. 화면 로직은 MainViewModel에 둔다.
    /// ViewModel은 App.OnStartup에서 만들어 넘겨준다.
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow(MainViewModel viewModel)
        {
            InitializeComponent();
            DataContext = viewModel;
        }
    }
}
