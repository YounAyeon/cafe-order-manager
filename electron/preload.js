// preload 스크립트 (MIG-002).
// 렌더러 페이지보다 먼저, 격리된 공간(contextIsolation)에서 실행된다.
// ipcRenderer 전체를 넘기지 않고, 주문 조회 함수 하나만 window.orderApi로 공개한다.
const { contextBridge, ipcRenderer } = require('electron');

contextBridge.exposeInMainWorld('orderApi', {
  // 메인 프로세스의 ipcMain.handle('orders:get')을 호출하고 주문 배열을 Promise로 돌려준다.
  getOrders: () => ipcRenderer.invoke('orders:get'),
});
