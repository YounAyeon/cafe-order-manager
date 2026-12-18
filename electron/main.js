// Electron 메인 프로세스 (MIG-001).
// Node 쪽에서 실행되며 창(BrowserWindow)을 만들고 index.html(렌더러)을 연다.
// 주문 목록(MIG-002)과 실시간 수신(MIG-003)은 렌더러가 fetch/WebSocket으로 직접 처리한다.
const path = require('node:path');
const { app, BrowserWindow } = require('electron');

function createWindow() {
  const win = new BrowserWindow({
    width: 900,
    height: 640,
    title: 'Cafe Order Manager',
    webPreferences: {
      // 보안 기본값. 둘 다 Electron 기본값이지만 완료 기준이므로 명시한다.
      // contextIsolation: 렌더러의 페이지 스크립트와 Electron 내부 코드를 분리한다.
      contextIsolation: true,
      // nodeIntegration: 렌더러에서 require, fs 같은 Node 기능을 쓰지 못하게 한다.
      nodeIntegration: false,
    },
  });

  win.loadFile(path.join(__dirname, 'index.html'));
}

app.whenReady().then(() => {
  createWindow();

  // macOS: 창을 모두 닫아도 앱은 남아 있다가 Dock 아이콘을 누르면 창을 다시 만든다.
  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createWindow();
  });
});

// Windows·Linux: 마지막 창을 닫으면 앱을 끝낸다.
app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});
