using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using CafeOrderManager.Models;

namespace CafeOrderManager.Services
{
    /// <summary>목업 서버 REST API (RT-002 누락 주문 동기화).</summary>
    public interface IOrderApiClient
    {
        /// <summary>
        /// GET /orders. since가 있으면 그 시각 이후(초과) 주문만, 없으면 전체. 서버는 최신순으로 돌려준다.
        /// 서버 오류·시간 초과는 HttpRequestException / TaskCanceledException으로 던진다.
        /// </summary>
        Task<IReadOnlyList<Order>> GetOrdersAsync(DateTimeOffset? since, CancellationToken cancellationToken);
    }
}
