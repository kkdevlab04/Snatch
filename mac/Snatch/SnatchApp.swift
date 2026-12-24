import SwiftUI

// 메뉴바 앱 진입점. Dock 아이콘 없이 상단 메뉴바에만 상주 (LSUIElement).
@main
struct SnatchApp: App {
    var body: some Scene {
        MenuBarExtra("Snatch", systemImage: "scissors") {
            Button("설정…") {
                NSApp.activate(ignoringOtherApps: true)
                NSApp.sendAction(Selector(("showSettingsWindow:")), to: nil, from: nil)
            }
            .keyboardShortcut(",")

            Divider()

            Button("종료") { NSApp.terminate(nil) }
                .keyboardShortcut("q")
        }

        Settings {
            Text("설정 (준비 중)")
                .frame(width: 320, height: 140)
        }
    }
}
