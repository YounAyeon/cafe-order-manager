using CafeOrderManager.Models;

namespace CafeOrderManager.Services
{
    /// <summary>영수증 ESC/POS 데이터 생성 (PRT-001). ViewModel은 이 인터페이스로 호출만 한다.</summary>
    public interface IReceiptService
    {
        /// <summary>주문 → 영수증 바이트. 파일을 건드리지 않는다.</summary>
        byte[] Build(Order order);

        /// <summary>Build 결과를 receipt-&lt;주문번호&gt;.bin으로 저장하고 전체 경로를 돌려준다. 저장 실패는 IOException 등으로 던진다.</summary>
        string Save(Order order);
    }
}
