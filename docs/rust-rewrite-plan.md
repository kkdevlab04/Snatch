# Snatch Rust 재구현 계획서 (초안)

작성일: 2026-12-10 · 상태: 초안 (코드 미작성) · 관련 커밋: `41dcefb`

## 1. 결론 요약
- 지금 바로 전체 재구현은 비추천. 편집창(약 6만 자 코드)과 트레이·단축키·클립보드가 Windows 전용이라 작업량이 크다.
- 단계적으로 가려면 **1단계(코어 라이브러리)**부터, 각 단계마다 WPF 버전과 기능을 비교 검증한다.
- Rust로 바꾸는 가장 큰 이득은 메모리·기동 속도. 현재 WPF 앱은 캡처·편집 체감 성능에 문제가 측정되지 않았다(측정 결과 참고).

## 2. 기능 목록 (WPF 현재 기준)

| 영역 | 기능 | 주요 파일 | Rust 난이도 |
|---|---|---|---|
| 캡처 | 영역·전체·창·스크롤 캡처, 포인터 포함, 캡처 제외 표시 | Capture.cs, ScrollCapture.cs, CaptureOverlay | 높음 (GDI/DXGI 필요) |
| 편집기 | 도형·화살표·펜·텍스트·번호·모자이크·자르기·줌·실행취소 | AnnotationWindow*.cs/xaml | 매우 높음 (UI 전부 재작성) |
| 클립보드 | 감시, 큐(10개), 묶음 붙여넣기, 여러 파일 전달 | ClipboardWatcher.cs, App.xaml.cs | 중간 (Win32 클립보드 API) |
| 히스토리 | 100개 보관, 썸네일, 고정, 검색·필터 | ClipHistory.cs, HistoryWindow | 중간 |
| 빠른 붙여넣기 | Alt+V 6개 목록, 전체 보기, 클릭 복사 | QuickPasteWindow.xaml.cs | 중간 |
| 칩·미리보기 | 커서 옆 칩·미리보기, 페이드 | QueueStrip.xaml.cs | 중간 (투명 창) |
| 미니 카드·고정 | 캡처 후 미니 창, 화면 고정 | MiniCardWindow.cs, PinWindow.cs | 중간 |
| 단축키 | 전역 핫키 등록·충돌 시 대체 후보 | Hotkeys.cs, App.xaml.cs | 낮음 (RegisterHotKey) |
| 트레이 | 우클릭 메뉴(다크), 최근 복사, 옵션 | App.xaml.cs, TrayMenuRenderer.cs | 중간 |
| 설정 | 설정창, settings.json | SettingsWindow*, Settings.cs | 낮음~중간 |
| OCR | 마지막 캡처 글자 추출 | OcrService.cs | 중간 (Windows OCR 호출) |
| 단축어 | 텍스트 자동 바꾸기 | TextExpander.cs | 낮음 |
| 유튜브 | 링크 복사 시 자동 다운로드 | YoutubeDownloader.cs | 낮음 (외부 도구 호출) |
| 기타 | 자동실행, 소리, 단일 인스턴스, 토스트, 스페이스 감지 | AutoStart.cs, Sound.cs, ToastManager.cs | 낮음 |

## 3. 권장 단계

| 단계 | 내용 | 완료 기준 |
|---|---|---|
| 0 | 이 표를 기능 체크리스트로 확정 | 항목별 "동일 동작" 정의 |
| 1 | 코어: 캡처, 클립보드 감시, 히스토리 저장소 (UI 없음) | WPF와 같은 파일·히스토리 결과 |
| 2 | 핫키·트레이·설정 | 단축키 등록·충돌 대체 동일 |
| 3 | 빠른 붙여넣기·히스토리 창 | Alt+V, 검색, Enter, 클릭 복사 |
| 4 | 칩·미니 카드·고정 창 (투명·최상위) | 커서 추종, 포커스 안 뺏김 |
| 5 | 편집기 | 도구별 결과 픽셀 비교 |
| 6 | OCR·유튜브·단축어 | 기능 동작 |

## 4. 기술 선택 (검토 대상)
- Windows API: `windows` crate (Win32, 클립보드, 핫키, 캡처).
- UI 후보: egui(가볍고 직접 그림), Tauri(웹 UI, 편집기는 웹 캔버스), Slint.
  - 투명·최상위 칩 창과 커서 추종이 가장 까다로움. 프로토타입으로 먼저 검증.
- 편집기는 UI 프레임워크 선택에 가장 크게 좌우됨.

## 5. 위험
- 편집기 재작성이 전체 공수의 대부분.
- 투명 창·포커스 유지(WS_EX_NOACTIVATE) 동작 차이.
- 기존 WPF 사용자 데이터(`%APPDATA%\Snatch\settings.json`, `history`) 호환.

## 6. 측정 근거 (WPF 현재)
- 편집기 줌 프레임 중앙값 10.7ms, p95 14.8ms (끊김 없음).
- 설정창 열림 약 54ms (웜 상태).
- 따라서 "느림"이 이유라면 Rust 전환보다 개별 UI 전환 효과를 먼저 본다.

## 7. 다음 결정 (사용자)
- 1단계 착수 여부, UI 프레임워크 후보 중 프로토타입 우선순위.
