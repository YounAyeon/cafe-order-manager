# 문제 해결 기록

README의 "문제 해결 사례"와 면접 답변의 재료가 된다. 직접 겪은 것만 적는다.

## 형식
```
### [기능ID] 제목
- 문제: 무슨 증상이 있었나
- 원인: 왜 그랬나
- 해결: 무엇을 바꿨나 (커밋 링크)
- 배운 점:
```

---

### [HARNESS] "WPF 앱(.NET Framework)" 템플릿이 보이지 않음
- 문제: 새 프로젝트를 만들 때 .NET Framework용 WPF 템플릿이 목록에 없었다.
- 원인: VS Code(C# Dev Kit)의 "새 .NET 프로젝트 만들기"에서 찾고 있었다. 이 메뉴는 .NET 6/8(SDK 스타일) 템플릿만 보여 준다.
- 해결: Visual Studio 2022에서 "WPF 앱(.NET Framework)" 템플릿으로 만들었다. 그래도 템플릿이 없을 때는 Visual Studio Installer에서 ".NET Framework 4.8 개발 도구"가 설치되어 있는지 확인한다.
- 배운 점: VS Code와 Visual Studio는 다른 도구다. 이름이 비슷한 "WPF 애플리케이션" 템플릿은 .NET 8용이다.

### [HARNESS] Node를 설치했는데 start-check에 "node 없음"으로 나옴
- 문제: Node v24를 설치한 뒤에도 `scripts/start-check.sh`가 node를 찾지 못했다.
- 원인: 설치 전에 열어 둔 터미널은 갱신되기 전의 PATH를 그대로 쓴다.
- 해결: 터미널이나 VS Code를 다시 열었다.
- 배운 점: 환경 변수는 프로세스가 시작될 때 복사된다. 도구를 설치한 뒤에는 셸을 새로 연다.
