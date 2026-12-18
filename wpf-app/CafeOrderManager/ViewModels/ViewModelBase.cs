using System.Collections.Generic;
using System.ComponentModel;
using System.Runtime.CompilerServices;

namespace CafeOrderManager.ViewModels
{
    /// <summary>
    /// 모든 ViewModel의 부모. 속성 값이 바뀌었다고 화면(바인딩)에 알리는 기능을 한곳에 모은다.
    /// </summary>
    public abstract class ViewModelBase : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        /// <summary>
        /// [CallerMemberName] 덕분에 속성 안에서 OnPropertyChanged()만 부르면
        /// 컴파일러가 그 속성 이름을 문자열로 채워 준다.
        /// </summary>
        protected void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        /// <summary>
        /// 값이 실제로 바뀌었을 때만 필드에 저장하고 알린다.
        /// 사용 예: set => SetProperty(ref _selectedOrder, value);
        /// </summary>
        protected bool SetProperty<T>(ref T field, T value, [CallerMemberName] string propertyName = null)
        {
            if (EqualityComparer<T>.Default.Equals(field, value)) return false;
            field = value;
            OnPropertyChanged(propertyName);
            return true;
        }
    }
}
