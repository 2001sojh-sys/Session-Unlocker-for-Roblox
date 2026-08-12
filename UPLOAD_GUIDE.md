# 기존 GitHub 저장소 업로드 가이드

대상 저장소:

```text
ko9ma7/Session-Unlocker-for-Roblox
```

이 폴더의 파일들은 저장소 루트에 그대로 덮어쓸 수 있도록 구성되어 있습니다.

## 권장 방법 - 새 브랜치 후 업로드

기존 저장소를 로컬에 clone한 상태에서 이 패키지의 파일을 저장소 루트에 덮어씁니다.

그 다음:

```bash
git status
git checkout -b feature/guided-auto-multi-launch
git add README.md CHANGES.md TEST_CHECKLIST.md UPLOAD_GUIDE.md RELEASE_NOTES_v2.1.md PR_DESCRIPTION.md COMMIT_MESSAGE.txt SessionUnlockerForRoblox.sln SessionUnlockerForRoblox RobloxPlayerBeta.TestStub .gitignore .gitattributes
git commit -F COMMIT_MESSAGE.txt
git push -u origin feature/guided-auto-multi-launch
```

GitHub에서 Pull Request를 만들 때 `PR_DESCRIPTION.md`의 내용을 본문으로 사용할 수 있습니다.

## master에 직접 반영하는 경우

저장소 정책상 직접 push가 허용되고 별도 브랜치가 필요 없다면:

```bash
git status
git add README.md CHANGES.md TEST_CHECKLIST.md UPLOAD_GUIDE.md RELEASE_NOTES_v2.1.md PR_DESCRIPTION.md COMMIT_MESSAGE.txt SessionUnlockerForRoblox.sln SessionUnlockerForRoblox RobloxPlayerBeta.TestStub .gitignore .gitattributes
git commit -F COMMIT_MESSAGE.txt
git push origin master
```

## GitHub 웹에서 직접 업로드하는 경우

1. 저장소의 `Add file` → `Upload files`
2. 기존 파일을 새 파일로 교체
3. 다음 새 문서 추가
   - `CHANGES.md`
   - `TEST_CHECKLIST.md`
   - `UPLOAD_GUIDE.md`
   - `RELEASE_NOTES_v2.1.md`
   - `PR_DESCRIPTION.md`
4. `SessionUnlockerForRoblox/`의 변경된 소스 업로드
5. `RobloxPlayerBeta.TestStub/` 폴더 추가
6. Commit message는 `COMMIT_MESSAGE.txt` 사용

## 업로드 전 확인

```text
SessionUnlockerForRoblox.sln
SessionUnlockerForRoblox/MainForm.cs
SessionUnlockerForRoblox/MainForm.Designer.cs
SessionUnlockerForRoblox/RobloxLaunchService.cs
SessionUnlockerForRoblox/RobloxHandleService.cs
SessionUnlockerForRoblox/RobloxExecutableLocator.cs
README.md
CHANGES.md
TEST_CHECKLIST.md
```

이 파일들이 모두 포함됐는지 확인하세요.

## 빌드 산출물은 업로드하지 않음

다음 폴더/파일은 Git에 올리지 않습니다.

```text
.vs/
bin/
obj/
*.user
*.suo
*.pdb
```

`.gitignore`에 포함되어 있습니다.
