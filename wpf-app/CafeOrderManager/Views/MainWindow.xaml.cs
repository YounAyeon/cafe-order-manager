using System.Windows;
using CafeOrderManager.ViewModels;

namespace CafeOrderManager.Views
{
    /// <summary>
    /// 규칙: InitializeComponent()와 DataContext 설정 외의 로직을 두지 않는다. 로직은 MainViewModel에 둔다.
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
