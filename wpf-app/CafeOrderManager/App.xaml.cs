using System;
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
        /// <summary>목업 서버 주소 (docs/convention/server.md).</summary>
        private const string ServerUrl = "ws://localhost:4000/ws";

        /// <summary>REST 주소. 누락 주문 동기화(GET /orders)에 쓴다. 끝의 /가 있어야 "orders"가 뒤에 붙는다.</summary>
        private const string ApiBaseUrl = "http://localhost:4000/";

        /// <summary>앱을 닫을 때 수신 루프를 멈추는 신호.</summary>
        private readonly CancellationTokenSource _shutdown = new CancellationTokenSource();

        protected override void OnStartup(StartupEventArgs e)
        {
            base.OnStartup(e);

            var socket = new OrderSocketService(new OrderApiClient(new Uri(ApiBaseUrl)));
            var viewModel = new MainViewModel(new MessageBoxDialogService(), socket);
            new MainWindow(viewModel).Show();

            // 연결과 수신은 뒤에서 계속 돈다. 기다리지 않는다(await 하지 않음).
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
