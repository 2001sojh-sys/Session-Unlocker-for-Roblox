# Session Unlocker for Roblox

공식 Windows `RobloxPlayerBeta.exe`를 기준으로 첫 번째 Roblox를 실행하고, 사용자가 선택한 첫 Roblox 프로세스에서 `ROBLOX_singletonEvent`를 찾아 닫은 뒤 두 번째 Roblox 프로세스를 자동 실행하는 WinForms 도구입니다.

> 이 프로젝트는 Roblox Corporation과 관련이 없는 비공식 도구입니다. Roblox 업데이트에 따라 동작이 바뀌거나 중단될 수 있습니다.

## 주요 기능

- `RobloxPlayerBeta.exe` 자동 탐지
  - Roblox 프로토콜 레지스트리 경로 확인
  - `%LOCALAPPDATA%\Roblox\Versions\version-*` 확인
  - 가장 최근의 유효한 Player 실행 파일 선택
- 실행 파일 직접 지정 지원
- **1번 버튼으로 첫 Roblox 직접 실행**
- **2번 버튼으로 첫 Roblox 창 선택**
  - 선택한 창의 HWND / PID / 프로세스명 / 실행 경로 / 창 제목 / Window Class 확인
  - 실제 선택한 `RobloxPlayerBeta.exe` 경로를 실행 경로에 자동 반영
- 선택한 Roblox 프로세스의 Handle Table 자체 조회
  - 별도의 Microsoft Process Explorer가 필요하지 않음
  - `ROBLOX_singletonEvent` 이름과 일치하는 Event Handle만 대상 처리
- 핸들 처리 성공 후 **두 번째 Roblox 자동 실행**
- 두 번째 `RobloxPlayerBeta.exe`가 별도 PID로 유지되는지 자동 감시
- `RobloxPlayerLauncher.exe` / `RobloxPlayerInstaller.exe` 생성 여부 진단 로그
- 두 번째 실행 실패 시 `두 번째 다시 실행` 지원
- 실행 중인 모든 `RobloxPlayerBeta.exe` 종료 버튼
- 테스트용 `RobloxPlayerBeta.TestStub` 프로젝트 포함

---

## 사용 방법

### 1. 프로그램 실행 및 Roblox 경로 확인

프로그램을 관리자 권한으로 실행합니다.

시작 시 `RobloxPlayerBeta.exe`를 자동으로 탐지합니다.

자동 탐지에 실패한 경우:

1. `실행 파일 선택` 클릭
2. Roblox 설치 폴더의 `RobloxPlayerBeta.exe` 선택

일반적인 설치 위치는 다음 형태입니다.

```text
%LOCALAPPDATA%\Roblox\Versions\version-xxxxxxxxxxxxxxxx\RobloxPlayerBeta.exe
```

### 2. `1. 첫 Roblox 실행`

`1. 첫 Roblox 실행` 버튼을 누릅니다.

프로그램이 지정된 `RobloxPlayerBeta.exe`를 직접 실행하고 새 Roblox PID가 유지되는지 확인합니다.

정상적인 경우 진행 로그에 다음과 비슷하게 표시됩니다.

```text
1번 단계 시작: 첫 RobloxPlayerBeta.exe를 직접 실행합니다.
CreateProcess 반환 PID: 30540
새 프로세스 감지: RobloxPlayerBeta.exe PID=30540
첫 번째 RobloxPlayerBeta가 1.2초 이상 유지됨: PID=30540
```

이미 Roblox가 실행 중이면 새로 실행하지 않고 `2. 대상 창 찾기`를 사용하도록 안내합니다.

### 3. `2. 대상 창 찾기`

`2. 대상 창 찾기` 버튼을 누른 뒤 **방금 실행된 첫 번째 Roblox 창을 한 번 클릭**합니다.

프로그램은 선택한 창에서 다음 정보를 가져옵니다.

```text
HWND
PID
Process name
Executable path
Window title
Window class
```

선택된 프로세스가 `RobloxPlayerBeta.exe`인지 확인한 후, 해당 PID의 시스템 Handle Table을 조회합니다.

대상 Event:

```text
\Sessions\<session>\BaseNamedObjects\ROBLOX_singletonEvent
```

일치하는 Event Handle을 찾으면 해당 원본 Handle을 닫습니다.

정상 로그 예시:

```text
대상 발견: Handle=0x644, Name=\Sessions\1\BaseNamedObjects\ROBLOX_singletonEvent
ROBLOX_singletonEvent 원본 핸들을 닫았습니다.
분석 결과: ... / 이름 일치 1개 / 닫기 성공 1개
```

### 4. 두 번째 Roblox 자동 실행

`ROBLOX_singletonEvent` 제거가 성공하면 별도의 추가 버튼을 누를 필요 없이 프로그램이 같은 `RobloxPlayerBeta.exe`를 자동으로 한 번 더 실행합니다.

정상적인 경우:

```text
CreateProcess 반환 PID: 41232
새 프로세스 감지: RobloxPlayerBeta.exe PID=41232
두 번째 RobloxPlayerBeta가 1.2초 이상 유지됨: PID=41232
완료: 첫 PID=30540, 두 번째 PID=41232
```

상태 표시가 **`멀티 실행 완료`**로 바뀌면 두 개의 Roblox Player가 별도 PID로 실행된 것입니다.

두 번째 실행이 실패한 경우 `두 번째 다시 실행` 버튼으로 재시도할 수 있습니다.

---

## 전체 동작 순서

