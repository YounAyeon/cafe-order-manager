using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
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
    /// 재연결(RT-002), 중복 방지(RT-003), 잘못된 JSON의 자세한 처리(RT-004)는 아직 없다.
    /// </summary>
    public sealed class OrderSocketService : IOrderSocketService
    {
        private const int BufferSize = 4096;

        public event EventHandler<Order> OrderReceived;
        public event EventHandler<ConnectionState> ConnectionStateChanged;

        public async Task RunAsync(Uri serverUri, CancellationToken cancellationToken)
        {
            using (var socket = new ClientWebSocket())
            {
                try
                {
                    SetState(ConnectionState.Connecting);

                    // ConfigureAwait(false): 이어지는 코드를 UI 스레드로 돌려보내지 않는다.
                    // 그래서 아래 수신 루프와 이벤트는 백그라운드 스레드에서 실행된다.
                    await socket.ConnectAsync(serverUri, cancellationToken).ConfigureAwait(false);
                    SetState(ConnectionState.Connected);

                    await ReceiveLoopAsync(socket, cancellationToken).ConfigureAwait(false);
                }
                catch (OperationCanceledException)
                {
                    // 앱 종료로 취소됨. 정상 종료다.
                    Debug.WriteLine("[socket] 수신 취소됨(앱 종료)");
                }
                catch (WebSocketException ex)
                {
                    // 서버가 꺼져 있거나 연결이 갑자기 끊김. 재연결은 RT-002에서 한다.
                    Debug.WriteLine($"[socket] 연결 실패 또는 끊김: {ex.Message}");
                }
                finally
                {
                    SetState(ConnectionState.Disconnected);
                }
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

        private void HandleMessage(string text)
        {
            Order order;
            try
            {
                var message = JsonConvert.DeserializeObject<OrderMessageDto>(text);
                if (message?.Type != "order.created" || message.Order == null)
                {
                    Debug.WriteLine($"[socket] 처리하지 않는 메시지: {text}");
                    return;
                }
                order = ToOrder(message.Order);
            }
            catch (Exception ex) when (ex is JsonException || ex is FormatException || ex is ArgumentException || ex is OverflowException)
            {
                // 깨진 JSON이나 형식이 다른 값. 앱이 죽지 않게 건너뛴다. 자세한 처리는 RT-004.
                Debug.WriteLine($"[socket] 메시지를 읽지 못해 건너뜀: {ex.Message} / {text}");
                return;
            }

            OrderReceived?.Invoke(this, order);
        }

        /// <summary>서버 형식(DTO) → 화면에서 쓰는 Order. Status는 private set이라 생성자로 넘긴다.</summary>
        private static Order ToOrder(OrderDto dto)
        {
            var status = (OrderStatus)Enum.Parse(typeof(OrderStatus), dto.Status);
            var order = new Order(status)
            {
                OrderNo = int.Parse(dto.Id, CultureInfo.InvariantCulture),
                CreatedAt = dto.CreatedAt.LocalDateTime
            };

            if (dto.Items != null)
            {
                foreach (var item in dto.Items)
                {
                    order.Items.Add(new OrderItem { MenuName = item.Name, Quantity = item.Qty, UnitPrice = item.Price });
                }
            }

            return order;
        }

        private void SetState(ConnectionState state)
        {
            ConnectionStateChanged?.Invoke(this, state);
        }
    }
}
