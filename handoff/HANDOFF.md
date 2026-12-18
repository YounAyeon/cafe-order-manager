# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: ORD-003 주문 취소 + IDialogService
- 상태: 완료. verifier 합격(완료 기준 2/2, ORD-001·002 회귀 없음), F5 실행 확인, build.sh 성공. 12-19 분량(ORD 전체)을 12-18에 끝냄.
- 다음 작업: SERVER Node 목업 서버 (REST + WebSocket). 시작 전에 ORD-003을 develop으로 PR·머지한다.
- 막힌 점: 없음
- 메모:
  - SERVER는 `docs/spec/03-feature-spec.md`에 기능 ID가 없다. AGENTS.md 규칙 5(ID 없는 기능 금지)와 부딪히므로 /start에서 먼저 사람에게 묻는다: (a) HARNESS처럼 인프라 작업으로 보고 RT-001 명세의 서버 측 요구(`GET /orders`, `GET /orders?since=`, WebSocket `order.created`)만 구현, 또는 (b) 명세에 SRV-xxx ID를 추가. 서버 규칙은 `docs/convention/server.md`.
  - 브랜치: SERVER는 기능 ID가 없으므로 브랜치 이름을 정해야 한다(예: `feature/SERVER`).
  - RT-001 주의: `Order.Status` setter가 private이라 Newtonsoft.Json이 상태를 읽지 못한다. `[JsonConstructor]`로 `Order(OrderStatus initialStatus)`를 쓰게 하거나 DTO를 둔다. 새 주문은 `Orders.Insert(0, ...)`로 넣어야 최신순이 유지된다. 백그라운드 수신은 Dispatcher 경유(규칙 3).
  - 조립 위치: 지금은 `MainWindow.xaml.cs`에서 `new MainViewModel(new MessageBoxDialogService())`. RT-001에서 `IOrderSocketService`가 추가되면 `App.xaml.cs` `OnStartup`으로 옮기는 것을 고려한다.
  - `MainViewModel()` 빈 생성자는 XAML 디자이너 전용(항상 아니오를 돌려주는 대화상자). 실행 코드에서 쓰지 않는다.
  - 결정(ORD-001 A안): "들어온 주문이 없습니다"는 전체 주문 0건일 때만. 필터 결과에 따라 선택이 해제된다. 취소 주문은 [전체]에서만 보인다(화면설계서에 취소 필터 없음).
  - `/end` 전에는 실행 중인 앱을 닫는다(MSB3027).
