// ESC/POS 명령 바이트 (MIG-007). WPF Services/EscPos.cs와 같은 값이다.
// 영수증 프린터는 텍스트 사이에 끼운 이 명령으로 글꼴·정렬·자르기를 바꾼다.
// ESC = 0x1B, GS = 0x1D. 명령 뒤의 n은 켜기(1)/끄기(0), 정렬 종류 등 값이다.

const ESC = 0x1b;
const GS = 0x1d;

export const EscPos = {
  /** ESC @ : 프린터 초기화. 영수증 맨 앞 */
  initialize: Buffer.from([ESC, 0x40]),
  /** ESC E 1 : 굵게 켜기 */
  boldOn: Buffer.from([ESC, 0x45, 0x01]),
  /** ESC E 0 : 굵게 끄기 */
  boldOff: Buffer.from([ESC, 0x45, 0x00]),
  /** ESC a 0 : 왼쪽 정렬 */
  alignLeft: Buffer.from([ESC, 0x61, 0x00]),
  /** ESC a 1 : 가운데 정렬 */
  alignCenter: Buffer.from([ESC, 0x61, 0x01]),
  /** GS V 0 : 용지 자르기(전체). 영수증 맨 끝 */
  cut: Buffer.from([GS, 0x56, 0x00]),
  /** LF : 줄바꿈 */
  lineFeed: 0x0a,
} as const;
