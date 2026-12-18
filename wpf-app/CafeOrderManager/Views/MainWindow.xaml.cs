using System.Windows;
using CafeOrderManager.Services;
using CafeOrderManager.ViewModels;

namespace CafeOrderManager.Views
{
    /// <summary>
    /// 규칙: InitializeComponent()와 DataContext 설정 외의 로직을 두지 않는다. 로직은 MainViewModel에 둔다.
    /// </summary>
    public partial class MainWindow : Window
    {
        public MainWindow()
        {
            InitializeComponent();
            DataContext = new MainViewModel(new MessageBoxDialogService());
        }
    }
}
