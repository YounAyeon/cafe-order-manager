using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Linq;
using System.Windows.Data;
using System.Windows.Input;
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

        /// <summary>
        /// 화면에 실제로 보이는 목록. 원본 Orders는 그대로 두고 "보이는 방식"(필터)만 바꾼다.
        /// 나중에 RT-001로 Orders에 주문이 추가돼도 필터가 자동으로 적용된다.
        /// </summary>
        public ICollectionView OrdersView { get; }

        private Order _selectedOrder;
        /// <summary>목록에서 선택한 주문. 오른쪽 ④ 상세에 표시된다. 선택이 없으면 null.</summary>
        public Order SelectedOrder
        {
            get => _selectedOrder;
            set => SetProperty(ref _selectedOrder, value);
        }

        private OrderStatus? _selectedFilter;
        /// <summary>② 상태 필터. null이면 "전체".</summary>
        public OrderStatus? SelectedFilter
        {
            get => _selectedFilter;
            private set
            {
                if (SetProperty(ref _selectedFilter, value))
                {
                    ApplyFilter();
                }
            }
        }

        /// <summary>필터 버튼 명령. CommandParameter로 OrderStatus 값(전체는 null)을 받는다.</summary>
        public ICommand FilterCommand { get; }

        /// <summary>⑤ [접수]: 선택한 주문이 대기일 때만 실행 가능.</summary>
        public ICommand AcceptCommand { get; }

        /// <summary>⑤ [완료]: 선택한 주문이 접수일 때만 실행 가능.</summary>
        public ICommand CompleteCommand { get; }

        public MainViewModel()
        {
            // 최신순: 주문 시각이 늦은 것이 위로 온다.
            foreach (var order in CreateSampleOrders().OrderByDescending(o => o.CreatedAt))
            {
                Orders.Add(order);
            }

            OrdersView = CollectionViewSource.GetDefaultView(Orders);
            OrdersView.Filter = MatchesFilter;

            FilterCommand = new RelayCommand(parameter => SelectedFilter = parameter as OrderStatus?);

            AcceptCommand = new RelayCommand(
                _ => ChangeSelectedStatus(OrderStatus.Accepted),
                _ => CanChangeSelected(OrderStatus.Accepted));
            CompleteCommand = new RelayCommand(
                _ => ChangeSelectedStatus(OrderStatus.Completed),
                _ => CanChangeSelected(OrderStatus.Completed));
        }

        /// <summary>규칙 자체는 Order.CanChangeTo에 있고, ViewModel은 "선택이 있는가"만 더한다.</summary>
        private bool CanChangeSelected(OrderStatus next)
        {
            return SelectedOrder != null && SelectedOrder.CanChangeTo(next);
        }

        private void ChangeSelectedStatus(OrderStatus next)
        {
            SelectedOrder.ChangeStatus(next);

            // 바뀐 상태로 필터를 다시 적용한다. 필터 밖으로 나가면 선택도 해제된다(ApplyFilter).
            ApplyFilter();

            // 버튼 활성 여부를 바로 다시 계산하게 한다.
            CommandManager.InvalidateRequerySuggested();
        }

        private bool MatchesFilter(object item)
        {
            return SelectedFilter == null || ((Order)item).Status == SelectedFilter;
        }

        private void ApplyFilter()
        {
            OrdersView.Refresh();

            // 선택한 주문이 필터에 걸려 목록에서 사라졌다면 상세도 비운다.
            if (SelectedOrder != null && !MatchesFilter(SelectedOrder))
            {
                SelectedOrder = null;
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

            yield return new Order(OrderStatus.Accepted)
            {
                OrderNo = 1023,
                CreatedAt = today.AddHours(13).AddMinutes(55),
                Items = { new OrderItem { MenuName = "카페라떼", Quantity = 1, UnitPrice = 5000 } }
            };
            yield return new Order(OrderStatus.Pending)
            {
                OrderNo = 1024,
                CreatedAt = today.AddHours(14).AddMinutes(2),
                Items =
                {
                    new OrderItem { MenuName = "아메리카노", Quantity = 2, UnitPrice = 4500 },
                    new OrderItem { MenuName = "치즈케이크", Quantity = 1, UnitPrice = 5500 }
                }
            };
            yield return new Order(OrderStatus.Completed)
            {
                OrderNo = 1022,
                CreatedAt = today.AddHours(13).AddMinutes(48),
                Items = { new OrderItem { MenuName = "바닐라라떼", Quantity = 1, UnitPrice = 5500 } }
            };
        }
    }
}
