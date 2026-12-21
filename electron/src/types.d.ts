// 메인·preload·RN 화면(mobile/)이 함께 쓰는 타입 (MIG-003, MIG-004).
// import/export가 없는 선언 파일이라 전역으로 보인다. mobile/tsconfig.json이 이 파일을 include한다.
// IPC 양쪽(Electron과 RN 화면)이 같은 원본을 보므로 모양이 어긋나면 어느 한쪽에서 컴파일 오류가 난다.
// 서버 응답(GET /orders, WebSocket order.created)의 모양과 같다. WPF의 Models/Order.cs에 해당.

/** 서버의 상태 이름. WPF OrderStatus enum과 같은 값. */
type OrderStatus = 'Pending' | 'Accepted' | 'Completed' | 'Canceled';

interface OrderItem {
  name: string;
  qty: number;
  price: number;
}

interface Order {
  id: string;
  /** ISO 8601 문자열. 예: "2026-12-18T14:02:00+09:00" */
  createdAt: string;
  status: OrderStatus;
  items: OrderItem[];
}

/** preload가 contextBridge로 렌더러에 공개하는 API */
interface OrderApi {
  getOrders(): Promise<Order[]>;
  /**
   * 서버가 보낸 새 주문(검증 통과분)을 받을 때마다 callback을 부른다 (MIG-005).
   * 돌려주는 함수를 부르면 구독을 끊는다(React useEffect 정리 함수에서 사용).
   */
  onOrderCreated(callback: (order: Order) => void): () => void;
  /** 영수증 ESC/POS 바이트를 메인 프로세스에서 만들어 저장하고 파일 경로를 돌려준다 (MIG-007). 접수·완료 주문만. */
  saveReceipt(order: Order): Promise<string>;
}

interface Window {
  orderApi: OrderApi;
}
