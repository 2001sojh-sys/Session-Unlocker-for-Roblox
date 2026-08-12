# 변경 내역

## v2.1 - Guided Auto Multi Launch Flow

### 사용자 흐름 변경

기존 버전은 첫 Roblox를 사용자가 외부에서 직접 실행해야 했습니다.

이번 버전부터 프로그램 안에서 아래 순서로 처음부터 끝까지 진행합니다.

```text
1. Roblox 실행 파일 자동 탐지 또는 직접 지정
2. [1. 첫 Roblox 실행]
3. [2. 대상 창 찾기] → 첫 Roblox 창 클릭
4. singletonEvent 제거 후 두 번째 Roblox 자동 실행
```

### 추가된 기능

- `1. 첫 Roblox 실행` 버튼 추가
- 첫 Roblox 실행 시 새 `RobloxPlayerBeta.exe` PID 자동 감시
- 이미 Roblox가 실행 중일 때 중복 실행하지 않고 안내
- `2. 대상 창 찾기` 선택 후 자동으로 다음 단계 진행
- 대상 창에서 실제 `RobloxPlayerBeta.exe` 실행 경로 자동 반영
- `ROBLOX_singletonEvent` 제거 성공 후 두 번째 Roblox 자동 실행
- 두 번째 Roblox 별도 PID 유지 여부 자동 확인
- 두 번째 실행 실패 시 `두 번째 다시 실행` 버튼 제공
- 모든 Roblox 프로세스 종료 기능 유지
- Launcher / Installer / Player 생성 진단 로그 유지

### UI 변경

기존 버튼:

```text
대상 창 찾기
핸들 다시 처리
두 번째 Roblox 실행
```

새 버튼:

```text
1. 첫 Roblox 실행
2. 대상 창 찾기
두 번째 다시 실행
Roblox 모두 종료
```

`핸들 제거 후 두 번째 자동 실행` 체크박스는 제거했습니다.

이제 대상 창 처리에 성공하면 항상 두 번째 Roblox 실행 단계까지 자동으로 이어집니다.

### 코드 변경

#### `MainForm.cs`

- 첫 Roblox 실행 워크플로 추가
- 이미 실행 중인 Roblox 감지
- 대상 선택 성공 후 자동 두 번째 실행
- 버튼 상태를 현재 워크플로에 맞게 갱신
- UI Thread의 TextBox 값을 worker thread에서 직접 읽지 않도록 실행 인수를 사전 캡처

#### `RobloxLaunchService.cs`

다음 메서드를 분리했습니다.

```csharp
LaunchFirstAndObserve(...)
LaunchSecondAndObserve(...)
```

첫 실행과 두 번째 실행 모두 새 PID가 실제로 유지되는지를 같은 진단 로직으로 확인합니다.

기존 `LaunchAndObserve(...)`는 호환성을 위해 유지합니다.

#### `MainForm.Designer.cs`

새 2단계 주 흐름에 맞게 버튼과 안내 문구를 재구성했습니다.

### 문서 변경

- `README.md` 전체 사용법 업데이트
- `TEST_CHECKLIST.md` 새 워크플로 기준으로 수정
- `UPLOAD_GUIDE.md` 추가
- `RELEASE_NOTES_v2.1.md` 추가
- `PR_DESCRIPTION.md` 추가
- `COMMIT_MESSAGE.txt` 추가
