# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: RT-004 잘못된 메시지 처리, 브랜치 `feature/RT-004`
- 상태: 완료. verifier 1회차 합격, 사람이 chaos 모드로 확인(앱 유지, 새 주문 계속 수신, #9xxx 없음, 출력 창 사유 로그), end-check.sh 성공. RT 전체(001~004)와 12-21 분량까지 끝냄.
- 다음 작업: PRT-001 영수증 ESC/POS 데이터 생성 (12-22 예정). 시작 전에 RT-004를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
  - RT-004 구조: `OrderDto.Validate()`(필수 필드, 서버 POST 검증과 같은 기준) → `ToOrder()`는 통과한 것만. `HandleMessage`(메시지 단위 catch-all) → `ProcessMessage`(파싱 → type → order → Validate → Publish). `ConnectAndReceiveAsync` 마지막 catch는 앱 종료 취소를 제외한 모든 예외. `OrderApiClient`는 잘못된 주문만 건너뜀.
  - 목업 서버 chaos 모드에 필드 누락 메시지(20%, 번호 9001부터) 추가. 걸러지지 않으면 목록에 #9xxx가 보인다.
  - verifier 참고(고치지 않음): 동기화 응답에 타입이 맞지 않는 값(qty가 문자열 등)이 있으면 주문 하나가 아니라 응답 전체가 JsonException으로 실패한다. 극단적인 날짜(0001-01-01+09:00)는 `Publish`의 `new DateTimeOffset(...)`에서 예외가 날 수 있다. 목업 서버는 둘 다 만들지 않는다.
  - PRT-001 준비:
    - 명세: [영수증 생성] 버튼(접수 이상 상태에서 활성) → 가게명·주문번호·시각·메뉴·합계 → ESC/POS 바이트(초기화 `1B 40`, 굵게 `1B 45`, 정렬 `1B 61`, 자르기 `1D 56`) → `output/receipt-<주문번호>.bin`. 완료 기준: hex로 명령 순서 확인, 생성 로직은 Service, ViewModel은 호출만.
    - 화면설계 ⑤ 액션에 [영수증 생성] 버튼이 있다(지금 XAML에는 접수·완료·취소만). "접수 이상"에 취소가 포함되는지 /start에서 확인.
    - 한글 인코딩은 PRT-002(CP949). PRT-001에서 텍스트를 어떻게 바이트로 바꿀지(임시로 ASCII/UTF-8 vs 바로 CP949) 정해야 한다. .NET Framework 4.8은 `Encoding.GetEncoding(949)`를 기본 지원한다(.NET Core와 달리 CodePagesEncodingProvider 불필요).
    - `output/`은 .gitignore에 있다. 저장 위치는 실행 파일 기준인지 저장소 기준인지 정한다.
    - 가게명은 명세에 값이 없다. 상수로 둘지 /start에서 확인.
  - 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
