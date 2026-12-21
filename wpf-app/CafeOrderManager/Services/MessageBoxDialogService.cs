using System.Windows;

namespace CafeOrderManager.Services
{
    /// <summary>IDialogService의 실제 구현. WPF MessageBox를 쓰는 곳은 이 클래스 하나뿐이다.</summary>
    public class MessageBoxDialogService : IDialogService
    {
        public bool Confirm(string message, string title)
        {
            MessageBoxResult result = MessageBox.Show(
                message, title, MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No);
            return result == MessageBoxResult.Yes;
        }

        public void Inform(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Information);
        }

        public void ShowError(string message, string title)
        {
            MessageBox.Show(message, title, MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
