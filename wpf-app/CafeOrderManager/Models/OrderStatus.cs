namespace CafeOrderManager.Models
{
    /// <summary>주문 상태. 화면 표시 문구(대기/접수/완료)는 View의 Converter가 정한다.</summary>
    public enum OrderStatus
    {
        Pending,   // 대기
        Accepted,  // 접수
        Completed, // 완료
        Canceled   // 취소
    }
}
