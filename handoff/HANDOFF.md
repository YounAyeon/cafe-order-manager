# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: MIG-004 RN(Expo web) + TS 화면을 Electron 안에서 실행, 브랜치 `feature/MIG-004`
- 상태: 완료. 10:19 시작 → 10:27 구현 완료(4시간 제한 중 약 10분). verifier 1회차 합격, 사람이 export·서버 켬/끔·typecheck·git status 확인, end-check.sh 성공(WPF 빌드 + electron·mobile 타입 검사).
- 다음 작업: MIG-005 실시간 주문 수신(RN 화면에 구현). 시작 전에 MIG-004를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. macOS에서 처음 받으면 `server/`, `electron/`, `mobile/` 각각 `npm install`. WPF와 함께 확인하는 기준(MIG-005 "WPF와 신규 앱 두 화면", MIG-007 "WPF와 바이트 일치")과 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준, MIG-004가 일찍 끝나 여유 생김)
- 12-21: MIG-005 실시간 수신 → MIG-006 이관 분석 문서
- 12-22: MIG-007 영수증 이관(선택이지만 여유 있음) → 전체 기능 테스트
- 12-23 오후: README(구조도, 기능 표, 문제 해결 사례, 실행 화면, AI 활용), 이력서. 비워 둔다.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다.

## 실행 방법 (MIG-004 이후)
- 배포용: `mobile/`에서 `npm run export:web` → `electron/`에서 `npm start` (`loadFile(mobile/dist/index.html)`). export를 안 하면 창이 하얗고 메인 로그에 `[window]` 안내.
- 개발: `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(`--renderer-url=http://localhost:8081`). hot reload는 CSP에 막혀 있어 Ctrl+R(사람 결정).
- 렌더러 콘솔을 터미널에서 보려면 `electron/`에서 `npx electron . --enable-logging`.

## MIG-005 준비
- 명세 완료 기준: 서버가 보낸 주문이 새로고침 없이 목록 맨 위에 나타난다 / 같은 주문을 두 번 받아도 목록에 한 번만 나타난다 / 깨진 JSON을 받아도 앱이 멈추지 않고 이후 메시지를 계속 받는다 / 서버가 보낸 새 주문이 WPF와 신규 앱 두 화면에 모두 나타난다(Windows에서 확인).
- /start에서 정할 것:
  - WebSocket 위치: (a) RN 화면(렌더러)에서 `new WebSocket('ws://localhost:4000/ws')` 직접 연결 — WebSocket에는 CORS가 없고 CSP `connect-src`에 이미 허용. (b) 메인 프로세스에서 연결하고 IPC 이벤트(`webContents.send`)로 렌더러에 전달 — "외부 통신은 메인" 구조가 일관되고 WPF의 Service 위치와 같음. preload에 구독 함수(`onOrderCreated`) 추가 필요, `types.d.ts`의 `OrderApi`도 확장.
  - 필드 검증: 명세는 깨진 JSON만 요구. chaos 모드의 필드 누락 메시지(#9xxx)를 WPF `OrderDto.Validate`처럼 거를지(명세 밖이면 먼저 묻는다).
  - 재연결은 명세에 없다. 넣으려면 먼저 묻는다(규칙 5).
- 중복 방지: GET 목록과 WebSocket 주문이 겹칠 수 있다(WPF RT-003과 같은 문제). ID로 거른다. 데이터 조회·수신을 커스텀 훅(`useOrders`)으로 빼는 것이 자연스럽다.
- 테스트: 서버 `npm run start:chaos`(중복 0.3, 깨진 JSON 0.2, 필드 누락 0.2) 또는 `curl.exe -X POST http://localhost:4000/orders`. WPF와 동시에 띄워 두 화면 비교.

## MIG-006 메모 (문서에 넣을 이관 판단)
- CORS → 메인 프로세스 조회 + IPC (MIG-002)
- 공유 타입 한 원본(`electron/src/types.d.ts`)을 RN이 include (MIG-004)
- `style-src 'unsafe-inline'` 트레이드오프, hot reload 차단 결정 (MIG-004)
- `file://` 경로를 `experiments.baseUrl "."`로 해결 (MIG-004)
- 명세 재구성(v0.4) 배경: 공고 스택에 맞춤

## 메모
- MIG-004: Expo SDK 58, React 19.3, RN 0.88, `mobile/`의 TypeScript는 6.0.x(템플릿), `electron/`은 7.1.2. 템플릿이 만든 `mobile/AGENTS.md`와 `mobile/.claude/settings.json`은 지웠다. `expo-status-bar`는 쓰지 않아 제거.
- `end-check.sh`가 `electron/`과 `mobile/`의 `npx --no-install tsc --noEmit`도 돌린다.
- MIG-002의 CORS 판단은 실험이 아니라 브라우저 규칙으로 판단. 주문 0건 문구와 5초 타임아웃은 화면으로 재현하지 못함(코드로 확인).
- npm 설치가 `ECONNRESET`으로 실패하면 다시 시도. 설치 실패 상태에서 `npx tsc`를 쓰면 엉뚱한 `tsc` 패키지를 받으려 한다(troubleshooting [MIG-003]).
- Windows 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
- 푸시는 사람이 한다(`.claude/settings.json`에 `git push` 금지).
- 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
- develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
- `/end` 전에는 실행 중인 WPF 앱, 서버, Electron, Expo 개발 서버를 닫는다(MSB3027, 포트).
