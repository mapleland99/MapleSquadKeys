// 버프 키 감지 — 정한 키가 눌렸는지 ‘보기만’ 한다.
// NSEvent 전역 감시(손쉬운 사용 권한 필요)는 키를 막거나 바꾸지 못하고, 입력을 보내지도 않는다. 키 기록을 남기거나 서버로 보내지 않는다.
import AppKit
import ApplicationServices

enum KeyNames {
    /// 키보드 배열과 상관없이 같은 이름 (한글 입력 상태에서도 ㄴ → S)
    static let byCode: [UInt16: String] = [
        0: "A", 1: "S", 2: "D", 3: "F", 4: "H", 5: "G", 6: "Z", 7: "X", 8: "C", 9: "V", 11: "B", 12: "Q", 13: "W", 14: "E", 15: "R",
        16: "Y", 17: "T", 18: "1", 19: "2", 20: "3", 21: "4", 22: "6", 23: "5", 24: "=", 25: "9", 26: "7", 27: "-", 28: "8", 29: "0",
        30: "]", 31: "O", 32: "U", 33: "[", 34: "I", 35: "P", 37: "L", 38: "J", 39: "'", 40: "K", 41: ";", 42: "\\", 43: ",", 44: "/",
        45: "N", 46: "M", 47: ".", 50: "`",
        36: "Enter", 48: "Tab", 49: "Space", 51: "Backspace", 53: "Esc", 117: "Delete", 115: "Home", 119: "End", 116: "PageUp", 121: "PageDown",
        114: "Insert", 123: "Left", 124: "Right", 125: "Down", 126: "Up",
        122: "F1", 120: "F2", 99: "F3", 118: "F4", 96: "F5", 97: "F6", 98: "F7", 100: "F8", 101: "F9", 109: "F10", 103: "F11", 111: "F12",
        105: "F13", 107: "F14", 113: "F15",
        82: "NumPad0", 83: "NumPad1", 84: "NumPad2", 85: "NumPad3", 86: "NumPad4", 87: "NumPad5", 88: "NumPad6", 89: "NumPad7",
        91: "NumPad8", 92: "NumPad9", 65: "NumPad.", 67: "NumPad*", 69: "NumPad+", 75: "NumPad/", 78: "NumPad-", 76: "NumEnter",
    ]
    /// 수식키 혼자 (예: 버프 키를 Shift 로) — flagsChanged 의 keyCode
    static let modCode: [UInt16: String] = [56: "Shift", 60: "Shift", 59: "Ctrl", 62: "Ctrl", 58: "Option", 61: "Option", 55: "Cmd", 54: "Cmd"]

    static func modFlag(_ name: String) -> NSEvent.ModifierFlags {
        switch name {
        case "Shift": return .shift
        case "Ctrl": return .control
        case "Option", "Alt": return .option
        case "Cmd": return .command
        default: return []
        }
    }

    /// "Ctrl+1" → (수식키, 키). 윈도우 설정에서 온 "Alt+" 는 Option 으로 본다
    static func parse(_ s: String) -> (mods: NSEvent.ModifierFlags, key: String) {
        var k = s, m: NSEvent.ModifierFlags = []
        while true {
            if k.hasPrefix("Ctrl+") { m.insert(.control); k.removeFirst(5) }
            else if k.hasPrefix("Alt+") { m.insert(.option); k.removeFirst(4) }
            else if k.hasPrefix("Option+") { m.insert(.option); k.removeFirst(7) }
            else if k.hasPrefix("Shift+") { m.insert(.shift); k.removeFirst(6) }
            else if k.hasPrefix("Cmd+") { m.insert(.command); k.removeFirst(4) }
            else { break }
        }
        if k == "Alt" { k = "Option" }
        return (m, k)
    }

    /// 눌린 키 이름 (수식키 포함) — 설정 창에서 키 정할 때
    static func name(of e: NSEvent) -> String? {
        if e.type == .flagsChanged {
            guard let n = modCode[e.keyCode], e.modifierFlags.contains(modFlag(n)) else { return nil }
            return n
        }
        guard let base = byCode[e.keyCode] else { return nil }
        var p = ""
        let f = e.modifierFlags
        if f.contains(.control) { p += "Ctrl+" }
        if f.contains(.option) { p += "Option+" }
        if f.contains(.shift) { p += "Shift+" }
        if f.contains(.command) { p += "Cmd+" }
        return p + base
    }

