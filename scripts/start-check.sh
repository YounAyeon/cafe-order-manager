#!/usr/bin/env bash
# /start 전 상태 점검 (Windows에서는 Git Bash로 실행)
cd "$(dirname "$0")/.." || exit 1

echo "== 브랜치 =="
git branch --show-current

echo
echo "== 커밋되지 않은 변경 =="
git status --short || true

if git show-ref --verify --quiet refs/heads/develop; then
  behind=$(git rev-list --count HEAD..develop 2>/dev/null || echo 0)
  echo
  echo "== develop보다 뒤처진 커밋: $behind =="
  [ "$behind" != "0" ] && echo "-> git merge develop 을 먼저 고려하세요"
fi

echo
echo "== 핸드오프 =="
cat handoff/HANDOFF.md 2>/dev/null || echo "(없음)"

echo
echo "== 다음 마일스톤 항목 =="
grep -m1 -- "- \[ \]" milestones/ORDER.md || echo "(모두 완료)"

echo
echo "== 환경 =="
command -v node >/dev/null && echo "node $(node -v)" || echo "node 없음"
[ -f server/.env ] || echo "참고: server/.env 없음 (현재는 필요 없음)"
