# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: 전체 기능 테스트(`docs/test-report.md`, README용 캡처 `docs/images/` 3장), 브랜치 `feature/DOCS-test`
- 상태: 완료. 명세의 체크된 완료 기준 45개(ORD 9, RT 9, PRT 4, MIG 23) 모두 통과, 실패 0. 자동 확인(UI 자동화·CDP·서버 로그·`fc /b`) + ORD 7개는 사람이 직접 확인. verifier 합격(권장 3건 반영). 코드·명세 변경 없음. end-check.sh 성공.
- 다음 작업: README(ORDER.md 12-23 두 번째 항목). 시작 전에 `feature/DOCS-test`를 develop으로 PR·머지한다(base가 develop인지 확인). README는 기능 ID가 없으므로 `[DOCS]`로 진행.
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. macOS에서 처음 받으면 `server/`, `electron/`, `mobile/` 각각 `npm install`(electron은 iconv-lite 추가됨). WPF 확인과 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준, 예정보다 이틀 앞섬)
- 남은 것: README(구조도, 기능 표, 문제 해결 사례, 실행 화면, AI 활용), 이력서, 12-24 최종 검토 후 지원. README는 12-22에 앞당겨 할 수 있다. 12-23 오후는 이력서와 최종 점검용으로 비워 둔다.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다. 면접용 이관 설명 자료는 `docs/migration-analysis.md`.

## 실행 방법
- 배포용: `mobile/`에서 `npm run export:web` → `electron/`에서 `npm start` (`loadFile(mobile/dist/index.html)`). export를 안 하면 창이 하얗고 메인 로그에 `[window]` 안내.
- 개발: `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(`--renderer-url=http://localhost:8081`). hot reload는 CSP에 막혀 있어 Ctrl+R(사람 결정).
- 렌더러 콘솔을 터미널에서 보려면 `electron/`에서 `npx electron . --enable-logging`.
- 실시간 확인: 서버 `node index.js --chaos --auto`. 서버를 Electron보다 먼저 켠다(재연결 없음).
- 영수증 비교: 서버를 새로 켠 뒤(주문 시각이 서버 시작 기준) 두 앱에서 같은 주문 생성 → 저장소 루트에서 `fc.exe /b wpf-app\CafeOrderManager\bin\Debug\output\receipt-1022.bin electron\output\receipt-1022.bin`.

## README 준비
- 사용할 캡처(개인정보 없음 확인됨): `docs/images/wpf-main.png`(WPF 메인, 연결됨), `electron-rn-main.png`(Electron 안 RN 화면, 접수·완료에만 [영수증]), `wpf-electron-side-by-side.png`(같은 시점 두 화면). 영수증 hex는 이미지 대신 `test-report.md` PRT-001 행이나 `Format-Hex` 텍스트 블록으로.
- 새로 찍을 때 주의: Electron 화면의 영수증 저장 문구에 `C:\Users\<이름>\...` 경로가 나온다. 저장 전 화면을 찍거나 잘라 낸다. 가려진 창은 `CopyFromScreen` 대신 `PrintWindow`로.
- 문제 해결 사례 후보: CORS → IPC(MIG-002), CP949 vs UTF-8(PRT-002), 재연결·누락 동기화(RT-002), 바이트 일치를 위한 형식 맞추기(MIG-007).
- 근거 문서: 기능 표 → `03-feature-spec.md`, 테스트 → `test-report.md`, 이관 → `migration-analysis.md`, 구조도 → `architecture.md`의 mermaid. AI 활용은 git 규칙상 커밋 트레일러 대신 README에 밝힌다(하네스: AGENTS.md, /start·/impl·/end, verifier).

## 메모
- MIG-004: Expo SDK 58, React 19.3, RN 0.88, `mobile/`의 TypeScript는 6.0.x(템플릿), `electron/`은 7.1.2. Electron 45.8.2에 Node 24.24.0 내장.
- MIG-005: Electron 기본 `WebSocket` 사용(`ws` 패키지 없음). GET 실패 상태에서 소켓 주문이 오면 오류 문구와 목록이 함께 보일 수 있음(가능성 낮음, 그대로 둠).
- MIG-006: 목업 서버에는 상태 변경 API가 없다(WPF 상태 변경은 앱 메모리에서만).
- MIG-007: iconv-lite ^0.7.3. 확인하지 않은 차이 — CP949에 없는 글자의 대체 문자, 소수 금액 반올림(서버 가격은 정수라 영향 없음). 레이아웃을 바꾸면 C#·TS 두 파일을 함께 고친다.
- 테스트: WPF `ListBox`는 가상화되어 UI 자동화로 읽으면 화면 밖 항목이 빠진다(맨 위로 스크롤 후 읽기). 서버 `--chaos`는 자동 생성(10초)도 함께 켠다.
- Windows PowerShell 5.1에서 한글이 든 `.ps1`은 BOM 없는 UTF-8이면 깨진다(troubleshooting [MIG-007]).
- `end-check.sh`가 `electron/`과 `mobile/`의 `npx --no-install tsc --noEmit`도 돌린다.
- npm 설치가 `ECONNRESET`으로 실패하면 다시 시도. 설치 실패 상태에서 `npx tsc`를 쓰면 엉뚱한 `tsc` 패키지를 받으려 한다(troubleshooting [MIG-003]).
- Windows 터미널에서 `npm`을 인식하지 못하면 `$env:Path += ";C:\Program Files\nodejs"`(새 터미널마다) 또는 VS Code 완전 재시작.
- 푸시는 사람이 한다(`.claude/settings.json`에 `git push` 금지).
- 로컬 `main`은 원격과 이력이 다르다(`2f0e22c [HARNESS]`). 쓰지 않으면 그대로 둬도 된다.
- develop에서 `git pull --ff-only`가 실패하면 `git fetch` 후 `git merge --ff-only origin/develop`.
- `/end` 전에는 실행 중인 WPF 앱, 서버, Electron, Expo 개발 서버를 닫는다(MSB3027, 포트).
