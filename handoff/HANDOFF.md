# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: MIG 재구성 명세 반영(v0.4, AGENTS.md 기술 스택에 TS 추가) + MIG-003 Electron TypeScript 전환, 브랜치 `feature/MIG-003`
- 상태: 완료. verifier 1회차 합격, 사람이 서버 켬/끔·typecheck·git status 확인, end-check.sh 성공(Electron 타입 검사 포함).
- 다음 작업: MIG-004 RN(Expo web) + TS 화면을 Electron 안에서 실행 (**시간 제한 4시간**, 넘기면 중단하고 MIG-002/003 화면 유지 + MIG-006 문서에 막힌 지점 기록). 시작 전에 MIG-003을 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. WPF와 함께 확인하는 기준(MIG-005 "WPF와 신규 앱 두 화면", MIG-007 "WPF와 바이트 일치")과 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준)
- 12-21: MIG-004 시작
- 12-22: MIG-004 마무리(4시간 제한) → MIG-005 실시간 수신 → MIG-006 이관 분석 문서
- 12-23 오전: 여유 있으면 MIG-007(영수증 이관), 없으면 전체 테스트
- 12-23 오후: README(구조도, 기능 표, 문제 해결 사례, 실행 화면, AI 활용), 이력서. 비워 둔다.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다.

## MIG-004 준비
- 명세 완료 기준: Electron 창 안에서 RN 화면으로 주문 목록이 최신순으로 표시된다(export 결과를 `loadFile`로 열었을 때) / 서버가 꺼져 있어도 앱이 종료되지 않고 RN 화면에 오류 문구가 보인다 / `mobile/`에서 `npx tsc --noEmit` 오류 0건 / `contextIsolation` true, `nodeIntegration` false 유지.
- 방식(사람 승인): Expo(TypeScript) 앱을 `mobile/`에 만들고, 개발 중에는 Electron이 Expo 개발 서버를 `loadURL`, 배포용은 `npx expo export -p web` 결과를 `loadFile`. 데이터는 지금처럼 preload의 `window.orderApi`(IPC)로 받는다 → CORS 문제 없음.
- 예상 막힘 지점과 후보 해결:
  - export 결과의 자원 경로가 `/_expo/...`처럼 `/`로 시작해 `file://`에서 깨질 수 있다. 후보: Electron `protocol.handle`로 `app://` 같은 사용자 정의 프로토콜을 만들어 `mobile/dist`를 서빙(명세의 "loadFile"과 다르면 사람에게 먼저 묻는다), 또는 export 설정으로 경로 조정.
  - Expo 번들이 CSP(`script-src 'self'`)에 걸릴 수 있다. Expo의 `index.html`에는 지금 CSP 메타가 없으므로 CSP를 어디서 걸지(메타 주입 또는 세션 헤더) 정해야 한다.
  - `window.orderApi` 타입을 `mobile/`에서도 선언해야 한다. `electron/src/types.d.ts`와 공유할지 복사할지 /start에서 정한다.
  - `mobile/`은 Expo 템플릿이 정하는 TypeScript(5.x 계열)를 쓴다. `electron/`은 TypeScript 7.1.2(사람 확인: 그대로 둠).
- 지금 Electron 화면(`electron/index.html` + `src/renderer.ts`)은 MIG-004가 성공하면 RN 화면으로 교체, 실패하면 그대로 두고 MIG-005를 여기에 구현한다.

## MIG-005 미리
- 기준: 새로고침 없이 맨 위 추가 / 같은 주문 두 번 받아도 한 번만 / 깨진 JSON에도 계속 수신 / 새 주문이 WPF와 신규 앱 두 화면에 모두 나타남(Windows에서 확인).
- WebSocket에는 CORS가 적용되지 않아 렌더러에서 `ws://localhost:4000/ws`로 직접 연결 가능(CSP `connect-src`에 이미 있음). GET 목록과 WebSocket 주문이 겹칠 수 있어 ID로 중복 방지(WPF RT-003과 같은 문제). 테스트는 서버 `npm run start:chaos`. 필드 누락 메시지(#9xxx) 처리와 재연결은 명세에 없으니 넣으려면 먼저 묻는다.

## 메모
- MIG-003: 공유 타입은 `electron/src/types.d.ts` 전역 선언(렌더러가 `<script>`라 `import` 불가). `npm start` = `tsc && electron .`, `dist/`는 git 제외. preload 컴파일 결과의 `exports`는 샌드박스에서 정상 동작 확인.
- `end-check.sh`가 이제 `electron/`에서 `npx --no-install tsc --noEmit`도 돌린다.
- MIG-002의 CORS 판단은 실험이 아니라 브라우저 규칙으로 판단. 주문 0건 문구와 5초 타임아웃은 화면으로 재현하지 못함(코드로 확인).
- npm 설치가 `ECONNRESET`으로 실패하면 다시 시도. 설치 실패 상태에서 `npx tsc`를 쓰면 엉뚱한 `tsc` 패키지를 받으려 한다(troubleshooting [MIG-003]).
- Windows 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
- 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
- develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
- `/end` 전에는 실행 중인 WPF 앱, 서버, Electron을 닫는다(MSB3027, 포트).
