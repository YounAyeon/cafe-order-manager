// 주문 목록 화면 (SCR-001 ③, MIG-004). React Native 컴포넌트를 react-native-web이 DOM으로 그린다.
// 데이터는 Electron preload가 공개한 window.orderApi(IPC)로 받는다. 서버에 직접 요청하지 않는다(CORS).
import { useEffect, useState } from 'react';
import { FlatList, StyleSheet, Text, View } from 'react-native';
import { sortNewestFirst, statusText, summarize } from './orderFormat';

/** 화면 상태: 불러오는 중 / 목록 / 오류 */
type LoadState =
  | { kind: 'loading' }
  | { kind: 'loaded'; orders: Order[] }
  | { kind: 'error'; message: string };

/** Electron 밖(브라우저 단독)에서 열면 preload가 없어 window.orderApi가 없다. */
function getOrderApi(): OrderApi | undefined {
  return typeof window !== 'undefined' ? (window.orderApi as OrderApi | undefined) : undefined;
}

export default function OrderList() {
  const [state, setState] = useState<LoadState>({ kind: 'loading' });

  useEffect(() => {
    const api = getOrderApi();
    if (!api) {
      setState({ kind: 'error', message: 'Electron 앱에서 실행해 주세요. (주문 API를 찾을 수 없습니다)' });
      return;
    }

    let cancelled = false; // 화면이 사라진 뒤에 도착한 응답은 무시한다
    api
      .getOrders()
      .then((orders) => {
        if (!cancelled) setState({ kind: 'loaded', orders: sortNewestFirst(Array.isArray(orders) ? orders : []) });
      })
      .catch((err: unknown) => {
        // 서버가 꺼져 있거나 응답이 없으면 여기로 온다. 앱은 계속 실행된다.
        console.error('[orders] 주문 목록을 가져오지 못함:', err);
        if (!cancelled) setState({ kind: 'error', message: '서버에 연결할 수 없습니다. 서버를 켠 뒤 앱을 다시 실행해 주세요.' });
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <View style={styles.container}>
      <Text style={styles.title}>주문 목록</Text>
      {state.kind === 'loading' && <Text style={styles.message}>불러오는 중…</Text>}
      {state.kind === 'error' && <Text style={[styles.message, styles.error]}>{state.message}</Text>}
      {state.kind === 'loaded' && state.orders.length === 0 && <Text style={styles.message}>들어온 주문이 없습니다</Text>}
      {state.kind === 'loaded' && state.orders.length > 0 && (
        <FlatList
          style={styles.list}
          data={state.orders}
          keyExtractor={(order) => order.id}
          renderItem={({ item }) => (
            // Text에 넣은 문자열은 HTML로 해석되지 않는다(innerHTML을 쓰지 않음).
            <View style={styles.row}>
              <Text style={[styles.cell, styles.orderNo]}>#{item.id}</Text>
              <Text style={[styles.cell, styles.summary]}>{summarize(item.items)}</Text>
              <Text style={[styles.cell, styles.status]}>{statusText(item.status)}</Text>
            </View>
          )}
        />
      )}
    </View>
  );
}

const styles = StyleSheet.create({
  container: { flex: 1, paddingVertical: 16, paddingHorizontal: 20, backgroundColor: '#fff' },
  title: { fontSize: 18, fontWeight: '700', marginBottom: 12, color: '#222' },
  list: { flexGrow: 0, borderWidth: 1, borderColor: '#ddd' },
  row: { flexDirection: 'row', paddingVertical: 8, paddingHorizontal: 10, borderBottomWidth: 1, borderBottomColor: '#eee' },
  cell: { fontSize: 14, color: '#222' },
  orderNo: { width: 70, fontWeight: '600' },
  summary: { flex: 1 },
  status: { width: 60 },
  message: { marginTop: 40, textAlign: 'center', color: 'gray', fontSize: 14 },
  error: { color: '#c0392b' },
});
