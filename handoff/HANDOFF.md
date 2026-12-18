# 핸드오프

`/end`가 덮어쓰고, 다음 `/start`가 읽는다. 새 대화에서도 여기서 이어간다.

- 날짜: 2026-12-18
- 마지막 작업: HARNESS WPF 앱(.NET Framework 4.8) 프로젝트 생성, 빈 창 실행
- 상태: 완료 (build.sh 빌드 성공, TargetFrameworkVersion v4.8, bin/obj는 git에서 제외됨)
- 다음 작업: ORD-001 Model, ViewModelBase, RelayCommand, 가짜 주문 목록 바인딩
- 막힌 점: 없음
- 메모:
  - 구조: `wpf-app/wpf-app.sln` + `wpf-app/CafeOrderManager/`. 솔루션 이름은 wpf-app 그대로 둠(build.sh는 *.sln을 찾으므로 문제없음).
  - MainWindow는 아직 프로젝트 루트에 있다. ORD-001에서 `Views/`로 옮길 때 `App.xaml`의 StartupUri도 함께 고친다.
  - 작업 방식: 실행·디버깅·XAML 디자이너는 Visual Studio 2022, Claude Code와 git은 VS Code에서 한다.
  - 환경: Git 2.56.0, Node v24.19.0, VS Community 2022(.NET 데스크톱 개발).
