# 아키텍처

## 전체 구조
```mermaid
flowchart LR
  subgraph Server["server/ (Node 목업)"]
    REST["REST API<br/>GET /orders(?since=)<br/>POST /orders"]
    WS["WebSocket /ws<br/>order.created"]
    REST -->|POST·자동 생성 시 전송| WS
  end
  subgraph WPF["wpf-app/ (C# WPF)"]
    V["View<br/>MainWindow.xaml"] -->|바인딩| VM["ViewModel<br/>MainViewModel"]
    VM --> S1["OrderSocketService"]
    VM --> S2["ReceiptService"]
    S1 --> M["Model<br/>Order, OrderItem"]
    S2 --> M
  end
  WS -->|실시간 주문| S1
  REST -->|누락 주문 동기화| S1
  S2 -->|ESC/POS 바이트| F["output/receipt-*.bin"]
  subgraph EL["electron/ + mobile/ (MIG, TypeScript)"]
    EM["메인 프로세스<br/>electron/src/main.ts"] -->|IPC orders:get · orders:created<br/>preload.ts| ER["렌더러: RN 화면<br/>mobile/ (Expo web)"]
    ER -->|IPC receipt:save| EM
  end
  REST -->|GET /orders| EM
  WS -->|실시간 주문| EM
  EM -->|ESC/POS 바이트| F2["electron/output/receipt-*.bin"]
```

## 레이어 역할
| 레이어 | 폴더 | 역할 | 참조해도 되는 것 |
|---|---|---|---|
| View | `Views/` | XAML 화면, 바인딩만 | ViewModel |
| ViewModel | `ViewModels/` | 화면 상태, Command | Service, Model |
| Service | `Services/` | 소켓 통신, 영수증 생성, 대화상자 | Model |
| Model | `Models/` | 데이터 구조 | 없음 |

## 주문 수신 흐름 (RT-001)
```mermaid
sequenceDiagram
  participant S as Node 서버
  participant Sock as OrderSocketService
  participant VM as MainViewModel
  participant UI as UI 스레드
  S->>Sock: order.created (JSON)
  Sock->>Sock: 파싱 / 검증 (RT-004)
  Sock->>VM: OrderReceived 이벤트
  VM->>VM: 중복 확인 (RT-003)
  VM->>UI: Dispatcher.Invoke → Orders.Insert(0, order)
```

- 조립: `App.OnStartup`에서 `OrderSocketService`(+ `OrderApiClient`), `MessageBoxDialogService` → `MainViewModel` → `MainWindow`를 만들고 `RunAsync`를 시작한다. 종료 시 `OnExit`에서 `CancellationToken`으로 멈춘다.
- 서버 JSON은 `OrderMessageDto`로 받고 `OrderSocketService.ToOrder`에서 `Order`로 바꾼다. Model은 서버 형식을 모른다.
- 수신 루프는 `ConfigureAwait(false)`로 백그라운드 스레드에서 돈다. 이벤트를 받은 ViewModel이 Dispatcher로 넘긴다.

## 재연결과 동기화 흐름 (RT-002)
```mermaid
stateDiagram-v2
  [*] --> Reconnecting: 앱 시작
  Reconnecting --> Connected: 소켓 연결 + GET /orders(?since=) 성공
  Reconnecting --> Disconnected: 연결·동기화 실패
  Connected --> Disconnected: 끊김
  Disconnected --> Reconnecting: 1, 2, 4, 8, 16, 30초 대기 후
```
- 첫 연결은 `GET /orders`(전체)로 처음 목록을 채우고, 재연결은 `since=<마지막 주문 시각>`으로 놓친 주문만 받는다. 동기화 주문도 `OrderReceived` 이벤트로 넘어가 같은 Dispatcher 경로를 탄다.
- 마지막 주문 시각은 `OrderSocketService`가 기억한다(WebSocket 수신과 동기화 모두 `Publish`를 거친다).
- 소켓을 먼저 연결하고 동기화한다. 동기화 중 생긴 주문은 소켓으로 들어오므로 빠지지 않는다(겹칠 수 있음 → RT-003).

## 잘못된 메시지 처리 (RT-004)
- 메시지 하나: 파싱(`JsonException`) → type 확인 → order 확인 → `OrderDto.Validate()`(필수 필드) → `ToOrder()` → `Publish`. 어느 단계든 실패하면 로그만 남기고 그 메시지만 건너뛴다.
- 안전망 두 겹: `HandleMessage`의 `catch (Exception)`(메시지 단위, 수신 루프 유지), `ConnectAndReceiveAsync`의 `catch (Exception) when (!(ex is OperationCanceledException))`(연결 단위, 재연결 루프 유지). 앱 종료 취소는 삼키지 않는다.
- 동기화 응답(`OrderApiClient`)은 Validate를 통과하지 못한 주문만 건너뛴다. 응답 JSON 자체가 깨지면 동기화 실패로 보고 재연결한다.

