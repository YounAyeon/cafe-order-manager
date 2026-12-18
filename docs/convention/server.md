# 목업 서버 규칙

- 위치: `server/`, 실행: `npm start` (포트 4000)
- 파일: `index.js` 하나로 시작하고, 커지면 `routes/`, `ws/`로 나눈다.
- 데이터는 메모리 배열에 둔다(DB 없음).

## API
| 메서드 | 경로 | 설명 |
|---|---|---|
| GET | `/orders?since=<ISO 시각>` | 해당 시각 이후 주문 (RT-002 동기화용) |
| WS | `/ws` | 연결된 클라이언트에 `order.created` 전송 |

## 메시지 형식
```json
{ "type": "order.created",
  "order": { "id": "1024", "createdAt": "2026-12-18T14:02:00+09:00", "status": "Pending",
             "items": [{ "name": "아메리카노", "qty": 2, "price": 4500 }] } }
```

## 테스트용 스위치
- `npm run start:chaos`: 일정 확률로 같은 주문을 두 번 보내고(RT-003), 깨진 JSON을 보낸다(RT-004).
