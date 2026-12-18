# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: RT-001 WebSocket 주문 수신 + Dispatcher, 브랜치 `feature/RT-001`
- 상태: 완료. verifier 2회차 합격(1회차는 빈 catch 1건으로 실패 → 로그 추가), 사람이 F5 실행으로 수신·필터·연결 상태 확인, end-check.sh 성공. 12-20 분량 전부를 12-18에 끝냄.
- 다음 작업: RT-002 재연결 + 누락 주문 동기화. 시작 전에 RT-001을 develop으로 PR·머지한다.
- 막힌 점: 없음
- 메모:
  - 구조: `App.OnStartup`에서 `OrderSocketService` + `MessageBoxDialogService` → `MainViewModel(dialog, socket)` → `new MainWindow(viewModel)`. `RunAsync`는 await하지 않고 시작, `OnExit`에서 `_shutdown.Cancel()`. 서버 주소는 `App.xaml.cs`의 `ServerUrl` 상수.
  - `OrderSocketService.RunAsync`는 연결 → 수신 루프 → 끊기면 `Disconnected`로 끝난다. RT-002는 이 메서드를 감싸는 재시도 루프(1, 2, 4, 8초, 최대 30초)로 만들면 된다. 재연결 후 `GET /orders?since=`(시각은 `Uri.EscapeDataString`)로 누락분을 가져온다. HTTP는 `System.Net.Http`(csproj에 참조 있음).
  - 화면설계 ①은 "재연결 중(노랑)"인데 지금 문구는 "연결 중". RT-002에서 `ConnectionState`에 재연결 상태를 추가하거나 문구를 맞춘다. [재연결] 버튼도 화면설계에 있다(RT-002 범위인지 /start에서 확인).
  - 처음 목록은 아직 가짜 데이터 3건(서버 시작 데이터와 같은 #1022~#1024). RT-002 동기화 때 서버에서 받아 올지 정한다. 받아 오면 가짜 데이터와 겹치지 않게 한다.
  - RT-003: 지금은 받은 주문을 그대로 `Orders.Insert(0, ...)` 한다. chaos 모드에서 같은 주문이 두 번 보인다. 중복 확인은 `MainViewModel.OnOrderReceived`(Dispatcher 안)에서 OrderNo로.
  - RT-004: `HandleMessage`는 `JsonException`/`FormatException`/`ArgumentException`/`OverflowException`만 잡는다. `"items":[null]` 같은 값은 `NullReferenceException`으로 `RunAsync`까지 올라가 수신이 멈춘다(앱은 안 죽음). `RunAsync`도 그 밖의 예외는 로그 없이 끝난다. RT-004에서 정리.
  - Newtonsoft.Json 13.0.3은 csproj `PackageReference`. build.sh의 복원 단계가 받아 온다. VS에서 못 찾으면 "NuGet 패키지 복원".
  - `MainViewModel()` 빈 생성자는 XAML 디자이너 전용(소켓 null).
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
