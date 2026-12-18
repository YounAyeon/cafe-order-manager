using System;
using System.Collections.Generic;
using System.Globalization;
using CafeOrderManager.Models;

namespace CafeOrderManager.Services
{
    // 서버가 보내는 JSON 모양을 그대로 옮긴 클래스들 (docs/convention/server.md).
    // Newtonsoft.Json은 이름의 대소문자를 구분하지 않으므로 "id" → Id로 읽힌다.
    // 화면에서 쓰는 Order로의 변환은 OrderDto.ToOrder가 한다(WebSocket과 REST가 같이 쓴다). Model은 서버 형식을 모른다.

    /// <summary>{"type":"order.created","order":{...}}</summary>
    public class OrderMessageDto
    {
        public string Type { get; set; }
        public OrderDto Order { get; set; }
    }

    public class OrderDto
    {
        /// <summary>서버에서는 문자열("1025"). 숫자인지는 Validate()가 확인한다.</summary>
        public string Id { get; set; }

        /// <summary>
        /// "2026-12-18T14:02:00.000+09:00". 시간대가 붙어 있어서 DateTimeOffset으로 받는다.
        /// nullable(?)인 이유: 값이 없을 때 0001-01-01로 조용히 채워지지 않고 null로 남아 "누락"을 알 수 있다(RT-004).
        /// </summary>
        public DateTimeOffset? CreatedAt { get; set; }

        /// <summary>"Pending" 등. OrderStatus 이름과 같다.</summary>
        public string Status { get; set; }

        public List<OrderItemDto> Items { get; set; }

        /// <summary>
        /// 필수 필드 검사 (RT-004). 문제가 없으면 null, 있으면 무엇이 문제인지 문구.
        /// 기준은 목업 서버의 POST /orders 검증과 같다.
        /// </summary>
        public string Validate()
        {
            if (!int.TryParse(Id, NumberStyles.None, CultureInfo.InvariantCulture, out _))
                return $"id가 없거나 숫자가 아닙니다: {Id ?? "(없음)"}";

            if (CreatedAt == null)
                return "createdAt이 없습니다";

            // Enum.TryParse는 "1" 같은 숫자 문자열도 받아들이므로, 정의된 "이름"인지로 확인한다(대소문자 구분).
            if (Status == null || !Enum.IsDefined(typeof(OrderStatus), Status))
                return $"status 값이 올바르지 않습니다: {Status ?? "(없음)"}";

            if (Items == null || Items.Count == 0)
                return "items가 비어 있습니다";

            foreach (var item in Items)
            {
                if (item == null) return "items에 빈 항목(null)이 있습니다";
                if (string.IsNullOrWhiteSpace(item.Name)) return "items[].name이 없습니다";
                if (item.Qty < 1) return $"items[].qty는 1 이상이어야 합니다: {item.Qty}";
                if (item.Price < 0) return $"items[].price는 0 이상이어야 합니다: {item.Price}";
            }

            return null;
        }

        /// <summary>
        /// 서버 형식 → 화면에서 쓰는 Order. Status는 private set이라 생성자로 넘긴다.
        /// Validate()를 통과한 DTO에만 쓴다. 통과했으면 아래 변환은 실패하지 않는다.
        /// </summary>
        public Order ToOrder()
        {
            var status = (OrderStatus)Enum.Parse(typeof(OrderStatus), Status);
            var order = new Order(status)
            {
                OrderNo = int.Parse(Id, NumberStyles.None, CultureInfo.InvariantCulture),
                CreatedAt = CreatedAt.Value.LocalDateTime
            };

            foreach (var item in Items)
            {
                order.Items.Add(new OrderItem { MenuName = item.Name, Quantity = item.Qty, UnitPrice = item.Price });
            }

            return order;
        }
    }

    public class OrderItemDto
    {
        public string Name { get; set; }
        public int Qty { get; set; }
        public int Price { get; set; }
    }
}
