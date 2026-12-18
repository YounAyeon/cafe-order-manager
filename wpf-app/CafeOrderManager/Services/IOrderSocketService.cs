using System;
using System.Threading;
using System.Threading.Tasks;
using CafeOrderManager.Models;

namespace CafeOrderManager.Services
{
    /// <summary>
    /// 서버 WebSocket에서 주문을 받는 서비스 (RT-001).
    /// 이벤트는 백그라운드 스레드에서 발생할 수 있다. 받는 쪽은 화면을 바꾸기 전에 Dispatcher를 거쳐야 한다.
    /// </summary>
    public interface IOrderSocketService
    {
        /// <summary>order.created 메시지를 Order로 바꿔서 알린다.</summary>
        event EventHandler<Order> OrderReceived;

        /// <summary>연결 중 / 연결됨 / 끊김이 바뀔 때 알린다.</summary>
        event EventHandler<ConnectionState> ConnectionStateChanged;

        /// <summary>
        /// 연결하고 메시지를 받는다. 끊기면 간격을 늘려 가며 다시 연결하고, 연결될 때마다 놓친 주문을 가져온다.
        /// 취소될 때(앱 종료)까지 끝나지 않는다. 연결 실패나 끊김은 예외로 던지지 않고 상태로 알린다.
        /// </summary>
        Task RunAsync(Uri serverUri, CancellationToken cancellationToken);
    }
}