## 영수증 생성 (PRT-001)
- [영수증 생성] → `MainViewModel.ReceiptCommand`(접수·완료에서만 활성) → `IReceiptService.Save(order)` → `IDialogService.Inform(경로)`.
- `ReceiptService.Build`: 초기화 `1B 40` → 가운데·굵게 가게명 → 주문번호·시각 → 왼쪽 정렬 메뉴 줄 → 굵게 합계 → 여백 `0A`×3 → 자르기 `1D 56 00`. 명령 바이트는 `EscPos`에 모아 둔다.
- 텍스트 인코딩은 생성자로 받는다(`App.OnStartup`에서 지정). 저장 위치는 실행 파일 옆 `output/receipt-<주문번호>.bin`.

## 한글 인코딩 (PRT-002)
- `App.OnStartup`이 `Encoding.GetEncoding(949)`(CP949)를 `ReceiptService`에 넘긴다. 한글 2바이트, 영문·숫자 1바이트(ASCII와 같음).
- 메뉴·합계 줄의 오른쪽 정렬(`TwoColumns`)은 `_encoding.GetByteCount`로 폭을 계산한다. CP949 바이트 수 = 프린터 칸 수(한 줄 32칸).
- 한계: 한 줄을 넘는 긴 메뉴 이름은 공백 1칸만 두고 32칸을 넘긴다(줄바꿈 처리 없음). CP949에 없는 글자(이모지 등)는 `?`로 바뀐다.

## Electron 이관 (MIG-001)
- `electron/main.js`(메인 프로세스, Node): `BrowserWindow` 하나를 만들고 `index.html`을 연다. `contextIsolation: true`, `nodeIntegration: false`(렌더러에서 Node 기능 사용 불가).
- `electron/index.html`(렌더러, 브라우저): 화면만 담당. Node 기능 없음.
- CSP 메타 태그: 자기 파일(`'self'`)과 `http://localhost:4000`, `ws://localhost:4000`만 허용.
- 서버 코드는 바꾸지 않고 WPF와 같은 목업 서버를 함께 쓴다.

## Electron 주문 목록 (MIG-002)
- 흐름: `renderer.js` `window.orderApi.getOrders()` → `preload.js` `ipcRenderer.invoke('orders:get')` → `main.js` `ipcMain.handle` → Node `fetch(GET /orders, 5초 타임아웃)` → 주문 배열을 돌려줌.
- 조회를 메인 프로세스에서 하는 이유: 렌더러는 `file://` 출처라 `http://localhost:4000`으로 직접 `fetch`하면 CORS에 막힌다(서버에 CORS 헤더 없음, 서버는 바꾸지 않음). Node `fetch`에는 CORS가 없다.
- preload는 `contextBridge`로 `getOrders` 하나만 공개한다(`ipcRenderer` 전체를 넘기지 않음).
- 응답 검증(v0.6): `getOrders()`가 응답을 `unknown`으로 받아 배열인지 확인하고(아니면 조회 실패), 주문마다 `validateOrder`(MIG-005)로 검증해 잘못된 것만 건너뛴다(`[orders] 주문을 건너뜀:` 로그). WPF `OrderApiClient`와 같은 규칙.
- 렌더러: `createdAt` 내림차순 정렬, 대표 메뉴 "X 외 N", 상태 한글(WPF와 같은 규칙). 서버 문자열은 `textContent`로만 넣는다. 0건이면 "들어온 주문이 없습니다", 조회 실패면 빨간 오류 문구(앱은 계속 실행).
- 화면은 앱 시작 때 한 번만 조회한다. 새 주문 반영은 MIG-005(아래 "실시간 수신" 참고).

## Electron TypeScript (MIG-003)
- 소스는 `electron/src/*.ts`, `tsc`(strict)가 `electron/dist/*.js`로 컴파일한다. `npm start` = `tsc && electron .`, `package.json`의 `main`은 `dist/main.js`. `dist/`는 git 제외.
- 공유 타입은 `src/types.d.ts`(전역 선언): `Order`, `OrderItem`, `OrderStatus`, `OrderApi`, `Window.orderApi`. 메인·preload는 `import`를 쓰는 모듈, 렌더러는 `<script>`로 읽는 스크립트라 `import` 없이 전역 타입을 쓴다.
- 경로: 메인이 `dist/`에서 실행되므로 preload는 `dist/preload.js`.

