using System;
using System.Windows.Input;

namespace CafeOrderManager.ViewModels
{
    /// <summary>
    /// 버튼 클릭 같은 동작을 ViewModel 메서드에 연결하는 ICommand 구현.
    /// code-behind에 Click 이벤트 핸들러를 쓰지 않기 위해 필요하다.
    /// </summary>
    public class RelayCommand : ICommand
    {
        private readonly Action<object> _execute;
        private readonly Func<object, bool> _canExecute;

        public RelayCommand(Action<object> execute, Func<object, bool> canExecute = null)
        {
            _execute = execute ?? throw new ArgumentNullException(nameof(execute));
            _canExecute = canExecute;
        }

        /// <summary>
        /// WPF가 "지금 버튼을 눌러도 되는지" 다시 물어봐야 할 때 발생한다.
        /// CommandManager.RequerySuggested에 연결하면 포커스·입력 변화 때 WPF가 알아서 다시 확인한다.
        /// </summary>
        public event EventHandler CanExecuteChanged
        {
            add => CommandManager.RequerySuggested += value;
            remove => CommandManager.RequerySuggested -= value;
        }

        public bool CanExecute(object parameter) => _canExecute == null || _canExecute(parameter);

        public void Execute(object parameter) => _execute(parameter);
    }
}
