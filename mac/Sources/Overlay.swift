// 게임 위 작은 창 — 클릭 통과, 포커스 안 뺏음, 전체 화면 게임 위에도 보임
import AppKit

final class OverlayView: NSView {
    var items: [RunningBuff] = []
    var moveMode = false
    static let rowH: CGFloat = 30, width: CGFloat = 230

    override var isFlipped: Bool { true }

    private func fmt(_ s: Double) -> String {
        let n = Int(ceil(max(0, s)))
        return n >= 60 ? String(format: "%d:%02d", n / 60, n % 60) : "\(n)초"
    }

    override func draw(_ dirtyRect: NSRect) {
        NSColor.clear.setFill(); bounds.fill()
        if moveMode {
            let p = NSBezierPath(roundedRect: bounds.insetBy(dx: 1, dy: 1), xRadius: 8, yRadius: 8)
            NSColor(white: 0.1, alpha: 0.85).setFill(); p.fill()
            NSColor.systemOrange.setStroke(); p.lineWidth = 2; p.stroke()
            let t = "끌어서 옮기기 (메뉴에서 ‘위치 옮기기’ 다시 누르면 끝)" as NSString
            t.draw(in: bounds.insetBy(dx: 10, dy: 8), withAttributes: [.font: NSFont.systemFont(ofSize: 12, weight: .semibold), .foregroundColor: NSColor.white])
            if items.isEmpty { return }
        }
        let now = Date()
        for (i, r) in items.enumerated() {
            let y = CGFloat(i) * OverlayView.rowH + (moveMode ? 40 : 0)
            let row = NSRect(x: 0, y: y, width: bounds.width, height: OverlayView.rowH - 3)
            let bg = NSBezierPath(roundedRect: row, xRadius: 7, yRadius: 7)
            let left = r.left(now), cool = r.coolLeft(now)
            let tint: NSColor = r.kind == 1 ? .systemBlue : r.kind == 2 ? .systemPurple : .systemOrange
            NSColor(white: 0.08, alpha: 0.82).setFill(); bg.fill()
            // 남은 시간 막대
            var frac: CGFloat = 0
            if left > 0, r.buff.seconds > 0 { frac = CGFloat(min(1, left / Double(r.buff.seconds))) }
            else if r.hasCool, cool > 0, r.buff.cooldown > 0 { frac = CGFloat(min(1, cool / Double(r.buff.cooldown))) }
            if frac > 0 {
                let bar = NSRect(x: row.minX, y: row.maxY - 3, width: row.width * frac, height: 3)
                tint.withAlphaComponent(0.9).setFill(); NSBezierPath(rect: bar).fill()
            }
            var x: CGFloat = 6
            if let img = Icons.image(r.buff.icon) {
                img.draw(in: NSRect(x: x, y: y + 3, width: 21, height: 21)); x += 26
            }
            let warn = left > 0 && r.buff.warn > 0 && left <= Double(r.buff.warn)
            let timeText: String
            let timeColor: NSColor
            if left > 0 { timeText = fmt(left); timeColor = warn ? .systemRed : .white }
            else if r.hasCool && cool > 0 { timeText = "쿨 " + fmt(cool); timeColor = NSColor(white: 0.7, alpha: 1) }
            else if r.hasCool { timeText = "사용 가능"; timeColor = .systemGreen }
            else { timeText = "끝"; timeColor = .systemRed }
            let tAttr: [NSAttributedString.Key: Any] = [.font: NSFont.monospacedDigitSystemFont(ofSize: 13, weight: .bold), .foregroundColor: timeColor]
            let ts = timeText as NSString
            let tw = ts.size(withAttributes: tAttr).width
            ts.draw(at: NSPoint(x: row.maxX - tw - 8, y: y + 6), withAttributes: tAttr)
            let nAttr: [NSAttributedString.Key: Any] = [.font: NSFont.systemFont(ofSize: 12.5, weight: .semibold), .foregroundColor: NSColor.white]
            let nameRect = NSRect(x: x, y: y + 6, width: row.maxX - tw - 16 - x, height: 18)
            (r.buff.name as NSString).draw(with: nameRect, options: [.usesLineFragmentOrigin, .truncatesLastVisibleLine], attributes: nAttr, context: nil)
        }
    }
}

final class Overlay: NSPanel {
    let view = OverlayView(frame: .zero)
    var onMoved: ((NSPoint) -> Void)?

    init() {
        super.init(contentRect: NSRect(x: 0, y: 0, width: OverlayView.width, height: 40),
                   styleMask: [.borderless, .nonactivatingPanel], backing: .buffered, defer: false)
        isOpaque = false
        backgroundColor = .clear
        hasShadow = false
        level = .screenSaver   // 전체 화면 게임 위에도 (1.0.3: .statusBar 로는 전체 화면에서 안 보였다는 제보)
        isFloatingPanel = true
        collectionBehavior = [.canJoinAllSpaces, .fullScreenAuxiliary, .stationary, .ignoresCycle]
        ignoresMouseEvents = true
        isMovableByWindowBackground = true
        hidesOnDeactivate = false
        contentView = view
        NotificationCenter.default.addObserver(forName: NSWindow.didMoveNotification, object: self, queue: .main) { [weak self] _ in
            guard let self = self, self.view.moveMode else { return }
            self.onMoved?(self.frame.origin)
        }
    }

    override var canBecomeKey: Bool { false }
    override var canBecomeMain: Bool { false }

    func setMoveMode(_ on: Bool) {
        view.moveMode = on
        ignoresMouseEvents = !on
        view.needsDisplay = true
    }

    /// 저장한 위치(왼쪽 위 기준), 없으면 화면 오른쪽 위
    func place(count: Int, cfg: BuffConfig) {
        let h = CGFloat(max(count, 0)) * OverlayView.rowH + (view.moveMode ? 40 : 0)
        let height = max(h, 30)
        let screen = NSScreen.main?.visibleFrame ?? NSRect(x: 0, y: 0, width: 1440, height: 900)
        var top: CGFloat, left: CGFloat
        // 1.0.11: 다른 모니터(좌표가 음수일 수 있음)로 옮겨도 그대로 — 둘 다 -1 이면 아직 안 정함, 어느 화면에도 없으면 기본 자리
        let set = !(cfg.x == -1 && cfg.y == -1) && NSScreen.screens.contains(where: { $0.frame.contains(NSPoint(x: cfg.x + 10, y: cfg.y - 10)) })
        if set { left = CGFloat(cfg.x); top = CGFloat(cfg.y) }
        else { left = screen.maxX - OverlayView.width - 20; top = screen.maxY - 20 }
        let f = NSRect(x: left, y: top - height, width: OverlayView.width, height: height)
        if f != frame { setFrame(f, display: true) }
        view.frame = NSRect(origin: .zero, size: f.size)
        alphaValue = CGFloat(max(30, min(100, cfg.opacity))) / 100
    }
}
