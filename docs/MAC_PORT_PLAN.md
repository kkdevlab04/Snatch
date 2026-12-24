# Snatch 맥 버전 재작성 계획

방향: Swift + SwiftUI 네이티브 재작성 (추천안 A). 윈도우 코드(WPF/Win32)는 참고용으로만 두고 맥 프로젝트를 새로 만든다.

## 1. 기능 목록 (윈도우 코드 기준)

| 영역 | 윈도우 파일 | 맥 대응 방식 | 작업 ID |
|---|---|---|---|
| 클립보드 감시·히스토리 | ClipboardWatcher.cs, ClipHistory.cs | NSPasteboard changeCount 폴링 | F-001 |
| 전역 단축키 | Hotkeys.cs, Win32.cs | Carbon RegisterEventHotKey 또는 CGEventTap (손쉬운 사용 권한 필요) | F-002 |
| 화면 캡처 | Capture.cs, CaptureOverlay.xaml(.cs) | ScreenCaptureKit (화면 기록 권한 필요) | F-003 |
| 스크롤 캡처 | ScrollCapture.cs, ScrollBadge.cs | 캡처 연속 + 이미지 이어붙이기 | F-004 |
| 주석(편집기) | AnnotationWindow*.cs/.xaml | SwiftUI Canvas + 도형 모델 | U-001 |
| 고정 창 | PinWindow.cs | NSPanel (항상 위) | U-002 |
| 미니카드·큐 스트립 | MiniCardWindow.cs, QueueStrip.xaml(.cs) | SwiftUI 창 / 메뉴바 패널 | U-003 |
| 빠른 붙여넣기 | QuickPasteWindow.xaml(.cs) | SwiftUI 팝업 + 시스템 붙여넣기 이벤트 | F-005 |
| 토스트 알림 | ToastManager.cs, ToastWindow.xaml(.cs) | UserNotifications 또는 자체 토스트 창 | U-004 |
| OCR | OcrService.cs | Vision 프레임워크 (VNRecognizeTextRequest) | F-006 |
| 텍스트 확장(단축어) | TextExpander.cs | CGEventTap 키 입력 감시 | F-007 |
| 설정 | Settings.cs, SettingsWindow.xaml(.cs) | UserDefaults / JSON 파일 + SwiftUI Settings | U-005 |
| 자동 시작 | AutoStart.cs | SMAppService.mainApp | F-008 |
| 다운로드 감시 | DownloadWatcher.cs | FSEvents 또는 DispatchSource (~/Downloads) | F-009 |
| 유튜브 다운로드 | YoutubeDownloader.cs | yt-dlp 외부 프로세스 호출 (Process) | F-010 |
| 소리 | Sound.cs | NSSound / AVAudioPlayer | F-011 |
| 아이콘 추출 | IconExtract.cs | NSWorkspace.icon(forFile:) | F-012 |
| 입력 상자 | InputBox.cs | SwiftUI alert / sheet | U-006 |
| 칩/즐겨찾기 | Settings.cs (Favorite) | 설정 모델 그대로 이식 | F-013 |
| 곱하기 셰이더 효과 | MultiplyEffect.cs, Multiply.hlsl/.ps | CoreImage 필터 (blendMode multiply) 또는 생략 여부 결정 | U-007 |

## 2. 맥 쪽 필수 권한 (사용자 설정 필요)
- 손쉬운 사용 (단축키·텍스트 확장)
- 화면 기록 (캡처·스크롤 캡처)
- 알림 (토스트 대체 시)

권한 안내 화면을 첫 실행 때 띄우는 것도 포함한다.

## 3. 단계별 순서 (1개 먼저 → 검증 → 나머지)
1. Phase 0 — 프로젝트 뼈대: Xcode 프로젝트, 메뉴바 앱, 설정 저장 (F-014, Critical)
2. Phase 1 — 클립보드 히스토리 + 전역 단축키 (F-001, F-002)
3. Phase 2 — 캡처 + 주석 편집기 + 고정 창 (F-003, U-001, U-002)
4. Phase 3 — OCR, 텍스트 확장, 빠른 붙여넣기 (F-006, F-007, F-005)
5. Phase 4 — 스크롤 캡처, 다운로드 감시, 유튜브 다운로드, 자동 시작 (F-004, F-009, F-010, F-008)
6. Phase 5 — 토스트·사운드·아이콘·기타 UI 마감 (U-004, F-011, F-012, U-006, U-007)

각 단계마다 맥에서 빌드·실행해서 확인 후 다음 단계로 간다.

## 4. 이 환경(윈도우)의 한계
- Swift/Xcode는 맥에서만 빌드·실행 가능. 윈도우에서는 컴파일 검증 불가.
- 따라서 코드는 맥에서 빌드 확인이 필요하다.

## 5. 작업 상태 (CLAUDE.md Task ID 체계)
- F-014 (Phase 0 뼈대): IN_PROGRESS — `mac/` 폴더에 XcodeGen `project.yml` + 메뉴바 앱 진입점 작성. 맥에서 `xcodegen generate` 후 빌드 미확인.
- 나머지 항목은 TODO. 완료는 맥에서 검증된 뒤에만 DONE으로 바꾼다.

## 6. 빌드 방법 (맥)
```
brew install xcodegen
cd mac && xcodegen generate && open Snatch.xcodeproj
```
