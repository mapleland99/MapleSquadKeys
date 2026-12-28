// 1.0.10 게임 위 알림 창 (사이트 알림: 내 파티 신청·수락 · 자리 알림 · 인력소 초대) — 유저 2026-12-28 ‘2번하고 1번’
// 버프 작은 창과 따로 위치(메뉴 ‘알림 창 위치 옮기기’), 클릭 통과, 알림 하나 = 카드 하나, 20초 뒤 사라짐, 최대 3개
import AppKit

struct AlertItem { let id: Int; let kind: String; let text: String; let link: String; let at: Date }

final class AlertView: NSView {
    var items: [AlertItem] = []
    var moveMode = false
    static let rowH: CGFloat = 58, width: CGFloat = 300
    override var isFlipped: Bool { true }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill(); bounds.fill()
        var list = items
        if moveMode && list.isEmpty { list = [AlertItem(id: 0, kind: "applied", text: "끌어서 옮기세요 — 파티 신청·자리 알림이 여기 떠요", link: "", at: Date())] }
        for (i, a) in list.enumerated() {
            let y = CGFloat(i) * AlertView.rowH
            let row = NSRect(x: 1, y: y + 1, width: bounds.width - 2, height: AlertView.rowH - 6)
            let bad = ["rejected", "kicked", "disbanded", "invite_no"].contains(a.kind)
            let mine = ["applied", "accepted", "invited", "invite_ok", "left", "withdrawn"].contains(a.kind)
            let edge: NSColor = bad ? NSColor(red: 1, green: 0.43, blue: 0.35, alpha: 1) : mine ? NSColor(red: 0.44, green: 0.9, blue: 0.59, alpha: 1) : NSColor(red: 0.35, green: 0.67, blue: 1, alpha: 1)
            let p = NSBezierPath(roundedRect: row, xRadius: 9, yRadius: 9)
            NSColor(red: 0.09, green: 0.11, blue: 0.15, alpha: 0.95).setFill(); p.fill()
            edge.setStroke(); p.lineWidth = 2; p.stroke()
            let head = a.kind.hasPrefix("watch") ? "메랜99 자리 알림" : (a.kind == "pool" || a.kind.hasPrefix("invite")) ? "메랜99 인력소" : "메랜99 내 파티"
            (head as NSString).draw(at: NSPoint(x: row.minX + 11, y: row.minY + 5), withAttributes: [.font: NSFont.systemFont(ofSize: 10.5, weight: .bold), .foregroundColor: edge])
            (a.text as NSString).draw(with: NSRect(x: row.minX + 11, y: row.minY + 20, width: row.width - 22, height: row.height - 22),
                                      options: [.usesLineFragmentOrigin, .truncatesLastVisibleLine],
                                      attributes: [.font: NSFont.systemFont(ofSize: 12.5, weight: .semibold), .foregroundColor: NSColor.white], context: nil)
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

    func add(_ a: AlertItem) {
        view.items.append(a)
        if view.items.count > 3 { view.items.removeFirst(view.items.count - 3) }
    }

    /// 지난 알림 빼고 크기·위치 맞추기, 보일 게 없으면 숨김 (1초마다)
    func refresh(cfg: BuffConfig) {
        let now = Date()
        view.items.removeAll { now.timeIntervalSince($0.at) > AlertPanel.showSec }
        let rows = view.moveMode && view.items.isEmpty ? 1 : view.items.count
        if rows == 0 { if isVisible { orderOut(nil) }; return }
        let h = CGFloat(rows) * AlertView.rowH
        let screen = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        var left = screen.midX - AlertView.width / 2, top = screen.maxY - 40
        if let x = cfg.ax, let y = cfg.ay, x >= 0, y >= 0 { left = CGFloat(x); top = CGFloat(y) }
        let f = NSRect(x: left, y: top - h, width: AlertView.width, height: h)
        if f != frame { setFrame(f, display: true) }
        view.frame = NSRect(origin: .zero, size: f.size)
        view.needsDisplay = true
        if !isVisible { orderFrontRegardless() }
    }
}
