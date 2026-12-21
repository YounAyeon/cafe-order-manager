# 전체 기능 테스트 결과

- 일시: 2026-12-21, Windows 11, develop `f12ba8d`(MIG-007 머지) 기준 브랜치 `feature/DOCS-test`
- 대상: `docs/spec/03-feature-spec.md`에서 체크된 완료 기준 전부(ORD·RT·PRT·MIG)
- 방법: **자동** = 스크립트로 실행·관찰(UI 자동화로 WPF 목록·상태 읽기, Chrome DevTools Protocol로 Electron 화면 읽기·클릭, 서버 로그, `fc /b`), **코드** = 소스 확인, **사람** = 직접 조작(2026-12-21, 체크리스트대로 확인 완료)
- 환경: 서버 `node index.js --chaos`(10초마다 자동 생성 + 중복·깨진 JSON·필드 누락 섞음), WPF `bin/Debug/CafeOrderManager.exe`, Electron `npx electron .`(mobile export 결과 `loadFile`)

## 요약
| 구분 | 기준 수 | 통과 | 실패 | 비고 |
|---|---|---|---|---|
| ORD (WPF 주문 관리) | 9 | 9 | 0 | 7개는 사람이 직접 조작해 확인 |
| RT (WPF 실시간) | 9 | 9 | 0 | |
| PRT (WPF 영수증) | 4 | 4 | 0 | |
| MIG (이관) | 23 | 23 | 0 | |

실패 항목: 없음. 캡처는 목록 비교 직후(자동 생성 1건 뒤)에 찍어 #1061까지 보인다.

