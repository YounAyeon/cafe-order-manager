# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: SERVER Node 목업 서버 (REST + WebSocket), 브랜치 `feature/SERVER`
- 상태: 완료. verifier 합격(승인된 완료 기준 7/7), 사람이 Postman WebSocket으로 `order.created` 수신 확인, end-check.sh 성공(빌드, `node --check`, 명세 변경 없음). 12-20 분량을 12-18에 끝냄.
- 다음 작업: RT-001 WebSocket 수신 + Dispatcher. 시작 전에 SERVER를 develop으로 PR·머지한다.
- 막힌 점: 없음
- 메모:
  - SERVER는 기능 ID 없이 인프라 작업으로 진행했다(사람 결정). 새 주문 생성은 `POST /orders` + 자동 생성 둘 다(사람 결정). 규칙과 API는 `docs/convention/server.md`.
  - 실행: `cd server` → `npm install` → `npm start`(수동) / `npm run start:auto`(10초마다) / `npm run start:chaos`(자동 + 중복 30% + 잘린 JSON 20%). 간격은 `AUTO_INTERVAL_MS`.
  - 처음 데이터는 #1022~#1024(서버 시작 기준 17·10·3분 전), 새 id는 1025부터. 상태 문자열(`Pending`/`Accepted`/`Completed`)은 WPF `OrderStatus` 이름과 같다.
  - RT-001 매핑: 서버 JSON `id`/`createdAt`/`status`/`items[].name`/`qty`/`price` → WPF `OrderNo`/`CreatedAt`/`Status`/`MenuName`/`Quantity`/`UnitPrice`. 이름이 다르므로 DTO를 두거나 `[JsonProperty]`로 맞춘다. `Order.Status` setter가 private이라 `[JsonConstructor]`나 DTO→`new Order(status)`로 만든다. `id`는 문자열이다(OrderNo 타입 확인).
  - RT-001: 새 주문은 `Orders.Insert(0, ...)`, 백그라운드 수신은 `Application.Current.Dispatcher` 경유(규칙 3). `IOrderSocketService`가 생기면 조립 위치를 `App.xaml.cs` `OnStartup`으로 옮기는 것을 고려.
  - RT-002: `since`는 `Uri.EscapeDataString`으로 인코딩한다(`+09:00`의 `+`).
  - 사람 PC의 VS Code 터미널은 Node PATH가 갱신되지 않았을 수 있다. `npm`이 안 되면 VS Code를 완전히 다시 연다(troubleshooting).
  - 서버를 강제 종료한 뒤 EADDRINUSE가 나면 남은 `node index.js`를 찾아 끈다(troubleshooting).
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
