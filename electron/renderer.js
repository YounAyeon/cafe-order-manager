// 렌더러 스크립트 (MIG-002). 브라우저 환경에서 실행되며 Node 기능은 쓸 수 없다.
// 주문은 preload가 공개한 window.orderApi.getOrders()로 받는다.

// 서버의 영문 상태 이름 → 화면 표시 (WPF StatusToTextConverter와 같은 값)
const STATUS_TEXT = {
  Pending: '대기',
  Accepted: '접수',
  Completed: '완료',
  Canceled: '취소',
};

const listEl = document.getElementById('order-list');
const messageEl = document.getElementById('message');

// 대표 메뉴. 예: "아메리카노 외 1" (WPF Order.Summary와 같은 규칙)
function summarize(items) {
  if (!Array.isArray(items) || items.length === 0) return '';
  const first = items[0] && items[0].name ? items[0].name : '';
  return items.length === 1 ? first : `${first} 외 ${items.length - 1}`;
}

// 최신순(createdAt 내림차순). 서버도 최신순으로 주지만 화면 규칙을 여기서 보장한다.
function sortNewestFirst(orders) {
  return [...orders].sort((a, b) => Date.parse(b.createdAt) - Date.parse(a.createdAt));
}

// 서버가 보낸 문자열은 innerHTML이 아니라 textContent로 넣는다(HTML로 해석되지 않게).
function createOrderItem(order) {
  const li = document.createElement('li');
  li.className = 'order-item';

  const no = document.createElement('span');
  no.className = 'order-no';
  no.textContent = `#${order.id}`;

  const summary = document.createElement('span');
  summary.textContent = summarize(order.items);

  const status = document.createElement('span');
  status.textContent = STATUS_TEXT[order.status] ?? order.status;

  li.append(no, summary, status);
  return li;
}

function showMessage(text, isError) {
  messageEl.textContent = text;
  messageEl.classList.toggle('error', isError);
  messageEl.hidden = false;
}

function renderOrders(orders) {
  listEl.replaceChildren(...sortNewestFirst(orders).map(createOrderItem));
  if (orders.length === 0) {
    showMessage('들어온 주문이 없습니다', false);
  } else {
    messageEl.hidden = true;
  }
}

async function loadOrders() {
  try {
    const orders = await window.orderApi.getOrders();
    renderOrders(Array.isArray(orders) ? orders : []);
  } catch (err) {
    // 서버가 꺼져 있거나 응답이 없으면 여기로 온다. 앱은 계속 실행된다.
    console.error('[orders] 주문 목록을 가져오지 못함:', err);
    listEl.replaceChildren();
    showMessage('서버에 연결할 수 없습니다. 서버를 켠 뒤 앱을 다시 실행해 주세요.', true);
  }
}

loadOrders();
