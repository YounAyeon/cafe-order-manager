namespace CafeOrderManager.Services
{
    /// <summary>
    /// 사용자에게 확인을 받는 기능. ViewModel은 이 인터페이스만 알고, 실제로 무엇을 띄우는지는 모른다.
    /// 테스트에서는 항상 true/false를 돌려주는 가짜 구현으로 바꿔 끼울 수 있다.
    /// </summary>
    public interface IDialogService
    {
        /// <summary>예/아니오를 묻는다. 예를 고르면 true.</summary>
        bool Confirm(string message, string title);
    }
}
