# 문제 해결 기록

README의 "문제 해결 사례"와 면접 답변의 재료가 된다. 직접 겪은 것만 적는다.

## 형식
```
### [기능ID] 제목
- 문제: 무슨 증상이 있었나
- 원인: 왜 그랬나
- 해결: 무엇을 바꿨나 (커밋 링크)
- 배운 점:
```

---

### [DOCS] PowerShell에서 `cd server && npm start`가 "'&&' 토큰은 이 버전에서 올바른 문 구분 기호가 아닙니다"
- 문제: 확인용으로 안내받은 `cd server && npm start`를 VS Code 터미널(Windows PowerShell)에 붙여 넣자 파서 오류가 났다. README 실행 방법도 같은 형식이었다.
- 원인: `&&`(앞 명령이 성공하면 다음 실행)는 bash와 PowerShell 7 이상의 문법이다. Windows에 기본으로 들어 있는 Windows PowerShell 5.1은 지원하지 않는다.
- 해결: README 실행 방법을 한 줄에 명령 하나씩 쓰도록 바꿨다(bash·PowerShell·macOS 터미널 모두 동작). PowerShell 5.1에서 이어 쓰려면 `cd server; npm start`(`;`는 앞 명령의 성공 여부와 관계없이 실행).
- 배운 점: 실행 방법을 쓸 때는 읽는 사람의 셸을 가정하지 않는다. Windows 사용자가 많은 환경이면 한 줄씩 쓰는 편이 안전하다.

### [MIG-007] PowerShell 스크립트(.ps1)에 쓴 한글 버튼 이름을 찾지 못함
- 문제: WPF 영수증을 UI 자동화로 만들려고 `.ps1`에 `'영수증 생성'` 버튼 이름을 적었는데, 같은 코드를 콘솔에 직접 치면 찾고 파일로 실행하면 못 찾았다.
- 원인: Windows PowerShell 5.1은 BOM 없는 UTF-8 파일을 시스템 ANSI 코드 페이지(CP949)로 읽는다. 파일 안 한글이 다른 글자로 바뀌어 이름이 일치하지 않았다. (같은 때 WPF 창이 최소화되어 좌표 -32000으로 클릭이 닿지 않는 문제도 겹쳤다.)
- 해결: `Get-Content -Raw -Encoding UTF8`로 읽어 실행(또는 파일을 BOM 있는 UTF-8로 저장). 창은 `ShowWindow(h, 9)`로 복원한 뒤 클릭.
- 배운 점: PRT-002와 같은 문제(인코딩을 모르고 읽으면 한글이 깨짐)가 도구 쪽에서도 생긴다. 한글이 들어간 스크립트는 인코딩을 명시한다.

### [MIG-003] `npx tsc`가 "This is not the tsc command you are looking for"
- 문제: `npm install --save-dev typescript`가 네트워크 끊김(`ECONNRESET`)으로 실패했는데, 이어서 실행한 `npx tsc --version`이 엉뚱한 `tsc@2.0.4` 패키지를 내려받으려 했다.
- 원인: `npx`는 로컬 `node_modules/.bin`에 명령이 없으면 같은 이름의 npm 패키지를 찾아 설치한다. TypeScript 컴파일러의 패키지 이름은 `typescript`이고, `tsc`라는 이름의 패키지는 전혀 다른(지원 종료된) 것이다. 설치가 실패해 로컬에 `tsc`가 없었기 때문에 생긴 일이다.
- 해결: `npm install --save-dev typescript`를 다시 실행해 설치했다(네트워크 끊김은 일시적). 이후 `npx tsc`는 로컬 TypeScript를 쓴다. `end-check.sh`에서는 `npx --no-install tsc`로 써서, 설치가 안 된 상태면 다른 패키지를 받지 않고 바로 실패하게 했다.
- 배운 점: `npx 명령`은 "로컬에 없으면 인터넷에서 받아 실행"이다. 설치 실패 뒤에는 `npx`를 쓰기 전에 설치부터 확인한다.

