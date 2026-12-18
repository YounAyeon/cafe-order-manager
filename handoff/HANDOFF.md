# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: MIG-002 Electron 주문 목록 표시, 브랜치 `feature/MIG-002`
- 상태: 완료. verifier 1회차 합격(창 캡처로 최신순·한글 상태·서버 꺼짐 문구 확인), 사람이 서버 켬/끔 상태로 직접 확인, end-check.sh 성공, `node --check electron/*.js` 통과.
- 다음 작업: MIG-003 Electron 실시간 주문 수신(WebSocket). 시작 전에 MIG-002를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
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
