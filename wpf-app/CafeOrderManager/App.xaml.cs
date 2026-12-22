using System;
using System.IO;
using System.Text;
using System.Threading;
using System.Windows;
using CafeOrderManager.Services;
using CafeOrderManager.ViewModels;
using CafeOrderManager.Views;

namespace CafeOrderManager
{
    /// <summary>
    /// 앱의 시작점. 서비스 → ViewModel → 창을 여기서 한 번에 만들어 연결한다(조립).
    /// App.xaml의 StartupUri 대신 OnStartup을 쓰는 이유: 창에 ViewModel을 넘기고, 창을 띄운 뒤 소켓 연결을 시작하기 위해서.
    /// </summary>
    public partial class App : Application
    {
        /// <summary>목업 서버 주소.</summary>
        private const string ServerUrl = "ws://localhost:4000/ws";

        /// <summary>REST 주소. 누락 주문 동기화(GET /orders)에 쓴다. 끝의 /가 있어야 "orders"가 뒤에 붙는다.</summary>
        private const string ApiBaseUrl = "http://localhost:4000/";

        /// <summary>영수증 맨 위에 찍는 가게명.</summary>
        private const string StoreName = "Cafe Order Manager";

        /// <summary>앱을 닫을 때 수신 루프를 멈추는 신호.</summary>
        private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var socket = new OrderSocketService(new OrderApiClient(new Uri(ApiBaseUrl)));
            // 영수증: 실행 파일 옆 output/ 폴더에 저장.
            // 인코딩은 CP949(코드 페이지 949). 국내 영수증 프린터는 UTF-8이 아니라 CP949로 한글을 해석한다.
            // CP949에 없는 글자(이모지 등)는 '?'로 바뀐다.
            var receipt = new ReceiptService(
                Encoding.GetEncoding(949),
                StoreName,
                Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "output"));

            var viewModel = new MainViewModel(new MessageBoxDialogService(), socket, receipt);
            new MainWindow(viewModel).Show();

            // 연결과 수신은 앱이 끝날 때까지 끝나지 않는 루프라서 기다리지 않고 시작만 한다(await 하지 않음).
            // _ = 는 반환된 Task를 일부러 버린다는 표시다.
            // 연결 실패·끊김은 RunAsync 안에서 처리하고 상태로 알린 뒤 다시 연결한다.
            // 첫 연결 때 GET /orders로 처음 목록을 받는다.
            _ = socket.RunAsync(new Uri(ServerUrl), _shutdown.Token);
        }

        protected override void OnExit(ExitEventArgs e)
        {
            _shutdown.Cancel();
            base.OnExit(e);
        }
    }
}
