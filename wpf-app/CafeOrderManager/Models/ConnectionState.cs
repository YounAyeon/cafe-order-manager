namespace CafeOrderManager.Models
{
    /// <summary>서버와의 WebSocket 연결 상태. SCR-001 ① 상단 바에 표시된다.</summary>
    public enum ConnectionState
    {
        Disconnected,
        Connecting,
        Connected
    }
}
