using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Linq;
using System.Runtime.CompilerServices;

namespace CafeOrderManager.Models
{
    /// <summary>
    /// 주문 한 건. 다른 레이어를 참조하지 않는다.
    /// 상태가 화면에서 바뀌므로 INotifyPropertyChanged를 직접 구현한다.
    /// 이 인터페이스는 WPF가 아니라 .NET 기본 라이브러리(System.ComponentModel)에 있어서 Model이 화면에 의존하지 않는다.
    /// </summary>
    public class Order : INotifyPropertyChanged
    {
        public event PropertyChangedEventHandler PropertyChanged;

        public Order() : this(OrderStatus.Pending) { }

        /// <summary>처음 상태를 정해서 만든다. 이후 상태는 ChangeStatus로만 바뀐다.</summary>
        public Order(OrderStatus initialStatus)
        {
            _status = initialStatus;
        }

        public int OrderNo { get; set; }
        public DateTime CreatedAt { get; set; }

        private OrderStatus _status;
        /// <summary>setter를 막아 두어, 순서를 건너뛰는 변경이 코드 어디에서도 불가능하게 한다.</summary>
        public OrderStatus Status
        {
            get => _status;
            private set
            {
                if (_status == value) return;
                _status = value;
                OnPropertyChanged();
            }
        }

        /// <summary>
        /// 허용되는 변경만 나열한다: 대기 → 접수, 접수 → 완료, 대기·접수 → 취소.
        /// 여기 없는 변경은 모두 불가이므로 완료·취소된 주문은 어떤 상태로도 바뀌지 않는다.
        /// </summary>
        public bool CanChangeTo(OrderStatus next)
        {
            switch (next)
            {
                case OrderStatus.Accepted:
                    return Status == OrderStatus.Pending;
                case OrderStatus.Completed:
                    return Status == OrderStatus.Accepted;
                case OrderStatus.Canceled:
                    return Status == OrderStatus.Pending || Status == OrderStatus.Accepted;
                default:
                    return false;
            }
        }

        public void ChangeStatus(OrderStatus next)
        {
            if (!CanChangeTo(next))
            {
                throw new InvalidOperationException($"주문 #{OrderNo}: {Status} → {next} 변경은 허용되지 않습니다.");
            }
            Status = next;
        }

        private void OnPropertyChanged([CallerMemberName] string propertyName = null)
        {
            PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
        }

        public List<OrderItem> Items { get; set; } = new List<OrderItem>();

        public int Total => Items.Sum(item => item.Amount);

        /// <summary>목록에 보일 대표 메뉴. 예: "아메리카노 외 1"</summary>
        public string Summary
        {
            get
            {
                if (Items.Count == 0) return "";
                string first = Items[0].MenuName;
                return Items.Count == 1 ? first : $"{first} 외 {Items.Count - 1}";
            }
        }
    }
}
