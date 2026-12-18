using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Linq;
using CafeOrderManager.Models;

namespace CafeOrderManager.ViewModels
{
    /// <summary>SCR-001 메인 주문 화면의 상태. (ORD-001: 주문 목록)</summary>
    public class MainViewModel : ViewModelBase
    {
        /// <summary>
        /// 화면의 주문 목록. ObservableCollection은 항목이 추가·삭제될 때 화면에 알려 준다.
        /// (List&lt;T&gt;는 알리지 않아서 나중에 RT-001로 주문이 들어와도 화면이 그대로다.)
        /// </summary>
        public ObservableCollection<Order> Orders { get; } = new ObservableCollection<Order>();

        public MainViewModel()
        {
            // 최신순: 주문 시각이 늦은 것이 위로 온다.
            foreach (var order in CreateSampleOrders().OrderByDescending(o => o.CreatedAt))
            {
                Orders.Add(order);
            }
        }

        /// <summary>
        /// 화면설계서 SCR-001 그림의 가짜 주문 3건.
        /// 정렬이 실제로 동작하는지 보려고 일부러 섞인 순서로 만든다.
        /// RT-001에서 서버 수신으로 바뀌면 이 메서드는 지운다.
        /// </summary>
        private static IEnumerable<Order> CreateSampleOrders()
        {
            DateTime today = DateTime.Today;

            yield return new Order
            {
                OrderNo = 1023,
                CreatedAt = today.AddHours(13).AddMinutes(55),
                Status = OrderStatus.Accepted,
                Items = { new OrderItem { MenuName = "카페라떼", Quantity = 1, UnitPrice = 5000 } }
            };
            yield return new Order
            {
                OrderNo = 1024,
                CreatedAt = today.AddHours(14).AddMinutes(2),
                Status = OrderStatus.Pending,
                Items =
                {
                    new OrderItem { MenuName = "아메리카노", Quantity = 2, UnitPrice = 4500 },
                    new OrderItem { MenuName = "치즈케이크", Quantity = 1, UnitPrice = 5500 }
                }
            };
            yield return new Order
            {
                OrderNo = 1022,
                CreatedAt = today.AddHours(13).AddMinutes(48),
                Status = OrderStatus.Completed,
                Items = { new OrderItem { MenuName = "바닐라라떼", Quantity = 1, UnitPrice = 5500 } }
            };
        }
    }
}
