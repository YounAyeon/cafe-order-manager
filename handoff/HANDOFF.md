# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: MIG-002 Electron 주문 목록 표시, 브랜치 `feature/MIG-002`
- 상태: 완료. verifier 1회차 합격(창 캡처로 최신순·한글 상태·서버 꺼짐 문구 확인), 사람이 서버 켬/끔 상태로 직접 확인, end-check.sh 성공, `node --check electron/*.js` 통과.
- 다음 작업: MIG 재구성 명세안 승인 받기(아래) → 승인되면 새 MIG-003(TypeScript 전환). 시작 전에 MIG-002를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. WPF와 함께 확인하는 기준(MIG-005 "WPF와 신규 앱 두 화면", MIG-007 "WPF와 바이트 일치")은 Windows에서 확인한다. macOS 셸은 zsh라 PATH 문제 해결법(`$env:Path`)은 해당 없음.

## 대기 중인 결정: MIG 재구성 (2026-12-18, 명세 diff 승인 전, 파일은 아직 안 고침)
배경: 지원 공고가 TypeScript, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 청소 플랫폼에서 RN(Expo)·TS 실무 경험이 있다(이력서의 주된 근거). 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거".
사용자 결정: A(TS 전환)·B(RN을 Electron 안에서)·D(이관 분석 문서) 승인, C(영수증 이관)는 여유 있을 때. B는 Expo web export를 Electron에서 불러오는 방식, 4시간 안에 안 되면 멈추고 MIG-002 화면 유지 + D 문서에 "목표 구조와 막힌 지점" 기록. 12-23 오후는 README·이력서용으로 비워 둔다.
제안한 명세(사용자가 diff를 보고 승인해야 반영):
- 버전 v0.4 추가. MIG 공통: 신규 앱은 TS, 화면은 RN(Expo web)을 Electron 창 안에서 실행, 상태 변경·취소는 이관 안 함(영수증은 MIG-007에서만).
- MIG-003 Electron TS 전환: `npx tsc --noEmit` 오류 0(strict) / `npm start`로 MIG-002 동작 유지 / dist/ git 제외. 주문 타입(Order, OrderItem, OrderStatus)을 한 곳에 정의.
- MIG-004 RN(Expo web)+TS를 Electron 안에서: 데이터는 preload의 `window.orderApi`(IPC). 개발은 loadURL(Expo 개발 서버), 배포용은 `npx expo export -p web` 결과를 loadFile. 기준: Electron 창 안 RN 화면에 최신순 목록(loadFile 기준) / 서버 꺼짐 오류 문구 / mobile/ `tsc --noEmit` 0 / contextIsolation·nodeIntegration 유지. 시간 제한 4시간. 위험: export 결과의 `/` 절대 경로가 file://에서 깨질 수 있음, Expo 번들이 CSP(`script-src 'self'`)에 걸릴 수 있음.
- MIG-005 실시간 수신(구 MIG-003): 구 기준 3개 + "새 주문이 WPF와 신규 앱 두 화면에 모두 나타난다". MIG-004 성공 시 RN 화면, 실패 시 MIG-002 화면에 구현.
- MIG-006 이관 분석 문서 `docs/migration-analysis.md`: WPF 기능 ID 전부의 이관 여부·대응 위치·미이관 이유 표 / 구조 비교 표(언어·UI 갱신·실시간 수신·스레드·외부 통신 위치) / 전환 순서와 이유, 공존 기간 위험과 대응 / 직접 겪은 이관 문제(CORS → IPC 등).
- MIG-007 영수증 이관(선택): 메인 프로세스(TS)에서 ESC/POS + CP949 → `output/receipt-<번호>.bin`. 기준: 같은 주문으로 WPF와 바이트 단위 일치 / 로직은 메인, 화면은 IPC 호출만.
- 함께 바꿀 것: AGENTS.md 기술 스택(Electron + TS, RN(web) + Expo + TS, RN 화면은 Electron 안) — 고정 항목이라 승인 필요. 범위 표의 "이관 앱 영수증 제외" → "MIG-007에서만". ORDER.md MIG 목록을 003~007로, MIG-004 4시간 제한 기록.
- 순서: MIG-003(1~2h) → 004(최대 4h) → 005(1h) → 006(1h) → 007(선택, 1.5~2h) → README·이력서(12-23 오후).

## 메모
  - MIG-002 결정(사람 승인): 렌더러(`file://`)에서 서버로 직접 `fetch`하면 CORS에 막히므로(서버에 CORS 헤더 없음, 서버 변경 금지) 메인 프로세스가 Node `fetch`로 `GET /orders`(5초 타임아웃)를 하고 `ipcMain.handle('orders:get')` → preload `contextBridge`의 `window.orderApi.getOrders()`로 넘긴다. 렌더러에서도 `createdAt` 내림차순 재정렬. 기능명세 v0.3에 처리 문구를 맞춰 고쳤다(완료 기준은 그대로).
  - CORS로 막힌다는 것은 실험하지 않고 브라우저 규칙으로 판단했다.
  - 확인 못 한 것: 주문 0건 문구(목업 서버가 항상 3건으로 시작해 재현 불가, 코드로만 확인), 응답 없는 서버의 5초 타임아웃.
  - MIG-003 준비:
    - 명세 완료 기준: 서버가 보낸 주문이 새로고침 없이 목록 맨 위에 나타난다 / 같은 주문을 두 번 받아도 목록에 한 번만 나타난다 / 깨진 JSON을 받아도 앱이 멈추지 않고 이후 메시지를 계속 받는다.
    - WebSocket에는 CORS가 적용되지 않으므로 렌더러(`renderer.js`)에서 `new WebSocket('ws://localhost:4000/ws')`로 직접 연결할 수 있다. CSP `connect-src`에 `ws://localhost:4000`이 이미 있다.
    - 중복 방지는 화면에 있는 주문 ID 집합으로 한다. GET으로 받은 목록과 WebSocket으로 받은 주문이 겹칠 수 있다(WPF RT-003과 같은 문제).
    - 테스트: 서버 `npm run start:chaos`(중복 0.3, 깨진 JSON 0.2, 필드 누락 0.2) 또는 `curl.exe -X POST http://localhost:4000/orders`. 필드 누락 메시지(#9xxx)를 거를지는 명세에 없으니 /start에서 확인.
    - 재연결은 MIG-003 명세에 없다. 넣으려면 먼저 묻는다(규칙 5).
  - MIG-004 미리: RN(web)은 진짜 브라우저라 메인 프로세스 우회가 불가능하다. `GET /orders`에 서버 CORS 허용(명세 변경 필요)이나 개발 서버 프록시가 필요할 가능성이 높다. MIG-004 /start에서 사람에게 묻는다.
  - 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
  - end-check.sh는 `electron/` 문법을 검사하지 않는다. `node --check electron/*.js`로 따로 확인.
  - 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
  - `/end` 전에는 실행 중인 WPF 앱, 서버, Electron을 닫는다(MSB3027, 포트).
