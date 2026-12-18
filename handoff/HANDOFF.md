# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: PRT-002 한글 인코딩(CP949), 브랜치 `feature/PRT-002`
- 상태: 완료. verifier 1회차 합격, 사람이 직접 실행해 CP949 디코딩·hex 확인, end-check.sh 성공. WPF 핵심 기능(ORD·RT·PRT) 전부 완료.
- 다음 작업: MIG-001 Electron 앱 생성(빈 창). 시작 전에 PRT-002를 develop으로 PR·머지한다(base가 develop인지 확인).
- 막힌 점: 없음
- 메모:
  - PRT-002 결정(사람 승인): `App.xaml.cs`에서 `Encoding.GetEncoding(949)`를 넘긴다. `ReceiptService.TwoColumns`는 `_encoding.GetByteCount`로 폭을 계산한다(CP949 한글 2, 영문 1 = 프린터 칸 수).
  - 비교 자료: UTF-8로 만든 PRT-001 영수증을 CP949로 읽으면 `二쇰Ц #1023`처럼 깨진다. 기록은 `docs/troubleshooting.md` [PRT-002].
  - 알려진 한계(명세 밖, architecture.md에 기록): 32칸을 넘는 긴 메뉴 이름은 줄을 넘긴다. CP949에 없는 글자는 `?`.
  - MIG-001 준비:
    - 명세 완료 기준: `electron/`에서 `npm install` 후 `npm start`로 창이 뜬다 / `contextIsolation`이 true, `nodeIntegration`이 false / `node_modules/`가 git에 포함되지 않는다.
    - 기술 스택 고정: Electron(`electron/`). MIG는 12-23 정오까지 못 끝나면 중단하고 마무리로 넘어간다(ORDER.md).
    - 서버 코드는 바꾸지 않는다(MIG 공통). 상태 변경·취소·영수증은 이관하지 않는다.
    - Node PATH 문제가 다시 나면 troubleshooting의 [HARNESS] Node 항목 참고.
  - 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
  - `/end` 전에는 실행 중인 WPF 앱과 서버를 닫는다(MSB3027, 포트).
