// 주문 목록 데이터 훅(조회 + 실시간 수신). 화면(OrderList)은 이 훅의 결과만 그린다.
// WPF로 치면 MainViewModel의 Orders 컬렉션 + OnOrderReceived(AddOrderIfNew) 역할이다.
import { useEffect, useRef, useState } from 'react';
import { sortNewestFirst } from './orderFormat';

export type OrdersStatus =
  | { kind: 'loading' }
  | { kind: 'loaded' }
  | { kind: 'error'; message: string };

/** Electron 밖(브라우저 단독)에서 열면 preload가 없어 window.orderApi가 없다. */
function getOrderApi(): OrderApi | undefined {
  return typeof window !== 'undefined' ? (window.orderApi as OrderApi | undefined) : undefined;
}

export function useOrders(): { orders: Order[]; status: OrdersStatus } {
  const [orders, setOrders] = useState<Order[]>([]);
  const [status, setStatus] = useState<OrdersStatus>({ kind: 'loading' });
  // 화면에 이미 있는 주문 ID. 중복 판단은 여기서 한다(상태 갱신 함수 안에서 부수 효과를 내지 않으려고 ref로 둔다).
  const knownIds = useRef(new Set<string>());

  useEffect(() => {
    const api = getOrderApi();
    if (!api) {
      setStatus({ kind: 'error', message: 'Electron 앱에서 실행해 주세요. (주문 API를 찾을 수 없습니다)' });
      return;
    }

    let disposed = false; // 화면이 사라진 뒤에 도착한 결과는 무시한다

    // 1) 구독을 먼저 시작한다. GET 응답을 기다리는 동안 들어온 주문도 놓치지 않기 위해서다(WPF가 소켓을 먼저 연결하고 동기화하는 것과 같은 이유).
    const unsubscribe = api.onOrderCreated((order) => {
      if (disposed) return;
      if (knownIds.current.has(order.id)) {
        // 같은 주문이 두 번 오거나(chaos 중복 전송), GET 목록과 겹친 경우 (WPF AddOrderIfNew와 같은 처리)
        console.log(`[order] 중복 주문 #${order.id} 무시`);
        return;
      }
      knownIds.current.add(order.id);
      setOrders((prev) => [order, ...prev]); // 새 주문은 맨 위
    });

    // 2) 그다음 기존 목록을 받아, 아직 없는 것만 합친다.
    api
      .getOrders()
      .then((fetched) => {
        if (disposed) return;
        const fresh = (Array.isArray(fetched) ? fetched : []).filter((o) => !knownIds.current.has(o.id));
        fresh.forEach((o) => knownIds.current.add(o.id));
        setOrders((prev) => sortNewestFirst([...prev, ...fresh]));
        setStatus({ kind: 'loaded' });
      })
      .catch((err: unknown) => {
        // 서버가 꺼져 있거나 응답이 없으면 여기로 온다. 앱은 계속 실행된다.
        console.error('[orders] 주문 목록을 가져오지 못함:', err);
        if (!disposed) setStatus({ kind: 'error', message: '서버에 연결할 수 없습니다. 서버를 켠 뒤 앱을 다시 실행해 주세요.' });
      });

    // 정리: 화면이 사라질 때 구독을 끊는다. 끊지 않으면 리스너가 쌓여 같은 주문을 여러 번 처리한다.
    return () => {
      disposed = true;
      unsubscribe();
    };
  }, []);

  return { orders, status };
}
