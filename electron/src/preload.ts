// preload 스크립트 (MIG-002).
// 렌더러 페이지보다 먼저, 격리된 공간(contextIsolation)에서 실행된다.
// ipcRenderer 전체를 넘기지 않고, 주문 조회 함수 하나만 window.orderApi로 공개한다.
import { contextBridge, ipcRenderer } from 'electron';

// 공개하는 객체를 OrderApi 타입으로 고정한다. 렌더러의 Window.orderApi 선언과 모양이 어긋나면 컴파일 오류가 난다.
const orderApi: OrderApi = {
  // 메인 프로세스의 ipcMain.handle('orders:get')을 호출하고 주문 배열을 Promise로 돌려준다.
  // invoke는 Promise<any>라서, 메인이 돌려주는 타입(Order[])을 여기서 명시한다.
  getOrders: () => ipcRenderer.invoke('orders:get') as Promise<Order[]>,
};

contextBridge.exposeInMainWorld('orderApi', orderApi);