### [PRT-002] UTF-8로 만든 영수증의 한글이 CP949 프린터에서 깨짐
- 문제: PRT-001에서 UTF-8로 만든 `receipt-1023.bin`을 CP949로 읽으면(국내 영수증 프린터가 하는 일) 한글이 깨진다. `주문` → `二쇰Ц`, `카페라떼` → `移댄럹?쇰뼹`, `합계` → `?⑷퀎`. 영문과 숫자는 그대로 나온다.
- 원인: 같은 글자도 인코딩마다 바이트가 다르다. `주문`은 UTF-8로 `EC A3 BC EB AC B8`(한 글자 3바이트), CP949로 `C1 D6 B9 AE`(한 글자 2바이트)다. 프린터는 받은 바이트를 CP949 표에서 찾기 때문에 UTF-8 바이트를 엉뚱한 글자로 찍는다. 영문·숫자는 두 인코딩 모두 ASCII와 같아서 멀쩡하다.
- 해결: `App.xaml.cs`에서 `ReceiptService`에 넘기는 인코딩을 `Encoding.GetEncoding(949)`로 바꿨다. 다시 만든 파일은 `C1 D6 B9 AE 20 23 31 30 32 33`(`주문 #1023`)으로 시작하고 CP949로 읽으면 한글이 정상이다.
- 함께 고친 것: 오른쪽 정렬이 글자 수 기준이라 한글 줄이 밀렸다(프린터에서 한글은 두 칸). `TwoColumns`가 `_encoding.GetByteCount`로 폭을 계산하게 바꿔, `카페라떼 x1`(11바이트) + 공백 16 + `5,000`(5) = 32칸으로 맞췄다.
- 확인 방법: PowerShell에서 `[Text.Encoding]::GetEncoding(949).GetString([IO.File]::ReadAllBytes("<경로>"))`로 읽어 보고, `Format-Hex <경로>`로 바이트를 본다.
- 배운 점: 문자열은 인코딩을 정해야 바이트가 된다. 받는 쪽(프린터)이 쓰는 인코딩에 맞춰야 한다. CP949에 없는 글자(이모지 등)는 `?`로 바뀐다.

