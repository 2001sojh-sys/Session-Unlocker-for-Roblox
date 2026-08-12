# 테스트 체크리스트

## 0. 빌드 환경

- [ ] Windows 10/11 x64
- [ ] Visual Studio 2022
- [ ] .NET Framework 4.7.2 Developer Pack 설치
- [ ] Solution Configuration = Debug 또는 Release
- [ ] `SessionUnlockerForRoblox` 시작 프로젝트 지정
- [ ] 프로그램 실행 시 UAC 관리자 권한 요청 확인

---

## 1. 실행 파일 자동 탐지

1. Roblox가 설치된 PC에서 프로그램 실행
2. 경로 입력란 확인

예상 결과:

- [ ] `RobloxPlayerBeta.exe`가 자동 입력됨
- [ ] 로그에 `RobloxPlayerBeta.exe 자동 탐지:` 표시
- [ ] `1. 첫 Roblox 실행` 버튼 활성화

---

## 2. 실행 파일 직접 지정

1. 경로를 비우거나 잘못된 경로 상태 준비
2. `실행 파일 선택` 클릭
3. `RobloxPlayerBeta.exe` 선택

예상 결과:

- [ ] 경로가 정상 반영됨
- [ ] 설정 파일에 저장됨
- [ ] 잘못된 이름의 EXE를 선택하면 경고 표시

---

## 3. 1번 버튼 - 첫 Roblox 실행

사전 조건:

- 실행 중인 `RobloxPlayerBeta.exe` 없음

절차:

1. `1. 첫 Roblox 실행` 클릭

예상 결과:

- [ ] `RobloxPlayerBeta.exe`가 실행됨
- [ ] `CreateProcess 반환 PID` 로그 생성
- [ ] `새 프로세스 감지: RobloxPlayerBeta.exe` 로그 생성
- [ ] 1.2초 이상 유지 시 성공 판정
- [ ] 상태 = `첫 Roblox 실행 완료`
- [ ] `2. 대상 창 찾기` 버튼 활성화

---

## 4. 이미 첫 Roblox가 실행 중인 상태에서 1번 클릭

사전 조건:

- `RobloxPlayerBeta.exe` 1개 이상 실행 중

절차:

1. `1. 첫 Roblox 실행` 클릭

예상 결과:

- [ ] 새 Roblox를 중복 실행하지 않음
- [ ] `Roblox가 이미 실행 중` 안내
- [ ] 기존 Roblox를 사용할 경우 2번으로 진행하라는 메시지

---

## 5. 2번 버튼 - 대상 창 선택

사전 조건:

- 첫 Roblox 실행 중

절차:

1. `2. 대상 창 찾기` 클릭
2. 첫 Roblox 창 클릭

예상 결과:

- [ ] 마우스 선택 모드 시작
- [ ] HWND 표시
- [ ] PID 표시
- [ ] Process = `RobloxPlayerBeta.exe`
- [ ] 실제 실행 경로 표시
- [ ] Window title / class 표시
- [ ] 선택한 프로세스 경로가 실행 파일 경로에 자동 반영

---

## 6. 잘못된 창 선택

절차:

1. `2. 대상 창 찾기` 클릭
2. 메모장 또는 다른 앱 클릭

예상 결과:

- [ ] 해당 프로세스 정보는 읽음
- [ ] `RobloxPlayerBeta.exe가 아닙니다` 경고
- [ ] Handle Close 단계로 진행하지 않음
- [ ] 두 번째 Roblox를 실행하지 않음

---

## 7. singletonEvent 자동 처리

사전 조건:

- 첫 Roblox 창을 정상 선택

예상 로그:

```text
대상 PID ...의 시스템 핸들 테이블을 분석합니다.
Event 객체 중 'ROBLOX_singletonEvent' 이름을 가진 핸들만 닫습니다.
대상 발견: Handle=..., Name=\Sessions\...\ROBLOX_singletonEvent
ROBLOX_singletonEvent 원본 핸들을 닫았습니다.
```

검증:

- [ ] 이름 일치 1개 이상
- [ ] 닫기 성공 1개 이상
- [ ] 첫 Roblox 프로세스가 종료되지 않음

---

## 8. 두 번째 Roblox 자동 실행

singletonEvent 처리 성공 직후 별도 버튼 없이 자동으로 진행됩니다.

예상 결과:

- [ ] 같은 `RobloxPlayerBeta.exe`가 다시 실행됨
- [ ] 첫 PID와 다른 새 PID 감지
- [ ] 새 PID가 1.2초 이상 유지됨
- [ ] 상태 = `멀티 실행 완료`
- [ ] 완료 메시지에 첫 PID / 두 번째 PID 표시

---

## 9. 두 번째 실행 실패 후 재시도

사전 조건:

- singletonEvent 제거 성공
- 두 번째 Player 자동 실행은 실패

절차:

1. `두 번째 다시 실행` 클릭

예상 결과:

- [ ] 첫 Roblox가 살아 있는지 확인
- [ ] 같은 EXE를 다시 실행
- [ ] 새 PID 재감시

---

## 10. Roblox 모두 종료

사전 조건:

- Roblox 1개 또는 2개 실행 중

절차:

1. `Roblox 모두 종료` 클릭

예상 결과:

- [ ] 모든 `RobloxPlayerBeta.exe` 종료 시도
- [ ] 성공/실패 개수 표시
- [ ] 선택 대상 상태 초기화
- [ ] 다시 1번부터 진행 가능

---

## 11. TestStub 통합 테스트

`RobloxPlayerBeta.TestStub`을 빌드합니다.

출력 파일명:

```text
RobloxPlayerBeta.exe
```

테스트 절차:

1. Unlocker의 실행 파일 경로에 TestStub `RobloxPlayerBeta.exe` 지정
2. `1. 첫 Roblox 실행`
3. 첫 Stub 창 확인
4. `2. 대상 창 찾기`
5. 첫 Stub 창 클릭
6. Handle Close 확인
7. 두 번째 Stub 자동 실행 확인

예상 결과:

- [ ] 첫 Stub PID 생성
- [ ] `ROBLOX_singletonEvent` 발견
- [ ] Handle Close 성공
- [ ] 두 번째 Stub이 별도 PID로 실행

---

## 12. 회귀 테스트

- [ ] 자동 탐지 후 프로그램 재시작 시 경로 유지
- [ ] 실행 인수 변경 후 프로그램 재시작 시 값 유지
- [ ] 대상 선택 중 `선택 취소` 정상 동작
- [ ] 도구 자체 창을 클릭해도 대상으로 처리하지 않음
- [ ] 작업 중 버튼 중복 입력 방지
- [ ] 두 번째 실행 후 첫 Roblox PID 유지
- [ ] x64 Debug 빌드
- [ ] x64 Release 빌드
