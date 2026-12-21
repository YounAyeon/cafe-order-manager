// WebSocket 메시지 → 주문 (MIG-005). 파싱과 검증만 하는 순수 함수.
// WPF의 OrderSocketService.ProcessMessage + OrderDto.Validate(RT-004)와 같은 규칙이다.
// 서버가 보낸 값은 믿지 않는다: JSON.parse 결과는 unknown으로 받고, 모양을 하나씩 확인한 뒤에야 Order로 쓴다.

export type ParseResult =
  | { ok: true; order: Order }
  | { ok: false; reason: string };

const STATUSES: readonly OrderStatus[] = ['Pending', 'Accepted', 'Completed', 'Canceled'];

/** 메시지 한 건을 해석한다. 예외를 던지지 않고 결과로 알린다(잘못된 메시지는 예상된 일이라서). */
export function parseOrderMessage(text: string): ParseResult {
  let data: unknown;
  try {
    data = JSON.parse(text);
  } catch {
    return { ok: false, reason: 'JSON 파싱 실패(깨진 메시지)' };
  }

  if (!isObject(data)) return { ok: false, reason: '메시지가 객체가 아닙니다' };
  if (data.type !== 'order.created') return { ok: false, reason: `처리하지 않는 type: ${String(data.type)}` };

  const reason = validateOrder(data.order);
  if (reason) return { ok: false, reason };
  return { ok: true, order: data.order as Order };
}

/** 문제가 없으면 null, 있으면 무엇이 문제인지 문구. 기준은 목업 서버의 POST /orders 검증과 같다. */
export function validateOrder(order: unknown): string | null {
  if (!isObject(order)) return 'order가 없습니다';

  // "1025"처럼 숫자로만 된 문자열 (WPF: int.TryParse(NumberStyles.None))
  if (typeof order.id !== 'string' || !/^\d+$/.test(order.id)) return `id가 없거나 숫자가 아닙니다: ${String(order.id)}`;

  if (typeof order.createdAt !== 'string' || Number.isNaN(Date.parse(order.createdAt))) return 'createdAt이 없거나 날짜가 아닙니다';

  // 정의된 이름인지 확인(대소문자 구분). WPF: Enum.IsDefined
  if (!STATUSES.includes(order.status as OrderStatus)) return `status 값이 올바르지 않습니다: ${String(order.status)}`;

  if (!Array.isArray(order.items) || order.items.length === 0) return 'items가 비어 있습니다';
  for (const item of order.items as unknown[]) {
    if (!isObject(item)) return 'items에 빈 항목(null)이 있습니다';
    if (typeof item.name !== 'string' || item.name.trim() === '') return 'items[].name이 없습니다';
    if (typeof item.qty !== 'number' || !Number.isInteger(item.qty) || item.qty < 1) return `items[].qty는 1 이상이어야 합니다: ${String(item.qty)}`;
    if (typeof item.price !== 'number' || item.price < 0) return `items[].price는 0 이상이어야 합니다: ${String(item.price)}`;
  }

  return null;
}

function isObject(value: unknown): value is Record<string, unknown> {
  return typeof value === 'object' && value !== null && !Array.isArray(value);
}
