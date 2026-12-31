// 게임 위 알림 창 (사이트 알림: 내 파티 신청·수락 · 자리 알림 · 인력소 초대) — 1.0.10, 유저 2026-12-28 ‘2번하고 1번’
// 1.0.11 (윈도우판과 같게, 유저 2026-12-31): 최대 2장 · 새 카드가 위에서 밀고 들어옴 · 카드 오른쪽 위에 남은 초 ·
//        자리 알림이면 ‘⌃⇧D 작성자 DM’ (Ctrl+Shift+D 로 작성자 디스코드 DM 열기 + 지원 문구 복사)
// 버프 작은 창과 따로 위치, 클릭 통과, 실제 알림은 20초, 미리 보기는 짧게
import AppKit

struct AlertItem {
    let id: Int; let kind: String; let text: String; let link: String; var at: Date
    var dm: String? = nil       // 작성자 디스코드 번호 (자리 알림)
    var apply: String = ""      // 내 지원 문구 (DM 열 때 클립보드로)
    var life: TimeInterval = 0  // 떠 있는 초 (0 = 20초)
    var sec: TimeInterval { life > 0 ? life : AlertPanel.showSec }
    func left(_ now: Date) -> Int { max(0, Int((sec - now.timeIntervalSince(at)).rounded(.up))) }
}

final class AlertView: NSView {
    var items: [AlertItem] = []          // 오래된 것 → 새 것
    var moveMode = false
    var animAt = Date.distantPast, animShift: CGFloat = 0
    static let gap: CGFloat = 6, width: CGFloat = 320
    override var isFlipped: Bool { true }

    static let headFont = NSFont.systemFont(ofSize: 10.5, weight: .bold)
    static let bodyFont = NSFont.systemFont(ofSize: 12.5, weight: .semibold)

    /// 카드 높이: 글 줄 수에 맞춤 (두 줄까지)
    static func cardH(_ a: AlertItem) -> CGFloat {
        let body = (a.text as NSString).boundingRect(with: NSSize(width: width - 24, height: 200), options: [.usesLineFragmentOrigin],
                                                     attributes: [.font: bodyFont]).height
        return 8 + 14 + 4 + min(ceil(body), 34) + 10
    }
    var shown: [AlertItem] {
        var l = Array(items.reversed())   // 새 알림이 맨 위
        if moveMode && l.isEmpty { l = [AlertItem(id: 0, kind: "applied", text: "끌어서 옮기시기 바랍니다 — 파티 신청·자리 알림이 여기 뜹니다", link: "", at: Date())] }
        return l
    }
    var totalH: CGFloat { shown.reduce(2) { $0 + AlertView.cardH($1) + AlertView.gap } }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill(); bounds.fill()
        let now = Date()
        let t = min(1, now.timeIntervalSince(animAt) / 0.3)
        var y: CGFloat = 1 - (moveMode ? 0 : CGFloat(1 - (1 - pow(1 - t, 3))) * animShift)   // 처음엔 빠르게, 끝은 천천히
        for a in shown {
            let h = AlertView.cardH(a)
            let row = NSRect(x: 1, y: y, width: bounds.width - 2, height: h)
            let bad = ["rejected", "kicked", "disbanded", "invite_no"].contains(a.kind)
            let mine = ["applied", "accepted", "invited", "invite_ok", "left", "withdrawn"].contains(a.kind)
            let edge: NSColor = bad ? NSColor(red: 1, green: 0.43, blue: 0.35, alpha: 1) : mine ? NSColor(red: 0.44, green: 0.9, blue: 0.59, alpha: 1) : NSColor(red: 0.35, green: 0.67, blue: 1, alpha: 1)
            let p = NSBezierPath(roundedRect: row, xRadius: 10, yRadius: 10)
            NSColor(red: 0.09, green: 0.11, blue: 0.15, alpha: 0.95).setFill(); p.fill()
            edge.setStroke(); p.lineWidth = 2; p.stroke()
            var head = a.kind.hasPrefix("watch") ? "메랜99 자리 알림" : (a.kind == "pool" || a.kind.hasPrefix("invite")) ? "메랜99 인력소" : "메랜99 내 파티"
            if a.dm != nil { head += "  ·  ⌃⇧D 작성자 DM" }
            (head as NSString).draw(at: NSPoint(x: row.minX + 12, y: row.minY + 8), withAttributes: [.font: AlertView.headFont, .foregroundColor: edge])
            if !moveMode {   // 남은 초
                let s = "\(a.left(now))초" as NSString
                let w = s.size(withAttributes: [.font: AlertView.headFont]).width
                s.draw(at: NSPoint(x: row.maxX - 12 - w, y: row.minY + 8), withAttributes: [.font: AlertView.headFont, .foregroundColor: NSColor(white: 0.62, alpha: 1)])
            }
            (a.text as NSString).draw(with: NSRect(x: row.minX + 12, y: row.minY + 26, width: row.width - 24, height: h - 32),
                                      options: [.usesLineFragmentOrigin, .truncatesLastVisibleLine],
                                      attributes: [.font: AlertView.bodyFont, .foregroundColor: NSColor.white], context: nil)
            y += h + AlertView.gap
        }
        if moveMode {
            let p = NSBezierPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), xRadius: 9, yRadius: 9)
            p.setLineDash([5, 3], count: 2, phase: 0); NSColor.systemOrange.setStroke(); p.lineWidth = 2; p.stroke()
        }
    }
}

