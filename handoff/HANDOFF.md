# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-21
- 마지막 작업: MIG-002 수정(리뷰 지적 반영) — Electron `getOrders()`가 `GET /orders` 응답도 `validateOrder`로 검증(배열 아니면 조회 실패, 잘못된 주문만 건너뜀, WPF `OrderApiClient`와 같은 규칙). 명세 v0.6(처리 문구만, 완료 기준 그대로). README 실행 방법을 한 줄씩으로(PowerShell 5.1 `&&` 미지원). 브랜치 `feature/MIG-002-fix`. verifier 1회 합격, 사람 확인 완료, end-check.sh 성공. 머지 후 develop → main PR을 한 번 더 만든다.
- 그 전 작업: README 작성(`README.md`), 브랜치 `feature/DOCS-readme`(PR #19), develop → main 반영(PR #20)
- 상태: 완료. 구성: 소개(개인 프로젝트·ESC/POS 바이트까지·AI 활용) → 두 화면 캡처 → 기술 스택 → mermaid 구조도 → 기능 표(45개 재확인 링크) → 이관 요약 → 문제 해결 사례 3개(CORS→IPC, CP949, 영수증 바이트 일치) → 실행 방법 → 개발 방식과 AI 활용 → 한계 → 문서 목록. verifier 1회차 실패(이관 범위를 넓게 읽히게 쓴 2곳) → 수정 → 2회차 합격. 사람 확인 완료. 회사명·개인정보 없음. end-check.sh 성공.
- 다음 작업: 이력서(ORDER.md 12-23 세 번째 항목), 12-24 최종 검토 후 지원. 시작 전에 `feature/DOCS-readme`를 develop으로 PR·머지하고, 제출용으로 develop → main PR도 필요하다(git 규칙: main은 제출용). 이력서는 저장소 밖 작업이라 /start 흐름이 맞지 않으면 그냥 대화로 진행해도 된다.
- 막힌 점: 없음
- 진행 원칙: 응답은 한국어로 한다(사용자 지시, 프로젝트 끝까지). 문체는 담백하게, 결론부터.
- 작업 환경: 회사는 Windows, 집은 macOS. macOS에서는 WPF를 빌드·실행할 수 없다(`build.sh`가 SKIP). MIG(Electron·Expo·TS)와 서버는 macOS에서 그대로 된다. macOS에서 처음 받으면 `server/`, `electron/`, `mobile/` 각각 `npm install`(electron은 iconv-lite 추가됨). WPF 확인과 README용 WPF 캡처는 Windows에서.

## 남은 일정 (12-21 기준, 예정보다 이틀 앞섬)
- 남은 것: MIG-002 수정 머지 후 develop → main 반영, 이력서, 12-24 최종 검토 후 지원. README는 12-21에 끝냈다.
- 리뷰에서 받은 나머지 제안: (1) 머지된 원격 `feature/*` 브랜치 정리 — 사람이 GitHub에서(AI는 `git push` 금지). 설정 "Automatically delete head branches"를 켜면 이후 자동. 로컬 브랜치는 `git branch -d`로 정리 가능(머지된 것만 지워짐). (2) 학습 로그를 자기 말로 다시 쓰기 — RT-001(Dispatcher), RT-002(재연결·백오프), RT-003(중복 방지), PRT-002(CP949), MIG-002(CORS→IPC) 다섯 개. 사람이 직접 한다.
- 이력서 메모: 개인 프로젝트임을 밝힌다. "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성". 근거로 쓸 수치·사실: 기능 16개(WPF 9, 이관 7), 완료 기준 45개 재확인, chaos 모드(중복·깨진 JSON·필드 누락)에서 두 앱 목록 일치, 두 앱 영수증 바이트 일치, 재연결·누락 동기화. 면접 설명 자료는 `docs/migration-analysis.md`와 README "문제 해결 사례". 사용자의 RN(Expo)·TS 실무 경험이 주된 근거이고 이 프로젝트는 공고 스택으로 직접 이관해 본 증거.
- 배경: 지원 공고가 TS, "Electron 기반 React Native", WPF 기능 이관(Socket·프린터), 기존 앱 분석을 요구한다. 사용자는 RN(Expo)·TS 실무 경험이 있고(이력서 주된 근거), 이 프로젝트는 "공고 스택으로 직접 이관해 본 증거". 이력서에는 개인 프로젝트임을 밝히고 "프린터 연동"이 아니라 "ESC/POS 출력 데이터 생성"으로 쓴다. 면접용 이관 설명 자료는 `docs/migration-analysis.md`.

## 실행 방법
- 배포용: `mobile/`에서 `npm run export:web` → `electron/`에서 `npm start` (`loadFile(mobile/dist/index.html)`). export를 안 하면 창이 하얗고 메인 로그에 `[window]` 안내.
- 개발: `mobile/`에서 `npm run web`(8081) + `electron/`에서 `npm run dev`(`--renderer-url=http://localhost:8081`). hot reload는 CSP에 막혀 있어 Ctrl+R(사람 결정).
- 렌더러 콘솔을 터미널에서 보려면 `electron/`에서 `npx electron . --enable-logging`.
- 실시간 확인: 서버 `node index.js --chaos --auto`. 서버를 Electron보다 먼저 켠다(재연결 없음).
- 영수증 비교: 서버를 새로 켠 뒤(주문 시각이 서버 시작 기준) 두 앱에서 같은 주문 생성 → 저장소 루트에서 `fc.exe /b wpf-app\CafeOrderManager\bin\Debug\output\receipt-1022.bin electron\output\receipt-1022.bin`.

## README 메모
- README를 고칠 때: 이관 범위는 `migration-analysis.md` 1절과 맞춘다(목록 표시만 이관, 필터·상세·상태 변경·재연결은 남김). "읽기 전용" 대신 "서버 데이터를 바꾸지 않는 기능"(영수증은 로컬 파일을 씀). 공개 저장소라 지원 회사 이름은 넣지 않는다.
- 캡처를 새로 찍을 때: Electron 화면의 영수증 저장 문구에 `C:\Users\<이름>\...` 경로가 나온다. 저장 전 화면을 찍거나 잘라 낸다. 가려진 창은 `CopyFromScreen` 대신 `PrintWindow`로.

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
