# AGENTS.md — Cafe Order Manager

## 프로젝트
매장용 주문접수 데스크톱 앱(WPF)을 만드는 개인 학습 프로젝트.
목표: WPF + MVVM 구조, WebSocket 실시간 주문 수신, ESC/POS 영수증 데이터 생성까지 구현하고 설명할 수 있게 되는 것.

- 마감: 2026-12-23 (12-24 지원서 제출)
- 기준 문서: `docs/spec/` (요구사항 → 화면설계 → 기능명세)
- 진행 상황: `milestones/ORDER.md`, 직전 작업 인계: `handoff/HANDOFF.md`

### 범위
| 포함 | 제외 (이번엔 하지 않음) |
|---|---|
| WPF(.NET Framework 4.8) 주문 화면, MVVM 직접 구현 | 이관 앱의 상태 변경·취소 (WPF에만 구현). 영수증은 MIG-007에서만 데이터 생성 |
| Electron + React Native(web) + TypeScript 주문 목록 화면 이관 (RN 화면은 Electron 창 안에서 실행, MIG-001~007, WPF 핵심 기능 완료 후) | |
| Node 목업 서버(REST + WebSocket) | 실제 프린터 출력 (바이트를 파일로 저장까지만) |
| 재연결·중복 방지·잘못된 JSON 처리 | DB, 로그인, 메뉴 관리 |
| ESC/POS 바이트 생성 + CP949 인코딩 | 설치 파일 배포 |

### 기술 스택 (고정, 바꾸려면 사람에게 먼저 묻는다)
- 클라이언트: C#, WPF, .NET Framework 4.8, `System.Net.WebSockets.ClientWebSocket`, Newtonsoft.Json
- MVVM: 라이브러리 없이 `ViewModelBase`, `RelayCommand` 직접 구현
- 서버: Node.js LTS, Express, ws
- 이관(MIG): Electron + TypeScript (`electron/`), React Native(web) + Expo + TypeScript (`mobile/`). RN 화면은 Electron 창 안에서 실행한다 (2026-12-21 사람 승인)

## 핵심 규칙 5개 (항상 지킨다)
1. **비밀값 금지**: `.env`, 토큰, 개인정보를 코드·커밋·문서에 넣지 않는다.
2. **의존 방향**: View → ViewModel → Service → Model. ViewModel은 `System.Windows.Controls`를 참조하지 않는다. Model은 다른 레이어를 참조하지 않는다.
3. **UI 스레드**: 소켓 수신 등 백그라운드 스레드에서 화면에 바인딩된 컬렉션을 바꿀 때는 반드시 `Application.Current.Dispatcher`를 거친다.
4. **기준 완화 금지**: 검증이 실패했을 때 기능명세의 완료 기준이나 검증 항목을 지우거나 느슨하게 고치지 않는다. 코드를 고친다.
5. **ID 없는 기능 금지**: `docs/spec/03-feature-spec.md`에 기능 ID가 없는 기능은 구현하지 않는다. 필요하면 명세에 추가할지 사람에게 먼저 묻는다.

## 작업 한 건의 흐름
1. `/start` — 현재 상태 확인, 다음 기능 ID 선정, 기획 보고 후 **멈춘다** (승인 전 코드 작성 금지)
2. 사람이 승인 → `/impl` — 구현, 빌드 확인
3. 검증 — `verifier` 서브에이전트가 기능명세의 완료 기준으로 합격/실패 판정. 실패하면 고쳐서 최대 3회, 그래도 실패하면 사람에게 넘긴다.
4. 사람 확인 — 직접 실행해 동작 확인
5. `/end` — 빌드 확인, 문서 갱신, 핸드오프 작성, 커밋 메시지 제안 (커밋·푸시는 사람이 한다)

## 학습 규칙 (이 프로젝트에서 가장 중요)
사람은 C#/WPF를 배우는 중이다. 코드를 만들 때마다 아래 세 가지를 짧게 설명하고, 같은 내용을 `docs/learning-log.md`에 추가한다.
- 이 코드가 왜 필요한가?
- 다른 방식으로 구현할 수 있는가?
- 오류가 나면 어디를 봐야 하는가?

한 번에 하나의 기능 ID만 다룬다. 큰 파일을 통째로 다시 쓰지 말고 바뀐 부분만 수정한다.

## 상황별로 열 문서
필요한 파일만 연다.
| 상황 | 문서 |
|---|---|
| C#/XAML 코드 작성 | `docs/convention/csharp-wpf.md` |
| 목업 서버 작업 | `docs/convention/server.md` |
| 커밋·브랜치·PR | `docs/convention/git.md` |
| 문서 갱신 | `docs/convention/docs.md` |
| 구조 확인 | `docs/architecture.md` |
| 문제를 해결했을 때 | `docs/troubleshooting.md`에 기록 |
