# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: ORD-001 1단계 (Model, ViewModelBase, RelayCommand, 가짜 주문 목록 바인딩)
- 상태: 완료. verifier 합격, F5 실행 확인(#1024 → #1023 → #1022), build.sh 성공. 기능명세 완료 기준 4개 중 2개 체크.
- 다음 작업: ORD-001 2단계 (필터, 상세, 합계). 남은 완료 기준은 "필터를 바꾸면 해당 상태만 보인다"와 "주문을 선택하면 상세와 합계가 맞게 표시된다".
- 막힌 점: 없음
- 메모:
  - 브랜치: `feature/ORD-001`. 2단계까지 끝낸 뒤 develop으로 PR·머지한다.
  - 2단계 구현 포인트: `MainViewModel`에 `SelectedOrder`(SetProperty) 추가, 필터는 `ICollectionView`와 ObservableCollection 필터링 중 선택(learning-log에 비교 기록), 필터 버튼에 `RelayCommand`를 처음 사용한다. 상세는 `Views/MainWindow.xaml`의 오른쪽 Border 자리에 채운다.
  - 가짜 데이터의 #1024 합계는 14,500이다(화면설계서 SCR-001 그림과 같음).
  - `OrderStatus`에 Canceled는 ORD-003에서 추가한다.
  - 파일을 옮기거나 `.csproj`를 바꾼 뒤에는 VS에서 솔루션을 다시 연다. 빌드 전에는 실행 중인 앱을 닫는다(troubleshooting 참고).