## RN 화면을 Electron 안에서 실행 (MIG-004)
- 화면은 `mobile/`(Expo SDK 58, TypeScript)의 React Native 앱이고, react-native-web이 DOM으로 그린다. MIG-002·003의 `electron/index.html`·`renderer.ts`는 이것으로 대체되어 지웠다.
- 실행 순서: `mobile/`에서 `npm run export:web`(→ `mobile/dist/`) → `electron/`에서 `npm start`(→ `loadFile(mobile/dist/index.html)`). 개발 중에는 `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(→ `loadURL(http://localhost:8081)`, 실행 인자 `--renderer-url=`).
- `file://` 경로: `app.json`의 `experiments.baseUrl: "."`로 export 결과의 자원 경로가 `./_expo/...`(상대 경로)가 된다.
- CSP: `mobile/public/index.html`(Expo HTML 템플릿)의 메타 태그. `script-src 'self'`, `style-src 'self' 'unsafe-inline'`(react-native-web의 런타임 `<style>` 주입과 리셋 스타일), `connect-src ws://localhost:4000`(MIG-005). 개발 모드의 Expo hot reload(`ws://localhost:8081`)는 막혀 있어 Ctrl+R로 새로고침한다(사람 결정: 배포용 CSP를 넓히지 않음).
- 데이터: `window.orderApi.getOrders()`(IPC). 공유 타입은 `mobile/tsconfig.json`이 `../electron/src/types.d.ts`를 include해서 Electron과 같은 원본을 쓴다.
- 화면 코드: `src/orderFormat.ts`(정렬·대표 메뉴·한글 상태, 순수 함수), `src/OrderList.tsx`(상태 `loading | loaded | error` 유니온, `FlatList`).

## 실시간 수신 (MIG-005)
- 흐름: 서버 `ws://localhost:4000/ws` → `main.ts` `connectOrderSocket()`(Node 기본 `WebSocket`) → `orderMessage.ts` `parseOrderMessage`(JSON 파싱 + 필드 검증, WPF `OrderDto.Validate`와 같은 규칙) → 통과한 주문만 `webContents.send('orders:created')` → `preload.ts` `onOrderCreated(callback)`(해제 함수 반환) → `mobile/src/useOrders.ts`.
- 연결 위치를 메인 프로세스로 둔 이유: 외부 통신은 메인이 맡는다는 MIG-002 구조와 일관되고, WPF에서 `OrderSocketService`가 Service 계층에 있는 것과 같은 자리다.
- `useOrders`: 구독을 먼저 걸고 GET으로 목록을 받는다(그 사이 주문을 놓치지 않음, RT-002와 같은 이유). `knownIds`(ref, ID 집합)로 중복을 거르고(RT-003), 새 주문은 맨 위에 넣는다. 언마운트 때 구독 해제.
- 잘못된 메시지는 메인 터미널에 `[socket] 메시지를 건너뜀: (사유)`, 중복은 렌더러 콘솔에 `[order] 중복 주문 #N 무시`.
- 재연결은 없다(명세 밖). 서버가 끊기면 앱을 다시 실행해야 한다. WPF(RT-002)와 다른 점.
- WPF와 신규 앱의 기능별 대응, 구조 비교, 이관 판단은 `docs/migration-analysis.md`(MIG-006).

## 영수증 데이터 생성 이관 (MIG-007)
- 흐름: RN [영수증] 버튼(접수·완료 행만) → `window.orderApi.saveReceipt(order)` → preload `invoke('receipt:save')` → `main.ts` `ipcMain.handle` → `validateOrder`로 재검증 + 상태 확인 → `receipt.ts` `saveReceipt` → `electron/output/receipt-<번호>.bin`(git 제외) → 경로를 화면에 돌려줌.
- `receipt.ts`는 WPF `ReceiptService.Build`와 같은 순서(초기화 → 가운데·굵게 가게명 → 주문번호·시각 → 왼쪽 정렬 메뉴 → 굵게 합계 → `0A`×3 → 자르기). 명령 바이트는 `escPos.ts`(WPF `EscPos.cs`).
- CP949: `iconv-lite`. `TwoColumns` 폭은 인코딩 바이트 수. 가게명·한 줄 32칸·시각 형식·천 단위 쉼표·주문번호(int 변환)를 WPF와 맞춰 바이트가 같다.
- 렌더러 입력도 믿지 않는다: id가 파일 이름에 들어가므로 숫자만 허용하는 검증이 경로 조작을 막는다.
> 구현하면서 실제 구조가 바뀌면 이 문서를 같이 고친다.