    /// 1.0.11 커맨드 키 (아란 ↓↓+공격 등, 유저 2026-12-31): 키 이름을 ">" 로 이어 저장 — 예: "Down>Down>Ctrl"
    static func steps(_ s: String) -> [String] { s.components(separatedBy: ">").filter { !$0.isEmpty } }
    static func isCombo(_ s: String) -> Bool { s.contains(">") }
    static let comboGap: TimeInterval = 0.6   // 커맨드 키 사이 최대 간격(초)

    /// 화면에 보일 이름 (맥 기호)
    static func pretty(_ s: String) -> String {
        if s.isEmpty { return "키 정하기" }
        if isCombo(s) { return steps(s).map { pretty($0) }.joined(separator: " + ") }
        if s == "Down" { return "↓" }; if s == "Up" { return "↑" }; if s == "Left" { return "←" }; if s == "Right" { return "→" }
        return s.replacingOccurrences(of: "Option", with: "⌥").replacingOccurrences(of: "Alt", with: "⌥")
            .replacingOccurrences(of: "Ctrl", with: "⌃").replacingOccurrences(of: "Cmd", with: "⌘")
            .replacingOccurrences(of: "Shift", with: "⇧")
    }
}

final class KeyWatcher {
    var onBuffKey: ((Int) -> Void)?           // 버프 번호
    var onPartyKey: ((String) -> Void)?       // F7 · F8 · F9 → "reset" · "stop" · "start"
    var onDmKey: (() -> Void)?        // 1.0.11 Ctrl+Shift+D
    var off = false                    // 1.0.11 단축키 OFF
    var buffs: [Buff] = []
    var gameOnly = true
    var chatKeys: Set<String> = []            // 1.0.9: 채팅 여는 키 (모두·파티·친구·길드·원정대에게) — 누르면 채팅 시작, 다음 Enter·Esc 가 끝
    var paused = false                        // 설정 창에서 키를 정하는 중
    private var monitors: [Any] = []
    private var down: Set<UInt16> = []
    private var chat = false, chatAt = Date.distantPast
    // 1.0.6 (유저 2026-12-17 ‘맥은 채팅 치는데도 버프가 등록됨’): 맥 한글 입력기는 글자를 조합하던 중 Enter 를 누르면
    //   첫 Enter 가 조합만 끝내고(게임은 아직 채팅 중) 두 번째 Enter 에 보내지는 일이 있어, Enter 를 번갈아 세면 한 번씩 밀림
    //   → 다음 채팅 때 ‘채팅 아님’으로 알고 글자가 버프 키로 잡힘. 채팅을 닫은 Enter 뒤 2.5초 안에 다른 키 없이 또 Enter = 같은 보내기로 보고 무시
    private var closedAt = Date.distantPast, keysSinceClose = 0

    /// 손쉬운 사용 권한 (없으면 맥이 허용 창을 띄움)
    static func trusted(prompt: Bool) -> Bool {
        let opts = [kAXTrustedCheckOptionPrompt.takeUnretainedValue() as String: prompt] as CFDictionary
        return AXIsProcessTrustedWithOptions(opts)
    }

    func start() {
        stop()
        if let m = NSEvent.addGlobalMonitorForEvents(matching: [.keyDown, .keyUp, .flagsChanged], handler: { [weak self] e in self?.handle(e) }) {
            monitors.append(m)
        }
    }
    func stop() { monitors.forEach { NSEvent.removeMonitor($0) }; monitors = [] }

    /// 지금 앞에 있는 앱이 메이플스토리 월드인지 — 앱 이름·번들 ID 로만 (1.0.11, 윈도우판과 같게):
    ///   예전엔 ‘maple’·‘메이플’만 들어가도 게임으로 봐서 이 프로그램(번들 ID 에 maple)·브라우저 창도 잡혔음
    static func frontIsGame() -> (Bool, String) {
        guard let app = NSWorkspace.shared.frontmostApplication else { return (false, "") }
        let name = app.localizedName ?? ""
        if app.processIdentifier == ProcessInfo.processInfo.processIdentifier { return (false, name) }
        let n = name.lowercased(), b = (app.bundleIdentifier ?? "").lowercased()
        let ok = n.contains("maplestory worlds") || n.contains("maplestoryworlds") || n.contains("메이플스토리 월드") || n == "msw"
            || b.contains("maplestoryworlds") || b.hasSuffix(".msw") || b.contains(".msw.")
            || n.contains("parsec") || b.contains("parsec")   // 원격 플레이 Parsec
        return (ok, name)
    }

    /// 지금 ‘게임 채팅 중’으로 보고 버프 키를 쉬는지 (메뉴에 표시 · ‘채팅 상태 풀기’)
    var chatting: Bool { inChat() }
    func clearChat() { chat = false; closedAt = .distantPast; down.removeAll() }

