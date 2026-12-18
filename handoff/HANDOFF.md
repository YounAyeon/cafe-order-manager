# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: PRT-001 영수증 ESC/POS 데이터 생성, 브랜치 `feature/PRT-001`
- 상태: 완료. verifier 1회차 합격(hex 직접 확인), 사람이 F5로 버튼 활성 조건·저장·hex 확인, end-check.sh 성공.
- 다음 작업: PRT-002 한글 인코딩(CP949). 시작 전에 PRT-001을 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
  - 결정(사람 승인): 버튼은 접수·완료에서만 활성(취소 제외). `ReceiptService(Encoding, storeName, outputDirectory)` — 지금 `App.xaml.cs`에서 `Encoding.UTF8`을 넘긴다. 저장 위치는 `AppDomain.CurrentDomain.BaseDirectory/output`(VS 실행 시 `bin\Debug\output\`). 가게명은 `App.xaml.cs`의 상수 "Cafe Order Manager". 저장 결과는 `IDialogService.Inform`/`ShowError`.
  - PRT-002 준비:
    - 명세 완료 기준: CP949로 디코딩하면 한글이 정상으로 읽힌다 / UTF-8로 잘못 인코딩했을 때와의 차이를 troubleshooting에 기록했다.
    - 바꿀 곳: `App.xaml.cs`의 `Encoding.UTF8` → `Encoding.GetEncoding(949)`. .NET Framework 4.8은 CP949를 기본 지원한다(.NET Core처럼 CodePagesEncodingProvider 등록이 필요 없다).
    - 비교 자료: 지금 만든 UTF-8 파일(`receipt-1023.bin`)에서 "주"는 `EC A3 BC`(3바이트). CP949에서는 2바이트(`C1 D6`). 한국어 영수증 프린터는 CP949로 읽으므로 UTF-8 바이트는 깨진 글자로 찍힌다.
    - 알려진 한계: `ReceiptService.TwoColumns`가 글자 수로 정렬해 한글 줄의 금액이 어긋난다. CP949 바이트 수(한글 2, 영문 1 = 프린터 칸 수)로 계산하면 맞출 수 있다. PRT-002 범위로 할지 /start에서 확인.
    - 확인 방법: PowerShell `[System.Text.Encoding]::GetEncoding(949).GetString([IO.File]::ReadAllBytes(경로))`로 디코딩, `Format-Hex`로 바이트 비교.
  - 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
