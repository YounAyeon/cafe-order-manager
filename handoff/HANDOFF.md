# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: RT-003 중복 주문 방지, 브랜치 `feature/RT-003`
- 상태: 완료. verifier 1회차 합격, 사람이 chaos 모드로 확인(목록에 중복 없음, VS 출력 창의 `중복 주문 #N 무시`가 서버의 `중복 전송`과 짝이 맞음), end-check.sh 성공.
- 다음 작업: RT-004 잘못된 메시지 처리. 시작 전에 RT-003을 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
  - 구현: `MainViewModel.OnOrderReceived` → Dispatcher 안에서 `AddOrderIfNew`가 `Orders.Any(OrderNo 같음)`이면 무시. WebSocket 수신과 RT-002 동기화가 모두 이 한 곳을 지난다. `_lastCreatedAt`은 그보다 먼저 `OrderSocketService.Publish`에서 갱신되므로 중복을 무시해도 since에 영향 없음.
  - 알려진 한계: 목업 서버를 재시작하면 id가 1025부터 다시 매겨져 새 주문이 옛 주문과 번호가 겹치고 무시된다(서버 메모리 저장의 한계, 범위 밖).
  - RT-004 범위:
    - 명세: JSON 파싱 실패나 필수 필드 누락 시 무시하고 로그만 남긴다. 완료 기준은 `docs/spec/03-feature-spec.md` RT-004 섹션.
    - 지금 상태: `HandleMessage`는 `JsonException`/`FormatException`/`ArgumentException`/`OverflowException`만 잡아 건너뛴다(chaos 모드의 잘린 JSON은 이미 처리됨, 사람이 출력 창에서 확인). 필수 필드 누락(`id`·`status` 없음 → `ToOrder`에서 `ArgumentNullException`은 ArgumentException이라 잡힘, `items`에 null 원소 → `NullReferenceException`은 안 잡힘)을 명시적으로 검사하는 코드는 없다.
    - 위험: 안 잡히는 예외가 나면 `ConnectAndReceiveAsync`를 지나 `RunAsync`까지 올라가 재연결 루프 전체가 멈춘다(`_ =`로 실행해 표시 없음). 메시지 단위로 막아야 한다.
    - 시험: 깨진 JSON은 chaos 모드로 나온다. 필수 필드 누락은 서버가 만들지 않으므로 시험 방법이 필요하다(`POST /orders`는 검증을 해서 잘못된 주문을 만들지 않는다).
  - develop과 main: PR #6이 main으로 머지된 것을 develop fast-forward로 정리했다(troubleshooting). 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