    private func inChat() -> Bool {
        if chat && Date().timeIntervalSince(chatAt) > 20 { chat = false }
        return chat
    }

    private func handle(_ e: NSEvent) {
        if paused { return }
        switch e.type {
        case .keyUp:
            down.remove(e.keyCode)
        case .keyDown:
            // 1.0.8 (유저 2026-12-17 ‘Esc 눌러도 채팅 상태가 안 풀리고 버프가 씹힘’): 키를 뗀 신호(keyUp)를 한 번 놓치면
            //   그 키가 down 에 남아 다음부터 아예 무시됐음 (Enter·Esc 도). 맥은 꾹 누름을 isARepeat 로 알 수 있으니 keyDown 은 그것만 봄
            if e.isARepeat { return }   // 꾹 누르고 있으면 한 번만
            // 1.0.11 자리 알림 → 작성자 디코 DM (윈도우판 Ctrl+Shift+D 와 같음): 알림이 떠 있을 때만 앱이 받음
            if e.keyCode == 2 && e.modifierFlags.contains(.control) && e.modifierFlags.contains(.shift) { onDmKey?(); return }
            if off { return }   // 1.0.11 메뉴 ‘단축키 ON’ 을 끈 동안 (버프 키·F7·F8·F9 무시)
            guard let base = KeyNames.byCode[e.keyCode] else { return }
            // 파티 타이머: F9 전체 시작 · F8 전체 정지 · F7 전체 초기화 (사이트 파티 타이머 화면이 열려 있을 때만 서버가 받음)
            if base == "F9" { onPartyKey?("start"); return }
            if base == "F8" { onPartyKey?("stop"); return }
            if base == "F7" { onPartyKey?("reset"); return }
            let here = !gameOnly || KeyWatcher.frontIsGame().0
            if base == "Enter" || base == "NumEnter" {   // 게임 채팅창 열기/보내기
                guard here else { return }
                let now = Date()
                if chat { chat = false; closedAt = now; keysSinceClose = 0 }
                else if now.timeIntervalSince(closedAt) < 2.5 && keysSinceClose == 0 { closedAt = .distantPast }   // 한글 조합 끝내기 + 보내기 두 번째 Enter
                else { chat = true; chatAt = now }
                return
            }
            if base == "Esc" { chat = false; return }
            keysSinceClose += 1
            if here && chatKeys.contains(base) { chat = true; chatAt = Date(); return }   // 1.0.9: 채팅 단축키로 연 채팅
            if !here || inChat() { return }
            match(key: base, flags: e.modifierFlags)
        case .flagsChanged:
            guard let n = KeyNames.modCode[e.keyCode] else { return }
            let pressed = e.modifierFlags.contains(KeyNames.modFlag(n))
            if !pressed { down.remove(e.keyCode); return }
            if down.contains(e.keyCode) { return }
            down.insert(e.keyCode)
            let here = !gameOnly || KeyWatcher.frontIsGame().0
            if !here || inChat() { return }
            match(key: n, flags: [])
        default:
            break
        }
    }

    private var hist: [(String, Date)] = []   // 1.0.11 커맨드 키용: 최근 누른 키
    private func match(key: String, flags: NSEvent.ModifierFlags) {
        let now = Date()
        hist.append((key, now)); if hist.count > 8 { hist.removeFirst(hist.count - 8) }
        for (i, b) in buffs.enumerated() where KeyNames.isCombo(b.key) {
            let st = KeyNames.steps(b.key)
            guard st.count >= 2, st.count <= hist.count else { continue }
            let tail = Array(hist.suffix(st.count))
            var ok = true
            for j in 0..<st.count {
                if KeyNames.parse(st[j]).key != tail[j].0 { ok = false; break }
                if j > 0 && tail[j].1.timeIntervalSince(tail[j - 1].1) > KeyNames.comboGap { ok = false; break }
            }
            if ok { hist.removeAll(); onBuffKey?(i) }
        }
        for (i, b) in buffs.enumerated() where !KeyNames.isCombo(b.key) {
            let (m, k) = KeyNames.parse(b.key)
            if k != key { continue }
            // 정한 수식키가 안 눌렸으면 아님 (수식키 없이 정한 키는 수식키 상관없이)
            if m.contains(.control) && !flags.contains(.control) { continue }
            if m.contains(.option) && !flags.contains(.option) { continue }
            if m.contains(.shift) && !flags.contains(.shift) { continue }
            if m.contains(.command) && !flags.contains(.command) { continue }
            onBuffKey?(i)
        }
    }
}
