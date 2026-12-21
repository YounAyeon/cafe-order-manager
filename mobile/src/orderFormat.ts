// 주문 목록 표시 규칙 (MIG-004). 화면과 분리한 순수 함수.
// WPF(Order.Summary, StatusToTextConverter)와 MIG-002 렌더러와 같은 규칙이다.
// Order, OrderItem, OrderStatus는 ../electron/src/types.d.ts의 전역 선언(tsconfig include).

/** 서버의 영문 상태 이름 → 화면 표시. 상태가 늘면 번역 누락이 컴파일 오류로 난다. */
export const STATUS_TEXT: Record<OrderStatus, string> = {
  Pending: '대기',
  Accepted: '접수',
  Completed: '완료',
  Canceled: '취소',
};

/** 타입상으로는 항상 번역이 있지만, 서버가 모르는 값을 보내면 원문을 그대로 보여 준다. */
export function statusText(status: OrderStatus): string {
  return STATUS_TEXT[status] ?? status;
}

/** 대표 메뉴. 예: "아메리카노 외 1" */
export function summarize(items: OrderItem[]): string {
  if (!Array.isArray(items) || items.length === 0) return '';
  const first = items[0]?.name ?? '';
  return items.length === 1 ? first : `${first} 외 ${items.length - 1}`;
}

/** 최신순(createdAt 내림차순). 서버도 최신순으로 주지만 화면 규칙을 여기서 보장한다. 원본 배열은 바꾸지 않는다. */
export function sortNewestFirst(orders: Order[]): Order[] {
  return [...orders].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt));
}
