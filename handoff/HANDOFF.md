# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: RT-002 재연결 + 누락 주문 동기화, 브랜치 `feature/RT-002`
- 상태: 완료. verifier 1회차 합격(완료 기준 3/3, RT-001·ORD 회귀 없음), 사람이 F5로 재연결·동기화·상태 표시 확인, end-check.sh 성공. 12-21 분량 중 RT-002까지 끝냄.
- 다음 작업: RT-003 중복 주문 방지. 시작 전에 RT-002를 develop으로 PR·머지한다.
- 막힌 점: 없음
- 메모:
  - 결정(사람 승인): 처음 목록은 첫 연결의 `GET /orders`(전체). 가짜 데이터는 XAML 디자이너 전용(`socket == null`). 상태는 대기 중 "끊김", 시도·동기화 중 "재연결 중", 성공 "연결됨". 첫 연결도 "재연결 중"으로 보인다. [재연결] 버튼은 넣지 않았다(화면설계 그림에만 있고 기능 ID 없음).
  - 목업 서버에 테스트용 `POST /ws/disconnect?seconds=10` 추가(server.md). 연결을 모두 끊고 그 시간 동안 새 WebSocket을 거부한다. REST·자동 생성은 계속 동작.
  - 구조: `OrderSocketService(IOrderApiClient)`. `RunAsync` 재시도 루프 → `ConnectAndReceiveAsync`(연결 → `SyncMissedOrdersAsync` → 수신). 모든 주문은 `Publish`를 거쳐 `_lastCreatedAt` 갱신 후 `OrderReceived`. `ToOrder`는 `OrderDto.ToOrder()`로 옮겼다.
  - RT-003: 중복은 두 군데서 생긴다. (1) chaos 모드의 같은 메시지 두 번, (2) 동기화와 소켓 수신이 겹칠 때. 서버를 재시작하면 id가 1025부터 다시 시작하므로 "같은 번호 = 같은 주문"이 깨지는 것은 목업 서버의 한계(메모리 저장)다. 중복 확인은 `MainViewModel.OnOrderReceived`의 Dispatcher 안에서 `Orders`에 같은 OrderNo가 있는지로 하면 UI 스레드 하나에서만 검사하게 된다.
  - RT-004: `ConnectAndReceiveAsync`와 `HandleMessage`가 잡지 않는 예외(예: `"items":[null]` → `NullReferenceException`)가 나면 `RunAsync` 전체가 끝나고 재연결도 멈춘다(`_ =`로 실행해 아무 표시 없음). RT-004에서 메시지 단위로 잡아 로그 후 계속하도록 정리한다.
  - 사람 확인 때 쓴 서버가 4000 포트에 켜져 있을 수 있다. 다음 작업 전에 닫는다.
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
