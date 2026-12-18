# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: ORD-002 주문 상태 변경 + CanExecute
- 상태: 완료. verifier 합격(완료 기준 3/3, ORD-001 회귀 없음), F5 실행 확인, build.sh 성공.
- 다음 작업: ORD-003 주문 취소 + IDialogService. 시작 전에 ORD-002를 develop으로 PR·머지하고 `feature/ORD-003` 브랜치를 만든다.
- 막힌 점: 없음
- 메모:
  - ORD-003: `OrderStatus`에 `Canceled`를 추가하고 `Order.CanChangeTo`에 "대기·접수 → 취소"를 넣는다. 허용 목록 방식이라 취소된 주문은 다른 상태로 자동으로 바뀔 수 없다(ORD-002 예외 항목의 "취소" 부분이 이것으로 충족됨). Converter에 "취소" 문구, 필터 버튼 추가 여부는 화면설계서를 보고 정한다.
  - RT-001 주의: `Order.Status` setter가 private이라 Newtonsoft.Json이 상태를 읽지 못한다. `[JsonConstructor]`로 `Order(OrderStatus initialStatus)`를 쓰게 하거나 별도 DTO를 둔다. 정렬은 처음 넣을 때만 적용되므로 새 주문은 `Insert(0, ...)` 또는 SortDescriptions.
  - 결정(ORD-001 A안): "들어온 주문이 없습니다"는 전체 주문 0건일 때만. 필터 결과에 따라 선택이 해제되는 것도 같은 원칙.
  - 하네스: `/start`, `/impl` 입력 시 `scripts/flow-context.sh` 훅이 개발 흐름과 문체 지침을 넣는다(.claude/settings.json UserPromptSubmit).
  - `/end` 전에는 실행 중인 앱을 닫는다(MSB3027 exe 잠금이 세 번 반복됨).
  - 일정: 12-19 분량(ORD-001 2단계, ORD-002)을 12-18에 끝냈다.