```text
프로그램 실행
   ↓
RobloxPlayerBeta.exe 자동 탐지 또는 직접 지정
   ↓
[1. 첫 Roblox 실행]
   ↓
첫 RobloxPlayerBeta PID 확인
   ↓
[2. 대상 창 찾기]
   ↓
첫 Roblox 창 클릭
   ↓
HWND → PID → RobloxPlayerBeta.exe 검증
   ↓
시스템 Handle Table 조회
   ↓
ROBLOX_singletonEvent 검색
   ↓
해당 원본 Handle 닫기
   ↓
두 번째 RobloxPlayerBeta.exe 자동 실행
   ↓
새 PID 유지 여부 확인
   ↓
멀티 실행 완료
```

---

## 직접 실행 인수

기본값:

```text
--app --rloc ko_kr --gloc ko_kr
```

필요한 경우 UI에서 직접 수정할 수 있습니다.

실행 파일 경로와 인수는 다음 위치에 저장됩니다.

```text
%LOCALAPPDATA%\SessionUnlockerForRoblox\settings.txt
```

---

## 빌드

### 요구 환경

- Windows 10/11 x64
- Visual Studio 2022 권장
- .NET Framework 4.7.2 Developer Pack

### 빌드 방법

1. `SessionUnlockerForRoblox.sln` 열기
2. `SessionUnlockerForRoblox`을 시작 프로젝트로 지정
3. `Release` 또는 `Debug` 빌드
4. 생성된 `SessionUnlockerForRoblox.exe` 실행

프로젝트는 Handle Table 구조를 처리하기 위해 x64로 설정되어 있습니다.

프로그램 Manifest는 관리자 권한 실행을 요청합니다.

---

## 프로젝트 구조

```text
Session-Unlocker-for-Roblox/
├─ SessionUnlockerForRoblox.sln
├─ SessionUnlockerForRoblox/
│  ├─ MainForm.cs
│  ├─ MainForm.Designer.cs
│  ├─ NativeMethods.cs
│  ├─ RobloxExecutableLocator.cs
│  ├─ RobloxHandleService.cs
│  ├─ RobloxLaunchService.cs
│  ├─ AppSettings.cs
│  ├─ Program.cs
│  └─ app.manifest
├─ RobloxPlayerBeta.TestStub/
├─ README.md
├─ CHANGES.md
├─ TEST_CHECKLIST.md
├─ RELEASE_NOTES_v2.1.md
└─ UPLOAD_GUIDE.md
```

---

## 테스트 Stub

`RobloxPlayerBeta.TestStub`은 실제 Roblox 없이 Handle 처리 흐름을 검증하기 위한 테스트 프로젝트입니다.

빌드 결과 파일명은 실제 대상과 동일하게:

```text
RobloxPlayerBeta.exe
```

가 되며, 내부에서:

```text
ROBLOX_singletonEvent
```

를 생성합니다.

따라서 실제 Roblox에 적용하기 전에 다음 흐름을 재현할 수 있습니다.

```text
첫 Stub 실행
→ 대상 창 선택
→ Stub PID 확인
→ singletonEvent 검색
→ Handle Close
→ 두 번째 Stub 자동 실행
```

자세한 테스트 절차는 `TEST_CHECKLIST.md`를 참고하세요.

---

## 문제 해결

### 자동 탐지가 안 됨

`실행 파일 선택`에서 직접 `RobloxPlayerBeta.exe`를 지정합니다.

### 1번 버튼에서 "이미 실행 중"이 표시됨

이미 실행 중인 Roblox를 첫 번째 대상으로 사용할 경우 그대로 `2. 대상 창 찾기`를 진행하면 됩니다.

완전히 처음부터 테스트하려면 `Roblox 모두 종료` 후 다시 1번부터 진행합니다.

### singletonEvent를 못 찾음

첫 번째 Roblox의 **게임 창 자체**를 선택했는지 확인합니다.

진행 로그의 다음 항목을 확인하세요.

```text
Process=RobloxPlayerBeta.exe
Event 객체 형식 인덱스
이름 일치
닫기 성공
```

### singletonEvent는 닫혔는데 두 번째 Roblox가 안 뜸

로그에서 다음 항목을 확인합니다.

```text
CreateProcess 반환 PID
새 프로세스 감지
RobloxPlayerLauncher.exe
RobloxPlayerInstaller.exe
RobloxPlayerBeta 후보가 생성 후 종료됨
```

Roblox 업데이트에 따라 멀티 인스턴스 처리 방식이 바뀔 수 있습니다.

---

## 변경 사항

이번 버전의 상세 변경점은 `CHANGES.md`에 정리되어 있습니다.

핵심 변경은 기존의:

```text
도구 실행 → 사용자가 Roblox를 별도로 실행 → 대상 선택
```

흐름을:

```text
도구 실행 → 1번 버튼으로 첫 Roblox 실행 → 2번 버튼으로 대상 선택 → 두 번째 Roblox 자동 실행
```

으로 변경한 것입니다.

---

## 주의사항

- 이 프로젝트는 Roblox의 공식 기능이 아닙니다.
- Roblox 또는 Windows 업데이트에 따라 내부 객체명이나 프로세스 동작이 변경될 수 있습니다.
- Handle을 직접 다루므로 관리자 권한이 필요합니다.
- 게임 또는 플랫폼의 이용 약관을 확인하고 본인 책임하에 사용하세요.

---

## 개발자

- 도금설계자의 비밀공간
- Original repository: `ko9ma7/Session-Unlocker-for-Roblox`
