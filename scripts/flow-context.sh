#!/usr/bin/env bash
# UserPromptSubmit 훅: /start, /impl 입력 시 전체 개발 흐름과 응답 지침을 컨텍스트로 넣는다.
# 다른 입력에는 아무것도 출력하지 않는다. stdout은 Claude의 컨텍스트에 추가된다.
input=$(cat)
printf '%s' "$input" | grep -Eq '"prompt"[[:space:]]*:[[:space:]]*"/(start|impl)([^a-zA-Z0-9_-]|")' || exit 0

cd "$(dirname "$0")/.." || exit 0
order=milestones/ORDER.md
[ -f "$order" ] || exit 0

done_n=$(grep -c '^- \[x\]' "$order")
todo_n=$(grep -c '^- \[ \]' "$order")
next=$(grep -m1 '^- \[ \]' "$order" | sed 's/^- \[ \] //')

echo "[개발 흐름 안내: 이 요청에 대한 응답의 맨 앞에 반영할 것]"
echo "마일스톤: 완료 ${done_n} / 남음 ${todo_n} / 다음 항목: ${next}"
echo "--- milestones/ORDER.md ---"
grep -E '^## |^- \[' "$order"
echo "---"
cat <<'EOF'
응답 순서:
1. 전체 흐름부터 짧게 보여 준다.
   - 작업 한 건의 단계(/start 기획 → 승인 → /impl 구현 → verifier 검증 → 사람 실행 확인 → /end) 중 지금 어디인지.
   - 마일스톤에서 끝난 것, 지금 하는 것, 그다음 것. 날짜 섹션 단위로 몇 줄이면 충분하다.
2. 이어서 이번에 구현할 것을 설명한다: 무엇을 만드는지, 왜 필요한지, 어떤 파일을 바꾸는지.
3. 그다음 원래 /start 또는 /impl 절차를 따른다.

문체:
- 담백하게 쓴다. 이모지를 쓰지 않는다.
- 굵은 글씨는 꼭 필요한 곳에만 쓴다. 표는 내용이 실제로 행과 열 구조일 때만 쓴다.
- 맞장구, 칭찬, "완벽합니다" 같은 과장, 같은 내용의 반복 요약을 하지 않는다.
- 확인된 사실과 추측을 구분하고, 결론부터 말한다.
EOF
