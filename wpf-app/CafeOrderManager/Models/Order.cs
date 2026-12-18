using System;
using System.Collections.Generic;
using System.Linq;

namespace CafeOrderManager.Models
{
    /// <summary>주문 한 건. 다른 레이어를 참조하지 않는 순수 데이터 클래스.</summary>
    public class Order
    {
        public int OrderNo { get; set; }
        public DateTime CreatedAt { get; set; }
        public OrderStatus Status { get; set; }
        public List<OrderItem> Items { get; set; } = new List<OrderItem>();

        /// <summary>합계 = 모든 메뉴 금액의 합.</summary>
        public int Total => Items.Sum(item => item.Amount);

        /// <summary>목록에 보일 대표 메뉴. 예: "아메리카노 외 1"</summary>
        public string Summary
        {
            get
            {
                if (Items.Count == 0) return "";
                string first = Items[0].MenuName;
                return Items.Count == 1 ? first : $"{first} 외 {Items.Count - 1}";
            }
        }
    }
}
