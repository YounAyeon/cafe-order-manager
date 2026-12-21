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

### [ORD-001] ICollectionView로 필터하기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 원본 `Orders`는 그대로 두고 "보이는 방식"만 바꾼다. `Filter` 조건을 바꾼 뒤 `Refresh()`를 부르면 목록이 다시 걸러진다. 나중에 RT-001로 `Orders`에 주문이 추가돼도 필터가 자동으로 적용된다.
- 다른 방법: 필터 결과를 담는 `ObservableCollection`을 하나 더 두고, 필터가 바뀔 때마다 Clear 후 다시 Add한다. 동작은 직관적이지만 원본과 결과를 항상 같이 갱신해야 해서 실시간 수신 때 누락되기 쉽다.
- 오류가 나면 볼 곳: 필터를 눌러도 그대로면 `ApplyFilter`의 `Refresh()`와 ListBox가 `OrdersView`를 바인딩하는지 본다. 정렬은 처음 데이터를 넣을 때만 적용했으므로, 새 주문은 `Insert(0, ...)`로 넣거나 `SortDescriptions`를 추가해야 최신순이 유지된다(RT-001).

### [ORD-001] Command + CommandParameter와 SelectedItem 바인딩 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 필터 버튼 4개를 `FilterCommand` 하나에 연결하고, 어떤 버튼인지는 `CommandParameter`(`{x:Static models:OrderStatus.Pending}`, 전체는 null)로 구분한다. `ListBox SelectedItem="{Binding SelectedOrder}"`는 선택을 ViewModel로 보내고, 상세 영역의 `DataContext="{Binding SelectedOrder}"` 덕분에 안쪽 바인딩을 `{Binding OrderNo}`처럼 짧게 쓸 수 있다.
- 다른 방법: 버튼마다 Command를 따로 만들 수 있다(중복이 생긴다). 필터를 `ComboBox`로 만들 수 있다(화면설계서와 모양이 다르다). 상세 영역을 `UserControl`로 분리할 수 있다.
- 오류가 나면 볼 곳: `InvalidCastException`이면 `CommandParameter`가 enum이 아니라 문자열로 넘어온 것이니 `x:Static`을 확인한다. 앱이 시작하자마자 첫 주문이 선택되면 `IsSynchronizedWithCurrentItem="False"`를 본다. 금액에 쉼표가 없으면 `StringFormat=N0`을 본다.

### [ORD-002] Model의 변경 알림과 상태 전이 규칙 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 목록과 상세가 같은 `Order` 객체를 바인딩하므로, `Order`가 `INotifyPropertyChanged`로 `Status` 변경을 알리면 두 곳이 함께 갱신된다. 전이 규칙(대기→접수→완료)은 `Order.CanChangeTo`/`ChangeStatus`에 두고 `Status` setter를 private으로 막았다. 버튼이든 나중의 실시간 수신이든 어떤 경로로도 순서를 건너뛸 수 없다.
- 다른 방법: `Order`를 감싸는 `OrderViewModel`이 알림을 보내게 하면 Model은 더 순수해지지만 클래스가 늘고 목록 타입이 바뀐다. 규칙을 ViewModel에만 두면 코드는 짧지만 다른 경로에서 규칙이 빠질 수 있다.
- 오류가 나면 볼 곳: 상태 글자가 안 바뀌면 `Status` setter의 `OnPropertyChanged()`를 본다. `InvalidOperationException`이 나면 메시지의 주문번호·상태로 어떤 호출이 규칙을 어겼는지 찾는다. 서버 JSON을 읽을 때(RT-001) 상태가 늘 대기로 나오면 private setter 때문이니 `[JsonConstructor]` 등으로 처리한다.

### [ORD-002] CanExecute와 버튼 활성화 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 버튼을 `Command`에 바인딩하면 WPF가 `CanExecute` 결과대로 버튼을 활성/비활성으로 바꾼다. 화면 코드에서 `IsEnabled`를 직접 다룰 필요가 없다. 상태를 바꾼 직후에는 `CommandManager.InvalidateRequerySuggested()`로 다시 계산을 요청해, 클릭이나 포커스 이동 없이도 버튼 상태가 바로 바뀌게 했다.
- 다른 방법: `RelayCommand`에 `RaiseCanExecuteChanged()`를 두고 필요한 때 직접 부르는 방식. 다시 계산하는 시점이 명확하지만 부르는 곳을 빠뜨리기 쉽다.
- 오류가 나면 볼 곳: 버튼이 늘 비활성이면 출력 창의 바인딩 오류를 본다. 버튼이 상세 영역(`DataContext=SelectedOrder`) 안에 있으면 `AcceptCommand`를 `Order`에서 찾게 되므로 위치를 확인한다.

