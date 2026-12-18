# 학습 로그

기능을 만들 때마다 세 가지를 내 말로 적는다. 면접 준비 자료로 쓴다.

## 형식
```
### [기능ID] 배운 것 제목 (날짜)
- 왜 필요한가:
- 다른 방법:
- 오류가 나면 볼 곳:
```

---

### [HARNESS] WPF 앱(.NET Framework) 프로젝트 구조 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `.sln`(솔루션)은 여러 프로젝트를 묶는 상자이고, `.csproj`(프로젝트)는 실제로 빌드되는 단위다. 앱은 `App.xaml`의 `StartupUri="MainWindow.xaml"` 설정 때문에 MainWindow를 첫 창으로 연다. `MainWindow.xaml`(화면)과 `MainWindow.xaml.cs`(코드비하인드)는 partial 클래스 하나를 나눠 쓴 것이고, `InitializeComponent()`가 둘을 연결한다.
- 다른 방법: .NET 8용 "WPF 애플리케이션" 템플릿(SDK 스타일 csproj, `dotnet new wpf`)으로도 만들 수 있다. 이번에는 매장 PC 환경을 고려해 고정 스택인 .NET Framework 4.8을 썼다. `StartupUri` 대신 `App.xaml.cs`의 `OnStartup`에서 창을 직접 만들어 띄우는 방법도 있다. 나중에 DI를 쓰면 이 방식이 필요하다.
- 오류가 나면 볼 곳: `.csproj`의 `<TargetFrameworkVersion>`, `App.xaml`의 `StartupUri` 경로(창을 `Views/`로 옮기면 함께 고쳐야 함), 빌드 출력 창, `bash scripts/build.sh` 결과.

### [ORD-001] INotifyPropertyChanged (2026-12-18)
- 왜 필요한가:
- 다른 방법:
- 오류가 나면 볼 곳:
