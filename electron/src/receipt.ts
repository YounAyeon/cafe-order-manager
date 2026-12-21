// 영수증 ESC/POS 데이터 생성 (MIG-007). WPF Services/ReceiptService.cs(PRT-001·002)를 TypeScript로 옮겼다.
// 같은 주문이면 WPF와 바이트 단위로 같은 파일이 나와야 한다. 레이아웃·형식을 바꿀 때는 두 파일을 함께 고친다.
import fs from 'node:fs';
import path from 'node:path';
import iconv from 'iconv-lite';
import { EscPos } from './escPos';

/** WPF App.StoreName과 같은 값 */
const STORE_NAME = 'Cafe Order Manager';
/** 한 줄 칸 수. 58mm 용지 영수증 프린터 기본 글꼴 기준(WPF LineWidth) */
const LINE_WIDTH = 32;
/** 국내 영수증 프린터가 한글을 해석하는 코드 페이지(PRT-002). Node 기본 TextEncoder는 UTF-8만 지원한다 */
const ENCODING = 'cp949';

/** 주문 → ESC/POS 바이트. WPF ReceiptService.Build와 같은 순서로 쌓는다. */
export function buildReceipt(order: Order): Buffer {
  const parts: Buffer[] = []; // C#의 MemoryStream 역할. 마지막에 Buffer.concat으로 합친다.
  const write = (command: Buffer) => parts.push(command);
  const writeLine = (text: string) => parts.push(encode(text), Buffer.from([EscPos.lineFeed]));

  write(EscPos.initialize);

  // 머리: 가운데 정렬, 가게명만 굵게
  write(EscPos.alignCenter);
  write(EscPos.boldOn);
  writeLine(STORE_NAME);
  write(EscPos.boldOff);
  writeLine(`주문 #${orderNo(order)}`);
  writeLine(formatDateTime(order.createdAt));

  // 본문: 왼쪽 정렬, 메뉴마다 "이름 x수량 ... 금액"
  write(EscPos.alignLeft);
  writeLine('-'.repeat(LINE_WIDTH));
  for (const item of order.items) {
    writeLine(twoColumns(`${item.name} x${item.qty}`, formatWon(item.price * item.qty)));
  }
  writeLine('-'.repeat(LINE_WIDTH));

  // 합계: 굵게
  const total = order.items.reduce((sum, item) => sum + item.price * item.qty, 0);
  write(EscPos.boldOn);
  writeLine(twoColumns('합계', formatWon(total)));
  write(EscPos.boldOff);

  // 자르기 전 여백 3줄, 자르기
  write(Buffer.from([EscPos.lineFeed, EscPos.lineFeed, EscPos.lineFeed]));
  write(EscPos.cut);

  return Buffer.concat(parts);
}

/** 바이트를 outputDirectory/receipt-<주문번호>.bin에 저장하고 경로를 돌려준다. 같은 주문은 덮어쓴다. */
export function saveReceipt(order: Order, outputDirectory: string): string {
  const data = buildReceipt(order);
  fs.mkdirSync(outputDirectory, { recursive: true }); // 이미 있으면 아무것도 하지 않는다
  const filePath = path.join(outputDirectory, `receipt-${orderNo(order)}.bin`);
  fs.writeFileSync(filePath, data);
  return filePath;
}

function encode(text: string): Buffer {
  // CP949에 없는 글자(이모지 등)는 '?'로 바뀐다(WPF Encoding.GetEncoding(949)와 같은 동작).
  return iconv.encode(text, ENCODING);
}

/**
 * 왼쪽·오른쪽 글자 사이를 공백으로 채워 한 줄(32칸)로 만든다.
 * 폭은 글자 수(string.length)가 아니라 CP949 바이트 수로 계산한다. 한글 2바이트 = 프린터 2칸(WPF TwoColumns와 같음).
 */
function twoColumns(left: string, right: string): string {
  const used = encode(left).length + encode(right).length;
  const spaces = Math.max(1, LINE_WIDTH - used);
  return left + ' '.repeat(spaces) + right;
}

/** 14500 → "14,500". WPF ToString("N0", InvariantCulture)와 같은 결과 */
function formatWon(amount: number): string {
  return amount.toLocaleString('en-US', { maximumFractionDigits: 0 });
}

/** "yyyy-MM-dd HH:mm" 로컬 시각. WPF는 DateTimeOffset.LocalDateTime을 이 형식으로 찍는다. */
function formatDateTime(iso: string): string {
  const d = new Date(iso);
  const pad = (n: number) => String(n).padStart(2, '0');
  return `${d.getFullYear()}-${pad(d.getMonth() + 1)}-${pad(d.getDate())} ${pad(d.getHours())}:${pad(d.getMinutes())}`;
}

/** WPF는 id를 int로 바꿔(OrderNo) 찍는다. "0012"라면 "12"가 되므로 같은 방식으로 맞춘다. */
function orderNo(order: Order): number {
  return Number.parseInt(order.id, 10);
}