### [ORD-003] IDialogService와 생성자 주입 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `MessageBox`는 화면 기술이라 ViewModel이 직접 부르면 레이어 규칙에 어긋나고, 테스트 중에 창이 떠서 멈춘다. ViewModel은 `IDialogService.Confirm`만 알고, 실제 구현(`MessageBoxDialogService`)은 View 쪽에서 생성자로 넘긴다. 테스트에서는 항상 예/아니오를 돌려주는 가짜 구현을 넘기면 된다.
- 다른 방법: ViewModel이 이벤트를 내보내고 View가 받아서 대화상자를 띄우는 방식, MVVM 라이브러리의 Messenger, DI 컨테이너(Microsoft.Extensions.DependencyInjection)로 조립하는 방식. 조립 위치를 `App.xaml.cs`의 `OnStartup`으로 옮기는 것도 가능하다(서비스가 늘어나면 고려).
- 오류가 나면 볼 곳: [취소]를 눌러도 창이 안 뜨면 code-behind가 `MessageBoxDialogService`를 넘기는지 본다(디자이너용 빈 생성자는 항상 아니오). 디자이너 미리보기가 안 나오면 매개변수 없는 생성자가 있는지 본다.

### [ORD-003] 상태 전이를 허용 목록으로 관리하기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `CanChangeTo`는 허용되는 변경만 나열하고 나머지는 모두 false다. 그래서 `Canceled`를 추가할 때 "취소된 주문은 다른 상태로 못 간다"를 따로 쓰지 않아도 자동으로 막혔다.
- 다른 방법: 금지되는 변경을 나열하는 방식은 상태가 늘 때마다 빠뜨리기 쉽다. 상태가 더 많아지면 `Dictionary<OrderStatus, OrderStatus[]>` 같은 전이 표로 데이터화한다.
- 오류가 나면 볼 곳: 버튼이 예상과 다르게 켜지면 `Order.CanChangeTo`의 switch 조건을 본다. 목록에 영어 상태명이 보이면 Converter의 `case`가 빠졌다.

### [SERVER] Express와 ws를 한 포트에서 같이 쓰기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `http.createServer(app)`로 만든 서버 하나를 Express(REST)와 `WebSocketServer({ server, path: '/ws' })`가 함께 쓴다. 클라이언트는 4000 포트 하나만 알면 `GET /orders`와 `ws://localhost:4000/ws`를 모두 쓸 수 있다. `POST /orders`나 자동 생성으로 주문을 만들면 `wss.clients`를 돌며 연결된 모든 클라이언트에 `order.created`를 보낸다(브로드캐스트).
- 다른 방법: REST와 WebSocket을 다른 포트로 띄울 수 있다(설정이 두 개가 된다). Socket.IO를 쓰면 재연결·방(room)이 내장돼 있지만, WPF 쪽 `ClientWebSocket`은 일반 WebSocket이라 Socket.IO 프로토콜과 맞지 않는다. 데이터는 DB 대신 메모리 배열에 두었다(범위 밖, 서버를 끄면 사라진다).
- 오류가 나면 볼 곳: 서버 콘솔의 `[ws] 연결됨`, `[order] #… 생성, N개 클라이언트에 전송`. N이 0이면 클라이언트가 연결되지 않은 것이다. `EADDRINUSE`면 남은 서버 프로세스를 찾는다(troubleshooting).

