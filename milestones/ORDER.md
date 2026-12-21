# 마일스톤

목표: 12-23까지 WPF + WebSocket 완성(+ 남는 시간에 Electron·RN(web) 이관), 12-24 지원서 제출.
`/start`는 위에서부터 체크되지 않은 첫 항목을 다음 작업 후보로 고른다.

## 12-18 (금) 하네스 + MVVM 기반
- [x] HARNESS: 레포 생성, 하네스 파일 커밋, setup.bat 실행
- [x] HARNESS: WPF 앱(.NET Framework 4.8) 프로젝트 생성, 빈 창 실행
- [x] ORD-001: Model, ViewModelBase, RelayCommand, 가짜 주문 목록 바인딩

## 12-19 (토) 주문 관리
- [x] ORD-001: 필터, 상세, 합계 (12-18에 앞당겨 완료)
- [x] ORD-002: 상태 변경 + CanExecute (12-18 완료)
- [x] ORD-003: 주문 취소 + IDialogService (12-18 완료)

## 12-20 (일) 실시간 수신
- [x] SERVER: Node 목업 서버 (REST + WebSocket) (12-18 완료)
- [x] RT-001: WebSocket 수신 + Dispatcher (12-18 완료)

## 12-21 (월) 안정화
- [x] RT-002: 재연결 + 누락 주문 동기화 (12-18 완료)
- [x] RT-003: 중복 방지 (12-18 완료)
- [x] RT-004: 잘못된 JSON 처리 (12-18 완료)

## 12-22 (화) 영수증
- [x] PRT-001: ESC/POS 바이트 생성 (12-18 완료)
- [x] PRT-002: CP949 인코딩 (12-18 완료)

## WPF 완료 후 남는 시간: 이관 (MIG)
PRT-002까지 끝난 뒤에만 시작한다. **12-23 정오까지 끝나지 않으면 남은 MIG는 중단하고 마무리로 넘어간다.**
- [x] MIG-001: Electron 앱 생성, 빈 창 (12-18 완료)
- [x] MIG-002: Electron 주문 목록 (GET /orders) (12-18 완료)
- [x] MIG-003: Electron TypeScript 전환 (12-21 완료)
- [x] MIG-004: RN(Expo web) + TS 화면을 Electron 안에서 실행 (12-21 완료, 제한 4시간 중 약 10분 사용)
- [x] MIG-005: 실시간 수신 (WebSocket, 중복·깨진 JSON 처리, WPF와 신규 앱 두 화면) (12-21 완료)
- [x] MIG-006: 이관 분석 문서 (`docs/migration-analysis.md`) (12-21 완료)
- [x] MIG-007: 영수증 데이터 생성 이관 (선택, 시간 남으면) (12-21 완료)

12-23 오후는 README·이력서용으로 비워 둔다. WPF와 함께 확인하는 기준(MIG-005, MIG-007)과 WPF 캡처는 Windows에서.

## 12-23 (수) 마무리
- [x] 전체 기능 테스트 (완료 기준 재확인) (12-21 완료, `docs/test-report.md`, 45개 통과)
- [x] README: 구조도, 기능 표, 문제 해결 사례 2~3개, 실행 화면 (12-21 완료)
- [ ] 이력서 작성

## 12-24 (목) 제출
- [ ] 최종 검토 후 지원
