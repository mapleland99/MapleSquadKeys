// 버프 타이머 설정 창
import AppKit

final class SettingsWindow: NSWindowController, NSWindowDelegate {
    var cfg: BuffConfig
    var onChange: ((BuffConfig) -> Void)?
    var onClose: (() -> Void)?
    var onCapture: ((Bool) -> Void)?          // 키 정하는 동안 버프 키 감지를 멈춤
    private let list = NSStackView()
    private var captureMonitor: Any?
    private var captureIndex = -1
    private var keyButtons: [NSButton] = []
    private let statusLabel = NSTextField(labelWithString: "")
    private let charPop = NSPopUpButton(frame: .zero, pullsDown: false)
    private let charDel = NSButton(title: "삭제", target: nil, action: nil)

    init(cfg: BuffConfig) {
        self.cfg = cfg
        let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 800, height: 560),
                         styleMask: [.titled, .closable, .miniaturizable, .resizable], backing: .buffered, defer: false)
        w.title = "\(APP_NAME) — 버프 타이머 설정"
        w.minSize = NSSize(width: 770, height: 420)
        super.init(window: w)
        w.delegate = self
        build()
        w.center()
    }
    required init?(coder: NSCoder) { fatalError() }

    private func changed() { cfg.save(); onChange?(cfg) }

    // MARK: 화면
    private func check(_ title: String, _ on: Bool, _ sel: Selector) -> NSButton {
        let b = NSButton(checkboxWithTitle: title, target: self, action: sel)
        b.state = on ? .on : .off
        return b
    }

    private func build() {
        guard let content = window?.contentView else { return }
        let root = NSStackView(); root.orientation = .vertical; root.alignment = .leading; root.spacing = 10
        root.edgeInsets = NSEdgeInsets(top: 14, left: 16, bottom: 14, right: 16)
        root.translatesAutoresizingMaskIntoConstraints = false
        content.addSubview(root)
        NSLayoutConstraint.activate([root.leadingAnchor.constraint(equalTo: content.leadingAnchor), root.trailingAnchor.constraint(equalTo: content.trailingAnchor),
                                     root.topAnchor.constraint(equalTo: content.topAnchor), root.bottomAnchor.constraint(equalTo: content.bottomAnchor)])

        let intro = NSTextField(wrappingLabelWithString: "게임에서 쓰는 버프 키를 ‘키 정하기’로 눌러 정하면, 그 키를 누를 때 남은 시간을 게임 위 작은 창에 보여 주고 끝나기 전에 음성으로 알려 줘요. 키는 막지 않고 그대로 게임에 가요.")
        intro.textColor = .secondaryLabelColor
        intro.preferredMaxLayoutWidth = 680
        root.addArrangedSubview(intro)

        // 캐릭터 프리셋 (1.0.5): 본캐·부캐마다 버프 목록을 따로 — 고르면 아래 목록이 그 캐릭터 것으로 바뀜 (메뉴 막대에서도 바꿀 수 있음)
        charPop.target = self; charPop.action = #selector(pickChar(_:))
        charPop.widthAnchor.constraint(greaterThanOrEqualToConstant: 160).isActive = true
        charDel.target = self; charDel.action = #selector(delChar)
        let charLbl = NSTextField(labelWithString: "캐릭터"); charLbl.font = .systemFont(ofSize: 13, weight: .semibold)
        let charRow = row([charLbl, charPop,
                           NSButton(title: "＋ 캐릭터 추가", target: self, action: #selector(addChar)),
                           NSButton(title: "이름 바꾸기", target: self, action: #selector(renameChar)), charDel])
        root.addArrangedSubview(charRow)

        let opts = NSStackView(); opts.orientation = .horizontal; opts.spacing = 16
        opts.addArrangedSubview(check("버프 타이머 켜기", cfg.enabled, #selector(togEnabled(_:))))
        opts.addArrangedSubview(check("메이플스토리 월드가 앞에 있을 때만", cfg.gameOnly, #selector(togGame(_:))))
        opts.addArrangedSubview(check("파티 타이머·파티원 버프 같이 보기", cfg.partyView, #selector(togParty(_:))))
        root.addArrangedSubview(opts)

        let op = NSStackView(); op.orientation = .horizontal; op.spacing = 8
        op.addArrangedSubview(NSTextField(labelWithString: "작은 창 투명도"))
        let sl = NSSlider(value: Double(cfg.opacity), minValue: 30, maxValue: 100, target: self, action: #selector(opacity(_:)))
        sl.widthAnchor.constraint(equalToConstant: 160).isActive = true
        op.addArrangedSubview(sl)
        // 1.0.9 (유저 2026-12-18 ‘모두·파티·친구·길드·원정대에게 채팅은 설정한 키로 바로 채팅에 들어가서 우리가 모름’ — 끝내는 건 Enter)
        let cl = NSTextField(labelWithString: "   채팅 여는 키"); op.addArrangedSubview(cl)
        let cf = NSTextField(string: cfg.chatKeys ?? ""); cf.placeholderString = "예: F1, F2"; cf.target = self; cf.action = #selector(editChatKeys(_:))
        cf.cell?.sendsActionOnEndEditing = true
        cf.toolTip = "모두·파티·친구·길드·원정대에게 채팅을 여는 키 (여러 개는 쉼표). 그 키를 누르고 Enter 를 누를 때까지 버프 키를 무시해요"
        cf.widthAnchor.constraint(equalToConstant: 110).isActive = true
        op.addArrangedSubview(cf)
        let ch = NSTextField(labelWithString: "모두·파티·친구·길드·원정대에게 채팅 키"); ch.textColor = .secondaryLabelColor; ch.font = .systemFont(ofSize: 11)
        op.addArrangedSubview(ch)
        root.addArrangedSubview(op)

        // 머리줄
        let holdLbl = lbl("유지(초)", 62)
        holdLbl.toolTip = "다시 눌러도 유지: 버프가 이 시간보다 많이 남았을 때 다시 누르면 시간을 그대로 둬요 (예: 홀리심볼 보충). 0 = 다시 누르면 늘 처음부터"
        let head = row([lbl("버프 이름", 170), lbl("지속(초)", 62), lbl("미리(초)", 62), lbl("쿨(초)", 62), holdLbl, lbl("키", 110), lbl("공유", 44), lbl("소리끔", 54), lbl("", 30)])
        root.addArrangedSubview(head)

        list.orientation = .vertical; list.alignment = .leading; list.spacing = 4
        let doc = FlippedView(); doc.translatesAutoresizingMaskIntoConstraints = false
        doc.addSubview(list); list.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([list.leadingAnchor.constraint(equalTo: doc.leadingAnchor), list.topAnchor.constraint(equalTo: doc.topAnchor),
                                     list.trailingAnchor.constraint(equalTo: doc.trailingAnchor), list.bottomAnchor.constraint(equalTo: doc.bottomAnchor)])
        let scroll = NSScrollView(); scroll.hasVerticalScroller = true; scroll.documentView = doc; scroll.drawsBackground = false
        scroll.translatesAutoresizingMaskIntoConstraints = false
        doc.widthAnchor.constraint(equalTo: scroll.contentView.widthAnchor).isActive = true
        root.addArrangedSubview(scroll)
        scroll.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -32).isActive = true
        scroll.setContentHuggingPriority(.defaultLow, for: .vertical)
        scroll.heightAnchor.constraint(greaterThanOrEqualToConstant: 180).isActive = true

        // 아래: 목록에서 추가 · 직접 추가
        let add = NSPopUpButton(frame: .zero, pullsDown: true)
        add.addItem(withTitle: "＋ 목록에서 추가")
        var lastGroup = ""
        for (idx, e) in Catalog.all.enumerated() {
            if e.group != lastGroup {
                if !lastGroup.isEmpty { add.menu?.addItem(.separator()) }
                let h = NSMenuItem(title: e.group, action: nil, keyEquivalent: ""); h.isEnabled = false
                add.menu?.addItem(h); lastGroup = e.group
            }
            let t = "   \(e.name) (\(e.seconds > 0 ? "\(e.seconds)초" : "")\(e.cooldown > 0 ? " · 쿨 \(e.cooldown)초" : ""))"
            let it = NSMenuItem(title: t, action: #selector(addFromCatalog(_:)), keyEquivalent: "")
            it.target = self; it.tag = idx
            add.menu?.addItem(it)
        }
        let manual = NSButton(title: "직접 추가", target: self, action: #selector(addManual))
        let link = NSButton(title: "사이트와 연결", target: self, action: #selector(openSite))
        let bottom = row([add, manual, link, statusLabel])
        statusLabel.textColor = .secondaryLabelColor
        root.addArrangedSubview(bottom)

        // 맨 아래 오른쪽: 저장 · 창 숨기기 (윈도우판과 같게, 유저 2026-12-17 ‘맥은 저장·숨김 버튼이 없네’)
        //   바꾸는 즉시 저장되지만, 고치던 칸까지 확실히 저장하고 ‘저장했어요’를 보여 주는 버튼. 숨기기 = 창만 닫고 메뉴 막대에서 계속 동작
        let spacer = NSView(); spacer.setContentHuggingPriority(.defaultLow, for: .horizontal)
        let save = NSButton(title: "저장", target: self, action: #selector(saveNow))
        let hide = NSButton(title: "창 숨기기", target: self, action: #selector(hideWindow))
        let actions = row([spacer, save, hide])
        root.addArrangedSubview(actions)
        actions.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -32).isActive = true
        rebuild()
    }

    private func lbl(_ s: String, _ w: CGFloat) -> NSTextField {
        let t = NSTextField(labelWithString: s); t.font = .systemFont(ofSize: 11, weight: .semibold); t.textColor = .secondaryLabelColor
        t.widthAnchor.constraint(equalToConstant: w).isActive = true
        return t
    }
    private func row(_ views: [NSView]) -> NSStackView {
        let r = NSStackView(views: views); r.orientation = .horizontal; r.spacing = 6; r.alignment = .centerY
        return r
    }
    private func field(_ s: String, _ w: CGFloat, tag: Int, sel: Selector) -> NSTextField {
        let f = NSTextField(string: s); f.tag = tag; f.target = self; f.action = sel
        f.cell?.sendsActionOnEndEditing = true
        f.widthAnchor.constraint(equalToConstant: w).isActive = true
        return f
    }

    /// 메뉴 막대에서 캐릭터를 바꿨을 때 등: 바깥에서 바뀐 설정으로 다시 그림
    func reload(_ c: BuffConfig) { stopCapture(); cfg = c; rebuild() }

    private func drawChars() {
        let l = cfg.charList, i = cfg.charIndex(l.count)
        charPop.removeAllItems()
        for (n, c) in l.enumerated() { charPop.addItem(withTitle: "\(c.name)  (버프 \(c.buffs.count))"); charPop.lastItem?.tag = n }
        charPop.selectItem(at: i)
        charDel.isEnabled = l.count > 1
    }

    func rebuild() {
        drawChars()
        list.arrangedSubviews.forEach { $0.removeFromSuperview() }
        keyButtons = []
        if cfg.buffs.isEmpty {
            let t = NSTextField(labelWithString: "아직 버프가 없어요. 아래 ‘목록에서 추가’로 내 직업 버프를 넣어 보세요.")
            t.textColor = .secondaryLabelColor
            list.addArrangedSubview(t)
        }
        for (i, b) in cfg.buffs.enumerated() {
            let name = field(b.name, 170, tag: i, sel: #selector(editName(_:)))
            let sec = field("\(b.seconds)", 62, tag: i, sel: #selector(editSec(_:)))
            let warn = field("\(b.warn)", 62, tag: i, sel: #selector(editWarn(_:)))
            let cool = field("\(b.cooldown)", 62, tag: i, sel: #selector(editCool(_:)))
            let hold = field("\(b.holdSec)", 62, tag: i, sel: #selector(editHold(_:)))
            hold.toolTip = "다시 눌러도 이 시간(초)보다 많이 남았으면 시간 그대로 (0 = 늘 처음부터)"
            let key = NSButton(title: KeyNames.pretty(b.key), target: self, action: #selector(captureKey(_:)))
            key.tag = i; key.widthAnchor.constraint(equalToConstant: 110).isActive = true
            keyButtons.append(key)
            let share = NSButton(checkboxWithTitle: "", target: self, action: #selector(togShare(_:))); share.tag = i; share.state = b.share ? .on : .off
            share.widthAnchor.constraint(equalToConstant: 44).isActive = true
            let mute = NSButton(checkboxWithTitle: "", target: self, action: #selector(togMute(_:))); mute.tag = i; mute.state = b.mute ? .on : .off
            mute.widthAnchor.constraint(equalToConstant: 54).isActive = true
            let del = NSButton(title: "✕", target: self, action: #selector(remove(_:))); del.tag = i; del.bezelStyle = .inline
            list.addArrangedSubview(row([name, sec, warn, cool, hold, key, share, mute, del]))
        }
    }

    private func num(_ f: NSTextField, _ lo: Int, _ hi: Int) -> Int { max(lo, min(hi, Int(f.stringValue.trimmingCharacters(in: .whitespaces)) ?? 0)) }

    // MARK: 동작
    @objc func togEnabled(_ b: NSButton) { cfg.enabled = b.state == .on; changed() }
    @objc func togGame(_ b: NSButton) { cfg.gameOnly = b.state == .on; changed() }
    @objc func togParty(_ b: NSButton) { cfg.partyView = b.state == .on; changed() }
    @objc func opacity(_ s: NSSlider) { cfg.opacity = Int(s.doubleValue); changed() }
    @objc func editName(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].name = f.stringValue.replacingOccurrences(of: "\t", with: " "); changed() }
    @objc func editSec(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].seconds = num(f, 0, 7200); f.stringValue = "\(cfg.buffs[f.tag].seconds)"; changed() }
    @objc func editWarn(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].warn = num(f, 0, 600); f.stringValue = "\(cfg.buffs[f.tag].warn)"; changed() }
    @objc func editCool(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].cooldown = num(f, 0, 7200); f.stringValue = "\(cfg.buffs[f.tag].cooldown)"; changed() }
    @objc func editChatKeys(_ f: NSTextField) {
        let r = BuffConfig.parseChatKeys(f.stringValue)
        if !r.bad.isEmpty { statusLabel.stringValue = "‘채팅 여는 키’에 쓸 수 없는 키: \(r.bad.joined(separator: ", ")) (F1, F2, Tab … · Enter·Esc·F7~F9 는 안 돼요)"; return }
        let v = f.stringValue.trimmingCharacters(in: .whitespaces)
        cfg.chatKeys = v.isEmpty ? nil : v; changed()
        statusLabel.stringValue = v.isEmpty ? "채팅 여는 키를 지웠어요" : "채팅 여는 키: \(v)"
    }
    @objc func editHold(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; let v = num(f, 0, 7200); cfg.buffs[f.tag].hold = v > 0 ? v : nil; f.stringValue = "\(v)"; changed() }
    @objc func togShare(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs[b.tag].share = b.state == .on; changed() }
    @objc func togMute(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs[b.tag].mute = b.state == .on; changed() }
    @objc func remove(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs.remove(at: b.tag); changed(); rebuild() }

    @objc func addFromCatalog(_ it: NSMenuItem) {
        let all = Catalog.all
        guard it.tag >= 0, it.tag < all.count else { return }
        let e = all[it.tag]
        cfg.buffs.append(Buff(name: e.name, seconds: e.seconds, key: "", warn: e.seconds >= 60 ? 10 : 5, share: true, icon: e.id, cooldown: e.cooldown, mute: false))
        changed(); rebuild()
        statusLabel.stringValue = "‘\(e.name)’ 추가 — ‘키 정하기’를 눌러 게임에서 쓰는 키를 정해 주세요"
    }
    // MARK: 캐릭터 프리셋
    private func askName(_ title: String, _ value: String, copyOption: Bool) -> (String, Bool)? {
        let a = NSAlert(); a.messageText = title
        a.informativeText = "본캐·부캐 이름 (예: 본캐 비숍, 부캐 보마)"
        let f = NSTextField(string: value); f.frame = NSRect(x: 0, y: 0, width: 240, height: 24)
        let copy = NSButton(checkboxWithTitle: "지금 캐릭터의 버프를 복사해서 시작", target: nil, action: nil); copy.state = .off
        if copyOption {
            let v = NSStackView(views: [f, copy]); v.orientation = .vertical; v.alignment = .leading; v.spacing = 6
            v.frame = NSRect(x: 0, y: 0, width: 260, height: 54); a.accessoryView = v
        } else { a.accessoryView = f }
        a.addButton(withTitle: "확인"); a.addButton(withTitle: "취소")
        a.window.initialFirstResponder = f
        guard a.runModal() == .alertFirstButtonReturn else { return nil }
        let s = f.stringValue.replacingOccurrences(of: "\t", with: " ").trimmingCharacters(in: .whitespaces)
        return s.isEmpty ? nil : (String(s.prefix(20)), copy.state == .on)
    }
    @objc func pickChar(_ p: NSPopUpButton) {
        window?.makeFirstResponder(nil); stopCapture()
        cfg.switchChar(p.selectedTag()); changed(); rebuild()
        statusLabel.stringValue = "‘\(cfg.charName)’ 버프로 바꿨어요"
    }
    @objc func addChar() {
        window?.makeFirstResponder(nil); stopCapture()
        guard let r = askName("캐릭터 추가", "", copyOption: true) else { return }
        let (name, copy) = r
        cfg.addChar(name, copyBuffs: copy); changed(); rebuild()
        statusLabel.stringValue = "‘\(name)’ 추가 — 이 캐릭터의 버프를 넣어 주세요"
    }
    @objc func renameChar() {
        window?.makeFirstResponder(nil)
        guard let r = askName("캐릭터 이름 바꾸기", cfg.charName, copyOption: false) else { return }
        let name = r.0
        cfg.renameChar(name); changed(); rebuild()
    }
    @objc func delChar() {
        guard cfg.charList.count > 1 else { return }
        let a = NSAlert(); a.messageText = "‘\(cfg.charName)’ 캐릭터를 지울까요?"
        a.informativeText = "이 캐릭터의 버프 목록(\(cfg.buffs.count)개)도 같이 지워져요."
        a.addButton(withTitle: "지우기"); a.addButton(withTitle: "취소")
        guard a.runModal() == .alertFirstButtonReturn else { return }
        stopCapture(); cfg.removeChar(); changed(); rebuild()
    }

    @objc func addManual() {
        cfg.buffs.append(Buff(name: "새 버프", seconds: 200, key: "", warn: 10, share: true, icon: 0, cooldown: 0, mute: false))
        changed(); rebuild()
    }
    @objc func saveNow() {
        window?.makeFirstResponder(nil)   // 고치던 칸(이름·초) 먼저 반영
        cfg.save(); onChange?(cfg)
        statusLabel.stringValue = "저장했어요"
        let a = NSAlert(); a.messageText = "저장했어요"; a.informativeText = "버프 타이머 설정을 저장했어요."
        a.addButton(withTitle: "확인")
        if let w = window { a.beginSheetModal(for: w, completionHandler: nil) } else { a.runModal() }
    }
    @objc func hideWindow() {
        window?.makeFirstResponder(nil)
        cfg.save(); onChange?(cfg)
        window?.performClose(nil)   // 창만 닫힘 — 프로그램은 위쪽 메뉴 막대(아이콘)에서 계속 동작, 다시 열기 = 메뉴 ‘버프 타이머 설정…’
    }
    @objc func openSite() {
        if let u = URL(string: SITE) { NSWorkspace.shared.open(u) }
        statusLabel.stringValue = "사이트의 파티 타이머 화면에서 ‘단축키 프로그램 켜기’를 누르면 연결돼요"
    }

    // 키 정하기: 다음에 누르는 키 (Esc = 취소, Delete = 지우기)
    @objc func captureKey(_ b: NSButton) {
        stopCapture()
        captureIndex = b.tag
        b.title = "키를 누르세요…"
        onCapture?(true)
        captureMonitor = NSEvent.addLocalMonitorForEvents(matching: [.keyDown, .flagsChanged]) { [weak self] e in
            guard let self = self, self.captureIndex >= 0 else { return e }
            if e.type == .keyDown && e.keyCode == 53 { self.stopCapture(); self.rebuild(); return nil }          // Esc
            if e.type == .keyDown && e.keyCode == 51 { self.setKey(""); return nil }                            // Backspace = 지우기
            guard let n = KeyNames.name(of: e) else { return e.type == .keyDown ? nil : e }
            if ["F7", "F8", "F9"].contains(n) { self.statusLabel.stringValue = "F7·F8·F9은 파티 타이머 단축키라 버프 키로 못 써요"; return nil }
            self.setKey(n)
            return nil
        }
    }
    private func setKey(_ n: String) {
        if captureIndex >= 0 && captureIndex < cfg.buffs.count { cfg.buffs[captureIndex].key = n; changed() }
        stopCapture(); rebuild()
    }
    private func stopCapture() {
        if let m = captureMonitor { NSEvent.removeMonitor(m) }
        captureMonitor = nil; captureIndex = -1
        onCapture?(false)
    }

    func windowWillClose(_ notification: Notification) {
        window?.makeFirstResponder(nil)   // 고치던 칸 저장
        stopCapture()
        onClose?()
    }
}

final class FlippedView: NSView { override var isFlipped: Bool { true } }
