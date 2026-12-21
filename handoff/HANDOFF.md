# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: MIG-005 실시간 주문 수신(WebSocket은 메인 프로세스 + IPC, 필드 검증 포함, 재연결 없음), 브랜치 `feature/MIG-005`
- 상태: 완료. 명세 v0.5(MIG-005 처리 문구 추가, 완료 기준은 그대로). verifier 1회차 합격. chaos+auto 서버 + WPF + Electron 동시 실행으로 두 화면 일치, 중복 #1026·#1032 한 번만, 필드 누락 #9001·#9002 제외, 깨진 JSON 뒤에도 계속 수신 확인. 사람 확인 완료. end-check.sh 성공.
- 다음 작업: MIG-006 이관 분석 문서(`docs/migration-analysis.md`). 시작 전에 MIG-005를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. macOS에서 처음 받으면 `server/`, `electron/`, `mobile/` 각각 `npm install`. MIG-007 "WPF와 바이트 일치"와 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준)
- 12-21: MIG-006 이관 분석 문서
- 12-22: MIG-007 영수증 이관(선택이지만 여유 있음) → 전체 기능 테스트
- 12-23 오후: README(구조도, 기능 표, 문제 해결 사례, 실행 화면, AI 활용), 이력서. 비워 둔다.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다.

## 실행 방법 (MIG-005 이후)
- 배포용: `mobile/`에서 `npm run export:web` → `electron/`에서 `npm start` (`loadFile(mobile/dist/index.html)`). export를 안 하면 창이 하얗고 메인 로그에 `[window]` 안내.
- 개발: `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(`--renderer-url=http://localhost:8081`). hot reload는 CSP에 막혀 있어 Ctrl+R(사람 결정).
- 렌더러 콘솔(`[order] 중복 주문` 등)을 터미널에서 보려면 `electron/`에서 `npx electron . --enable-logging`.
- 실시간 확인: 서버 `node index.js --chaos --auto`(10초마다 자동 생성 + 중복·깨진 JSON·필드 누락). 서버를 Electron보다 먼저 켠다(재연결 없음).

## MIG-006 메모 (문서에 넣을 이관 판단)
- CORS → 메인 프로세스 조회 + IPC (MIG-002)
- 공유 타입 한 원본(`electron/src/types.d.ts`)을 RN이 include (MIG-004)
- `style-src 'unsafe-inline'` 트레이드오프, hot reload 차단 결정 (MIG-004)
- `file://` 경로를 `experiments.baseUrl "."`로 해결 (MIG-004)
- 명세 재구성(v0.4) 배경: 공고 스택에 맞춤
- WPF 대응표(MIG-005): `OrderSocketService` → `main.ts connectOrderSocket`, `OrderDto.Validate` → `orderMessage.ts validateOrder`, `Dispatcher` + `ObservableCollection` → IPC 이벤트 + `setOrders`(React 상태), `AddOrderIfNew` → `useOrders`의 `knownIds`
- 이관하지 않은 것: 재연결(RT-001, 서버가 끊기면 앱 재실행 필요), 상태 변경·취소, 연결 상태 표시. 이유와 이관한다면 어떻게 할지(메인에서 지수 백오프 + 연결 상태 IPC 이벤트)
- 검증 결과 근거: 두 화면 캡처 비교(12-21, chaos 모드)

## 메모
- MIG-004: Expo SDK 58, React 19.3, RN 0.88, `mobile/`의 TypeScript는 6.0.x(템플릿), `electron/`은 7.1.2.
- MIG-005: Electron(Node 24) 기본 `WebSocket`을 써서 `ws` 패키지를 추가하지 않았다. GET이 실패한 상태에서 소켓 주문이 오면 오류 문구와 목록이 함께 보일 수 있음(verifier 참고 사항, 서버가 꺼지면 소켓도 안 붙어 실제 가능성 낮음, 그대로 둠).
- `end-check.sh`가 `electron/`과 `mobile/`의 `npx --no-install tsc --noEmit`도 돌린다.
- npm 설치가 `ECONNRESET`으로 실패하면 다시 시도. 설치 실패 상태에서 `npx tsc`를 쓰면 엉뚱한 `tsc` 패키지를 받으려 한다(troubleshooting [MIG-003]).
- Windows 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
- 푸시는 사람이 한다(`.claude/settings.json`에 `git push` 금지).
- 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
- develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
- `/end` 전에는 실행 중인 WPF 앱, 서버, Electron, Expo 개발 서버를 닫는다(MSB3027, 포트).