### [SERVER] since 동기화와 chaos 모드 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `GET /orders?since=<마지막 주문 시각>`은 연결이 끊긴 동안 놓친 주문만 돌려준다(RT-002). chaos 모드는 같은 주문을 두 번 보내거나(30%) 중간에서 잘린 JSON을 보내서(20%) RT-003·RT-004의 예외 처리를 실제로 시험할 수 있게 한다. 처음 데이터 시각은 고정값이 아니라 "서버 시작 기준 몇 분 전"이다. 고정값이면 그보다 이른 시간에 켰을 때 새 주문이 더 과거가 되어 최신순과 since가 어긋난다.
- 다른 방법: since 대신 마지막 주문 id(`?afterId=1024`)로 동기화할 수 있다. 시각 비교보다 단순하지만 명세(RT-002)가 시각 기준이다. chaos를 확률 대신 "N번째마다"로 정하면 결과가 매번 같아 테스트가 쉽다.
- 오류가 나면 볼 곳: since 결과가 비어 있으면 `+09:00`의 `+`가 URL에서 공백으로 바뀌었는지 본다. 클라이언트는 `%2B`로 인코딩하고(C#은 `Uri.EscapeDataString`), 서버는 공백을 `+`로 되돌린다. 시각을 읽지 못하면 400이 온다.

### [RT-001] async/await와 ClientWebSocket 수신 루프 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `ReceiveAsync`는 메시지가 올 때까지 기다린다. `await`로 기다리면 그동안 스레드를 붙잡지 않아서 UI가 멈추지 않는다. 메시지는 여러 조각으로 올 수 있으므로 `EndOfMessage`까지 모은 뒤 UTF-8로 바꾼다. 앱을 닫을 때는 `CancellationToken`을 취소해 루프를 멈춘다. `App.OnStartup`은 `RunAsync`를 await하지 않고 시작만 한다(창 띄우기가 연결을 기다리지 않게).
- 다른 방법: `Task.Run` 안에서 동기 방식으로 받는 방법(스레드 하나를 계속 점유한다). Socket.IO 같은 라이브러리(재연결 등이 내장, 대신 서버와 프로토콜을 맞춰야 한다).
- 오류가 나면 볼 곳: VS 출력 창(디버그)의 `[socket]` 줄. "연결 실패"면 서버가 켜져 있는지와 `App.xaml.cs`의 `ServerUrl`을 본다. 상단이 계속 "끊김"이면 서버를 먼저 켜고 앱을 다시 실행한다(재연결은 RT-002).

### [RT-001] 백그라운드 스레드와 Dispatcher (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `ConfigureAwait(false)` 때문에 수신 루프와 이벤트는 스레드풀(백그라운드)에서 실행된다. WPF에서 화면에 바인딩된 컬렉션·속성은 그것을 만든 UI 스레드만 바꿀 수 있어서, ViewModel은 `Application.Current.Dispatcher.Invoke(() => Orders.Insert(0, order))`로 UI 스레드에 일을 맡긴다(규칙 3). 앱이 이미 종료돼 `Application.Current`가 null이면 아무것도 하지 않는다.
- 다른 방법: 서비스가 `SynchronizationContext`를 저장해 UI 스레드로 `Post`하는 방법(ViewModel은 단순해지지만 서비스가 UI를 알게 된다). `BindingOperations.EnableCollectionSynchronization`으로 다른 스레드 변경을 허용하는 방법.
- 오류가 나면 볼 곳: `NotSupportedException`("이 형식의 CollectionView는 … 다른 스레드에서 변경을 지원하지 않습니다")이면 Dispatcher를 거치지 않은 경로가 있다. `Orders`를 바꾸는 곳을 모두 찾는다.

### [RT-001] DTO로 JSON 받기와 OnStartup 조립 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 서버 JSON(`id`, `qty`, `price`)과 Model(`OrderNo`, `Quantity`, `UnitPrice`)은 이름과 타입이 다르다. JSON 모양 그대로의 DTO로 받은 뒤 `ToOrder`에서 바꾸면 Model이 서버 형식을 몰라도 된다. `Order.Status`는 private set이라 `new Order(status)` 생성자로 넘긴다. 서비스·ViewModel·창은 `App.OnStartup`에서 한 번에 만들어 연결한다(그래서 `StartupUri`를 지웠다).
- 다른 방법: `Order`에 `[JsonProperty]`·`[JsonConstructor]`를 붙여 바로 역직렬화(클래스는 줄지만 Model이 Newtonsoft와 서버 형식에 묶인다). DI 컨테이너로 조립.
- 오류가 나면 볼 곳: 주문이 안 들어오면 출력 창의 "건너뜀" 줄과 원문 JSON을 본다. 시각이 9시간 어긋나면 `DateTimeOffset.LocalDateTime` 변환을 본다. 앱을 실행했는데 창이 안 뜨면 `OnStartup`의 `Show()`를 본다.

### [RT-002] 재시도 루프와 지수 백오프 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: `RunAsync`는 앱이 끝날 때까지 "연결 → 동기화 → 수신 → 끊김 → 대기"를 반복한다. 대기 시간은 실패할 때마다 두 배(1, 2, 4, 8, 16초)로 늘리고 30초에서 멈춘다. 서버가 오래 죽어 있을 때 요청을 퍼붓지 않기 위해서다. 한 번 연결에 성공하면 1초부터 다시 센다. `Task.Delay(delay, token)`에 토큰을 넘겨서 기다리는 중에 앱을 닫아도 바로 멈춘다. 상태는 기다리는 동안 "끊김", 시도하는 동안 "재연결 중"이다.
- 다른 방법: Polly 같은 재시도 라이브러리. 고정 간격 재시도(구현은 쉽지만 서버가 오래 꺼져 있으면 요청이 계속 쌓인다). 대기 시간에 무작위 값(jitter)을 더해 여러 클라이언트가 동시에 몰리지 않게 하는 방법.
- 오류가 나면 볼 곳: VS 출력 창의 `[socket] N초 후 다시 연결합니다` 줄. 간격이 안 늘어나면 `GetRetryDelay`와 `failures` 증가를, 앱을 닫아도 프로세스가 남으면 `Task.Delay`에 토큰을 넘겼는지 본다.

### [RT-002] HttpClient로 누락 주문 동기화 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 끊긴 동안 서버가 보낸 `order.created`는 받을 수 없으므로, 다시 연결되면 `GET /orders?since=<마지막 주문 시각>`으로 가져온다. 첫 연결은 since 없이 전체를 받아 처음 목록으로 쓴다. 시각은 밀리초와 시간대까지 보내고(`yyyy-MM-dd'T'HH:mm:ss.fffzzz`), `+09:00`의 `+`가 URL에서 공백이 되지 않게 `Uri.EscapeDataString`으로 `%2B` 인코딩한다. 서버는 최신순으로 주므로 오래된 것부터 알려서 `Insert(0)` 뒤에도 최신순이 유지되게 한다. `HttpClient`는 하나를 계속 쓴다(요청마다 만들면 소켓이 쌓인다).
- 다른 방법: 마지막 주문 id로 동기화(`afterId`). 동기화 중 들어온 소켓 메시지를 따로 모았다가 합치기(더 정확하지만 복잡하다).
- 오류가 나면 볼 곳: 출력 창의 `[socket] 동기화: since=…, N건`. 0건인데 빠진 주문이 있으면 브라우저로 같은 URL을 열어 본다. 400이면 시각 형식, `TaskCanceledException`이면 5초 시간 초과다. 앱 종료 취소와 시간 초과는 둘 다 `OperationCanceledException`이라 `when (token.IsCancellationRequested)`로 구분한다.

### [RT-003] 중복 방지와 멱등성 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 같은 주문은 두 경로로 다시 올 수 있다. 서버·네트워크가 같은 메시지를 두 번 보내는 경우(chaos 모드), 재연결 직후 동기화(GET)와 소켓 수신이 겹치는 경우. 주문번호로 한 번만 넣으면 같은 메시지를 몇 번 받아도 결과가 같다(멱등성). 두 경로 모두 `MainViewModel.AddOrderIfNew` 한 곳을 지나고, 이 메서드는 Dispatcher 안(UI 스레드)에서만 실행되므로 "있는지 확인 → 추가" 사이에 다른 스레드가 끼어들 수 없다(경쟁 상태 없음).
- 다른 방법: `HashSet<int>`로 번호를 따로 관리하면 검사가 O(1)이지만 `Orders`와 항상 맞춰야 한다(지금은 수백 건이라 `Any`로 충분). 서비스에서 걸러내는 방법(ViewModel은 단순해지지만 목록에 무엇이 있는지는 ViewModel이 가장 잘 안다). 서버가 메시지마다 고유 번호를 붙이고 클라이언트가 확인하는 방법.
- 오류가 나면 볼 곳: VS 출력 창(보기 → 출력, "디버그")의 `[order] 중복 주문 #N 무시`. 서버 콘솔의 `[chaos] 주문 #N 중복 전송`과 짝이 맞아야 한다. 새 주문이 안 들어오면 서버를 재시작해 번호가 1025부터 다시 매겨진 것은 아닌지 본다(목업 서버 한계). 출력 창의 `예외 발생: JsonReaderException`은 catch가 잡기 전의 알림이라 문제가 아니다.

### [RT-004] 신뢰할 수 없는 입력 검증하기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 형식이 맞는 JSON이어도 내용이 틀릴 수 있다. `createdAt`이 없으면 `DateTimeOffset`은 0001-01-01로 조용히 채워지고, `status`가 `"1"`이면 `Enum.Parse`가 숫자로 받아들인다. 그래서 파싱과 검증을 나눴다. `OrderDto.Validate()`가 사유 문구를 돌려주고(문제 없으면 null), `ToOrder()`는 통과한 값만 받는다. `CreatedAt`을 `DateTimeOffset?`로 바꿔 "값 없음"을 null로 구분하고, `int.TryParse`와 `Enum.IsDefined(typeof(OrderStatus), 문자열)`(정의된 이름인지, 대소문자 구분)로 확인한다. 기준은 서버의 POST 검증과 같게 맞췄다.
- 다른 방법: `[JsonProperty(Required = Required.Always)]`(누락은 잡지만 qty 범위 같은 값 검사는 따로 필요). JSON Schema 검증, FluentValidation 같은 라이브러리(기술 스택 밖). 예외로 알리기(`ToOrder`가 던지고 잡기) — 잘못된 입력은 예상된 일이라 예외보다 반환값이 맞다.
- 오류가 나면 볼 곳: VS 출력 창의 `[socket] 필수 필드 문제로 건너뜀: (사유)`. 정상 주문이 걸러지면 사유를 보고 서버가 보낸 값과 비교한다(status는 대소문자 구분). 목록에 #9xxx가 보이면 chaos 모드의 필드 누락 메시지가 검증을 통과한 것이다.

### [RT-004] 예외를 어디서 잡을까: 안전망 두 겹 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 알려진 예외 4종류만 잡던 때는 `"items":[null]`의 `NullReferenceException`이 루프 밖으로 나가 수신이 아무 표시 없이 멈출 수 있었다. 메시지 단위(`HandleMessage`)에서 모든 예외를 잡으면 그 메시지만 버리고 수신을 계속하고, 연결 단위(`ConnectAndReceiveAsync`)에서 잡으면 재연결 루프가 다시 시도한다. 단 앱 종료 취소(`OperationCanceledException`)는 `when` 필터로 제외해 위로 보낸다(삼키면 앱을 닫아도 루프가 돈다). 동기화 응답은 잘못된 주문만 건너뛴다(전체를 실패로 하면 같은 응답이 올 때마다 연결에 실패한다).
- 다른 방법: 알려진 예외만 계속 추가하기(빠뜨린 하나가 수신 전체를 멈춘다). 모든 곳에서 다 잡기(진짜 버그가 묻힌다) — 그래서 안전망 로그에는 `ex.Message`가 아니라 스택 트레이스가 있는 `ex` 전체를 남긴다.
- 오류가 나면 볼 곳: 출력 창의 `메시지 처리 중 예상하지 못한 오류`, `예상하지 못한 오류, 다시 연결합니다`. 이 줄이 보이면 검증이 놓친 경우가 있다는 뜻이니 스택 트레이스를 보고 `Validate`에 규칙을 추가한다. `예외 발생: JsonReaderException`은 catch 전의 알림이라 문제가 아니다.

### [PRT-001] ESC/POS 명령과 바이트 쌓기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 영수증 프린터는 텍스트 사이에 끼운 명령 바이트로 굵게·정렬·자르기를 바꾼다(ESC = `0x1B`, GS = `0x1D`). 초기화 `1B 40`을 맨 앞에, 자르기 `1D 56 00`을 맨 끝에 두고, 굵게 `1B 45 01/00`과 정렬 `1B 61 01/00`은 켜고 끄는 짝을 맞춘다. 명령을 `EscPos`에 이름 붙인 상수로 모아 `BoldOn`처럼 읽히게 했고, `MemoryStream`에 명령과 `Encoding.GetBytes(텍스트)`를 차례로 써서 `byte[]`를 만든다. `Build`(바이트 만들기)와 `Save`(파일 쓰기)를 나눠 바이트를 따로 확인하기 쉽게 했다. 인코딩은 생성자로 받아 PRT-002에서 넘기는 값만 바꾸면 된다.
- 다른 방법: ESCPOS_NET 같은 라이브러리(기술 스택 밖, 바이트를 직접 다뤄 보는 것이 목표). `List<byte>`에 `AddRange`로 쌓기. 레이아웃을 템플릿 문자열로 만들고 마지막에 한 번에 인코딩하기(명령 바이트를 끼우기가 불편하다).
- 오류가 나면 볼 곳: PowerShell `Format-Hex 파일`로 바이트 순서를 본다. 맨 앞 `1B 40`, 맨 끝 `1D 56 00`이 아니면 `Build`의 순서를 본다. 굵게가 끝까지 이어지면 `BoldOff`가 빠졌다. 금액에 쉼표가 없으면 `N0` 서식, 한글 줄 정렬이 어긋나면 글자 수 기준 정렬(PRT-002)을 본다.

### [PRT-001] 버튼 활성 조건과 Service 호출만 하는 ViewModel (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 완료 기준이 "생성 로직은 Service, ViewModel은 호출만"이다. `CreateReceipt`는 `_receipt.Save()`를 부르고 결과를 `IDialogService.Inform`으로 알리기만 한다. 버튼을 켜는 조건(접수·완료, 취소 제외)은 화면 상태 판단이라 ViewModel의 `CanCreateReceipt`에 둔다. 파일 저장 실패(권한, 잠금)는 예상 가능한 오류라 `IOException`/`UnauthorizedAccessException`만 잡아 `ShowError`로 보여 준다.
- 다른 방법: 결과를 대화상자 대신 상태 표시줄 문구로 보여 주기(화면설계에 없는 요소가 늘어난다). 저장을 async로(수백 바이트라 필요 없다).
- 오류가 나면 볼 곳: 버튼이 늘 비활성이면 `App.xaml.cs`에서 `ReceiptService`를 넘겼는지(null이면 비활성). 파일 위치는 대화상자의 경로(VS 실행 시 `bin\Debug\output\`).

### [PRT-002] 문자열과 바이트 사이의 인코딩: CP949 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: C# `string`은 글자이고, 프린터에 보내는 것은 바이트다. 글자를 바이트로 바꾸는 규칙이 인코딩이고, 받는 쪽과 같은 규칙을 써야 한다. 국내 영수증 프린터는 CP949로 읽으므로 `Encoding.GetEncoding(949)`를 쓴다. `주문`은 UTF-8로 6바이트(`EC A3 BC EB AC B8`), CP949로 4바이트(`C1 D6 B9 AE`)다. UTF-8 바이트를 CP949로 읽으면 `二쇰Ц`처럼 깨진다. 영문·숫자는 두 인코딩 모두 ASCII와 같아서 멀쩡하다. 인코딩을 생성자로 주입해 둔 덕분에 `App.xaml.cs` 한 줄만 바꿨다.
- 다른 방법: 프린터에 코드 페이지를 바꾸는 명령을 보내기(기종마다 명령이 다르다). UTF-8을 지원하는 프린터 쓰기(국내 매장 기종은 드물다). 정렬 폭은 한글 범위를 직접 판별하는 함수로 셀 수도 있지만, `_encoding.GetByteCount`가 CP949에서 한글 2·영문 1을 돌려주므로 그대로 인쇄 칸 수로 쓴다.
- 오류가 나면 볼 곳: `[Text.Encoding]::GetEncoding(949).GetString([IO.File]::ReadAllBytes(경로))`로 읽어 본다. 한글이 깨지면 `App.xaml.cs`에서 넘긴 인코딩을 본다. `?`가 보이면 CP949에 없는 글자(이모지 등)다. 정렬이 어긋나면 `TwoColumns`의 바이트 계산을 본다. .NET 6 이상으로 옮기면 `GetEncoding(949)`가 `NotSupportedException`을 내므로 `CodePagesEncodingProvider`를 먼저 등록해야 한다.

### [MIG-001] Electron의 두 프로세스와 보안 기본값 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: Electron 앱은 두 종류의 프로세스로 나뉜다. 메인 프로세스(`main.js`)는 Node에서 돌며 창을 만들고, 렌더러(`index.html`)는 창 안의 웹 페이지다. WPF로 치면 `App.OnStartup`이 창을 띄우는 쪽, XAML 화면이 렌더러에 가깝다. `contextIsolation: true`, `nodeIntegration: false`는 렌더러가 `require`·`fs` 같은 Node 기능을 못 쓰게 막아, 화면에 들어온 데이터(서버가 보낸 주문 등)가 PC 권한을 얻지 못하게 한다. 둘 다 기본값이지만 완료 기준이라 코드에 적었다. CSP 메타 태그는 페이지가 불러올 수 있는 곳을 자기 파일과 목업 서버로 제한한다.
- 다른 방법: Electron Forge 템플릿(패키징·배포까지 만들어 주지만 범위 밖이고 파일이 많다). 렌더러에 Node 기능이 필요하면 preload + `contextBridge`로 필요한 함수만 연다(이번엔 `fetch`/`WebSocket`만 쓰므로 불필요). CSP는 메인 프로세스에서 응답 헤더로 붙일 수도 있다.
- 오류가 나면 볼 곳: 창이 안 뜨면 `npm start`를 실행한 터미널(메인 프로세스 로그). 화면이 비면 개발자 도구(Ctrl+Shift+I) Console. 서버 연결이 막히면 Console의 "Refused to connect ... Content Security Policy"와 `connect-src` 주소·포트. `npm`을 인식하지 못하면 troubleshooting의 Node PATH 항목.

### [MIG-002] CORS를 피해 메인 프로세스에서 조회하고 IPC로 넘기기 (2026-12-18)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 브라우저(렌더러)는 페이지 출처와 다른 서버로 요청할 때 서버가 `Access-Control-Allow-Origin` 헤더로 허락해야 응답을 보여 준다(CORS). 렌더러는 `file://`, 서버는 `http://localhost:4000`이라 출처가 다르고, 목업 서버에는 그 헤더가 없다. 메인 프로세스는 Node라서 이 제한이 없으므로 여기서 `fetch`하고, `ipcMain.handle('orders:get')` ↔ `ipcRenderer.invoke('orders:get')`로 결과를 넘긴다. preload의 `contextBridge.exposeInMainWorld`는 렌더러에 `window.orderApi.getOrders` 하나만 공개한다. WPF로 치면 ViewModel(렌더러)이 Service 인터페이스(`orderApi`)만 알고 실제 통신은 Service(메인)가 하는 구조와 비슷하다.
- 다른 방법: 서버에 CORS 헤더 추가(명세상 서버 변경 금지). 메인에서 `session.webRequest`로 응답 헤더를 덧붙이기(보안 규칙 우회라 설명이 어색). `nodeIntegration: true`로 렌더러에서 Node 쓰기(서버 데이터가 PC 권한을 얻을 수 있어 위험).
- 오류가 나면 볼 곳: `npm start` 터미널의 `[orders] 주문 목록을 가져오지 못함:`(`ECONNREFUSED`면 서버 꺼짐, `HTTP 4xx/5xx`면 서버 응답). 개발자 도구 Console의 `window.orderApi is undefined`(preload 경로·오류). 상태가 영문으로 보이면 `STATUS_TEXT`에 없는 값. 서버 문자열은 `innerHTML`이 아니라 `textContent`로 넣어야 HTML로 해석되지 않는다.

### [MIG-003] JavaScript를 TypeScript(strict)로 옮기기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 메인·preload·렌더러가 IPC로 주고받는 주문의 모양을 컴파일 시점에 맞추기 위해서다. `src/types.d.ts`에 `Order`, `OrderStatus`(`'Pending' | 'Accepted' | 'Completed' | 'Canceled'`), `OrderApi`를 한 번 정의하고 세 파일이 같이 쓴다(WPF의 `Models/Order.cs` 역할). `strict`가 잡아 준 것: `getElementById`의 `null` 가능성(`requireElement`로 처리), 타입 없는 매개변수(암시적 `any`), `catch (err)`의 `unknown`(`instanceof Error` 확인 후 `message`). `STATUS_TEXT: Record<OrderStatus, string>`은 상태가 늘면 번역 누락을 컴파일 오류로 알려 준다(C# `switch`에서 enum 값을 빠뜨리는 실수를 막는 셈).
- 다른 방법: 공유 타입을 `export`/`import`하는 방식이 일반적이지만, `<script>`로 읽는 렌더러에 `import`를 쓰면 commonjs 컴파일 결과에 `exports`가 붙어 브라우저에서 "exports is not defined"가 난다. 그래서 `import`/`export` 없는 `.d.ts`(전역 선언)를 썼다. JS 그대로 `// @ts-check` + JSDoc으로 검사만 받는 방법, esbuild/vite로 번들링하는 방법도 있다.
- 오류가 나면 볼 곳: `npm run typecheck`(파일·줄·오류 코드). 창이 하얗면 `dist/`가 생겼는지와 `package.json`의 `main`(`dist/main.js`), `index.html`의 `dist/renderer.js` 경로. `res.json()`·`ipcRenderer.invoke`는 `any`라 `as Order[]`로 "믿는" 지점이고 실제 값 검증은 아니다(MIG-005에서 WebSocket 메시지는 검증 필요). preload 컴파일 결과의 `exports` 코드는 Electron 샌드박스에서 동작함을 실행으로 확인했다.

### [MIG-004] React Native(Expo web) 화면을 Electron 창에 띄우기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 공고의 "Electron 기반 React Native" 구조다. RN 컴포넌트(`View`, `Text`, `FlatList`)를 react-native-web이 DOM으로 바꿔 그리고, Expo가 그 결과를 정적 파일(`npx expo export -p web` → `dist/`)로 만든다. Electron 메인 프로세스는 그 `index.html`을 `loadFile`로 연다. 화면은 RN, 창·IPC·서버 통신은 Electron이 맡는다. WPF로 치면 XAML(View)만 RN으로 바꾸고 Service 역할(메인 프로세스)은 그대로 둔 셈이다. 막힐 줄 알았던 `file://` 경로 문제는 `app.json`의 `experiments.baseUrl: "."` 한 줄로 해결됐다(`/_expo/...` → `./_expo/...`).
- 다른 방법: 사용자 정의 프로토콜(`protocol.handle('app', ...)`)로 `dist/`를 서빙(경로 문제를 근본적으로 피하지만 코드가 늘고 명세의 `loadFile`과 달라짐). react-native-windows/macos로 네이티브 데스크톱 앱(Electron 없이, 공고 구조와 다름). 화면 상태를 boolean 여러 개 대신 `loading | loaded | error` 유니온으로 둔 것은 "오류인데 목록도 보이는" 모순 상태를 타입으로 막기 위해서다.
- CSP 판단: react-native-web은 실행 중에 `<style>`을 만들어 스타일을 넣으므로 `style-src 'unsafe-inline'`이 필요하다. `script-src`는 `'self'`로 유지했다(스크립트 주입이 스타일 주입보다 훨씬 위험). 개발 모드 hot reload(`ws://localhost:8081`)는 배포용 CSP를 넓히지 않으려고 막아 두고 Ctrl+R로 새로고침한다.
- 오류가 나면 볼 곳: 창이 하얗면 `mobile/dist/index.html`이 있는지(메인 로그의 `[window]` 안내, 먼저 `npm run export:web`)와 `<script src>`가 `./`로 시작하는지. "Electron 앱에서 실행해 주세요"가 보이면 preload가 없는 상태(브라우저 단독 실행). 렌더러 콘솔(CSP 위반 포함)은 `npx electron . --enable-logging`으로 터미널에서 본다. 타입은 `mobile/`에서 `npm run typecheck`. Expo 템플릿이 만든 `AGENTS.md`(Expo Router 권장)와 `.claude/settings.json`(Claude 플러그인)은 프로젝트 규칙·승인과 맞지 않아 지웠다.

### [MIG-005] WebSocket 실시간 수신을 메인 프로세스 + IPC로 옮기기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: WPF의 `OrderSocketService` + `MainViewModel.AddOrderIfNew`가 하던 일을 Electron·RN으로 옮긴 것이다. 메인 프로세스가 연결하고 메시지를 검증한 뒤, 통과한 주문만 IPC 이벤트(`webContents.send`)로 화면에 보낸다. 서버 값은 `JSON.parse` 결과를 `unknown`으로 받아 필드를 하나씩 확인한 뒤에야 `Order`로 쓴다(`as Order`는 "믿는" 것이지 검증이 아니다). 잘못된 메시지는 예상되는 일이라 예외 대신 `{ ok: false, reason }` 결과로 돌려준다. 화면 쪽 `useOrders` 훅은 구독 먼저 → GET 순서로 사이에 온 주문을 놓치지 않고, `knownIds` ref로 중복을 거른다. `onOrderCreated`가 해제 함수를 돌려주는 이유는 `useEffect` cleanup에서 리스너를 지우지 않으면 같은 주문을 여러 번 처리하기 때문이다. `types.d.ts`에 메서드를 먼저 추가하자 preload에서 "속성이 없다" 오류가 나서, 공유 타입이 구현 누락을 잡아 주는 것을 직접 봤다.
- 다른 방법: 렌더러(RN)에서 `new WebSocket`으로 직접 연결(WebSocket에는 CORS가 없어 가능, 코드가 짧지만 통신 코드가 두 곳으로 나뉜다). 검증에 zod 같은 스키마 라이브러리 사용(짧지만 의존성 추가). 상태를 Zustand나 `useReducer`로 관리(화면 하나라 훅으로 충분). 재연결(지수 백오프)은 명세 밖이라 넣지 않았다.
- 오류가 나면 볼 곳: 메인 터미널의 `[socket] 연결됨`(없으면 서버 확인), `[socket] 메시지를 건너뜀: (사유)`(정상 주문이 걸러지면 사유와 서버가 보낸 값 비교), `[socket] 연결 끊김`(재연결 없음, 앱 재실행). 렌더러 콘솔의 `[order] 중복 주문 #N 무시`는 `npx electron . --enable-logging`으로 터미널에서 본다.

### [MIG-006] 이관 분석 문서 쓰기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 이관은 코드를 옮기는 것만이 아니라 "무엇을 옮기고 무엇을 남겼는지, 왜 그 순서인지"를 설명할 수 있어야 한다. 기능 ID별 표로 정리하니 이관하지 않은 부분(필터·상세, 상태 변경, 재연결)이 빠짐없이 드러났다. 가장 중요한 구조 차이는 스레드다. WPF는 백그라운드 수신 스레드 → `Dispatcher` → UI 스레드, Electron은 각 프로세스가 단일 스레드 이벤트 루프라 `Dispatcher`가 없고 대신 프로세스 경계를 IPC로 넘는다. 순서 원칙은 "읽기 → 쓰기, 기능 단위로 하나씩 교체(스트랭글러 방식)": 서버에 쓰지 않는 기능부터 옮기면 실패해도 데이터가 망가지지 않고, 두 앱을 같은 서버로 나란히 비교할 수 있다. 쓰면서 목업 서버에 상태 변경 API가 없다는 것(WPF 상태 변경은 앱 메모리에서만 반영)을 확인했고, 이것이 공존 기간의 위험(신규 앱 상태가 오래된 값)으로 이어졌다.
- 다른 방법: 한 번에 전체를 바꾸는 빅뱅 전환(공존 위험은 없지만 실패하면 되돌리기 어렵다). 화면 단위가 아니라 계층 단위로 옮기기(먼저 서버 통신만 공용 모듈로 빼기 등, WPF·Electron 언어가 달라 이 프로젝트에선 어렵다).
- 오류가 나면 볼 곳: 문서 주장이 코드와 어긋나면 표에 적은 파일·함수 이름과 커밋 해시로 찾아 확인한다. MIG-007을 하면 1절 PRT 두 행과 3절 영수증 위험 행을 고친다.

### [MIG-007] 영수증 ESC/POS + CP949를 TypeScript로 옮기기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: 공고의 "프린터 기능 이관"에 해당한다. WPF `ReceiptService`를 메인 프로세스 TS로 옮기고 화면은 IPC로 호출만 한다. 정답이 분명한 이관이다: 같은 주문이면 바이트가 같아야 한다. 맞추면서 배운 것: (1) Node `Buffer`는 C# `byte[]`, 조각을 모아 `Buffer.concat`은 `MemoryStream`과 같은 역할. (2) Node 기본 `TextEncoder`는 UTF-8만 되어 CP949는 `iconv-lite`가 필요했다. (3) 오른쪽 정렬 폭은 `string.length`(UTF-16 글자 수)가 아니라 CP949 바이트 수로 계산해야 한다("바닐라라떼"는 5글자지만 10칸). (4) 작은 형식 차이도 바이트를 바꾼다: 시각(로컬, 두 자리 채움), 천 단위 쉼표, 주문번호(WPF는 int로 바꿔 찍음). (5) 렌더러가 보낸 주문도 메인에서 다시 검증한다. id가 파일 이름에 들어가므로 숫자만 허용하는 검증이 `../` 경로 조작도 막는다.
- 다른 방법: 화면은 주문 ID만 보내고 메인이 서버에서 다시 조회(더 안전, 요청 1회 추가). ESC/POS 라이브러리(`escpos` 등)는 프린터 연결까지 포함하고 바이트를 세밀하게 통제하기 어렵다. 시각 형식을 `toLocaleString`·date-fns로(로캘 따라 결과가 바뀔 수 있어 직접 조립). 레이아웃을 한 곳(예: 템플릿 JSON)에 두고 두 앱이 읽게 하면 중복이 줄지만 이번 범위를 넘는다.
- 오류가 나면 볼 곳: 바이트가 다르면 `Format-Hex`로 두 파일을 열어 처음 달라지는 위치를 본다. 시각 줄이면 타임존, 메뉴 줄이면 공백 수(폭 계산), 한글이면 인코딩. 화면에 빨간 문구가 뜨면 메인에서 던진 오류(`Error invoking remote method 'receipt:save': ...`), 메인 터미널의 `[receipt] 저장:` 로그.

### [MIG-002 fix] REST 응답도 실시간 메시지와 같은 규칙으로 검증하기 (2026-12-21)
> 초안. 내 말로 고쳐 쓸 것.
- 왜 필요한가: MIG-005에서 WebSocket 메시지는 `validateOrder`로 검증했지만 `GET /orders` 응답은 `as Order[]`로 그대로 믿고 있었다. 같은 서버에서 오는 같은 모양의 데이터인데 경로에 따라 규칙이 달랐고, WPF는 `OrderApiClient`에서 REST 응답도 `Validate`로 거른다. 응답을 `unknown`으로 받아 배열인지 확인하고(아니면 조회 실패 → 화면 오류 문구), 주문마다 같은 검증 함수를 돌려 잘못된 것만 건너뛴다. 외부에서 들어오는 값은 입구(경로)마다 빠짐없이 검증해야 한다는 것을 리뷰에서 지적받고 고쳤다.
- 다른 방법: 잘못된 주문이 하나라도 있으면 응답 전체를 실패로 처리(단순하지만 주문 하나 때문에 목록 전체가 안 보임). zod 같은 스키마 라이브러리로 `z.array(OrderSchema)` 검증(짧지만 의존성 추가, 항목 단위로 건너뛰려면 `safeParse`를 따로 돌려야 함).
- 오류가 나면 볼 곳: 메인 터미널의 `[orders] 주문을 건너뜀: (사유)`(정상 주문이 빠지면 사유와 서버 응답 비교), 응답이 배열이 아니면 `[orders] 주문 목록을 가져오지 못함: GET /orders 응답이 배열이 아닙니다`.
