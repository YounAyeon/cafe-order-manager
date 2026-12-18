# 목업 서버 규칙

- 위치: `server/`, 실행: `npm start` (포트 4000)
- 파일: `index.js` 하나로 시작하고, 커지면 `routes/`, `ws/`로 나눈다.
- 데이터는 메모리 배열에 둔다(DB 없음).

## API
| 메서드 | 경로 | 설명 |
|---|---|---|
| GET | `/orders` | 전체 주문, 최신순 |
| GET | `/orders?since=<ISO 시각>` | 해당 시각 이후(초과) 주문, 최신순 (RT-002 동기화용). 시각을 읽을 수 없으면 400. `+`는 `%2B`로 인코딩한다 |
| POST | `/orders` | 주문 생성 후 `order.created` 전송. 본문이 없으면 무작위 메뉴, `{"items":[{name,qty,price}]}`로 지정 가능. 201 + 생성된 주문 |
| WS | `/ws` | 연결된 클라이언트에 `order.created` 전송 |
| POST | `/ws/disconnect?seconds=10` | 테스트용(RT-002). 연결된 클라이언트를 모두 끊고 그 시간(0~300초, 기본 10) 동안 새 WebSocket 연결을 거부한다. REST와 자동 생성은 계속 동작 |

- 시작 데이터: WPF 가짜 데이터와 같은 #1022~#1024 (서버 시작 기준 17·10·3분 전). 새 주문 id는 1025부터.

## 메시지 형식
```json
{ "type": "order.created",
  "order": { "id": "1024", "createdAt": "2026-12-18T14:02:00+09:00", "status": "Pending",
             "items": [{ "name": "아메리카노", "qty": 2, "price": 4500 }] } }
```

## 실행 모드
- `npm start`: 수동. 주문은 `POST /orders`로만 생긴다.
- `npm run start:auto`: 10초마다 주문 자동 생성. 간격은 환경 변수 `AUTO_INTERVAL_MS`로 바꾼다.
- `npm run start:chaos`: 자동 생성 + 30% 확률로 같은 주문을 두 번 보내고(RT-003), 20% 확률로 잘린 JSON을 보내고(RT-004), 20% 확률로 필수 필드가 빠지거나 잘못된 메시지를 보낸다(RT-004: id·createdAt 없음, status 잘못됨, items 비어 있음·null, qty 0). 필드 누락 메시지의 번호는 9001부터라 클라이언트가 걸러내지 못하면 목록에 #9001 같은 번호가 보인다.
