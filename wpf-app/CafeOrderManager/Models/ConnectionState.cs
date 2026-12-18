namespace CafeOrderManager.Models
{
    /// <summary>
    /// 서버와의 WebSocket 연결 상태. SCR-001 ① 상단 바에 표시된다.
    /// Disconnected: 끊겨서 다음 시도를 기다리는 중 / Reconnecting: 연결을 시도하는 중 / Connected: 연결됨 (RT-002)
    /// </summary>
    public enum ConnectionState
    {
        Disconnected,
        Reconnecting,
        Connected
    }
}
