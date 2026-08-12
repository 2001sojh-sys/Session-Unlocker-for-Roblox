## 변경 내용

Roblox 멀티 인스턴스 실행 흐름을 사용자 중심의 2버튼 워크플로로 변경했습니다.

기존에는 사용자가 첫 Roblox를 별도로 실행한 뒤 Unlocker에서 창을 선택해야 했습니다. 이번 변경으로 Unlocker 자체에서 첫 Roblox를 실행하고, 대상 창 선택 후 singleton Event 처리와 두 번째 Roblox 실행까지 자동으로 이어집니다.

### 새 워크플로

1. RobloxPlayerBeta.exe 자동 탐지 또는 직접 지정
2. `1. 첫 Roblox 실행`
3. `2. 대상 창 찾기` 후 첫 Roblox 창 클릭
4. `ROBLOX_singletonEvent` 자동 처리
5. 두 번째 RobloxPlayerBeta.exe 자동 실행
6. 별도 PID 유지 여부 확인

### 코드 변경

- `MainForm.cs`
  - 첫 Roblox 실행 단계 추가
  - 이미 실행 중인 Roblox 중복 실행 방지
  - 대상 선택 후 두 번째 실행 자동 연결
  - 워크플로에 따른 버튼 상태 관리
- `RobloxLaunchService.cs`
  - `LaunchFirstAndObserve`
  - `LaunchSecondAndObserve`
  - 첫/두 번째 Player 모두 새 PID 감시
- `MainForm.Designer.cs`
  - 새 2버튼 주 흐름으로 UI 개편
- Test Stub 및 진단 로그 유지

### 문서

- README 사용법 전면 수정
- CHANGES 업데이트
- TEST_CHECKLIST 업데이트
- Release notes / upload guide 추가

## 검증

- 첫 Roblox 실행 경로
- 대상 창 HWND/PID 식별
- `ROBLOX_singletonEvent` 검색 및 Close
- 두 번째 Roblox 별도 PID 감시
- TestStub 통합 테스트 시나리오 포함

> 실제 Roblox 동작은 Roblox 업데이트에 따라 달라질 수 있습니다.
