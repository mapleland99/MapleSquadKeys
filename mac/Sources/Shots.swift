// 빌드 확인용 화면 사진: ‘MapleSquadKeys --shots 폴더’ → 설정 창 탭 5개(화이트·블랙) · 사냥터 추가 창 · 알림 카드 · 버프 창을 PNG 로 저장하고 끝남
// GitHub Actions 맥 러너에서만 씀 (보통 실행에는 영향 없음). 설정 파일·토큰은 건드리지 않음 (예시 값으로 그림)
import AppKit

enum Shots {
    static func png(_ view: NSView, _ path: String) {
        view.layoutSubtreeIfNeeded()
        guard let rep = view.bitmapImageRepForCachingDisplay(in: view.bounds) else { return }
        view.cacheDisplay(in: view.bounds, to: rep)
        // 창 배경은 창 틀이 그려서 사진에 안 들어감 → 테마 배경색을 깔고 그 위에 (블랙 테마가 하얗게 나오던 것)
        let size = view.bounds.size
        let out = NSBitmapImageRep(bitmapDataPlanes: nil, pixelsWide: rep.pixelsWide, pixelsHigh: rep.pixelsHigh, bitsPerSample: 8, samplesPerPixel: 4,
                                   hasAlpha: true, isPlanar: false, colorSpaceName: .deviceRGB, bytesPerRow: 0, bitsPerPixel: 0)
        guard let o = out, let ctx = NSGraphicsContext(bitmapImageRep: o) else { return }
        o.size = size
        NSGraphicsContext.saveGraphicsState(); NSGraphicsContext.current = ctx
        view.effectiveAppearance.performAsCurrentDrawingAppearance { NSColor.windowBackgroundColor.setFill(); NSRect(origin: .zero, size: size).fill() }
        rep.draw(in: NSRect(origin: .zero, size: size), from: .zero, operation: .sourceOver, fraction: 1, respectFlipped: false, hints: nil)
        NSGraphicsContext.restoreGraphicsState()
        try? o.representation(using: .png, properties: [:])?.write(to: URL(fileURLWithPath: path))
    }

    static func sampleCfg() -> BuffConfig {
        var c = BuffConfig()
        c.buffs = [Buff(name: "샤프 아이즈", seconds: 300, key: "S", warn: 5, share: true, icon: 3121002, cooldown: 0, mute: false),
                   Buff(name: "하이퍼 바디", seconds: 300, key: "D", warn: 10, share: false, icon: 1301007, cooldown: 0, mute: false),
                   Buff(name: "메소 가드", seconds: 180, key: "Shift", warn: 5, share: true, icon: 4211005, cooldown: 0, mute: true),
                   Buff(name: "콤보 드레인", seconds: 120, key: "Down>Down>Ctrl", warn: 10, share: false, icon: 21100005, cooldown: 0, mute: false),
                   Buff(name: "경쿠 15분", seconds: 900, key: "", warn: 10, share: false, icon: 900200, cooldown: 0, mute: false)]
        c.chars = [CharProfile(name: "기본", buffs: c.buffs), CharProfile(name: "보마", buffs: [])]
        c.cur = 0; c.chatKeys = "F1, F2"
        return c
    }
    static let watchSample = "ON\t1\nW\t0\t망각의 길 2\t우4,좌34\t\t\nW\t1\t“망각4” 검색어\t2층,우4,우1\t5,6\tjjul\nW\t2\t망각의 길 4\t\t\tdelivery\n" +
        ["1층", "2층", "3층", "4층", "좌1", "우1", "좌2", "우2", "좌3", "우3", "좌4", "우4", "배달심", "심매미"].map { "S\t\($0)" }.joined(separator: "\n") +
        "\nA\t시간의 신전\t망각의 길 2\t망2\nA\t시간의 신전\t망각의 길 4\t망4\nA\t리프레\t남겨진 용의 둥지\t남용둥\nA\t리프레\t블루 와이번의 둥지\t블와\n"

    static func run(dir: String) {
        try? FileManager.default.createDirectory(atPath: dir, withIntermediateDirectories: true)
        NSApp.setActivationPolicy(.regular)
        for b in sampleCfg().buffs { _ = Icons.image(b.icon) }   // 아이콘 미리 받아 두기
        RunLoop.current.run(until: Date().addingTimeInterval(4))
        for (dark, tag) in [(false, "white"), (true, "black")] {
            NSApp.appearance = NSAppearance(named: dark ? .darkAqua : .aqua)
            let s = SettingsWindow(cfg: sampleCfg())
            s.fillWatch(watchSample)
            s.showWindow(nil)
            guard let w = s.window, let cv = w.contentView else { continue }
            for i in 0..<5 {
                s.tabs.selectTabViewItem(at: i)
                if i == 2 { s.fillWatch(watchSample) }
                RunLoop.current.run(until: Date().addingTimeInterval(0.3))
                png(cv, "\(dir)/settings-\(i + 1)-\(tag).png")
            }
            let sheet = WatchAddSheet(areas: s.watchAreas, seats: s.watchSeats)
            sheet.showWindow(nil)
            RunLoop.current.run(until: Date().addingTimeInterval(0.3))
            if let sv = sheet.window?.contentView { png(sv, "\(dir)/watch-add-\(tag).png") }
            sheet.close(); w.close()
        }
        // 알림 카드 (최대 2장) · 버프 창
        NSApp.appearance = NSAppearance(named: .aqua)
        let av = AlertView(frame: .zero)
        av.items = [AlertItem(id: 1, kind: "applied", text: "철수님이 ‘망4 파티 구합니다’에 신청했습니다", link: "", at: Date()),
                    AlertItem(id: 2, kind: "watch", text: "망각의 길4 · 비숍 자리 났습니다", link: "", at: Date(), dm: "1")]
        av.frame = NSRect(x: 0, y: 0, width: AlertView.width, height: av.totalH)
        png(av, "\(dir)/alerts.png")
        let ov = OverlayView(frame: .zero)
        let now = Date()
        ov.items = sampleCfg().buffs.prefix(3).enumerated().map { RunningBuff(buff: $0.element, end: now.addingTimeInterval(Double(120 + $0.offset * 50)), coolEnd: nil) }
        ov.frame = NSRect(x: 0, y: 0, width: OverlayView.width, height: CGFloat(ov.items.count) * OverlayView.rowH)
        png(ov, "\(dir)/overlay.png")
        NSApp.terminate(nil)
    }
}
