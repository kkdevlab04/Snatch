# Snatch 프로젝트 규칙

> 전역 규칙(`~/.claude/CLAUDE.md`) 14장의 최소 규격 6개. 작성 2026-12-15(화) KST.
> Windows용 WPF(C#) 캡처·클립보드 앱. 저장소 루트가 곧 프로젝트 폴더다.
> 루프 대상은 `TASKS.md`의 `TODO` 중 `specs/작업ID.md`가 있고 그 파일에 「확정」이 적힌 것뿐이다.

## 1. 검증 명령 (게이트)

```bash
dotnet build Snatch.csproj -c Debug -nologo
```

- 오류 0개가 기준이다. 경고는 새로 늘리지 않는다. 2026-12-15 `master`(`41dcefb`) 기준 오류 0·경고 2, 약 13초.
- 테스트 프로젝트가 없다. 버그를 고치면 재현 절차를 아래 「실수 기록」에 적는다.
- `-c Release`와 `dotnet publish`는 게이트에 쓰지 않는다.

## 2. 실행 방법

- 루프에서는 앱을 띄우지 않는다.
- 이유 1: 설정과 클립보드 기록 위치가 `%APPDATA%\Snatch`로 고정이다. 실사용 데이터와 분리할 방법이 없다.
- 이유 2: 단일 실행 잠금(`Snatch_SingleInstance`)이 사용 중인 앱과 충돌한다.
- 화면 확인이 필요한 작업은 게이트 통과 후 「유저 확인 전」으로 보고한다.
- 사람이 띄울 때: `dotnet run --project Snatch.csproj` 또는 `dist\Snatch.exe`.

## 3. 배포

- 본서버·스테이징이 없다. 배포는 `publish.ps1`(`publish.bat`)이다. `dist\Snatch.exe`를 새로 만들고, 실행 중인 앱을 끄고 바꾼 뒤 다시 띄운다.
- 유저가 쓰고 있는 앱을 바꾸는 일이라 승인 후에만 한다. 루프는 `approval-queue.md`에 올린다.
- 기준 브랜치 `master`, 원격 `origin`(GitHub). 푸시는 승인 후.

## 4. 허용 경로

- 루프 작업 폴더 `.worktrees/loop` 안.
- 원래 작업 폴더(`.worktrees` 밖)의 파일은 읽기만 한다. 깃발 파일 2개(`loop-active.flag`, `loop-stop.flag`)만 예외다.

## 5. 금지 범위

- `publish.ps1`·`publish.bat` 실행과 수정, `dist/` 쓰기.
- 앱 실행, 실행 중인 `Snatch.exe` 종료.
- `%APPDATA%\Snatch`와 레지스트리 자동 시작 키(`HKCU\...\Run`) 쓰기.
- 원래 작업 폴더의 `mac/`·`docs/`(유저 작업물)와 형제 저장소 `Snatch-rs`.
- 새 NuGet 패키지 추가. 필요하면 승인 큐에 올린다.
- `git push`.

## 6. 롤백

- 루프 결과(로컬 커밋): 루프 브랜치에서 해당 커밋을 `git revert` 한다.
- 배포본: `dist\Snatch.old.exe`가 직전 실행 파일이다. 앱을 끄고 `Snatch.exe`로 복사해 되돌린다. 직전 1회분만 남는다.
- 롤백도 승인 후에 한다.

## 실수 기록

- (없음)
