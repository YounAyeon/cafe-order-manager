---
name: end
description: 기능 하나를 마무리한다. 빌드 확인, 문서 갱신, 핸드오프 작성, 커밋 메시지 제안. 사용자가 /end를 입력하거나 작업을 끝낼 때 사용.
---

# /end

1. `bash scripts/end-check.sh`를 실행한다. 빌드가 실패하면 끝내지 않고 사람에게 알린다.
2. `docs/convention/docs.md` 표를 보고 해당 문서를 갱신한다.
   - `docs/learning-log.md`: 이번 기능에서 배운 것. 세 질문의 답은 사람이 자기 말로 고치도록 초안만 쓴다.
   - `docs/troubleshooting.md`: 실제로 막혔다가 해결한 것만.
   - `milestones/ORDER.md`: 완료 항목 체크.
3. `handoff/HANDOFF.md`를 덮어쓴다: 날짜, 마지막 작업, 상태, 다음 작업, 막힌 점.
4. 커밋 메시지를 제안한다: `[<기능ID>] feat: <내용>`. 커밋과 푸시는 사람이 한다.
5. 다음 작업은 새 대화에서 `/start`로 시작하라고 안내한다.
