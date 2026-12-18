using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.WebSockets;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using CafeOrderManager.Models;
using Newtonsoft.Json;

namespace CafeOrderManager.Services
{
    /// <summary>
    /// ClientWebSocket으로 서버에 연결해 order.created를 받는다 (RT-001).
    /// 끊기면 1, 2, 4, 8, 16, 30초 간격으로 다시 연결하고, 연결될 때마다 놓친 주문을 REST로 가져온다 (RT-002).
    /// 중복은 받는 쪽(MainViewModel.AddOrderIfNew)이 걸러낸다(RT-003).
    /// 깨진 JSON·필수 필드 누락은 메시지 단위로 건너뛰고 로그만 남긴다. 어떤 예외도 수신·재연결 루프를 멈추지 않는다(RT-004).
    /// </summary>
    public sealed class OrderSocketService : IOrderSocketService
    {
        private const int BufferSize = 4096;
        private const int MaxDelaySeconds = 30;

        private readonly IOrderApiClient _api;

        /// <summary>지금까지 받은 주문 중 가장 늦은 시각. 재연결 때 GET /orders?since=에 쓴다. null이면 아직 하나도 없음.</summary>
        private DateTimeOffset? _lastCreatedAt;

        public event EventHandler<Order> OrderReceived;
        public event EventHandler<ConnectionState> ConnectionStateChanged;

        public OrderSocketService(IOrderApiClient api)
        {
            _api = api ?? throw new ArgumentNullException(nameof(api));
        }

        public async Task RunAsync(Uri serverUri, CancellationToken cancellationToken)
        {
            int failures = 0;
            try
            {
                // 앱이 끝날 때(취소)까지 "연결 → 수신 → 끊김 → 기다림"을 반복한다.
                while (true)
                {
                    bool wasConnected = await ConnectAndReceiveAsync(serverUri, cancellationToken).ConfigureAwait(false);
                    if (wasConnected)
                    {
                        failures = 0; // 한 번 연결에 성공했으면 대기 시간을 1초부터 다시 시작한다.
                    }

                    TimeSpan delay = GetRetryDelay(failures++);
                    SetState(ConnectionState.Disconnected);
                    Debug.WriteLine($"[socket] {delay.TotalSeconds}초 후 다시 연결합니다.");

                    // 기다리는 중에도 앱을 닫으면 바로 멈추도록 토큰을 넘긴다.
                    await Task.Delay(delay, cancellationToken).ConfigureAwait(false);
                }
            }
            catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
            {
                // 앱 종료로 취소됨. 정상 종료다.
                Debug.WriteLine("[socket] 수신 취소됨(앱 종료)");
            }
            finally
            {
                SetState(ConnectionState.Disconnected);
            }
        }

        /// <summary>지수 백오프: 실패 0번째 1초, 1번째 2초, 4초, 8초, 16초, 그 뒤로는 30초.</summary>
        private static TimeSpan GetRetryDelay(int failures)
        {
            int seconds = Math.Min(MaxDelaySeconds, 1 << Math.Min(failures, 5));
            return TimeSpan.FromSeconds(seconds);
        }

        /// <summary>
        /// 한 번 연결해서 끊길 때까지 받는다. 연결과 동기화까지 성공했으면 true.
        /// 연결·동기화 실패와 끊김은 여기서 로그만 남기고 끝낸다(다음 재시도는 RunAsync가 한다).
        /// 앱 종료 취소만 밖으로 던진다.
        /// </summary>
        private async Task<bool> ConnectAndReceiveAsync(Uri serverUri, CancellationToken cancellationToken)
        {
            using (var socket = new ClientWebSocket())
            {
                bool connected = false;
                try
                {
                    SetState(ConnectionState.Reconnecting);

                    // ConfigureAwait(false): 이어지는 코드를 UI 스레드로 돌려보내지 않는다.
                    // 그래서 아래 수신 루프와 이벤트는 백그라운드 스레드에서 실행된다.
                    await socket.ConnectAsync(serverUri, cancellationToken).ConfigureAwait(false);

                    // 소켓을 먼저 연결한 뒤 동기화한다. 동기화하는 사이에 생긴 주문은 소켓에 쌓여 있다가
                    // 아래 수신 루프에서 들어오므로 빠지지 않는다(대신 겹칠 수 있다 → RT-003).
                    await SyncMissedOrdersAsync(cancellationToken).ConfigureAwait(false);

                    connected = true;
                    SetState(ConnectionState.Connected);

                    await ReceiveLoopAsync(socket, cancellationToken).ConfigureAwait(false);
                }
                catch (WebSocketException ex)
                {
                    // 서버가 꺼져 있거나, 연결을 거부했거나, 연결이 갑자기 끊김.
                    Debug.WriteLine($"[socket] 연결 실패 또는 끊김: {ex.Message}");
                }
                catch (HttpRequestException ex)
                {
                    Debug.WriteLine($"[socket] 누락 주문 동기화 실패: {ex.Message}");
                }
                catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested)
                {
                    // 앱 종료가 아닌 취소 = HttpClient 시간 초과.
                    Debug.WriteLine($"[socket] 누락 주문 동기화 시간 초과: {ex.Message}");
                }
                catch (JsonException ex)
                {
                    // 동기화 응답 전체가 깨진 경우. 개별 주문의 문제는 OrderApiClient가 그 주문만 건너뛴다.
                    Debug.WriteLine($"[socket] 누락 주문 응답을 읽지 못함: {ex.Message}");
                }
                catch (Exception ex) when (!(ex is OperationCanceledException))
                {
                    // 마지막 안전망: 예상하지 못한 오류가 나도 재연결 루프는 멈추지 않는다(RT-004).
                    // 앱 종료 취소만 위(RunAsync)로 올려 보낸다.
                    Debug.WriteLine($"[socket] 예상하지 못한 오류, 다시 연결합니다: {ex}");
                }

                return connected;
            }
        }

