using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Data;
using System.Windows.Input;
using System.Windows.Threading;
using CafeOrderManager.Models;
using CafeOrderManager.Services;

namespace CafeOrderManager.ViewModels
{
    /// <summary>SCR-001 메인 주문 화면의 상태. (ORD-001: 주문 목록, RT-001: 실시간 수신)</summary>
    public class MainViewModel : ViewModelBase
    {
        /// <summary>
        /// 화면의 주문 목록. ObservableCollection은 항목이 추가·삭제될 때 화면에 알려 준다.
        /// (List&lt;T&gt;는 알리지 않아서 RT-001로 주문이 들어와도 화면이 그대로다.)
        /// </summary>
        public ObservableCollection<Order> Orders { get; } = new ObservableCollection<Order>();

        /// <summary>
        /// 화면에 실제로 보이는 목록. 원본 Orders는 그대로 두고 "보이는 방식"(필터)만 바꾼다.
        /// RT-001로 Orders에 주문이 추가돼도 필터가 자동으로 적용된다.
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

        /// <summary>⑤ [취소]: 선택한 주문이 대기·접수일 때만 실행 가능. 확인을 받은 뒤 취소한다.</summary>
        public ICommand CancelCommand { get; }

        /// <summary>⑤ [영수증 생성]: 선택한 주문이 접수·완료일 때만 실행 가능 (PRT-001).</summary>
        public ICommand ReceiptCommand { get; }

        private ConnectionState _connectionState = ConnectionState.Disconnected;
        /// <summary>① 상단 바의 서버 연결 상태 (RT-001).</summary>
        public ConnectionState ConnectionState
        {
            get => _connectionState;
            private set => SetProperty(ref _connectionState, value);
        }

        private readonly IDialogService _dialog;
        private readonly IReceiptService _receipt;

        /// <summary>XAML 디자이너 미리보기 전용. 소켓·영수증 없이 만든다. 실제 실행에서는 아래 생성자를 쓴다.</summary>
        public MainViewModel() : this(new DesignTimeDialogService(), null, null) { }

        /// <summary>
        /// 대화상자, 소켓, 영수증 서비스를 바깥에서 넘겨받는다(생성자 주입). 조립은 App.OnStartup에서 한다.
        /// socket이 null이면(디자이너) 실시간 수신 없이, receipt가 null이면 영수증 버튼이 비활성으로 동작한다.
        /// </summary>
        public MainViewModel(IDialogService dialog, IOrderSocketService socket, IReceiptService receipt)
        {
            _dialog = dialog ?? throw new ArgumentNullException(nameof(dialog));
            _receipt = receipt;

            if (socket != null)
            {
                // 실행할 때: 처음 목록은 첫 연결의 GET /orders가 채운다 (RT-002).
                socket.OrderReceived += OnOrderReceived;
                socket.ConnectionStateChanged += OnConnectionStateChanged;
            }
            else
            {
                // 디자이너 미리보기(소켓 없음)에서만 가짜 데이터를 보여 준다. 최신순으로 넣는다.
                foreach (var order in CreateSampleOrders().OrderByDescending(o => o.CreatedAt))
                {
                    Orders.Add(order);
                }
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
            CancelCommand = new RelayCommand(
                _ => CancelSelected(),
                _ => CanChangeSelected(OrderStatus.Canceled));
            ReceiptCommand = new RelayCommand(
                _ => CreateReceipt(),
                _ => CanCreateReceipt());
        }

        /// <summary>명세 "접수 이상": 접수·완료. 취소된 주문은 영수증을 만들지 않는다(사람 결정).</summary>
        private bool CanCreateReceipt()
        {
            return _receipt != null
                && SelectedOrder != null
                && (SelectedOrder.Status == OrderStatus.Accepted || SelectedOrder.Status == OrderStatus.Completed);
        }

        /// <summary>생성 로직은 ReceiptService에 있다. ViewModel은 호출하고 결과만 알린다(PRT-001 완료 기준).</summary>
        private void CreateReceipt()
        {
            try
            {
                string path = _receipt.Save(SelectedOrder);
                _dialog.Inform($"영수증 데이터를 저장했습니다.\n{path}", "영수증 생성");
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                // 폴더 권한 없음, 파일이 다른 프로그램에서 열려 있음 등
                _dialog.ShowError($"영수증을 저장하지 못했습니다.\n{ex.Message}", "영수증 생성");
            }
        }

        // 아래 두 핸들러는 소켓 수신 스레드(백그라운드)에서 불린다.
        // 화면에 바인딩된 Orders와 ConnectionState는 UI 스레드에서만 바꿀 수 있으므로 Dispatcher를 거친다(규칙 3).
        // 그냥 바꾸면 "다른 스레드가 이 개체를 소유하고 있어..." NotSupportedException이 난다.

        private void OnOrderReceived(object sender, Order order)
        {
            RunOnUiThread(() => AddOrderIfNew(order));
        }

        /// <summary>
        /// RT-003: 같은 주문번호가 이미 있으면 넣지 않는다.
        /// WebSocket 수신과 RT-002 동기화가 모두 여기를 지나므로 두 경로의 중복이 함께 막힌다.
        /// UI 스레드(Dispatcher 안)에서만 불리므로 "확인 → 추가" 사이에 다른 스레드가 끼어들 수 없다.
        /// </summary>
        private void AddOrderIfNew(Order order)
        {
            if (Orders.Any(existing => existing.OrderNo == order.OrderNo))
            {
                Debug.WriteLine($"[order] 중복 주문 #{order.OrderNo} 무시");
                return;
            }

            // 최신순 목록이므로 맨 위에 넣는다. 필터는 OrdersView가 자동으로 적용한다.
            Orders.Insert(0, order);
        }

        private void OnConnectionStateChanged(object sender, ConnectionState state)
        {
            RunOnUiThread(() => ConnectionState = state);
        }

        private static void RunOnUiThread(Action action)
        {
            Dispatcher dispatcher = Application.Current?.Dispatcher;
            if (dispatcher == null) return; // 앱이 이미 종료된 경우

            dispatcher.Invoke(action);
        }

        private void CancelSelected()
        {
            bool confirmed = _dialog.Confirm($"주문 #{SelectedOrder.OrderNo}을(를) 취소할까요?", "주문 취소");
            if (!confirmed) return; // 아니오: 아무것도 바꾸지 않는다.

            ChangeSelectedStatus(OrderStatus.Canceled);
        }

        /// <summary>디자이너에서 쓰는 대화상자. 아무것도 띄우지 않고 항상 아니오.</summary>
        private sealed class DesignTimeDialogService : IDialogService
        {
            public bool Confirm(string message, string title) => false;
            public void Inform(string message, string title) { }
            public void ShowError(string message, string title) { }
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
        /// XAML 디자이너 미리보기 전용. 실행할 때는 서버의 GET /orders가 처음 목록을 채운다 (RT-002).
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