### [HARNESS] "WPF 앱(.NET Framework)" 템플릿이 보이지 않음
- 문제: 새 프로젝트를 만들 때 .NET Framework용 WPF 템플릿이 목록에 없었다.
- 원인: VS Code(C# Dev Kit)의 "새 .NET 프로젝트 만들기"에서 찾고 있었다. 이 메뉴는 .NET 6/8(SDK 스타일) 템플릿만 보여 준다.
- 해결: Visual Studio 2022에서 "WPF 앱(.NET Framework)" 템플릿으로 만들었다. 그래도 템플릿이 없을 때는 Visual Studio Installer에서 ".NET Framework 4.8 개발 도구"가 설치되어 있는지 확인한다.
- 배운 점: VS Code와 Visual Studio는 다른 도구다. 이름이 비슷한 "WPF 애플리케이션" 템플릿은 .NET 8용이다.

### [HARNESS] Node를 설치했는데 start-check에 "node 없음"으로 나옴
- 문제: Node v24를 설치한 뒤에도 `scripts/start-check.sh`가 node를 찾지 못했다.
- 원인: 설치 전에 열어 둔 터미널은 갱신되기 전의 PATH를 그대로 쓴다.
- 해결: 터미널이나 VS Code를 다시 열었다.
- 배운 점: 환경 변수는 프로세스가 시작될 때 복사된다. 도구를 설치한 뒤에는 셸을 새로 연다.
- 재발(SERVER): VS Code 터미널에서 `npm install`이 "'npm' 용어가 … 인식되지 않습니다"로 실패했다. 같은 원인이다. VS Code를 완전히 닫았다 열거나, 그 터미널에서 `$env:Path += ";C:\Program Files\nodejs"`를 실행한다. Reload Window로는 PATH가 다시 읽히지 않는다.
- 재발(MIG-002): 서버를 띄운 터미널과 다른 새 터미널에서 `electron/`의 `npm start`가 같은 오류로 실패했다. 같은 해결(`$env:Path += ";C:\Program Files\nodejs"`)로 실행했다. 새 터미널마다 다시 해야 하므로 VS Code를 완전히 다시 여는 것이 근본 해결이다.

### [RT-002] PR이 develop이 아니라 main으로 머지됨
- 문제: RT-002 PR(#6)이 main으로 머지되어 `origin/develop`은 RT-001에 머물러 있었다.
- 원인: 저장소 기본 브랜치가 main이라 GitHub에서 PR을 만들 때 base가 main으로 잡혔다.
- 해결: main이 develop보다 RT-002 머지 하나만 앞서 있는 것을 확인(`git log origin/develop..origin/main`)하고, develop을 fast-forward로 맞췄다(`git merge --ff-only origin/main` 후 `git push origin develop`). main을 되돌리지는 않았다. Revert는 나중에 develop → main 머지 때 RT-002가 빠지는 함정이 있고, force push는 원격 이력을 지운다.
- 배운 점: PR을 만들 때 base 드롭다운을 확인한다. 저장소 Settings → General → Default branch를 develop으로 바꾸면 기본값이 develop이 된다.

### [SERVER] 서버를 끈 뒤 다시 켜면 EADDRINUSE (4000 포트 사용 중)
- 문제: `npm start`로 띄운 서버를 끄고 `npm run start:chaos`로 다시 켜자 `listen EADDRINUSE :::4000`으로 바로 종료됐다.
- 원인: 서버를 강제 종료할 때 npm 프로세스만 끝나고, 그 아래에서 실행되던 `node index.js`가 혼자 남아 포트를 계속 잡고 있었다(Windows는 부모를 끝내도 자식이 같이 끝나지 않는다).
- 해결: `Get-NetTCPConnection -LocalPort 4000 -State Listen`으로 포트를 잡은 프로세스 번호를 찾고, 명령줄이 `node index.js`인 것을 확인한 뒤 `Stop-Process -Id <번호>`로 껐다. 터미널에서 `Ctrl+C`로 끄면 보통 생기지 않는다.
- 배운 점: EADDRINUSE는 코드 문제가 아니라 이미 누가 그 포트를 쓰고 있다는 뜻이다. 남은 프로세스부터 찾는다.

### [ORD-001] 파일을 옮긴 뒤 VS에서 "'MainWindow.xaml'을(를) 여는 동안 '<MiscFiles>'에서 오류"
- 문제: `MainWindow.xaml`을 `Views/`로 옮기자 Visual Studio가 0x80004005 오류를 냈다.
- 원인: VS가 옮기기 전 경로의 탭을 계속 열고 있었고, 바뀐 `.csproj`를 아직 다시 읽지 않았다(`<MiscFiles>`는 프로젝트에 속하지 않은 파일이라는 뜻).
- 해결: 그 탭을 닫고 솔루션을 닫았다가 다시 열었다. 그래도 안 되면 `wpf-app/.vs` 폴더를 지운다.
- 배운 점: 바깥(Claude Code, git)에서 파일을 옮기거나 `.csproj`를 고친 뒤에는 VS에서 솔루션을 다시 연다.

### [ORD-001] 빌드 오류 MSB3027 "CafeOrderManager.exe 파일이 다른 프로세스에서 사용 중"
- 문제: `scripts/end-check.sh` 빌드가 exe를 복사하지 못하고 실패했다.
- 원인: F5로 띄운 앱이 아직 실행 중이라 Windows가 `bin\Debug\CafeOrderManager.exe`를 잠그고 있었다. 컴파일 자체는 통과했다.
- 해결: 앱 창을 닫고(또는 VS에서 Shift+F5) 다시 빌드했다.
- 배운 점: 실행 중인 exe는 덮어쓸 수 없다. 빌드 오류 중 MSB3021/MSB3027은 코드 문제가 아니라 파일 잠금 문제다.

### [ORD-001] VS Code C# Dev Kit "프로젝트 구성을 검색할 수 없습니다"
- 문제: VS Code에서 C# 확장 오류 알림이 뜨고 언어 서버가 충돌했다.
- 원인: C# Dev Kit은 SDK 스타일 `.csproj`를 기준으로 동작해서, .NET Framework 4.8의 예전 형식 `.csproj`를 읽지 못한다.
- 해결: 역할을 나눴다. 편집·실행은 Visual Studio 2022, Claude Code·git은 VS Code에서 한다. 알림이 거슬리면 확장을 "사용 안 함(작업 영역)"으로 끈다. 빌드 확인은 `scripts/build.sh`(MSBuild)로 한다.
- 배운 점: 편집기 오류 표시와 실제 빌드 결과는 다를 수 있다. 판단은 MSBuild 결과로 한다.
