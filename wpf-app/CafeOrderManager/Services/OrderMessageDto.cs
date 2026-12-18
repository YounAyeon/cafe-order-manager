using System;
using System.Collections.Generic;

namespace CafeOrderManager.Services
{
    // 서버가 보내는 JSON 모양을 그대로 옮긴 클래스들 (docs/convention/server.md).
    // Newtonsoft.Json은 이름의 대소문자를 구분하지 않으므로 "id" → Id로 읽힌다.
    // 화면에서 쓰는 Order로의 변환은 OrderSocketService.ToOrder가 한다. Model은 서버 형식을 모른다.

    /// <summary>{"type":"order.created","order":{...}}</summary>
    public class OrderMessageDto
    {
        public string Type { get; set; }
        public OrderDto Order { get; set; }
    }

    public class OrderDto
    {
        /// <summary>서버에서는 문자열("1025"). Order.OrderNo(int)로 바꿀 때 숫자인지 확인한다.</summary>
        public string Id { get; set; }

        /// <summary>"2026-12-18T14:02:00.000+09:00". 시간대가 붙어 있어서 DateTimeOffset으로 받는다.</summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>"Pending" 등. OrderStatus 이름과 같다.</summary>
        public string Status { get; set; }

        public List<OrderItemDto> Items { get; set; }
    }

    public class OrderItemDto
    {
        public string Name { get; set; }
        public int Qty { get; set; }
        public int Price { get; set; }
    }
}
