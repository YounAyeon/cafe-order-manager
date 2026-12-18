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

        /// <summary>알림을 보여 준다(확인 버튼 하나). 예: 영수증 저장 경로(PRT-001).</summary>
        void Inform(string message, string title);

        /// <summary>오류를 보여 준다(확인 버튼 하나). 예: 영수증 저장 실패(PRT-001).</summary>
        void ShowError(string message, string title);
    }
}
