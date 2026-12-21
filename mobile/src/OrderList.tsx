// 주문 목록 화면 (SCR-001 ③, MIG-004). React Native 컴포넌트를 react-native-web이 DOM으로 그린다.
// 데이터는 useOrders 훅이 Electron preload의 window.orderApi(IPC)로 받는다. 서버에 직접 요청하지 않는다(CORS).
// 새 주문(MIG-005)은 훅이 목록 맨 위에 넣고, 화면은 바뀐 목록을 다시 그린다(새로고침 없음).
import { useState } from 'react';
import { FlatList, Pressable, StyleSheet, Text, View } from 'react-native';
import { statusText, summarize } from './orderFormat';
import { useOrders } from './useOrders';

/** 영수증 버튼을 보여 줄 상태. WPF ReceiptCommand(접수·완료에서만 활성)와 같은 규칙 (MIG-007) */
function canPrintReceipt(order: Order): boolean {
  return order.status === 'Accepted' || order.status === 'Completed';
}

export default function OrderList() {
  const { orders, status } = useOrders();
  // 마지막 영수증 생성 결과(성공 경로 또는 오류). 화면은 IPC 호출과 결과 표시만 한다.
  const [receiptResult, setReceiptResult] = useState<{ ok: boolean; text: string } | null>(null);

  async function handleReceipt(order: Order) {
    try {
      const filePath = await window.orderApi.saveReceipt(order);
      setReceiptResult({ ok: true, text: `#${order.id} 영수증 저장: ${filePath}` });
    } catch (err) {
      // 메인 프로세스에서 던진 오류는 invoke의 reject로 온다.
      const message = err instanceof Error ? err.message : String(err);
      setReceiptResult({ ok: false, text: `#${order.id} 영수증 생성 실패: ${message}` });
    }
  }

  return (
    <View style={styles.container}>
      <Text style={styles.title}>주문 목록</Text>
      {receiptResult && (
        <Text style={[styles.receiptResult, !receiptResult.ok && styles.error]}>{receiptResult.text}</Text>
      )}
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
              <View style={styles.action}>
                {canPrintReceipt(item) && (
                  <Pressable style={styles.button} onPress={() => handleReceipt(item)}>
                    <Text style={styles.buttonText}>영수증</Text>
                  </Pressable>
                )}
              </View>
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
  row: { flexDirection: 'row', alignItems: 'center', paddingVertical: 8, paddingHorizontal: 10, borderBottomWidth: 1, borderBottomColor: '#eee' },
  cell: { fontSize: 14, color: '#222' },
  orderNo: { width: 70, fontWeight: '600' },
  summary: { flex: 1 },
  status: { width: 60 },
  action: { width: 70, alignItems: 'flex-end' },
  button: { paddingVertical: 4, paddingHorizontal: 10, borderWidth: 1, borderColor: '#999', borderRadius: 3, backgroundColor: '#f4f4f4' },
  buttonText: { fontSize: 13, color: '#222' },
  receiptResult: { marginBottom: 8, fontSize: 13, color: '#2e7d32' },
  message: { marginTop: 40, textAlign: 'center', color: 'gray', fontSize: 14 },
  error: { color: '#c0392b' },
});
