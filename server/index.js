'use strict';

// Cafe Order Manager 목업 서버
// - REST: GET /orders, GET /orders?since=, POST /orders
// - WebSocket: /ws 로 연결한 클라이언트 전체에 order.created 전송
// - 데이터는 메모리 배열에만 둔다 (서버를 끄면 사라짐)
// 규칙과 메시지 형식: docs/convention/server.md

const http = require('http');
const express = require('express');
const { WebSocketServer, WebSocket } = require('ws');

const PORT = Number(process.env.PORT) || 4000;
const args = process.argv.slice(2);
const CHAOS = args.includes('--chaos');
const AUTO = CHAOS || args.includes('--auto');
const AUTO_INTERVAL_MS = Number(process.env.AUTO_INTERVAL_MS) || 10000;

// chaos 모드 확률 (RT-003 중복, RT-004 깨진 JSON 재현용)
const CHAOS_DUPLICATE_RATE = 0.3;
const CHAOS_BROKEN_RATE = 0.2;
const CHAOS_INVALID_RATE = 0.2; // JSON은 맞지만 필수 필드가 빠졌거나 잘못된 메시지 (RT-004)

// 필드 누락 메시지에 쓰는 번호. 진짜 주문(1025~)과 겹치지 않게 9001부터 쓴다.
// 클라이언트가 걸러내지 못하면 목록에 #9001 같은 번호가 보이므로 바로 알 수 있다.
let nextInvalidId = 9001;

const INVALID_CASES = [
  ['id 없음', (o) => { delete o.id; }],
  ['createdAt 없음', (o) => { delete o.createdAt; }],
  ['status 잘못됨', (o) => { o.status = 'Unknown'; }],
  ['items 비어 있음', (o) => { o.items = []; }],
  ['items에 null', (o) => { o.items = [null]; }],
  ['qty 0', (o) => { o.items[0].qty = 0; }],
];

function makeInvalidMessage(order) {
  const bad = JSON.parse(JSON.stringify(order));
  bad.id = String(nextInvalidId++);
  const [reason, apply] = INVALID_CASES[Math.floor(Math.random() * INVALID_CASES.length)];
  apply(bad);
  return { text: JSON.stringify({ type: 'order.created', order: bad }), reason, id: bad.id };
}

const MENU = [
  { name: '아메리카노', price: 4500 },
  { name: '카페라떼', price: 5000 },
  { name: '바닐라라떼', price: 5500 },
  { name: '콜드브루', price: 5000 },
  { name: '치즈케이크', price: 5500 },
  { name: '크루아상', price: 3800 },
];

// ---------- 시각 ----------
// server.md 형식에 맞춰 한국 시간(+09:00) ISO 문자열로 저장한다.
const KST_OFFSET_MS = 9 * 60 * 60 * 1000;

function toKstIso(date) {
  return new Date(date.getTime() + KST_OFFSET_MS).toISOString().replace('Z', '+09:00');
}

// 서버 시작 시각 기준 n분 전
function minutesAgo(n) {
  return new Date(Date.now() - n * 60 * 1000);
}

// ---------- 데이터 ----------
// WPF 가짜 데이터(#1022~#1024)와 같은 주문으로 시작한다.
// 시각은 고정값이 아니라 "서버 시작 기준 몇 분 전"이다. 고정 시각(예: 14:02)이면 그보다 이른 시간에
// 서버를 켰을 때 새 주문이 기존 주문보다 과거가 되어 최신순과 since 동기화가 어긋난다.
const orders = [
  { id: '1022', createdAt: toKstIso(minutesAgo(17)), status: 'Completed', items: [{ name: '바닐라라떼', qty: 1, price: 5500 }] },
  { id: '1023', createdAt: toKstIso(minutesAgo(10)), status: 'Accepted', items: [{ name: '카페라떼', qty: 1, price: 5000 }] },
  {
    id: '1024', createdAt: toKstIso(minutesAgo(3)), status: 'Pending',
    items: [{ name: '아메리카노', qty: 2, price: 4500 }, { name: '치즈케이크', qty: 1, price: 5500 }],
  },
];
let nextId = 1025;

function newestFirst(list) {
  return [...list].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt));
}

function randomItems() {
  const count = 1 + Math.floor(Math.random() * 2);
  const picked = [...MENU].sort(() => Math.random() - 0.5).slice(0, count);
  return picked.map((m) => ({ name: m.name, qty: 1 + Math.floor(Math.random() * 2), price: m.price }));
}

// 요청 본문의 items가 올바른지 검사. 문제가 없으면 null, 있으면 오류 문구.
function validateItems(items) {
  if (!Array.isArray(items) || items.length === 0) return 'items는 1개 이상의 배열이어야 합니다';
  for (const it of items) {
    if (typeof it.name !== 'string' || it.name.trim() === '') return 'items[].name은 빈 문자열이 아니어야 합니다';
    if (!Number.isInteger(it.qty) || it.qty <= 0) return 'items[].qty는 1 이상의 정수여야 합니다';
    if (!Number.isInteger(it.price) || it.price < 0) return 'items[].price는 0 이상의 정수여야 합니다';
  }
  return null;
}

function createOrder(items) {
  const order = { id: String(nextId++), createdAt: toKstIso(new Date()), status: 'Pending', items };
  orders.push(order);
  broadcastOrderCreated(order);
  return order;
}

