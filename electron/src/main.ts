// Electron 메인 프로세스 (MIG-001).
// Node 쪽에서 실행되며 창(BrowserWindow)을 만들고 index.html(렌더러)을 연다.
// 주문 목록 조회(MIG-002)는 메인 프로세스가 하고 IPC로 렌더러에 넘긴다.
// 렌더러(file://)에서 서버(http://localhost:4000)로 fetch하면 출처가 달라 CORS에 막히기 때문이다.
// TypeScript 전환(MIG-003): src/main.ts → dist/main.js. 타입은 src/types.d.ts.
import fs from 'node:fs';
import path from 'node:path';
import { app, BrowserWindow, ipcMain } from 'electron';
import { parseOrderMessage, validateOrder } from './orderMessage';
import { saveReceipt } from './receipt';

const API_BASE_URL = 'http://localhost:4000';
const WS_URL = 'ws://localhost:4000/ws';
const REQUEST_TIMEOUT_MS = 5000;
// 영수증 저장 위치 (MIG-007): __dirname = electron/dist → electron/output. git에서 제외(.gitignore output/).
const RECEIPT_OUTPUT_DIR = path.join(__dirname, '..', 'output');

// 렌더러의 window.orderApi.getOrders() → preload의 ipcRenderer.invoke('orders:get') → 여기.
// 여기서 던진 오류는 렌더러의 invoke가 reject되는 것으로 전달된다(앱은 종료되지 않는다).
async function getOrders(): Promise<Order[]> {
  const res = await fetch(`${API_BASE_URL}/orders`, {
    signal: AbortSignal.timeout(REQUEST_TIMEOUT_MS),
  });
  if (!res.ok) throw new Error(`GET /orders 실패: HTTP ${res.status}`);
  // res.json()은 any를 돌려준다. 믿지 않고 unknown으로 받아 실시간 수신(MIG-005)과 같은 규칙으로 검증한다.
  // WPF OrderApiClient와 같은 동작: 응답 전체가 잘못되면 조회 실패, 잘못된 주문 하나는 그것만 건너뛴다.
  const data: unknown = await res.json();
  if (!Array.isArray(data)) throw new Error('GET /orders 응답이 배열이 아닙니다');

  const orders: Order[] = [];
  for (const item of data as unknown[]) {
    const reason = validateOrder(item);
    if (reason) {
      console.warn(`[orders] 주문을 건너뜀: ${reason}`);
      continue;
    }
    orders.push(item as Order);
  }
  return orders;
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

  // 영수증 생성 (MIG-007). 화면은 window.orderApi.saveReceipt(order)로 호출만 하고, 바이트 생성·저장은 여기서 한다.
  // 렌더러가 보낸 값도 믿지 않는다: 주문 모양을 다시 검증한다. id가 파일 이름에 들어가므로
  // 숫자만 허용하는 검증이 "../" 같은 경로 조작도 막는다.
  ipcMain.handle('receipt:save', (_event, order: unknown): string => {
    const reason = validateOrder(order);
    if (reason) throw new Error(`영수증을 만들 수 없는 주문: ${reason}`);
    const valid = order as Order;
    // WPF ReceiptCommand와 같은 조건: 접수·완료 주문만
    if (valid.status !== 'Accepted' && valid.status !== 'Completed') {
      throw new Error(`접수·완료 주문만 영수증을 만들 수 있습니다: #${valid.id} ${valid.status}`);
    }
    const filePath = saveReceipt(valid, RECEIPT_OUTPUT_DIR);
    console.log(`[receipt] 저장: ${filePath}`);
    return filePath;
  });

  createWindow();
  connectOrderSocket();

  // macOS: 창을 모두 닫아도 앱은 남아 있다가 Dock 아이콘을 누르면 창을 다시 만든다.
  app.on('activate', () => {
    if (BrowserWindow.getAllWindows().length === 0) createWindow();
  });
});

// 실시간 주문 수신 (MIG-005). WPF의 OrderSocketService에 해당한다.
// 메인 프로세스가 서버에 연결하고, 검증을 통과한 주문만 IPC('orders:created')로 화면에 보낸다.
// 메시지 하나가 잘못되어도 그 메시지만 건너뛰고 연결은 유지한다.
// 재연결은 MIG-005 범위 밖이다(WPF RT-002와의 차이, MIG-006 문서에 기록). 끊기면 앱을 다시 실행한다.
function connectOrderSocket(): void {
  // Electron의 Node(24)에 들어 있는 기본 WebSocket을 쓴다(별도 패키지 없음).
  const socket = new WebSocket(WS_URL);

  socket.addEventListener('open', () => console.log(`[socket] 연결됨: ${WS_URL}`));

  socket.addEventListener('message', (event: MessageEvent) => {
    try {
      const text = typeof event.data === 'string' ? event.data : String(event.data);
      const result = parseOrderMessage(text);
      if (!result.ok) {
        console.warn(`[socket] 메시지를 건너뜀: ${result.reason}`);
        return;
      }
      // 열린 창 모두에 보낸다(지금은 창 하나).
      for (const win of BrowserWindow.getAllWindows()) {
        win.webContents.send('orders:created', result.order);
      }
    } catch (err) {
      // 안전망: 예상하지 못한 오류도 이 메시지만 버리고 수신은 계속한다(WPF HandleMessage와 같은 자리).
      console.error('[socket] 메시지 처리 중 예상하지 못한 오류:', err);
    }
  });

  socket.addEventListener('error', () => console.error(`[socket] 연결 오류: ${WS_URL} (서버가 꺼져 있는지 확인)`));
  socket.addEventListener('close', (event: CloseEvent) => console.warn(`[socket] 연결 끊김 (code ${event.code}). 재연결하지 않습니다.`));
}

// Windows·Linux: 마지막 창을 닫으면 앱을 끝낸다.
app.on('window-all-closed', () => {
  if (process.platform !== 'darwin') app.quit();
});
