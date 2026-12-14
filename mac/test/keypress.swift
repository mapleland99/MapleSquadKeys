// 실행 시험용: 키 하나를 눌렀다 뗌 (GitHub Actions 맥에서 버프 키 감지 확인). 앱에는 안 들어감.
import CoreGraphics
import Foundation
let code = CGKeyCode(Int(CommandLine.arguments.dropFirst().first ?? "0") ?? 0)
let src = CGEventSource(stateID: .hidSystemState)
CGEvent(keyboardEventSource: src, virtualKey: code, keyDown: true)?.post(tap: .cghidEventTap)
usleep(80_000)
CGEvent(keyboardEventSource: src, virtualKey: code, keyDown: false)?.post(tap: .cghidEventTap)