// ---------- WebSocket ----------
const app = express();
const server = http.createServer(app);
// POST /ws/disconnect 로 정한 시각까지는 새 WebSocket 연결을 거부한다 (RT-002 재연결 시험용).
let rejectWsUntil = 0;

const wss = new WebSocketServer({
  server,
  path: '/ws',
  verifyClient: () => Date.now() >= rejectWsUntil,
});

wss.on('connection', (ws, req) => {
  console.log(`[ws] 연결됨 (${req.socket.remoteAddress}), 현재 ${wss.clients.size}개`);
  ws.on('close', () => console.log(`[ws] 연결 끊김, 현재 ${wss.clients.size}개`));
  ws.on('error', (err) => console.error('[ws] 오류:', err.message));
});

function sendToAll(text) {
  for (const client of wss.clients) {
    if (client.readyState === WebSocket.OPEN) client.send(text);
  }
}

function broadcastOrderCreated(order) {
  const message = JSON.stringify({ type: 'order.created', order });
  sendToAll(message);

  if (CHAOS && Math.random() < CHAOS_DUPLICATE_RATE) {
    sendToAll(message); // 같은 주문을 한 번 더 (RT-003)
    console.log(`[chaos] 주문 #${order.id} 중복 전송`);
  }
  if (CHAOS && Math.random() < CHAOS_BROKEN_RATE) {
    sendToAll(message.slice(0, Math.floor(message.length / 2))); // 중간에서 잘린 JSON (RT-004)
    console.log('[chaos] 깨진 JSON 전송');
  }
  if (CHAOS && Math.random() < CHAOS_INVALID_RATE) {
    const invalid = makeInvalidMessage(order);
    sendToAll(invalid.text); // 필수 필드 누락·잘못된 값 (RT-004)
    console.log(`[chaos] 필드 누락 메시지 전송 (${invalid.reason}, id ${invalid.id ?? '없음'})`);
  }
  console.log(`[order] #${order.id} 생성, ${wss.clients.size}개 클라이언트에 전송`);
}

// ---------- REST ----------
app.use(express.json());

// GET /orders            : 전체 주문, 최신순
// GET /orders?since=ISO  : 그 시각 이후(초과) 주문만, 최신순 (RT-002 동기화용)
app.get('/orders', (req, res) => {
  let result = orders;

  if (req.query.since !== undefined) {
    // URL에서 '+'는 공백으로 바뀌므로(+09:00 → " 09:00") 되돌린다. 클라이언트는 %2B로 인코딩하는 것이 정석.
    const since = String(req.query.since).replace(/ /g, '+');
    const sinceMs = Date.parse(since);
    if (Number.isNaN(sinceMs)) {
      return res.status(400).json({ error: `since 값을 시각으로 읽을 수 없습니다: ${req.query.since}` });
    }
    result = orders.filter((o) => Date.parse(o.createdAt) > sinceMs);
  }

  res.json(newestFirst(result));
});

// POST /orders           : 본문이 없으면 무작위 메뉴로 주문 생성
// POST /orders {items}   : 지정한 메뉴로 주문 생성
app.post('/orders', (req, res) => {
  const items = req.body && req.body.items !== undefined ? req.body.items : randomItems();
  const error = validateItems(items);
  if (error) return res.status(400).json({ error });

  res.status(201).json(createOrder(items));
});

// POST /ws/disconnect?seconds=10 : 연결된 클라이언트를 모두 끊고, 그 시간 동안 새 연결을 거부한다.
// REST와 자동 생성은 계속 동작하므로 "끊긴 동안 생긴 주문"을 만들 수 있다 (RT-002 시험용).
app.post('/ws/disconnect', (req, res) => {
  const seconds = req.query.seconds === undefined ? 10 : Number(req.query.seconds);
  if (!Number.isFinite(seconds) || seconds < 0 || seconds > 300) {
    return res.status(400).json({ error: 'seconds는 0~300 사이 숫자여야 합니다' });
  }

  rejectWsUntil = Date.now() + seconds * 1000;
  let count = 0;
  for (const client of wss.clients) {
    client.terminate(); // 종료 인사 없이 끊는다 (네트워크가 갑자기 끊긴 상황)
    count++;
  }
  console.log(`[ws] 클라이언트 ${count}개 강제 종료, ${seconds}초 동안 새 연결 거부`);
  res.json({ disconnected: count, rejectSeconds: seconds });
});

// 본문 JSON이 깨졌을 때 HTML 대신 JSON으로 400을 돌려준다.
app.use((err, req, res, next) => {
  if (err.type === 'entity.parse.failed') {
    return res.status(400).json({ error: '요청 본문이 올바른 JSON이 아닙니다' });
  }
  next(err);
});

// ---------- 시작 ----------
server.listen(PORT, () => {
  const mode = CHAOS ? 'chaos' : AUTO ? 'auto' : 'manual';
  console.log(`목업 서버 실행: http://localhost:${PORT} (REST), ws://localhost:${PORT}/ws (WebSocket), 모드: ${mode}`);
  if (AUTO) console.log(`${AUTO_INTERVAL_MS / 1000}초마다 주문 자동 생성`);
});

if (AUTO) {
  setInterval(() => createOrder(randomItems()), AUTO_INTERVAL_MS);
}
