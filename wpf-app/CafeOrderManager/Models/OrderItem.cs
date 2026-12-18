namespace CafeOrderManager.Models
{
    /// <summary>주문 안의 메뉴 한 줄 (예: 아메리카노 x2).</summary>
    public class OrderItem
    {
        public string MenuName { get; set; }
        public int Quantity { get; set; }
        public int UnitPrice { get; set; }

        /// <summary>금액 = 단가 x 수량. 저장하지 않고 매번 계산해서 값이 어긋날 일이 없다.</summary>
        public int Amount => UnitPrice * Quantity;
    }
}
