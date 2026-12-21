// preload 스크립트 (MIG-002).
// 렌더러 페이지보다 먼저, 격리된 공간(contextIsolation)에서 실행된다.
// ipcRenderer 전체를 넘기지 않고, 주문 조회·새 주문 구독 함수만 window.orderApi로 공개한다.
import { contextBridge, ipcRenderer, type IpcRendererEvent } from 'electron';

// 공개하는 객체를 OrderApi 타입으로 고정한다. 렌더러의 Window.orderApi 선언과 모양이 어긋나면 컴파일 오류가 난다.
const orderApi: OrderApi = {
  // 메인 프로세스의 ipcMain.handle('orders:get')을 호출하고 주문 배열을 Promise로 돌려준다.
  // invoke는 Promise<any>라서, 메인이 돌려주는 타입(Order[])을 여기서 명시한다.
  getOrders: () => ipcRenderer.invoke('orders:get') as Promise<Order[]>,

  // MIG-005: 메인 프로세스가 webContents.send('orders:created', order)로 보낸 새 주문을 받는다.
  // event 객체(내부에 sender 등 Electron 객체가 있음)는 화면에 넘기지 않고 order만 넘긴다.
  onOrderCreated: (callback) => {
    const listener = (_event: IpcRendererEvent, order: Order) => callback(order);
    ipcRenderer.on('orders:created', listener);
    // 구독 해제 함수. 화면이 사라질 때(useEffect 정리) 불러야 리스너가 쌓이지 않는다.
    return () => {
      ipcRenderer.removeListener('orders:created', listener);
    };
  },

  // MIG-007: 메인 프로세스의 ipcMain.handle('receipt:save')를 호출한다. 저장된 파일 경로를 돌려준다.
  saveReceipt: (order) => ipcRenderer.invoke('receipt:save', order) as Promise<string>,
};

contextBridge.exposeInMainWorld('orderApi', orderApi);
