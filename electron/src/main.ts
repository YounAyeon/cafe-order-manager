// Electron 메인 프로세스 (MIG-001).
// Node 쪽에서 실행되며 창(BrowserWindow)을 만들고 index.html(렌더러)을 연다.
// 주문 목록 조회(MIG-002)는 메인 프로세스가 하고 IPC로 렌더러에 넘긴다.
// 렌더러(file://)에서 서버(http://localhost:4000)로 fetch하면 출처가 달라 CORS에 막히기 때문이다.
// TypeScript 전환(MIG-003): src/main.ts → dist/main.js. 타입은 src/types.d.ts.
import fs from 'node:fs';
import path from 'node:path';
import { app, BrowserWindow, ipcMain } from 'electron';

const API_BASE_URL = 'http://localhost:4000';
const REQUEST_TIMEOUT_MS = 5000;

// 렌더러의 window.orderApi.getOrders() → preload의 ipcRenderer.invoke('orders:get') → 여기.
// 여기서 던진 오류는 렌더러의 invoke가 reject되는 것으로 전달된다(앱은 종료되지 않는다).
async function getOrders(): Promise<Order[]> {
  const res = await fetch(`${API_BASE_URL}/orders`, {
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
  });
  if (!res.ok) throw new Error(`GET /orders 실패: HTTP ${res.status}`);
  // res.json()은 any를 돌려준다. 서버가 Order[] 모양으로 준다고 믿는 지점(검증은 하지 않음).
  return (await res.json()) as Order[];
}

function createWindow(): void {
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
      // preload: 렌더러보다 먼저 실행되어 contextBridge로 필요한 함수(getOrders)만 공개한다.
      // __dirname은 컴파일된 dist/ 폴더다.
      preload: path.join(__dirname, 'preload.js'),
    },
  });

  // 화면은 mobile/의 React Native(Expo web) 앱이다 (MIG-004).
  // - 개발(`npm run dev`): 실행 인자 --renderer-url=http://localhost:8081 (Expo 개발 서버)을 loadURL로 연다.
  //   환경 변수 대신 인자를 쓰는 이유: npm 스크립트에서 환경 변수 문법이 Windows(cmd)와 macOS가 달라서.
  // - 배포용(`npm start`): `npx expo export -p web` 결과(mobile/dist)를 loadFile로 연다.
  //   app.json의 experiments.baseUrl "."로 자원 경로가 ./_expo/...(상대 경로)라 file://에서도 열린다.
  const rendererUrl = getRendererUrl();
  if (rendererUrl) {
    win.loadURL(rendererUrl);
  } else {
    // __dirname = electron/dist → 두 단계 위가 저장소 루트
    const indexPath = path.join(__dirname, '..', '..', 'mobile', 'dist', 'index.html');
    if (!fs.existsSync(indexPath)) {
      console.error(`[window] RN 화면이 없습니다: ${indexPath}\n  먼저 mobile/에서 \`npm run export:web\`을 실행하세요.`);
    }
    win.loadFile(indexPath);
  }
}

/** --renderer-url=<주소> 인자가 있으면 그 주소, 없으면 undefined */
function getRendererUrl(): string | undefined {
  const prefix = '--renderer-url=';
  const arg = process.argv.find((a) => a.startsWith(prefix));
  return arg ? arg.slice(prefix.length) : undefined;
}

app.whenReady().then(() => {
  ipcMain.handle('orders:get', async (): Promise<Order[]> => {
    try {
      return await getOrders();
    } catch (err) {
      // strict에서 catch의 err는 unknown이다. Error인지 확인한 뒤 message를 읽는다.
      const message = err instanceof Error ? err.message : String(err);
      console.error('[orders] 주문 목록을 가져오지 못함:', message);
      throw err;
    }
  });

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
