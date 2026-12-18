using System;
using System.Globalization;
using System.IO;
using System.Text;
using CafeOrderManager.Models;

namespace CafeOrderManager.Services
{
    /// <summary>
    /// 주문 → 영수증 레이아웃(가게명, 주문번호, 시각, 메뉴, 합계) → ESC/POS 바이트 (PRT-001).
    /// 텍스트를 바이트로 바꾸는 인코딩은 생성자로 받는다. 앱에서는 한글 프린터용 CP949를 넘긴다(PRT-002).
    /// </summary>
    public sealed class ReceiptService : IReceiptService
    {
        /// <summary>한 줄 글자 수. 58mm 용지 영수증 프린터의 기본 글꼴 기준.</summary>
        private const int LineWidth = 32;

        private readonly Encoding _encoding;
        private readonly string _storeName;
        private readonly string _outputDirectory;

        public ReceiptService(Encoding encoding, string storeName, string outputDirectory)
        {
            _encoding = encoding ?? throw new ArgumentNullException(nameof(encoding));
            _storeName = storeName ?? throw new ArgumentNullException(nameof(storeName));
            _outputDirectory = outputDirectory ?? throw new ArgumentNullException(nameof(outputDirectory));
        }

        public byte[] Build(Order order)
        {
            if (order == null) throw new ArgumentNullException(nameof(order));

            using (var bytes = new MemoryStream())
            {
                Write(bytes, EscPos.Initialize);

                // 머리: 가운데 정렬, 가게명만 굵게
                Write(bytes, EscPos.AlignCenter);
                Write(bytes, EscPos.BoldOn);
                WriteLine(bytes, _storeName);
                Write(bytes, EscPos.BoldOff);
                WriteLine(bytes, $"주문 #{order.OrderNo}");
                WriteLine(bytes, order.CreatedAt.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture));

                // 본문: 왼쪽 정렬, 메뉴마다 "이름 x수량 ... 금액"
                Write(bytes, EscPos.AlignLeft);
                WriteLine(bytes, new string('-', LineWidth));
                foreach (var item in order.Items)
                {
                    WriteLine(bytes, TwoColumns($"{item.MenuName} x{item.Quantity}", FormatWon(item.Amount)));
                }
                WriteLine(bytes, new string('-', LineWidth));

                // 합계: 굵게
                Write(bytes, EscPos.BoldOn);
                WriteLine(bytes, TwoColumns("합계", FormatWon(order.Total)));
                Write(bytes, EscPos.BoldOff);

                // 자르기 전에 용지를 밀어 올린다(자르는 칼과 인쇄 위치 사이 여백)
                bytes.WriteByte(EscPos.LineFeed);
                bytes.WriteByte(EscPos.LineFeed);
                bytes.WriteByte(EscPos.LineFeed);
                Write(bytes, EscPos.Cut);

                return bytes.ToArray();
            }
        }

        public string Save(Order order)
        {
            byte[] data = Build(order);

            Directory.CreateDirectory(_outputDirectory); // 이미 있으면 아무것도 하지 않는다
            string path = Path.Combine(_outputDirectory, $"receipt-{order.OrderNo}.bin");
            File.WriteAllBytes(path, data); // 같은 주문을 다시 만들면 덮어쓴다
            return path;
        }

        private static void Write(Stream stream, byte[] command)
        {
            stream.Write(command, 0, command.Length);
        }

        private void WriteLine(Stream stream, string text)
        {
            byte[] encoded = _encoding.GetBytes(text);
            stream.Write(encoded, 0, encoded.Length);
            stream.WriteByte(EscPos.LineFeed);
        }

        /// <summary>
        /// 왼쪽 글자와 오른쪽 글자 사이를 공백으로 채워 한 줄(LineWidth)로 만든다.
        /// 폭은 글자 수가 아니라 인코딩한 바이트 수로 계산한다(PRT-002).
        /// CP949에서 한글은 2바이트, 영문·숫자는 1바이트이고, 영수증 프린터도 한글을 두 칸, 영문을 한 칸으로 찍기 때문이다.
        /// UTF-8(한글 3바이트)로 바꾸면 이 계산은 맞지 않는다.
        /// </summary>
        private string TwoColumns(string left, string right)
        {
            int used = _encoding.GetByteCount(left) + _encoding.GetByteCount(right);
            int spaces = Math.Max(1, LineWidth - used);
            return left + new string(' ', spaces) + right;
        }

        private static string FormatWon(int amount)
        {
            return amount.ToString("N0", CultureInfo.InvariantCulture); // 14500 → "14,500"
        }
    }
}
