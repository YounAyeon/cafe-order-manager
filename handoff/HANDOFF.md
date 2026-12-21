# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: MIG-006 이관 분석 문서(`docs/migration-analysis.md`), 브랜치 `feature/MIG-006`
- 상태: 완료. 코드 변경 없음. verifier 1회차 합격(권장 1건 반영: 서버 라우트 목록 문구). 사람이 문서 확인. end-check.sh 성공.
- 다음 작업: MIG-007 영수증 데이터 생성 이관(선택). 시작 전에 MIG-006을 develop으로 PR·머지한다(base가 develop인지 확인). MIG-007을 하지 않기로 하면 바로 전체 기능 테스트로 넘어간다.
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. macOS에서 처음 받으면 `server/`, `electron/`, `mobile/` 각각 `npm install`. MIG-007 "WPF와 바이트 일치"와 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준)
- 12-21~22: MIG-007 영수증 이관(선택, 12-23 정오까지 안 끝나면 중단) → 전체 기능 테스트
- 12-23 오후: README(구조도, 기능 표, 문제 해결 사례, 실행 화면, AI 활용), 이력서. 비워 둔다.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다. 면접용 이관 설명 자료는 `docs/migration-analysis.md`.

## 실행 방법
- 배포용: `mobile/`에서 `npm run export:web` → `electron/`에서 `npm start` (`loadFile(mobile/dist/index.html)`). export를 안 하면 창이 하얗고 메인 로그에 `[window]` 안내.
- 개발: `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(`--renderer-url=http://localhost:8081`). hot reload는 CSP에 막혀 있어 Ctrl+R(사람 결정).
- 렌더러 콘솔을 터미널에서 보려면 `electron/`에서 `npx electron . --enable-logging`.
- 실시간 확인: 서버 `node index.js --chaos --auto`. 서버를 Electron보다 먼저 켠다(재연결 없음).

## MIG-007 준비
- 명세 완료 기준: 같은 주문으로 WPF와 신규 앱이 만든 파일이 바이트 단위로 같다 / 생성 로직이 메인 프로세스에 있고 화면은 IPC로 호출만 한다.
- 옮길 원본: `wpf-app/.../Services/ReceiptService.cs`(`Build`, `TwoColumns` 32칸, `_encoding.GetByteCount`로 폭 계산), `EscPos.cs`(명령 바이트). 가게명·시각 형식·합계 형식·여백 `0A`×3·자르기 `1D 56 00`까지 똑같아야 한다.
- /start에서 정할 것:
  - CP949 인코딩 방법: Node 기본 `TextEncoder`는 UTF-8만 된다. 후보 (a) `iconv-lite` 패키지 추가(새 의존성, 사람 승인 필요) (b) Electron 렌더러/Chromium `TextDecoder`는 디코딩만 되므로 인코딩에는 못 씀. 사실상 (a).
  - 시각 형식: WPF는 로컬 시각으로 포맷한다. TS에서 같은 문자열이 나오는지(타임존, 자리수) 확인.
  - 화면 호출 방법: RN 목록 행에 [영수증] 버튼을 둘지, 선택 후 버튼 하나를 둘지. 상태 조건(WPF는 접수·완료에서만 활성)도 맞출지.
  - 저장 위치: WPF는 exe 옆 `output/`. Electron은 `app.getPath` 또는 저장소 기준 `output/` 중 선택.
- 비교 방법: 같은 주문 번호로 두 앱에서 생성 → `fc /b`(Windows) 또는 `cmp`로 바이트 비교, `Format-Hex`로 hex 확인.
- 끝나면 `docs/migration-analysis.md` 1절 PRT-001·002 행과 3절 영수증 위험 행을 고친다.

## 메모
- MIG-004: Expo SDK 58, React 19.3, RN 0.88, `mobile/`의 TypeScript는 6.0.x(템플릿), `electron/`은 7.1.2. Electron 45.8.2에 Node 24.24.0 내장.
- MIG-005: Electron 기본 `WebSocket` 사용(`ws` 패키지 없음). GET 실패 상태에서 소켓 주문이 오면 오류 문구와 목록이 함께 보일 수 있음(가능성 낮음, 그대로 둠).
- MIG-006: 목업 서버에는 상태 변경 API가 없다(WPF 상태 변경은 앱 메모리에서만). 공존 위험으로 문서에 기록.
- `end-check.sh`가 `electron/`과 `mobile/`의 `npx --no-install tsc --noEmit`도 돌린다.
- npm 설치가 `ECONNRESET`으로 실패하면 다시 시도. 설치 실패 상태에서 `npx tsc`를 쓰면 엉뚱한 `tsc` 패키지를 받으려 한다(troubleshooting [MIG-003]).
- Windows 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
- 푸시는 사람이 한다(`.claude/settings.json`에 `git push` 금지).
- 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
- develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
- `/end` 전에는 실행 중인 WPF 앱, 서버, Electron, Expo 개발 서버를 닫는다(MSB3027, 포트).
