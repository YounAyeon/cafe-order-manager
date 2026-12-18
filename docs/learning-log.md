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

### [ORD-001] INotifyPropertyChanged와 ViewModelBase (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 바인딩된 화면은 `PropertyChanged` 이벤트를 받아야 다시 그려진다. ViewModel마다 같은 코드를 반복하지 않도록 `ViewModelBase`에 `OnPropertyChanged`와 `SetProperty`를 모았다. `[CallerMemberName]`을 쓰면 속성 이름을 문자열로 직접 쓰지 않아도 되어 오타가 나지 않는다.
- 다른 방법: CommunityToolkit.Mvvm의 `ObservableObject`와 `[ObservableProperty]`(소스 생성기)를 쓰는 방법이 있다. 이번에는 원리를 익히려고 직접 구현했다.
- 오류가 나면 볼 곳: 값이 바뀌었는데 화면이 그대로라면 setter가 `SetProperty`를 거치는지 본다. VS 출력 창의 `System.Windows.Data Error`에서 바인딩 경로 오타를 찾는다. 바인딩은 필드가 아니라 public **속성**만 찾는다.

### [ORD-001] ICommand와 RelayCommand (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 버튼 동작을 code-behind의 Click 핸들러 대신 ViewModel 메서드에 연결하려고 쓴다. `CanExecute`가 false면 버튼이 자동으로 비활성화된다.
- 다른 방법: `CanExecuteChanged`를 `CommandManager.RequerySuggested`에 맡기지 않고 `RaiseCanExecuteChanged()`를 직접 부르는 방식이 있다. 언제 다시 확인할지는 더 명확하지만 호출을 빠뜨리기 쉽다.
- 오류가 나면 볼 곳: 버튼이 계속 비활성이면 `canExecute` 조건을 본다. 눌러도 반응이 없으면 XAML의 `Command="{Binding ...}"` 이름을 확인한다.

### [ORD-001] ObservableCollection과 DataTemplate (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `ObservableCollection<T>`는 항목이 추가·삭제될 때 화면에 알려 준다. `List<T>`는 알리지 않아서, 나중에 RT-001로 주문이 들어와도 화면이 바뀌지 않는다. `DataTemplate`은 목록 한 줄을 어떻게 그릴지 정한다.
- 다른 방법: 정렬과 필터를 `ICollectionView`(`CollectionViewSource`)에 맡길 수 있다. ORD-001 2단계 필터 작업에서 비교한다.
- 오류가 나면 볼 곳: 순서가 틀리면 `MainViewModel`의 `OrderByDescending`을 본다. 목록이 비어 있으면 `DataContext`가 설정됐는지, `Orders`가 public get 속성인지 확인한다.

### [ORD-001] IValueConverter와 디자인 타임 DataContext (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: enum `Pending`을 "대기"로 바꾸는 표시 문구는 화면의 관심사라 View의 Converter에 둔다. Model은 화면 문구를 몰라도 된다. `d:DataContext`(`d:DesignInstance`)를 쓰면 실행하지 않아도 XAML 디자이너에 가짜 데이터가 보인다. 실행할 때는 무시된다.
- 다른 방법: Model이나 ViewModel에 `StatusText` 속성을 두는 방법, `DataTrigger`로 상태마다 문구를 지정하는 방법이 있다.
- 오류가 나면 볼 곳: Converter를 못 찾으면 `Window.Resources`의 `x:Key`와 `xmlns:conv` namespace를 본다. 디자이너에서는 보이는데 실행하면 안 보이면 code-behind의 `DataContext = new MainViewModel()`을 확인한다.