final class AlertPanel: NSPanel {
    let view = AlertView(frame: .zero)
    var onMoved: ((NSPoint) -> Void)?
    static let showSec: TimeInterval = 20
    static let maxCards = 2
    private var anim: Timer?

    init() {
        super.init(contentRect: NSRect(x: 0, y: 0, width: AlertView.width, height: 58),
                   styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false; backgroundColor = .clear; hasShadow = false
        level = .screenSaver
        isFloatingPanel = true
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        ignoresMouseEvents = true; isMovableByWindowBackground = true; hidesOnDeactivate = false
        contentView = view
        NotificationCenter.default.addObserver(forName: NSWindow.didMoveNotification, object: self, queue: .main) { [weak self] _ in
            guard let self = self, self.view.moveMode else { return }
            self.onMoved?(self.frame.origin)
        }
    }
    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    func setMoveMode(_ on: Bool) { view.moveMode = on; ignoresMouseEvents = !on; view.needsDisplay = true }

    /// 새 카드: 위에서 들어오며 아래 카드를 밀어냄, 3장째가 오면 가장 오래된 카드가 빠짐
    static let oldKeepSec: TimeInterval = 3   // 새 알림이 오면 먼저 와 있던 알림은 3초 뒤 사라짐 (윈도우판과 같음)
    func add(_ a: AlertItem) {
        let now = Date()
        for i in view.items.indices where view.items[i].sec - now.timeIntervalSince(view.items[i].at) > AlertPanel.oldKeepSec {
            view.items[i].at = now.addingTimeInterval(AlertPanel.oldKeepSec - view.items[i].sec)
        }
        view.items.append(a)
        if view.items.count > AlertPanel.maxCards { view.items.removeFirst(view.items.count - AlertPanel.maxCards) }
        view.animShift = AlertView.cardH(a) + AlertView.gap
        view.animAt = Date()
        anim?.invalidate()
        anim = Timer.scheduledTimer(withTimeInterval: 1.0 / 60, repeats: true) { [weak self] t in
            guard let self = self else { t.invalidate(); return }
            self.view.needsDisplay = true
            if Date().timeIntervalSince(self.view.animAt) > 0.32 { t.invalidate() }
        }
    }

    /// 지난 알림 빼고 크기·위치 맞추기, 보일 게 없으면 숨김 (1초마다)
    func refresh(cfg: BuffConfig) {
        let now = Date()
        view.items.removeAll { now.timeIntervalSince($0.at) > $0.sec }
        if view.items.isEmpty && !view.moveMode { if isVisible { orderOut(nil) }; return }
        let h = view.totalH
        let screen = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        var left = screen.midX - AlertView.width / 2, top = screen.maxY - 40
        // 1.0.11: 다른 모니터(주 모니터 왼쪽·아래는 좌표가 음수)로 옮겨도 그대로 — 어느 화면에도 없을 때만 기본 자리로
        if let x = cfg.ax, let y = cfg.ay, NSScreen.screens.contains(where: { $0.frame.contains(NSPoint(x: x + 10, y: y - 10)) }) {
            left = CGFloat(x); top = CGFloat(y)
        }
        let f = NSRect(x: left, y: top - h, width: AlertView.width, height: h)
        if f != frame { setFrame(f, display: true) }
        view.frame = NSRect(origin: .zero, size: f.size)
        view.needsDisplay = true
        if !isVisible { orderFrontRegardless() }
    }
}
