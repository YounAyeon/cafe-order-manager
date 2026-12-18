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
        /// <summary>서버에서는 문자열("1025"). Order.OrderNo(int)로 바꿀 때 숫자인지 확인한다.</summary>
        public string Id { get; set; }

        /// <summary>"2026-12-18T14:02:00.000+09:00". 시간대가 붙어 있어서 DateTimeOffset으로 받는다.</summary>
        public DateTimeOffset CreatedAt { get; set; }

        /// <summary>"Pending" 등. OrderStatus 이름과 같다.</summary>
        public string Status { get; set; }

        public List<OrderItemDto> Items { get; set; }

        /// <summary>
        /// 서버 형식 → 화면에서 쓰는 Order. Status는 private set이라 생성자로 넘긴다.
        /// 값이 형식에 맞지 않으면 FormatException/ArgumentException/OverflowException을 던진다.
        /// </summary>
        public Order ToOrder()
        {
            var status = (OrderStatus)Enum.Parse(typeof(OrderStatus), Status);
            var order = new Order(status)
            {
                OrderNo = int.Parse(Id, CultureInfo.InvariantCulture),
                CreatedAt = CreatedAt.LocalDateTime
            };

            if (Items != null)
            {
                foreach (var item in Items)
                {
                    order.Items.Add(new OrderItem { MenuName = item.Name, Quantity = item.Qty, UnitPrice = item.Price });
                }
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
