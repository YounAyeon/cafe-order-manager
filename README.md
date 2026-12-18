# Cafe Order Manager

매장용 주문접수 데스크톱 앱. C# WPF(.NET Framework 4.8)로 실시간 주문 수신, 주문 상태 관리, ESC/POS 영수증 데이터 생성을 구현한 개인 프로젝트입니다.

> 개인 학습 프로젝트입니다. AI 개발 도구(Claude Code)를 활용했고, 기능별 설계·검증·학습 기록은 `docs/`에 있습니다.

## 기술 스택
C#, WPF, .NET Framework 4.8, MVVM(직접 구현), ClientWebSocket, Node.js(Express, ws) 목업 서버

## 구조
<!-- docs/architecture.md 의 다이어그램을 마지막 날 옮긴다 -->

## 기능
| 기능 ID | 기능 | 상태 |
|---|---|---|
| ORD-001~003 | 주문 목록, 상태 변경, 취소 | 진행 전 |
| RT-001~004 | WebSocket 수신, 재연결·동기화, 중복 방지, 오류 메시지 처리 | 진행 전 |
| PRT-001~002 | ESC/POS 영수증 데이터 생성, CP949 인코딩 | 진행 전 |

## 문제 해결 사례
<!-- docs/troubleshooting.md 에서 2~3개 골라 옮긴다 -->

## 실행 방법
```bash
cd server && npm install && npm start   # 목업 서버 (포트 4000)
```
Visual Studio에서 `wpf-app/*.sln` 열고 F5

## 개발 방식
기능명세(`docs/spec`) → 기획 승인 → 구현 → 별도 검증 에이전트 판정 → 직접 실행 확인 → 문서 갱신 순서로 기능 단위 개발.
