# Git 규칙

## 브랜치
- `main`: 제출용 / `develop`: 통합
- 기능 브랜치: `feature/<기능ID>` (예: `feature/ORD-001`) → `develop`으로 PR

## 커밋 메시지
```
[<기능ID>] <종류>: <내용>
```
- 종류: `feat` 기능, `fix` 수정, `docs` 문서, `refactor`, `chore` 설정
- 예: `[ORD-002] feat: RelayCommand CanExecute로 상태 변경 버튼 제어`
- 기능 ID가 없는 작업은 `[HARNESS]`, `[DOCS]`를 쓴다.

## AI 사용 표기
AI가 함께 작성한 커밋의 `Co-Authored-By` 줄은 지우지 않는다. AI 활용은 숨기지 않는다.

## PR
- `.github/pull_request_template.md` 형식을 따른다.
- 병합은 사람이 GitHub에서 한다.
