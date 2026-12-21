# 이관 분석: WPF → Electron + React Native(TypeScript)

WPF 주문접수 앱(`wpf-app/`)의 주문 목록 화면을 Electron + React Native(Expo web) + TypeScript(`electron/`, `mobile/`)로 옮기면서 판단한 내용을 정리한다. 기준: `docs/spec/03-feature-spec.md` v0.5, MIG-001~005 완료 시점(2026-12-21). PRT 행과 영수증 위험 행은 MIG-007 완료 후 갱신.

## 1. 기능별 이관 현황

| WPF 기능 | 이관 | 신규 앱 대응 위치 | 이관하지 않은 부분과 이유 |
|---|---|---|---|
| ORD-001 주문 목록 조회 | 일부 | `electron/src/main.ts` `getOrders()`(GET /orders) → IPC `orders:get` → `mobile/src/useOrders.ts` → `mobile/src/OrderList.tsx`(`FlatList`), 정렬·대표 메뉴·상태 한글은 `mobile/src/orderFormat.ts` | 상태 필터 탭(WPF `ICollectionView.Filter`)과 상세 패널(메뉴·수량·합계)은 옮기지 않았다. 이관 대상을 SCR-001 ③ 목록 하나로 좁혀(MIG 공통) 실시간 수신까지 먼저 끝내기 위해서다. 다음 순서라면 필터는 `useState` + `filter()`, 상세는 선택 ID 상태로 옮긴다 |
| ORD-002 주문 상태 변경 | 안 함 | 없음(상태는 표시만) | 범위 밖(AGENTS.md, MIG 공통). 상태 변경은 서버에 쓰는 기능이라 두 앱이 동시에 쓰면 충돌 규칙(어느 쪽이 이기는지)이 먼저 필요하다. 공존 기간에는 WPF에만 둔다(3절) |
| ORD-003 주문 취소 | 안 함 | 없음 | ORD-002와 같은 이유. 확인 대화상자(`IDialogService`)도 함께 남는다 |
| RT-001 WebSocket 주문 수신 | 함 | `main.ts` `connectOrderSocket()`(Node 기본 `WebSocket`) → `webContents.send('orders:created')` → `preload.ts` `onOrderCreated` → `useOrders`가 목록 맨 위에 추가 (MIG-005) | 연결 상태 표시(연결됨·재연결 중·끊김)는 옮기지 않았다. 재연결이 없어 상태가 사실상 연결됨/끊김뿐이라 화면에 둘 가치가 작다 |
| RT-002 재연결과 누락 주문 동기화 | 일부 | 앱 시작 때 GET 한 번(`useOrders`, 구독 먼저 → GET) | 자동 재연결(1·2·4·8·16·30초)과 `since=` 동기화는 옮기지 않았다(MIG-005 명세 밖). 서버가 끊기면 신규 앱은 다시 실행해야 하고, 재실행 시 전체 GET으로 목록이 맞춰진다. 옮긴다면 메인 프로세스에 백오프 루프와 마지막 주문 시각을 두고, 연결 상태를 IPC 이벤트로 화면에 보낸다(WPF `OrderSocketService`와 같은 자리) |
| RT-003 중복 주문 방지 | 함 | `useOrders.ts`의 `knownIds`(ref, ID 집합) — 소켓 주문과 GET 결과 모두 거름 | 없음 |
| RT-004 잘못된 메시지 처리 | 함 | `electron/src/orderMessage.ts` `parseOrderMessage` / `validateOrder`(WPF `OrderDto.Validate`와 같은 규칙), `main.ts` 메시지 단위 안전망 `try/catch`. `GET /orders` 응답도 `getOrders()`에서 같은 함수로 검증해 잘못된 주문만 건너뜀(WPF `OrderApiClient`와 같음, v0.6) | 없음. 연결 단위 안전망(재연결 루프 유지)은 재연결이 없어 해당 없음 |
| PRT-001 영수증 ESC/POS 데이터 생성 | 함 | `electron/src/receipt.ts` `buildReceipt` / `saveReceipt`, 명령 바이트 `electron/src/escPos.ts` → `main.ts` `ipcMain.handle('receipt:save')`(렌더러 입력 재검증, 접수·완료만) → `preload.ts` `saveReceipt` → `OrderList.tsx` [영수증] 버튼. 저장 `electron/output/receipt-<번호>.bin` (MIG-007) | 없음. 같은 주문으로 WPF와 바이트 단위로 같음을 `fc /b`로 확인(#1022·#1023 화면 버튼, #1024 메뉴 2개·합계 14,500) |
| PRT-002 한글 인코딩(CP949) | 함 | `receipt.ts` — `iconv-lite`로 CP949 인코딩(Node 기본 `TextEncoder`는 UTF-8만 지원), 오른쪽 정렬 폭은 CP949 바이트 수 | 없음. 확인하지 않은 차이: CP949에 없는 글자의 대체 문자, 소수 금액 반올림(서버 가격은 정수) |

## 2. 구조 비교

| 항목 | WPF (`wpf-app/`) | 신규 앱 (`electron/` + `mobile/`) |
|---|---|---|
| 언어·런타임 | C# / .NET Framework 4.8 | TypeScript(strict) / Electron(Chromium + Node 24), 화면은 React Native → react-native-web |
| 화면 정의 | XAML(`Views/MainWindow.xaml`) | RN 컴포넌트(`mobile/src/OrderList.tsx`), Expo가 정적 파일로 export → `loadFile` |
| UI 갱신 방식 | 데이터 바인딩: `ObservableCollection<Order>` + `INotifyPropertyChanged`(`ViewModelBase`). 컬렉션을 바꾸면 화면이 따라온다 | React 상태: `useState` + `setOrders(prev => ...)`. 새 배열을 만들면 다시 그린다(불변 갱신) |
| 화면 상태·로직 위치 | `MainViewModel`(Command, 필터, 선택) | 커스텀 훅 `useOrders`(목록·상태·중복), 순수 함수 `orderFormat.ts` |
| 실시간 수신 | `ClientWebSocket` 수신 루프(`OrderSocketService`) | 메인 프로세스의 `WebSocket` 이벤트(`message`) |
| 스레드 처리 | 수신 루프는 백그라운드 스레드(`ConfigureAwait(false)`). 컬렉션 변경은 `Dispatcher`로 UI 스레드에 넘긴다(`RunOnUiThread`) | 메인·렌더러 모두 단일 스레드 이벤트 루프라 `Dispatcher`가 필요 없다. 대신 프로세스가 둘이라 IPC로 넘긴다(`webContents.send` → `ipcRenderer.on`) |
| 외부 통신 위치 | Service 계층(`OrderSocketService`, `OrderApiClient`) | 메인 프로세스(`main.ts`). 렌더러는 preload가 공개한 `window.orderApi`만 쓴다 |
| 계층 경계 | 의존 방향 View → ViewModel → Service → Model, 인터페이스(`IOrderSocketService` 등) | 프로세스 경계 렌더러 ↔ preload(`contextBridge`) ↔ 메인. `contextIsolation: true`, `nodeIntegration: false` |
| 서버 데이터 검증 | `OrderMessageDto` → `OrderDto.Validate()` → `ToOrder()` | `JSON.parse` → `unknown` → `validateOrder` → `Order`. 결과는 `{ ok, order | reason }` |
| 공유 타입 | `Models/Order.cs` 등 | `electron/src/types.d.ts`(전역 선언) 하나를 `mobile/tsconfig.json`이 include |
| 비동기 오류 | `async`/`await`, `catch (Exception)`, 취소는 `CancellationToken` | `async`/`await`, `catch (err: unknown)`, 타임아웃은 `AbortSignal.timeout(5000)` |
| 빌드·실행 | MSBuild → `CafeOrderManager.exe` | `tsc` → `electron/dist/`, `expo export -p web` → `mobile/dist/`, `electron .` |

## 3. 전환 순서와 공존 기간

### 순서와 이유
| 순서 | 단계 | 이유 |
|---|---|---|
| 1 | 빈 창 + 보안 기본값(MIG-001) | 이후 모든 단계의 바탕. 보안 설정(`contextIsolation`, CSP)은 나중에 바꾸면 영향이 넓어 처음에 정한다 |
| 2 | 읽기 전용 목록(MIG-002) | 서버에 쓰지 않아 실패해도 데이터가 망가지지 않는다. 통신 경로(메인 → IPC → 화면)를 가장 단순한 기능으로 먼저 확인한다 |
| 3 | TypeScript 전환(MIG-003) | 코드가 적을 때 바꿔야 비용이 작다. 이후 IPC로 오가는 `Order` 모양을 컴파일 시점에 맞춘다 |
| 4 | RN 화면을 Electron 안에서 실행(MIG-004) | 목표 구조("Electron 기반 React Native")를 기능이 적은 상태에서 먼저 성립시킨다. 실패하면 MIG-002 화면으로 계속 가는 대안이 있었다 |
| 5 | 실시간 수신(MIG-005) | 여전히 읽기 전용이다. WPF와 같은 서버 메시지를 두 앱이 동시에 받아 결과를 나란히 비교할 수 있다 |
| 6 | 영수증 데이터 생성(MIG-007, 선택) | 출력도 서버에 쓰지 않는다. WPF 결과와 바이트 비교로 정답 판정이 쉽다 |
| 7 | 상태 변경·취소(이번 범위 밖) | 서버 상태를 바꾸는 기능이라 마지막. 이것을 옮기는 시점이 WPF를 내릴 수 있는 시점이다 |

원칙: 읽기 → 쓰기 순서, 기능 단위로 하나씩 교체(스트랭글러 방식). 각 단계가 끝날 때마다 WPF와 같은 서버로 결과를 비교한다.

### 공존 기간(WPF와 신규 앱 병행)의 위험과 대응
| 위험 | 대응 |
|---|---|
| 두 앱이 같은 주문의 상태를 동시에 바꿔 충돌 | 쓰기 기능(상태 변경·취소)은 WPF에만 둔다. 신규 앱은 읽기 전용. 쓰기를 옮길 때는 서버에 버전 확인(낙관적 잠금) 같은 충돌 규칙을 먼저 만든다 |
| 신규 앱의 상태 표시가 오래된 값으로 남음 | 지금 목업 서버에는 상태 변경 API가 없고(`server/index.js`의 라우트는 `GET /orders`, `POST /orders`, 테스트용 `POST /ws/disconnect`) WPF의 상태 변경도 앱 메모리에서만 반영된다(`MainViewModel.ChangeSelectedStatus` → `Order.ChangeStatus`). 신규 앱은 시작 시 GET 값만 보여 준다. 운영 전환 전에 상태 변경 이벤트(예: `order.updated`)를 서버 계약에 추가해야 한다 |
| 서버 메시지 형식 변경이 한쪽에만 반영 | 검증 규칙이 C#(`OrderDto.Validate`)과 TS(`validateOrder`) 두 곳에 있다. 같은 잘못된 메시지 목록(서버 chaos 모드의 `INVALID_CASES`)으로 두 앱을 함께 확인하고, 형식을 바꿀 때는 두 파일을 같은 PR에서 고친다 |
| 연결이 끊겼을 때 동작 차이 | WPF는 자동 재연결 + 누락 동기화, 신규 앱은 재연결 없음. 공존 기간에는 WPF가 주 화면이고, 신규 앱은 서버 재시작 뒤 다시 실행하도록 안내한다. 운영 전환 전 RT-002 이관이 필요하다 |
| 영수증이 앱마다 다르게 출력 | 레이아웃 코드가 C#(`ReceiptService`)과 TS(`receipt.ts`) 두 곳에 있다. MIG-007에서 같은 주문 3건의 바이트가 같음을 확인했다. 레이아웃을 바꿀 때는 두 파일을 같은 PR에서 고치고 `fc /b`로 다시 비교한다. 다르면 신규 앱 영수증은 쓰지 않는다 |
| 한쪽만 고친 버그 | 기능 ID를 공유하고(WPF ORD·RT·PRT ↔ MIG), 이 문서 1절의 표로 대응 위치를 찾는다 |

## 4. 이관하면서 직접 겪은 문제

| 문제 | 원인 | 해결 | 근거 |
|---|---|---|---|
| 렌더러에서 `fetch('http://localhost:4000/orders')`를 할 수 없음 | 렌더러는 `file://` 출처라 다른 출처 요청에 CORS가 적용된다. 서버에 CORS 헤더가 없고 서버는 바꾸지 않는 조건 | 조회를 메인 프로세스(Node `fetch`, CORS 없음)로 옮기고 IPC(`ipcMain.handle('orders:get')` / `invoke`)로 화면에 전달. 명세 v0.3에서 MIG-002 처리 문구를 구현에 맞춤 | 커밋 `3dcc6ee`, 명세 v0.3, `architecture.md` MIG-002 |
| 메인·preload·화면이 주고받는 주문 모양이 어긋날 위험 | JS에서는 IPC 값이 `any` | `types.d.ts` 하나에 `Order`·`OrderApi`를 정의하고 Electron과 RN이 함께 사용(RN은 tsconfig `include`). MIG-005에서 `onOrderCreated`를 타입에 먼저 추가하자 preload에서 "속성이 없다" 오류로 구현 누락이 드러났다 | 커밋 `8be1cf9`, `26694b5`, `b6d8ae9` |
| `<script>`로 읽는 렌더러에 `import`를 쓰면 "exports is not defined" | commonjs 컴파일 결과에 `exports`가 붙음 | 공유 타입을 `import`/`export` 없는 전역 `.d.ts`로 작성 | `learning-log.md` [MIG-003] |
| Expo export 결과를 `loadFile`로 열면 화면이 하얌 | export가 자원 경로를 `/_expo/...`(절대 경로)로 만든다. `file://`에서는 디스크 루트를 가리킴 | `app.json`의 `experiments.baseUrl: "."`로 상대 경로(`./_expo/...`) | 커밋 `26694b5`, `architecture.md` MIG-004 |
| react-native-web 스타일이 CSP에 막힘 | react-native-web은 실행 중에 `<style>`을 만들어 넣는다 | `style-src 'unsafe-inline'`만 허용하고 `script-src`는 `'self'` 유지(스크립트 주입이 더 위험). 트레이드오프로 기록 | `mobile/public/index.html`, `learning-log.md` [MIG-004] |
| 개발 모드에서 Expo hot reload가 동작하지 않음 | hot reload 연결(`ws://localhost:8081`)이 CSP `connect-src`에 없다 | 배포용 CSP를 넓히지 않기로 결정(사람 결정), 개발 중에는 Ctrl+R | `architecture.md` MIG-004 |
| 템플릿·도구가 프로젝트 규칙과 충돌 | Expo 템플릿이 `mobile/AGENTS.md`(Expo Router 권장), `mobile/.claude/settings.json`을 생성 | 승인된 구조와 맞지 않아 삭제 | `learning-log.md` [MIG-004] |
| `npx tsc`가 엉뚱한 패키지를 받으려 함 | `npm install` 실패(`ECONNRESET`)로 로컬 `typescript`가 없을 때 npx가 이름이 같은 다른 패키지를 찾음 | 설치 재시도, 검사 스크립트는 `npx --no-install tsc` | `troubleshooting.md` [MIG-003] |
| 실시간 수신 위치 결정 | 렌더러에서 직접 연결도 가능(WebSocket에는 CORS 없음) | 외부 통신은 메인에 둔다는 MIG-002 구조와 WPF Service 위치에 맞춰 메인 + IPC. 명세 v0.5에 반영 | 커밋 `b6d8ae9`, 명세 v0.5 |
| 재연결을 이관하지 않음 | MIG-005 명세에 없음(규칙 5) | 의도적으로 제외하고 차이를 이 문서와 코드 주석에 남김. 확인: 서버를 끄면 `[socket] 연결 끊김 ... 재연결하지 않습니다`, 다시 켜도 신규 앱에는 새 주문이 오지 않고 WPF만 다시 연결됨 | `main.ts` `connectOrderSocket` |

### WPF ↔ 신규 앱 코드 대응 (실시간 수신)
| WPF | 신규 앱 |
|---|---|
| `OrderSocketService` 수신 루프 | `main.ts` `connectOrderSocket()` |
| `OrderDto.Validate()` / `ToOrder()` | `orderMessage.ts` `validateOrder` / `parseOrderMessage` |
| `OrderReceived` 이벤트 | IPC `orders:created` + preload `onOrderCreated` |
| `Dispatcher` + `ObservableCollection.Insert(0, ...)` | `setOrders(prev => [order, ...prev])` |
| `MainViewModel.AddOrderIfNew` | `useOrders`의 `knownIds` |
| `HandleMessage`의 `catch (Exception)` | `main.ts` message 핸들러의 `try/catch` |
| 소켓 먼저 연결 → 동기화(RT-002) | 구독 먼저 → GET(`useOrders`) |
