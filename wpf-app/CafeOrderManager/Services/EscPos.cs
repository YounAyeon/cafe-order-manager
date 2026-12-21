namespace CafeOrderManager.Services
{
    /// <summary>
    /// ESC/POS 명령 바이트 (PRT-001). 영수증 프린터는 텍스트 사이에 끼운 이 명령으로 글꼴·정렬·자르기를 바꾼다.
    /// ESC = 0x1B, GS = 0x1D. 명령 뒤의 n은 켜기(1)/끄기(0), 정렬 종류 등 값이다.
    /// </summary>
    public static class EscPos
    {
        private const byte Esc = 0x1B;
        private const byte Gs = 0x1D;

        /// <summary>ESC @ : 프린터 초기화(이전 설정을 모두 지운다). 영수증 맨 앞에 둔다.</summary>
        public static readonly byte[] Initialize = { Esc, 0x40 };

        /// <summary>ESC E 1 : 굵게 켜기</summary>
        public static readonly byte[] BoldOn = { Esc, 0x45, 0x01 };

        /// <summary>ESC E 0 : 굵게 끄기</summary>
        public static readonly byte[] BoldOff = { Esc, 0x45, 0x00 };

        /// <summary>ESC a 0 : 왼쪽 정렬</summary>
        public static readonly byte[] AlignLeft = { Esc, 0x61, 0x00 };

        /// <summary>ESC a 1 : 가운데 정렬</summary>
        public static readonly byte[] AlignCenter = { Esc, 0x61, 0x01 };

        /// <summary>GS V 0 : 용지 자르기(전체). 영수증 맨 끝에 둔다.</summary>
        public static readonly byte[] Cut = { Gs, 0x56, 0x00 };

        /// <summary>LF : 줄바꿈(인쇄하고 한 줄 내림)</summary>
        public const byte LineFeed = 0x0A;
    }
}
