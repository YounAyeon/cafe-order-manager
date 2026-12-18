# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: MIG-001 Electron 앱 생성(빈 창), 브랜치 `feature/MIG-001`
- 상태: 완료. verifier 1회차 합격, 사람이 `npm install`·`npm start`로 창·Console·종료·git status 확인, end-check.sh 성공, `node --check electron/main.js` 통과.
- 다음 작업: MIG-002 Electron 주문 목록 표시(GET /orders). 시작 전에 MIG-001을 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
  - MIG-001 결정(사람 승인): Electron Forge 없이 `electron`(45.8.2)만 devDependency. preload 없음(렌더러는 브라우저 API `fetch`/`WebSocket`만 쓴다). CSP는 `index.html` 메타 태그: `default-src 'self'; script-src 'self'; style-src 'self'; connect-src http://localhost:4000 ws://localhost:4000`.
  - `index.html`의 `<h1>Cafe Order Manager</h1>`는 자리 표시용. MIG-002에서 목록으로 바꾼다.
  - MIG-002 준비:
    - 명세 완료 기준: 서버의 주문이 최신순으로 표시된다 / 서버가 꺼져 있어도 앱이 종료되지 않고 오류 문구가 보인다 / 상태가 대기/접수/완료 한글로 표시된다.
    - 출력 형식: 주문번호·대표 메뉴·상태(WPF SCR-001 ③과 같은 형식). 주문이 없으면 "들어온 주문이 없습니다".
    - CSP `script-src 'self'`라서 인라인 `<script>`는 막힌다. 스크립트는 별도 파일(예: `renderer.js`)로 둔다. 스타일도 인라인 `style=""` 대신 CSS 파일.
    - 서버는 `GET /orders`를 최신순으로 준다(`docs/convention/server.md`). status 값은 WPF `OrderStatus`와 같은 영문 이름 `Pending`/`Accepted`/`Completed`/`Canceled`.
    - 서버 코드는 바꾸지 않는다(MIG 공통).
  - end-check.sh는 `electron/` 문법을 검사하지 않는다. `node --check electron/*.js`로 따로 확인.
  - 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - develop에서 `git pull --ff-only`가 "Cannot fast-forward to multiple branches"로 실패한 적이 있다(원인 미확인). `git fetch` 후 `git merge --ff-only origin/develop`으로 대신했다.
  - `/end` 전에는 실행 중인 WPF 앱, 서버, Electron을 닫는다(MSB3027, 포트).
