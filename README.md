# Cafe Order Manager

매장용 주문접수 데스크톱 앱입니다. C# WPF로 실시간 주문 수신, 주문 상태 관리, ESC/POS 영수증 데이터 생성을 구현한 뒤, 주문 목록·실시간 수신·영수증 데이터 생성을 **Electron + React Native(Expo web) + TypeScript**로 이관했습니다.

> 개인 학습 프로젝트입니다(2026-12-18 ~ 12-21). 실제 프린터 출력은 하지 않고, 프린터로 보낼 ESC/POS 바이트를 파일로 만드는 데까지 구현했습니다. AI 개발 도구(Claude Code)를 활용했고 방식은 [개발 방식과 AI 활용](#개발-방식과-ai-활용)에 적었습니다.

![WPF 앱(왼쪽)과 Electron 안의 RN 화면(오른쪽)이 같은 서버의 주문을 실시간으로 받는 모습](docs/images/wpf-electron-side-by-side.png)

왼쪽은 WPF 앱, 오른쪽은 이관한 앱(Electron 창 안의 React Native 화면)입니다. 같은 목업 서버에서 주문을 실시간으로 받습니다.

## 기술 스택
| 구분 | 사용 기술 |
|---|---|
| 기존 앱 | C#, WPF, .NET Framework 4.8, MVVM(`ViewModelBase`·`RelayCommand` 직접 구현), `ClientWebSocket`, Newtonsoft.Json |
| 이관 앱 | TypeScript(strict), Electron(메인·preload·IPC), React Native + Expo(web), react-native-web, iconv-lite(CP949) |
| 서버 | Node.js, Express(REST), ws(WebSocket) — 목업, 테스트용 장애 주입(중복·깨진 JSON·필드 누락·강제 끊김) |

## 구조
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
  REST -->|누락 주문 동기화<br/>OrderApiClient| S1
  S2 -->|ESC/POS 바이트| F["output/receipt-*.bin"]
  subgraph EL["electron/ + mobile/ (이관, TypeScript)"]
    EM["메인 프로세스<br/>electron/src/main.ts"] -->|IPC orders:get · orders:created<br/>preload.ts| ER["렌더러: RN 화면<br/>mobile/ (Expo web)"]
    ER -->|IPC receipt:save| EM
  end
  REST -->|GET /orders| EM
  WS -->|실시간 주문| EM
  EM -->|ESC/POS 바이트| F2["electron/output/receipt-*.bin"]
```
- WPF: View → ViewModel → Service → Model 한 방향 의존. 소켓 수신은 백그라운드 스레드에서 하고, 화면 컬렉션 변경은 `Dispatcher`로 UI 스레드에 넘깁니다.
- 이관 앱: 외부 통신(REST, WebSocket)과 파일 생성은 Electron 메인 프로세스가 맡고, RN 화면은 preload가 공개한 `window.orderApi`(IPC)만 씁니다(`contextIsolation: true`, `nodeIntegration: false`).
- 자세한 흐름: [docs/architecture.md](docs/architecture.md)

## 기능
기능은 [기능명세](docs/spec/03-feature-spec.md)의 ID 단위로 만들었고, 명세의 완료 기준 45개를 모두 다시 확인했습니다([테스트 결과](docs/test-report.md)).

| 기능 ID | 기능 | 핵심 구현 |
|---|---|---|
| ORD-001~003 | 주문 목록·필터·상세, 상태 변경(대기→접수→완료), 취소 | `ObservableCollection` + `ICollectionView` 필터, `RelayCommand.CanExecute`로 버튼 제어, 확인 대화상자는 `IDialogService` 경유 |
| RT-001 | WebSocket 실시간 수신 | 수신 루프는 백그라운드, 목록 변경은 `Dispatcher` |
| RT-002 | 재연결과 누락 주문 동기화 | 1·2·4·8·16·30초 백오프, 재연결 후 `GET /orders?since=<마지막 주문 시각>` |
| RT-003 | 중복 주문 방지 | 주문 ID 기준, 실시간 수신과 동기화가 겹쳐도 한 번만 |
| RT-004 | 잘못된 메시지 처리 | 깨진 JSON·필수 필드 누락은 로그만 남기고 건너뜀, 수신 루프 유지 |
| PRT-001~002 | ESC/POS 영수증 데이터, CP949 | 초기화·굵게·정렬·자르기 명령 + CP949 한글, 오른쪽 정렬 폭은 CP949 바이트 수 |
| MIG-001~004 | Electron 앱, 주문 목록 표시, TypeScript 전환, RN 화면을 Electron 안에서 실행 | Expo web export 결과를 `loadFile`, 공유 타입 파일 하나를 Electron과 RN이 함께 사용 |
| MIG-005 | 이관 앱 실시간 수신 | 메인 프로세스 WebSocket → 검증 → IPC 이벤트 → `useOrders` 훅(중복 방지) |
| MIG-006 | 이관 분석 문서 | [docs/migration-analysis.md](docs/migration-analysis.md) |
| MIG-007 | 영수증 데이터 생성 이관 | TS + iconv-lite로 WPF와 **바이트 단위로 같은** 파일 생성 |

| WPF 앱 | 이관한 앱 |
|---|---|
| ![WPF 메인 화면](docs/images/wpf-main.png) | ![Electron 안의 RN 화면](docs/images/electron-rn-main.png) |

## 이관 요약
WPF 앱의 무엇을, 어떤 순서로, 왜 옮겼는지는 [이관 분석 문서](docs/migration-analysis.md)에 기능 ID별로 정리했습니다.
- **옮긴 것**: 주문 목록 표시(최신순, 대표 메뉴, 한글 상태), 실시간 수신(중복 방지·잘못된 메시지 처리 포함), 영수증 데이터 생성(CP949 포함)
- **남긴 것**: 상태 필터 탭과 주문 상세 패널(이관 대상을 목록 화면 하나로 좁힘), 상태 변경·취소(서버에 쓰는 기능이라 두 앱이 함께 쓰려면 충돌 규칙이 먼저 필요), 자동 재연결과 연결 상태 표시(이관 앱은 재실행 시 전체 목록으로 다시 맞춤)
- **순서**: 서버 데이터를 바꾸지 않는 기능만 옮겼고, 쓰기 기능(상태 변경·취소)은 WPF에 남겼습니다. 옮긴다면 마지막 단계로 둡니다. 단계마다 같은 서버로 두 앱의 결과를 나란히 비교했습니다.
- **가장 큰 구조 차이**: WPF는 백그라운드 수신 스레드에서 `Dispatcher`로 UI 스레드에 넘기고, Electron은 프로세스마다 단일 스레드 이벤트 루프라 `Dispatcher` 대신 IPC로 메인 프로세스에서 화면으로 넘깁니다.

## 문제 해결 사례

### 1. 화면에서 서버로 직접 요청하면 CORS에 막힘 → 메인 프로세스 조회 + IPC (MIG-002)
- 문제: Electron 렌더러는 `file://` 출처라 `http://localhost:4000`으로 `fetch`하면 CORS에 막힙니다. 서버에 CORS 헤더가 없고, 기존 앱과 같은 서버를 쓰기 위해 서버는 바꾸지 않는다는 조건이었습니다.
- 해결: 조회를 메인 프로세스(Node `fetch`, CORS 없음)로 옮기고 `ipcMain.handle` / `ipcRenderer.invoke`로 화면에 넘겼습니다. preload는 `contextBridge`로 필요한 함수만 공개합니다. 이후 실시간 수신(MIG-005)과 영수증 생성(MIG-007)도 같은 구조로 메인 프로세스에 두었는데, 이는 WPF에서 통신·영수증을 Service 계층에 둔 것과 같은 자리입니다.
- 근거: [docs/architecture.md](docs/architecture.md) "Electron 주문 목록 (MIG-002)", [이관 분석 4절](docs/migration-analysis.md)

### 2. UTF-8로 만든 영수증의 한글이 깨짐 → CP949와 바이트 폭 계산 (PRT-002)
- 문제: 국내 영수증 프린터는 CP949로 해석합니다. UTF-8로 만든 영수증을 CP949로 읽으면 `주문`이 `二쇰Ц`처럼 깨지고, 오른쪽 정렬도 한글 줄에서 밀렸습니다.
- 원인: `주문`은 UTF-8로 6바이트(`EC A3 BC EB AC B8`), CP949로 4바이트(`C1 D6 B9 AE`)입니다. 프린터에서 한글은 두 칸인데 정렬을 글자 수로 계산했습니다.
- 해결: 인코딩을 CP949로 바꾸고, 정렬 폭을 인코딩한 바이트 수(`GetByteCount`)로 계산했습니다.
- 근거: [docs/troubleshooting.md](docs/troubleshooting.md) [PRT-002]

### 3. 두 앱의 영수증을 바이트 단위로 같게 만들기 (MIG-007)
- 문제: 영수증 생성을 TypeScript로 옮기면서 "같은 주문이면 WPF와 바이트가 같아야 한다"를 완료 기준으로 잡았습니다. Node 기본 `TextEncoder`는 UTF-8만 지원합니다.
- 해결: `iconv-lite`로 CP949 인코딩을 하고, 바이트를 바꾸는 작은 형식 차이를 하나씩 맞췄습니다. 대상은 로컬 시각(`yyyy-MM-dd HH:mm`), 천 단위 쉼표, 주문번호(WPF는 정수로 변환해 출력), 정렬 폭(CP949 바이트 수)입니다. 화면이 보낸 주문도 메인 프로세스에서 다시 검증해, 파일 이름에 들어가는 ID로 경로를 조작할 수 없게 했습니다.
- 결과: 같은 주문으로 두 앱이 만든 파일을 `fc /b`로 비교해 차이가 없음을 확인했습니다(메뉴 1개·2개, 합계 14,500 포함).
- 근거: [docs/migration-analysis.md](docs/migration-analysis.md) 1절 PRT 행, [docs/test-report.md](docs/test-report.md) MIG-007

## 실행 방법
필요: Windows(WPF), Visual Studio(.NET Framework 4.8), Node.js 20 이상

명령은 한 줄씩 실행합니다(Windows PowerShell 5.1은 `&&`를 지원하지 않음). 저장소 루트에서 시작합니다.

1. 목업 서버 (포트 4000). 장애 주입 모드는 `npm start` 대신 `npm run start:chaos`
```
cd server
npm install
npm start
```
2. WPF 앱: Visual Studio에서 `wpf-app/wpf-app.sln`을 열고 F5
3. 이관 앱: 새 터미널에서 RN 화면을 export한 뒤 Electron 실행
```
cd mobile
npm install
npm run export:web
cd ../electron
npm install
npm start
```
- 서버를 먼저 켭니다. 이관 앱은 자동 재연결이 없습니다.
- 영수증: WPF는 [영수증 생성], 이관 앱은 접수·완료 주문의 [영수증] 버튼. 파일은 각각 `wpf-app/CafeOrderManager/bin/Debug/output/`, `electron/output/`에 생깁니다. 같은 주문의 두 파일은 `fc.exe /b <파일1> <파일2>`로 비교할 수 있습니다.

## 개발 방식과 AI 활용
Claude Code를 사용했고, AI가 만든 코드를 그대로 받지 않도록 작업 규칙을 먼저 정했습니다.
- **규칙 문서**: [AGENTS.md](AGENTS.md)에 범위, 기술 스택 고정, 핵심 규칙을 두었습니다. 규칙은 비밀값 금지, 의존 방향, UI 스레드는 `Dispatcher` 경유, 검증이 실패해도 완료 기준을 느슨하게 고치지 않기, 명세에 ID가 없는 기능은 만들지 않기입니다.
- **기능 단위 흐름**: 기능 ID 하나마다 `/start`(현재 상태와 기획 보고 후 멈춤) → 사람이 승인 → `/impl`(구현·빌드) → 별도 검증 에이전트([verifier](.claude/agents/verifier.md))가 명세의 완료 기준으로 합격/실패 판정 → 사람이 직접 실행해 확인 → `/end`(빌드 확인, 문서 갱신, 인계 메모) 순서로 진행했습니다([.claude/skills](.claude/skills)).
- **사람이 한 일**: 기능명세와 범위 결정, 기획 승인과 선택지 결정, 직접 실행 확인, 커밋 검토·푸시·PR 머지(AI의 `git push`는 설정으로 막음).
- **AI가 한 일**: 구현 초안, 빌드·검증, 문서 초안. 코드를 만들 때마다 "왜 필요한가 / 다른 방법은 / 오류가 나면 어디를 보나"를 설명하게 해 [학습 기록](docs/learning-log.md)으로 남겼습니다.
- 커밋에는 AI 표기 트레일러를 붙이지 않고, 이 절로 밝힙니다.

## 한계
- 서버는 목업입니다(메모리 저장, DB·인증 없음, 상태 변경 API 없음).
- 실제 프린터 출력은 하지 않습니다(ESC/POS 바이트 파일 생성까지).
- 이관 앱에는 상태 필터·주문 상세, 상태 변경·취소, 자동 재연결, 연결 상태 표시가 없습니다(이유는 [이관 분석](docs/migration-analysis.md)).
- 설치 파일 배포는 하지 않았습니다.

## 문서
| 문서 | 내용 |
|---|---|
| [docs/spec/](docs/spec/) | 요구사항, 화면설계, 기능명세(완료 기준) |
| [docs/architecture.md](docs/architecture.md) | 구조와 흐름 |
| [docs/migration-analysis.md](docs/migration-analysis.md) | WPF → Electron + RN 이관 분석 |
| [docs/test-report.md](docs/test-report.md) | 전체 기능 테스트 결과 |
| [docs/troubleshooting.md](docs/troubleshooting.md) | 문제 해결 기록 |
| [docs/learning-log.md](docs/learning-log.md) | 기능별 학습 기록 |