## ORD
| ID | 완료 기준 | 방법 | 결과 | 근거 |
|---|---|---|---|---|
| ORD-001 | 가짜 주문 3건이 최신순으로 표시된다 | 사람 | 통과 | 현재는 서버 주문으로 대체됨. 자동: 서버 주문이 최신순(#1061 → #1022)으로 표시됨 |
| ORD-001 | 필터를 바꾸면 해당 상태만 보인다 | 사람 | 통과 | |
| ORD-001 | 주문을 선택하면 상세와 합계가 맞게 표시된다 | 사람 | 통과 | 캡처 `images/wpf-electron-side-by-side.png`의 #1023 상세(카페라떼 x1 5,000, 합계 5,000) |
| ORD-001 | code-behind에 로직이 없다 | 코드 | 통과 | `Views/MainWindow.xaml.cs`는 `InitializeComponent()`와 `DataContext` 설정뿐 |
| ORD-002 | 상태 변경이 바인딩으로 목록과 상세에 동시에 반영된다 | 사람 | 통과 | |
| ORD-002 | 순서를 건너뛰는 변경이 불가능하다 | 사람 | 통과 | |
| ORD-002 | `RelayCommand`의 `CanExecute`로 버튼이 활성/비활성된다 | 사람 | 통과 | 자동: 미선택 시 [접수]·[완료]·[취소]·[영수증 생성] 비활성(UI 자동화 `IsEnabled=False`), #1022·#1023 선택 시 [영수증 생성] 활성 |
| ORD-003 | 대기·접수 주문만 취소된다 | 사람 | 통과 | |
| ORD-003 | 확인 대화상자는 ViewModel이 직접 띄우지 않는다 | 코드·사람 | 통과 | `MainViewModel`은 `IDialogService.Confirm`만 호출, `ViewModels/`·`Models/`에 `MessageBox`·`System.Windows.Controls` 참조 없음 |

## RT
| ID | 완료 기준 | 방법 | 결과 | 근거 |
|---|---|---|---|---|
| RT-001 | 서버가 보낸 주문이 새로고침 없이 목록에 나타난다 | 자동 | 통과 | 자동 생성 주문 #1025~#1061이 WPF 목록 맨 위에 차례로 추가됨 |
| RT-001 | 수신 중에도 UI가 멈추지 않는다 | 자동 | 통과 | 수신 중 UI 자동화로 목록 읽기·스크롤·클릭·대화상자가 모두 응답 |
| RT-001 | 컬렉션 변경이 Dispatcher를 거친다 | 코드 | 통과 | `MainViewModel.RunOnUiThread`(`Application.Current.Dispatcher`) → `AddOrderIfNew` |
| RT-002 | 서버를 껐다 켜면 자동으로 다시 연결된다 | 자동 | 통과 | `POST /ws/disconnect?seconds=12` → 끊김 → 12초 뒤 서버 로그 `[ws] 연결됨`, WPF 상태 "연결됨" |
| RT-002 | 끊긴 동안 생성된 주문이 재연결 후 목록에 나타난다 | 자동 | 통과 | 끊긴 동안 생성된 #1035(수동 POST)·#1036(자동, 서버 로그 "0개 클라이언트에 전송")이 재연결 후 WPF 목록에 나타남 |
| RT-002 | 연결 상태 표시가 연결됨 / 재연결 중 / 끊김으로 바뀐다 | 자동 | 통과 | 50ms 간격 관찰: 0.0s 끊김 → 7.0s 재연결 중 → 7.1s 연결됨(연결 거부 6초) |
| RT-003 | 같은 주문을 두 번 받아도 목록에 한 번만 나타난다 (RT-002 동기화 포함) | 자동 | 통과 | 중복 전송 #1037·#1039·#1042·#1047·#1049·#1057, 재연결 동기화 후에도 WPF 목록 39건 = 고유 39건 |
| RT-004 | 서버가 깨진 JSON을 보내도 앱이 종료되지 않는다 | 자동 | 통과 | 깨진 JSON 4회 이후에도 WPF 실행 유지 |
| RT-004 | 이후 정상 메시지는 계속 수신된다 | 자동 | 통과 | 깨진 JSON·필드 누락(#9001~#9007, id 없음) 이후 주문 계속 수신, 목록에 #9xxx 없음 |

## PRT
| ID | 완료 기준 | 방법 | 결과 | 근거 |
|---|---|---|---|---|
| PRT-001 | 바이트 파일이 생성되고 hex로 확인했을 때 명령 순서가 맞다 | 자동 | 통과 | `receipt-1023.bin`: `1B 40` → `1B 61 01` → `1B 45 01` 가게명 → `1B 45 00` → 주문번호·시각 → `1B 61 00` → 메뉴 → `1B 45 01` 합계 `1B 45 00` → `0A 0A 0A` → `1D 56 00` |
| PRT-001 | 영수증 생성 로직이 Service에 있고 ViewModel은 호출만 한다 | 코드 | 통과 | `MainViewModel`은 `_receipt.Save(SelectedOrder)` 호출과 결과 안내만, 생성은 `Services/ReceiptService.Build` |
| PRT-002 | CP949로 디코딩하면 한글이 정상으로 읽힌다 | 자동 | 통과 | CP949 디코딩: "주문 #1023", "카페라떼 x1 … 5,000", "합계 … 5,000". UTF-8로 읽으면 같은 바이트가 깨짐 |
| PRT-002 | UTF-8과의 차이를 troubleshooting에 기록했다 | 문서 | 통과 | `troubleshooting.md` [PRT-002] |

## MIG
| ID | 완료 기준 | 방법 | 결과 | 근거 |
|---|---|---|---|---|
| MIG-001 | `npm install` 후 `npm start`로 창이 뜬다 | 자동 | 통과 | `electron/`에서 `npm install` 후 실행, "Cafe Order Manager" 창 |
| MIG-001 | `contextIsolation` true, `nodeIntegration` false | 코드 | 통과 | `electron/src/main.ts` `webPreferences` |
| MIG-001 | `node_modules/`가 git에 포함되지 않는다 | 자동 | 통과 | `git check-ignore`: `electron/node_modules`, `mobile/node_modules` 제외 |
| MIG-002 | 서버의 주문이 최신순으로 표시된다 | 자동 | 통과 | Electron 목록 #1060 → #1022 |
| MIG-002 | 서버가 꺼져 있어도 앱이 종료되지 않고 오류 문구가 보인다 | 자동 | 통과 | 서버 끈 상태로 실행: 창 유지, "서버에 연결할 수 없습니다. 서버를 켠 뒤 앱을 다시 실행해 주세요." |
| MIG-002 | 상태가 대기/접수/완료 한글로 표시된다 | 자동 | 통과 | 캡처 `images/electron-rn-main.png` |
| MIG-003 | `npx tsc --noEmit` 오류 0건 (strict) | 자동 | 통과 | `end-check.sh` Electron 타입 검사 |
| MIG-003 | `npm start`로 MIG-002 동작이 유지된다 | 자동 | 통과 | MIG-002 세 항목과 같음 |
| MIG-003 | `dist/`가 git에 포함되지 않는다 | 자동 | 통과 | `git check-ignore`: `electron/dist`, `mobile/dist` |
| MIG-004 | Electron 창 안 RN 화면에 최신순 목록 (`loadFile`) | 자동 | 통과 | `mobile/dist/index.html`을 `loadFile`, 캡처 `images/electron-rn-main.png` |
| MIG-004 | 서버가 꺼져 있어도 RN 화면에 오류 문구 | 자동 | 통과 | MIG-002와 같은 실행 |
| MIG-004 | `mobile/`에서 `npx tsc --noEmit` 오류 0건 | 자동 | 통과 | `end-check.sh` RN 타입 검사 |
| MIG-004 | `contextIsolation` true, `nodeIntegration` false 유지 | 코드 | 통과 | MIG-001과 같음 |
| MIG-005 | 서버가 보낸 주문이 새로고침 없이 목록 맨 위에 나타난다 | 자동 | 통과 | Electron 목록 맨 위에 새 주문 추가 |
| MIG-005 | 같은 주문을 두 번 받아도 한 번만 나타난다 | 자동 | 통과 | 렌더러 로그 `[order] 중복 주문 #1057 무시`, Electron 목록 39건 = 고유 39건 |
| MIG-005 | 깨진 JSON을 받아도 앱이 멈추지 않고 이후 메시지를 계속 받는다 | 자동 | 통과 | 메인 로그 `JSON 파싱 실패` ×2, 필드 누락 건너뜀 ×3 이후 계속 수신 |
| MIG-005 | 새 주문이 WPF와 신규 앱 두 화면에 모두 나타난다 | 자동 | 통과 | 같은 시점 두 목록 #1060~#1022 39건 완전히 같음, 캡처 `images/wpf-electron-side-by-side.png` |
| MIG-006 | WPF 기능 ID 전부(ORD·RT·PRT)에 대해 이관 여부, 신규 앱 대응 위치, 이관하지 않은 이유가 표로 있다 | 문서 | 통과 | `migration-analysis.md` 1절 |
| MIG-006 | 구조 비교 표(언어·UI 갱신 방식·실시간 수신·스레드 처리·외부 통신 위치)가 WPF와 신규 앱에 대해 있다 | 문서 | 통과 | 2절 |
| MIG-006 | 전환 순서와 그 이유, 공존 기간(WPF와 신규 앱 병행)의 위험과 대응이 적혀 있다 | 문서 | 통과 | 3절 |
| MIG-006 | 직접 겪은 이관 문제(CORS → IPC 등)가 근거와 함께 적혀 있다 | 문서 | 통과 | 4절 |
| MIG-007 | 같은 주문으로 WPF와 신규 앱이 만든 파일이 바이트 단위로 같다 | 자동 | 통과 | 두 앱 화면 버튼으로 #1022·#1023 생성 → `fc /b` "no differences encountered", SHA-256 같음(205바이트). 메뉴 2개·합계 14,500 경우는 MIG-007 구현 때 확인(238바이트 일치) |
| MIG-007 | 생성 로직이 메인 프로세스에 있고 화면은 IPC로 호출만 한다 | 코드·자동 | 통과 | `main.ts` `ipcMain.handle('receipt:save')` → `receipt.ts`. 대기 주문(#1024)에는 버튼 없음 |

## 확인된 예상 동작 (실패 아님)
- 신규 앱은 서버 연결이 끊기면 다시 연결하지 않는다(MIG-005 범위 밖, `migration-analysis.md` RT-002 행). 시험 중 끊긴 뒤 신규 앱 목록은 #1034에서 멈췄고, 다시 실행하자 GET으로 전체 목록이 맞춰졌다.

## 테스트 중 겪은 일 (앱 문제 아님)
- WPF 목록을 UI 자동화로 읽을 때 일부 주문이 빠져 보였다. 원인은 WPF `ListBox`의 가상화(화면에 보이는 항목만 UI 요소로 만듦)와, 앞선 클릭에서 목록을 아래로 스크롤해 둔 것. 맨 위로 스크롤한 뒤 다시 읽으니 전부 있었다.
- 창이 다른 창에 가려져 화면 복사(`CopyFromScreen`)에 엉뚱한 창이 찍혔다. 창 내용만 찍는 `PrintWindow`로 바꿨다.

## 캡처 (README용)
- `docs/images/wpf-main.png`: WPF 메인(연결됨)
- `docs/images/electron-rn-main.png`: Electron 안의 RN 화면(접수·완료에만 [영수증] 버튼)
- `docs/images/wpf-electron-side-by-side.png`: 같은 시점 두 화면
