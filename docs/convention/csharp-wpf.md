# C# / WPF 규칙

## 폴더
```
wpf-app/CafeOrderManager/
├── Models/        Order.cs, OrderItem.cs, OrderStatus.cs, ConnectionState.cs
├── ViewModels/    ViewModelBase.cs, RelayCommand.cs, MainViewModel.cs
├── Views/         MainWindow.xaml
│   └── Converters/  OrderStatusToTextConverter.cs (화면 표시용 값 변환)
├── Services/      IOrderSocketService.cs, OrderSocketService.cs, OrderMessageDto.cs(서버 JSON 모양), IOrderApiClient.cs, OrderApiClient.cs(REST), EscPos.cs(명령 바이트), IReceiptService.cs, ReceiptService.cs, IDialogService.cs, MessageBoxDialogService.cs
└── App.xaml       App.xaml.cs의 OnStartup에서 서비스 → ViewModel → 창을 조립한다 (StartupUri 없음)
```

## 네이밍
- 클래스, 메서드, 프로퍼티: PascalCase / private 필드: `_camelCase`
- 인터페이스: `I` 접두사 / 비동기 메서드: `Async` 접미사
- Command 프로퍼티: `AcceptCommand`처럼 `Command` 접미사

## MVVM
- `MainWindow.xaml.cs`에는 `InitializeComponent()`와 DataContext 설정 외에 로직을 두지 않는다.
- 바인딩되는 프로퍼티는 setter에서 `OnPropertyChanged()`를 호출한다.
- 목록은 `ObservableCollection<T>`를 쓴다.
- ViewModel에서 `MessageBox`를 직접 부르지 않는다. `IDialogService`를 거친다.

## 비동기 / 스레드
- `async void`는 이벤트 핸들러에만 쓴다.
- 백그라운드에서 UI 컬렉션을 바꿀 때: `Application.Current.Dispatcher.Invoke(() => ...)`
- 수신 루프는 `CancellationToken`으로 멈출 수 있게 만든다.

## 예외
- 소켓 수신 루프 안의 예외는 잡아서 로그를 남기고 루프를 유지한다(RT-004).
- 빈 `catch { }`는 금지. 최소한 `Debug.WriteLine`으로 남긴다.
