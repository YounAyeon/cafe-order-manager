// 주문 목록 화면 (SCR-001 ③, MIG-004). React Native 컴포넌트를 react-native-web이 DOM으로 그린다.
// 데이터는 useOrders 훅이 Electron preload의 window.orderApi(IPC)로 받는다. 서버에 직접 요청하지 않는다(CORS).
// 새 주문(MIG-005)은 훅이 목록 맨 위에 넣고, 화면은 바뀐 목록을 다시 그린다(새로고침 없음).
import { FlatList, StyleSheet, Text, View } from 'react-native';
import { statusText, summarize } from './orderFormat';
import { useOrders } from './useOrders';

export default function OrderList() {
  const { orders, status } = useOrders();

  return (
    <View style={styles.container}>
      <Text style={styles.title}>주문 목록</Text>
      {status.kind === 'loading' && orders.length === 0 && <Text style={styles.message}>불러오는 중…</Text>}
      {status.kind === 'error' && <Text style={[styles.message, styles.error]}>{status.message}</Text>}
      {status.kind === 'loaded' && orders.length === 0 && <Text style={styles.message}>들어온 주문이 없습니다</Text>}
      {orders.length > 0 && (
        <FlatList
          style={styles.list}
          data={orders}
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
