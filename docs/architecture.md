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
  subgraph EL["electron/ (MIG)"]
    EM["메인 프로세스<br/>main.js"] -->|창 생성, loadFile| ER["렌더러<br/>index.html"]
  end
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
- `electron/index.html`(렌더러, 브라우저): preload 없음. MIG-002·003에서 브라우저 API(`fetch`, `WebSocket`)로 목업 서버에 직접 붙는다.
- CSP 메타 태그: 자기 파일(`'self'`)과 `http://localhost:4000`, `ws://localhost:4000`만 허용.
- 서버 코드는 바꾸지 않고 WPF와 같은 목업 서버를 함께 쓴다.

> 구현하면서 실제 구조가 바뀌면 이 문서를 같이 고친다.
