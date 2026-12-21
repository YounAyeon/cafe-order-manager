#!/usr/bin/env bash
# /end 전 점검: 빌드 종료 코드, 명세 변경 여부
cd "$(dirname "$0")/.." || exit 1

echo "== 빌드 =="
bash scripts/build.sh
code=$?
if [ $code -ne 0 ]; then
  echo "빌드 실패 (exit $code) -> 끝낼 수 없습니다."
  exit $code
fi

if [ -f server/package.json ]; then
  echo
  echo "== 서버 문법 확인 =="
  node --check server/index.js || exit 1
fi

if [ -f electron/tsconfig.json ]; then
  echo
  echo "== Electron 타입 검사 (MIG-003) =="
  (cd electron && npx --no-install tsc --noEmit) || exit 1
fi

if [ -f mobile/tsconfig.json ]; then
  echo
  echo "== RN(mobile) 타입 검사 (MIG-004) =="
  (cd mobile && npx --no-install tsc --noEmit) || exit 1
fi

echo
echo "== 기능명세 변경 (완료 기준을 고치지 않았는지 확인) =="
git diff --stat -- docs/spec || true

echo
echo "== 변경 파일 =="
git status --short
