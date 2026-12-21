using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;
using CafeOrderManager.Models;
using Newtonsoft.Json;

namespace CafeOrderManager.Services
{
    /// <summary>HttpClient로 목업 서버의 GET /orders를 부른다 (RT-002).</summary>
    public sealed class OrderApiClient : IOrderApiClient
    {
        // HttpClient는 요청마다 만들지 않고 하나를 계속 쓴다(매번 만들면 연결 자원이 쌓인다).
        private static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };

        private readonly Uri _baseUri;

        /// <param name="baseUri">예: http://localhost:4000/ (끝의 /가 있어야 "orders"가 뒤에 붙는다)</param>
        public OrderApiClient(Uri baseUri)
        {
            _baseUri = baseUri ?? throw new ArgumentNullException(nameof(baseUri));
        }

        public async Task<IReadOnlyList<Order>> GetOrdersAsync(DateTimeOffset? since, CancellationToken cancellationToken)
        {
            string path = "orders";
            if (since.HasValue)
            {
                // 서버와 같은 ISO 형식(밀리초 + 시간대). "+09:00"의 +는 URL에서 공백이 되므로 %2B로 인코딩한다.
                string iso = since.Value.ToString("yyyy-MM-dd'T'HH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
                path += "?since=" + Uri.EscapeDataString(iso);
            }

            using (HttpResponseMessage response = await Http.GetAsync(new Uri(_baseUri, path), cancellationToken).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode(); // 400·500이면 HttpRequestException
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);

                var dtos = JsonConvert.DeserializeObject<List<OrderDto>>(json) ?? new List<OrderDto>();

                // 잘못된 주문이 하나 섞여 있어도 나머지는 받는다(RT-004).
                // 전체를 실패로 처리하면 서버가 같은 응답을 줄 때마다 동기화가 실패해 영영 연결되지 못한다.
                var orders = new List<Order>();
                foreach (var dto in dtos)
                {
                    string error = dto == null ? "빈 주문(null)" : dto.Validate();
                    if (error != null)
                    {
                        Debug.WriteLine($"[api] 잘못된 주문을 건너뜀: {error}");
                        continue;
                    }
                    orders.Add(dto.ToOrder());
                }
                return orders;
            }
        }
    }
}
