# 마일스톤

목표: 12-23까지 WPF + WebSocket 완성, 12-24 지원서 제출.
`/start`는 위에서부터 체크되지 않은 첫 항목을 다음 작업 후보로 고른다.

## 12-18 (금) 하네스 + MVVM 기반
- [x] HARNESS: 레포 생성, 하네스 파일 커밋, setup.bat 실행
- [x] HARNESS: WPF 앱(.NET Framework 4.8) 프로젝트 생성, 빈 창 실행
- [x] ORD-001: Model, ViewModelBase, RelayCommand, 가짜 주문 목록 바인딩

## 12-19 (토) 주문 관리
- [x] ORD-001: 필터, 상세, 합계 (12-18에 앞당겨 완료)
- [ ] ORD-002: 상태 변경 + CanExecute
- [ ] ORD-003: 주문 취소 + IDialogService

## 12-20 (일) 실시간 수신
- [ ] SERVER: Node 목업 서버 (REST + WebSocket)
- [ ] RT-001: WebSocket 수신 + Dispatcher

## 12-21 (월) 안정화
- [ ] RT-002: 재연결 + 누락 주문 동기화
- [ ] RT-003: 중복 방지
- [ ] RT-004: 잘못된 JSON 처리

## 12-22 (화) 영수증
- [ ] PRT-001: ESC/POS 바이트 생성
- [ ] PRT-002: CP949 인코딩

## 12-23 (수) 마무리
- [ ] 전체 기능 테스트 (완료 기준 재확인)
- [ ] README: 구조도, 기능 표, 문제 해결 사례 2~3개, 실행 화면
- [ ] 이력서 작성

## 12-24 (목) 제출
- [ ] 최종 검토 후 지원

## 여유 시
- [ ] 주문 목록 화면 1개를 Electron + React Native(web)로 이관
