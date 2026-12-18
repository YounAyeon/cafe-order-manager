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

- 조립: `App.OnStartup`에서 `OrderSocketService`, `MessageBoxDialogService` → `MainViewModel` → `MainWindow`를 만들고 `RunAsync`를 시작한다. 종료 시 `OnExit`에서 `CancellationToken`으로 멈춘다.
- 서버 JSON은 `OrderMessageDto`로 받고 `OrderSocketService.ToOrder`에서 `Order`로 바꾼다. Model은 서버 형식을 모른다.
- 수신 루프는 `ConfigureAwait(false)`로 백그라운드 스레드에서 돈다. 이벤트를 받은 ViewModel이 Dispatcher로 넘긴다.

> 구현하면서 실제 구조가 바뀌면 이 문서를 같이 고친다.
