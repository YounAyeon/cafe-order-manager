using System;
using System.Globalization;
using System.Windows.Data;
using CafeOrderManager.Models;

namespace CafeOrderManager.Views.Converters
{
    /// <summary>
    /// OrderStatus enum을 화면 문구로 바꾼다. (Pending → "대기")
    /// 표시 문구는 화면의 관심사라서 Model이 아니라 View 쪽에 둔다.
    /// </summary>
    public class OrderStatusToTextConverter : IValueConverter
    {
        public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
        {
            if (!(value is OrderStatus status)) return "";

            switch (status)
            {
                case OrderStatus.Pending: return "대기";
                case OrderStatus.Accepted: return "접수";
                case OrderStatus.Completed: return "완료";
                case OrderStatus.Canceled: return "취소";
                default: return status.ToString();
            }
        }

        // 화면 → 데이터 방향(입력)으로는 쓰지 않는다.
        public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture)
        {
            throw new NotSupportedException();
        }
    }
}