        /// <summary>
        /// 처음 연결이면 GET /orders(전체), 재연결이면 GET /orders?since=마지막 주문 시각.
        /// 서버는 최신순으로 주므로 오래된 것부터 알린다. 받는 쪽이 맨 위에 넣으면(Insert(0)) 최신순이 유지된다.
        /// </summary>
        private async Task SyncMissedOrdersAsync(CancellationToken cancellationToken)
        {
            var orders = await _api.GetOrdersAsync(_lastCreatedAt, cancellationToken).ConfigureAwait(false);
            Debug.WriteLine($"[socket] 동기화: since={_lastCreatedAt?.ToString("o") ?? "(전체)"}, {orders.Count}건");

            foreach (var order in orders.OrderBy(o => o.CreatedAt))
            {
                Publish(order);
            }
        }

        private async Task ReceiveLoopAsync(ClientWebSocket socket, CancellationToken cancellationToken)
        {
            var buffer = new byte[BufferSize];

            while (socket.State == WebSocketState.Open)
            {
                string text = await ReceiveTextAsync(socket, buffer, cancellationToken).ConfigureAwait(false);
                if (text == null)
                {
                    Debug.WriteLine("[socket] 서버가 연결을 닫았습니다.");
                    return;
                }

                HandleMessage(text);
            }
        }

        /// <summary>
        /// 메시지 하나를 문자열로 받는다. 큰 메시지는 여러 조각으로 오므로 EndOfMessage까지 모은다.
        /// 서버가 연결을 닫으면 null.
        /// </summary>
        private static async Task<string> ReceiveTextAsync(ClientWebSocket socket, byte[] buffer, CancellationToken cancellationToken)
        {
            using (var message = new MemoryStream())
            {
                WebSocketReceiveResult result;
                do
                {
                    result = await socket.ReceiveAsync(new ArraySegment<byte>(buffer), cancellationToken).ConfigureAwait(false);
                    if (result.MessageType == WebSocketMessageType.Close)
                    {
                        return null;
                    }
                    message.Write(buffer, 0, result.Count);
                }
                while (!result.EndOfMessage);

                return Encoding.UTF8.GetString(message.ToArray());
            }
        }

        /// <summary>
        /// 메시지 하나를 처리한다. 어떤 메시지가 와도 여기서 예외가 밖으로 나가지 않는다(RT-004).
        /// 그래서 잘못된 메시지 하나 때문에 수신 루프나 재연결 루프가 멈추지 않는다.
        /// </summary>
        private void HandleMessage(string text)
        {
            try
            {
                ProcessMessage(text);
            }
            catch (Exception ex)
            {
                // 마지막 안전망: 예상하지 못한 오류도 이 메시지 하나만 버리고 수신은 계속한다(csharp-wpf.md 예외 규칙).
                Debug.WriteLine($"[socket] 메시지 처리 중 예상하지 못한 오류, 건너뜀: {ex} / {text}");
            }
        }

        /// <summary>파싱 → 종류 확인 → 필수 필드 검증 → 알림. 각 단계에서 문제가 있으면 로그만 남기고 건너뛴다.</summary>
        private void ProcessMessage(string text)
        {
            OrderMessageDto message;
            try
            {
                message = JsonConvert.DeserializeObject<OrderMessageDto>(text);
            }
            catch (JsonException ex)
            {
                // 깨진 JSON, 또는 숫자 자리에 글자처럼 타입이 맞지 않는 값.
                Debug.WriteLine($"[socket] JSON을 읽지 못해 건너뜀: {ex.Message} / {text}");
                return;
            }

            if (message?.Type != "order.created")
            {
                Debug.WriteLine($"[socket] 처리하지 않는 메시지: {text}");
                return;
            }

            if (message.Order == null)
            {
                Debug.WriteLine($"[socket] order가 없어 건너뜀: {text}");
                return;
            }

            string error = message.Order.Validate();
            if (error != null)
            {
                Debug.WriteLine($"[socket] 필수 필드 문제로 건너뜀: {error} / {text}");
                return;
            }

            Publish(message.Order.ToOrder());
        }

        /// <summary>마지막 주문 시각을 갱신하고 받는 쪽에 알린다. WebSocket 수신과 REST 동기화가 같이 쓴다.</summary>
        private void Publish(Order order)
        {
            var createdAt = new DateTimeOffset(order.CreatedAt);
            if (_lastCreatedAt == null || createdAt > _lastCreatedAt.Value)
            {
                _lastCreatedAt = createdAt;
            }

            OrderReceived?.Invoke(this, order);
        }

        private void SetState(ConnectionState state)
        {
            ConnectionStateChanged?.Invoke(this, state);
        }
    }
}
