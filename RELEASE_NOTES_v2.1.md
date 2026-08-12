# v2.1 - Guided Auto Multi Launch

## 핵심 변경

첫 번째 Roblox를 외부에서 미리 실행해야 했던 기존 흐름을 제거했습니다.

이제 프로그램 하나에서 다음 순서로 진행됩니다.

```text
Roblox 경로 탐지/선택
→ 1. 첫 Roblox 실행
→ 2. 대상 창 찾기
→ 첫 Roblox 창 클릭
→ ROBLOX_singletonEvent 자동 제거
→ 두 번째 Roblox 자동 실행
→ 별도 PID 확인
```

## 주요 개선점

- 첫 Roblox 직접 실행 버튼 추가
- 이미 Roblox가 실행 중이면 중복 실행 방지
- 첫 Roblox 창을 클릭하면 실제 PID/경로 자동 확인
- Process Explorer 없이 Handle Table 분석
- singletonEvent 처리 후 두 번째 Player 자동 실행
- 첫/두 번째 Roblox PID 유지 여부 감시
- 실패 시 두 번째 실행 재시도 버튼
- 전체 종료 버튼 유지
- README와 테스트 문서 전면 업데이트

## 호환성

- Windows x64
- .NET Framework 4.7.2
- Visual Studio 2022 권장

## 참고

Roblox 업데이트로 프로세스 또는 Named Object 동작이 변경되면 본 기능이 다시 작동하지 않을 수 있습니다.
