// 설정 창 — 1.0.11 (유저 2026-12-31 ‘맥에서도 윈도우랑 기능 최대한 차이 없게’):
//   윈도우판과 같은 탭 5개 (버프 타이머 · 버프 창 설정 · 파티 · 알림 · 채팅 키 · 도움말) + 테마 화이트/블랙
//   파티 · 알림 탭에서 사냥터 · 자리 알림을 보고 · 추가하고 · 끄고 · 지움 (/api/keys/watch*)
import AppKit

final class SettingsWindow: NSWindowController, NSWindowDelegate {
    var cfg: BuffConfig
    var onChange: ((BuffConfig) -> Void)?
    var onClose: (() -> Void)?
    var onCapture: ((Bool) -> Void)?          // 키 정하는 동안 버프 키 감지를 멈춤
    var onTheme: ((Bool) -> Void)?            // 테마 블랙 켜고 끄기 (바로 저장)
    var onMoveOverlay: (() -> Void)?, onTestOverlay: (() -> Void)?
    var onMoveAlerts: (() -> Void)?, onTestAlerts: (() -> Void)?
    var onAlertOn: ((Bool) -> Void)?          // 파티 기능 켜기 (바로 적용)
    let tabs = NSTabView()
    private let list = NSStackView()
    private var captureMonitor: Any?
    private var captureIndex = -1
    private var keyButtons: [NSButton] = []
    private let statusLabel = NSTextField(labelWithString: "")
    private let charSeg = NSSegmentedControl()
    private let charDel = NSButton(title: "삭제", target: nil, action: nil)
    private let opTxt = NSTextField(string: "")
    private let opSlider = NSSlider(value: 85, minValue: 30, maxValue: 100, target: nil, action: nil)
    // 사냥터 · 자리 알림
    private let watchOn = NSButton(checkboxWithTitle: "사냥터 · 자리 알림 받기", target: nil, action: nil)
    private let watchList = NSStackView()
    private let watchMsg = NSTextField(labelWithString: "")
    var watchAreas: [[String]] = []           // [지역, 사냥터, 줄임말]
    var watchSeats: [String] = []
    private var watchLoaded = false

    init(cfg: BuffConfig) {
        self.cfg = cfg
        let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 840, height: 620),
                         styleMask: [.titled, .closable, .miniaturizable], backing: .buffered, defer: false)
        w.title = "설정 - \(APP_NAME)"
        super.init(window: w)
        w.delegate = self
        build()
        w.center()
    }
    required init?(coder: NSCoder) { fatalError() }

    private func changed() { cfg.save(); onChange?(cfg) }

    // MARK: 작은 부품
    private func check(_ title: String, _ on: Bool, _ sel: Selector) -> NSButton {
        let b = NSButton(checkboxWithTitle: title, target: self, action: sel)
        b.state = on ? .on : .off
        return b
    }
    private func lbl(_ s: String, _ w: CGFloat) -> NSTextField {
        let t = NSTextField(labelWithString: s); t.font = .systemFont(ofSize: 11, weight: .semibold); t.textColor = .secondaryLabelColor
        t.widthAnchor.constraint(equalToConstant: w).isActive = true
        return t
    }
    private func title(_ s: String) -> NSTextField { let t = NSTextField(labelWithString: s); t.font = .systemFont(ofSize: 13, weight: .bold); return t }
    private func note(_ s: String) -> NSTextField {
        let t = NSTextField(wrappingLabelWithString: s); t.textColor = .secondaryLabelColor; t.font = .systemFont(ofSize: 11.5)
        t.preferredMaxLayoutWidth = 760; return t
    }
    private func row(_ views: [NSView]) -> NSStackView {
        let r = NSStackView(views: views); r.orientation = .horizontal; r.spacing = 8; r.alignment = .centerY
        return r
    }
    private func spacer() -> NSView { let v = NSView(); v.setContentHuggingPriority(.defaultLow, for: .horizontal); return v }
    private func field(_ s: String, _ w: CGFloat, tag: Int, sel: Selector) -> NSTextField {
        let f = NSTextField(string: s); f.tag = tag; f.target = self; f.action = sel
        f.cell?.sendsActionOnEndEditing = true
        f.widthAnchor.constraint(equalToConstant: w).isActive = true
        return f
    }
    /// 둥근 상자 (윈도우판 카드처럼) — 안에 세로로 쌓음
    private func card(_ views: [NSView]) -> CardView { CardView(views) }
    private func page(_ views: [NSView]) -> NSView {
        let v = FlippedView()
        let st = NSStackView(views: views); st.orientation = .vertical; st.alignment = .leading; st.spacing = 12
        st.edgeInsets = NSEdgeInsets(top: 14, left: 18, bottom: 14, right: 18)
        st.translatesAutoresizingMaskIntoConstraints = false
        v.addSubview(st)
        NSLayoutConstraint.activate([st.leadingAnchor.constraint(equalTo: v.leadingAnchor), st.trailingAnchor.constraint(equalTo: v.trailingAnchor),
                                     st.topAnchor.constraint(equalTo: v.topAnchor), st.bottomAnchor.constraint(lessThanOrEqualTo: v.bottomAnchor)])
        for x in views where x is CardView { x.widthAnchor.constraint(equalTo: st.widthAnchor, constant: -36).isActive = true }
        return v
    }
    private var linked: Bool { TokenStore.load() != nil }
    private func linkView() -> NSView {
        if linked {
            let t = NSTextField(labelWithString: "✓ 동기화 완료"); t.font = .systemFont(ofSize: 13, weight: .bold); t.textColor = .systemGreen
            t.toolTip = "사이트와 연결돼 있습니다"
            return t
        }
        return NSButton(title: "연결 ↗", target: self, action: #selector(openLink))
    }

    // MARK: 화면
    private func build() {
        guard let content = window?.contentView else { return }
        let root = NSStackView(); root.orientation = .vertical; root.alignment = .leading; root.spacing = 8
        root.edgeInsets = NSEdgeInsets(top: 10, left: 14, bottom: 14, right: 14)
        root.translatesAutoresizingMaskIntoConstraints = false
        content.addSubview(root)
        NSLayoutConstraint.activate([root.leadingAnchor.constraint(equalTo: content.leadingAnchor), root.trailingAnchor.constraint(equalTo: content.trailingAnchor),
                                     root.topAnchor.constraint(equalTo: content.topAnchor), root.bottomAnchor.constraint(equalTo: content.bottomAnchor)])

        // 위: 테마 화이트 / 블랙 (윈도우판과 같음, 누르면 바로 저장)
        let theme = NSSegmentedControl(labels: ["화이트", "블랙"], trackingMode: .selectOne, target: self, action: #selector(pickTheme(_:)))
        theme.selectedSegment = cfg.dark == true ? 1 : 0
        let top = row([spacer(), NSTextField(labelWithString: "테마"), theme])
        root.addArrangedSubview(top)
        top.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -28).isActive = true

        let names = ["버프 타이머", "버프 창 설정", "파티 · 알림", "채팅 키", "도움말"]
        let views = [buffPage(), windowPage(), partyPage(), chatPage(), helpPage()]
        for (i, n) in names.enumerated() { let it = NSTabViewItem(identifier: i); it.label = n; it.view = views[i]; tabs.addTabViewItem(it) }
        tabs.delegate = self
        root.addArrangedSubview(tabs)
        tabs.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -28).isActive = true
        tabs.setContentHuggingPriority(.defaultLow, for: .vertical)

        // 아래: 안내 · 저장 · 닫기
        statusLabel.textColor = .secondaryLabelColor; statusLabel.lineBreakMode = .byTruncatingTail
        statusLabel.stringValue = "바꾼 내용은 ‘저장’을 눌러야 적용됩니다 (파티 · 알림은 바로 적용) · v\(APP_VERSION)"
        let save = NSButton(title: "저장", target: self, action: #selector(saveNow)); save.keyEquivalent = "\r"
        let hide = NSButton(title: "닫기", target: self, action: #selector(hideWindow))
        let actions = row([statusLabel, spacer(), hide, save])
        root.addArrangedSubview(actions)
        actions.widthAnchor.constraint(equalTo: root.widthAnchor, constant: -28).isActive = true
        rebuild()
    }

    private func buffPage() -> NSView {
        let intro = note("‘키 정하기’를 누르고 게임 버프 키(A, Shift, 1 …)를 그대로 누르시기 바랍니다. 공유 · 소리끔은 체크로 바꿉니다.\n‘유지(초)’: 이 시간보다 많이 남았을 때 다시 누르면 시간을 그대로 둡니다 (예: 홀리심볼 다시 줄 때) · 0이면 늘 처음부터.")
        intro.preferredMaxLayoutWidth = 760
        // 캐릭터: 드롭다운 대신 이름 버튼 나란히 (윈도우판과 같음)
        charSeg.trackingMode = .selectOne; charSeg.target = self; charSeg.action = #selector(pickChar(_:))
        charDel.target = self; charDel.action = #selector(delChar)
        let enabled = check("버프 타이머 켜기", cfg.enabled, #selector(togEnabled(_:)))
        let charRow = row([charSeg, NSButton(title: "＋ 캐릭터", target: self, action: #selector(addChar)),
                           NSButton(title: "이름", target: self, action: #selector(renameChar)), charDel, spacer(), enabled])
        let game = check("게임 창이 앞에 있을 때만 반응 (다른 프로그램 · 게임 채팅 중(Enter)엔 무시)", cfg.gameOnly, #selector(togGame(_:)))

        let holdLbl = lbl("유지(초)", 62)
        holdLbl.toolTip = "다시 눌러도 유지: 버프가 이 시간보다 많이 남았을 때 다시 누르면 시간을 그대로 둡니다 (예: 홀리심볼 보충). 0 = 다시 누르면 늘 처음부터"
        // 1.0.11 윈도우판 표와 같은 순서·모양 (유저 2026-12-31 ‘맥 버프 타이머 목록이 왜 저래, 이미지도 안 보이고’)
        let head = row([lbl("", 28), lbl("버프 이름", 140), lbl("지속(초)", 56), lbl("쿨타임(초)", 62), lbl("단축키", 104), lbl("미리 알림", 62), holdLbl, lbl("보기", 92), lbl("소리", 56), lbl("", 26)])
        head.spacing = 6
        for v in head.arrangedSubviews { (v as? NSTextField)?.alignment = .center }
        head.edgeInsets = NSEdgeInsets(top: 0, left: 8, bottom: 0, right: 8)

        list.orientation = .vertical; list.alignment = .leading; list.spacing = 0
        let doc = FlippedView(); doc.translatesAutoresizingMaskIntoConstraints = false
        doc.addSubview(list); list.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([list.leadingAnchor.constraint(equalTo: doc.leadingAnchor), list.topAnchor.constraint(equalTo: doc.topAnchor),
                                     list.trailingAnchor.constraint(equalTo: doc.trailingAnchor), list.bottomAnchor.constraint(equalTo: doc.bottomAnchor)])
        let scroll = NSScrollView(); scroll.hasVerticalScroller = true; scroll.autohidesScrollers = true; scroll.documentView = doc; scroll.drawsBackground = false
        scroll.translatesAutoresizingMaskIntoConstraints = false
        doc.widthAnchor.constraint(equalTo: scroll.contentView.widthAnchor).isActive = true
        scroll.heightAnchor.constraint(equalToConstant: 270).isActive = true
        scroll.widthAnchor.constraint(equalToConstant: 770).isActive = true

        let add = NSPopUpButton(frame: .zero, pullsDown: true)
        add.addItem(withTitle: "＋ 버프 목록에서 추가")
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
        let v = page([intro, charRow, game, head, scroll, row([add, manual])])
        charRow.widthAnchor.constraint(equalToConstant: 770).isActive = true
        return v
    }

    private func windowPage() -> NSView {
        opSlider.doubleValue = Double(cfg.opacity); opSlider.target = self; opSlider.action = #selector(opacity(_:))
        opSlider.widthAnchor.constraint(equalToConstant: 240).isActive = true
        opTxt.stringValue = "\(cfg.opacity)"; opTxt.alignment = .right; opTxt.target = self; opTxt.action = #selector(opacityText(_:))
        opTxt.cell?.sendsActionOnEndEditing = true; opTxt.widthAnchor.constraint(equalToConstant: 52).isActive = true
        let opBox = card([row([title("투명도"), spacer(), opSlider, opTxt, NSTextField(labelWithString: "%")])])
        let pos = card([row([title("위치"), spacer(), NSButton(title: "위치 옮기기", target: self, action: #selector(moveOverlay)),
                             NSButton(title: "미리 보기 (10초)", target: self, action: #selector(testOverlay))])])
        let pv = card([row([title("파티 타이머 · 다른 파티원 버프도 같이 보기"), spacer(), check("", cfg.partyView, #selector(togParty(_:)))])])
        let link = card([row([title("사이트와 연결"), spacer(), linkView()])])
        for b in [opBox, pos, pv, link] { b.stack.arrangedSubviews.first?.widthAnchor.constraint(equalToConstant: 740).isActive = true }
        return page([note("메이플스토리 월드를 전체 화면으로 써도 버프 창이 게임 위에 보입니다."), opBox, pos, pv, link])
    }

    private func partyPage() -> NSView {
        let on = card([row([title("파티 기능 켜기"), spacer(), check("", cfg.alertOn != false, #selector(togAlertOn(_:)))])])
        let aw = card([row([title("알림 창"), spacer(), NSButton(title: "옮기기", target: self, action: #selector(moveAlerts)),
                            NSButton(title: "미리 보기", target: self, action: #selector(testAlerts))])])
        watchOn.target = self; watchOn.action = #selector(togWatch(_:)); watchOn.isEnabled = false
        watchList.orientation = .vertical; watchList.alignment = .leading; watchList.spacing = 4
        let doc = FlippedView(); doc.translatesAutoresizingMaskIntoConstraints = false
        doc.addSubview(watchList); watchList.translatesAutoresizingMaskIntoConstraints = false
        NSLayoutConstraint.activate([watchList.leadingAnchor.constraint(equalTo: doc.leadingAnchor), watchList.topAnchor.constraint(equalTo: doc.topAnchor),
                                     watchList.trailingAnchor.constraint(equalTo: doc.trailingAnchor), watchList.bottomAnchor.constraint(equalTo: doc.bottomAnchor)])
        let sc = NSScrollView(); sc.hasVerticalScroller = true; sc.autohidesScrollers = true; sc.documentView = doc; sc.drawsBackground = false
        sc.translatesAutoresizingMaskIntoConstraints = false
        doc.widthAnchor.constraint(equalTo: sc.contentView.widthAnchor).isActive = true
        sc.heightAnchor.constraint(equalToConstant: 118).isActive = true
        sc.widthAnchor.constraint(equalToConstant: 740).isActive = true
        watchMsg.textColor = .secondaryLabelColor
        let wbox = card([row([title("사냥터 · 자리 알림"), note("사이트 · 디코 DM 과 같은 설정"), spacer(), watchOn]), sc,
                         row([NSButton(title: "＋ 사냥터 추가", target: self, action: #selector(addWatch)),
                              NSButton(title: "사이트에서 자세히 ↗", target: self, action: #selector(openMeWatch)), watchMsg])])
        let link = card([row([title("사이트와 연결"), spacer(), linkView()])])
        for b in [on, aw, wbox, link] { b.stack.arrangedSubviews.first?.widthAnchor.constraint(equalToConstant: 740).isActive = true }
        return page([note("이 화면의 설정은 저장을 누르지 않아도 바로 적용됩니다."), on, aw, wbox, link])
    }

    private func chatPage() -> NSView {
        let cf = NSTextField(string: cfg.chatKeys ?? ""); cf.placeholderString = "예: F1, F2"; cf.target = self; cf.action = #selector(editChatKeys(_:))
        cf.cell?.sendsActionOnEndEditing = true
        cf.widthAnchor.constraint(equalToConstant: 220).isActive = true
        let box = card([row([title("채팅 여는 키"), spacer(), cf]), note("예: F1, F2 · 쉼표로 여러 개 · Enter·Esc·F7·F8·F9 는 안 됩니다")])
        box.stack.arrangedSubviews.first?.widthAnchor.constraint(equalToConstant: 740).isActive = true
        return page([note("모두·파티·친구·길드·원정대에게 채팅을 단축키로 바로 여는 경우, 그 키를 적어 두면\nEnter 를 칠 때까지 버프 키를 무시합니다 (채팅 글자를 버프로 잘못 세지 않게)."), box])
    }

    private func helpPage() -> NSView {
        let t = note("• 버프 타이머: 게임에서 버프 키를 누르면 남은 시간이 게임 위 작은 창에 뜹니다. 끝나기 전에 음성으로 알려 줍니다.\n• 파티 타이머: 사이트의 파티 타이머 화면이 열려 있을 때 F9 전체 시작 · F8 전체 정지 · F7 전체 초기화.\n• 파티 기능: 켜면 내 파티 신청 · 자리 알림이 게임 위에 뜹니다. 자리 알림이 떠 있을 때 ⌃⇧D 로 작성자 디스코드 DM 을 엽니다.\n\n이 프로그램은 키를 감지만 하고 그대로 게임에 전달합니다. 키를 막거나 대신 보내지 않습니다.\n소스는 GitHub 에 공개돼 있습니다.")
        let b1 = NSButton(title: "사용 설명 (GitHub) ↗", target: self, action: #selector(openGit))
        let b2 = NSButton(title: "메랜99 열기 ↗", target: self, action: #selector(openSiteHome))
        return page([t, row([b1, b2])])
    }

    /// 메뉴 막대에서 캐릭터를 바꿨을 때 등: 바깥에서 바뀐 설정으로 다시 그림
    func reload(_ c: BuffConfig) { stopCapture(); cfg = c; rebuild() }

    private func drawChars() {
        let l = cfg.charList, i = cfg.charIndex(l.count)
        charSeg.segmentCount = l.count
        for (n, c) in l.enumerated() { charSeg.setLabel(c.name, forSegment: n); charSeg.setWidth(0, forSegment: n) }   // 버프 개수는 안 보임 (유저 2026-12-31)
        charSeg.selectedSegment = i
        charDel.isEnabled = l.count > 1
    }

    func rebuild() {
        drawChars()
        list.arrangedSubviews.forEach { $0.removeFromSuperview() }
        keyButtons = []
        if cfg.buffs.isEmpty {
            let t = NSTextField(labelWithString: "아직 버프가 없습니다. 아래 ‘버프 목록에서 추가’로 내 직업 버프를 넣으시기 바랍니다.")
            t.textColor = .secondaryLabelColor
            list.addArrangedSubview(t)
        }
        iconViews = []
        for (i, b) in cfg.buffs.enumerated() {
            let iv = NSImageView(); iv.imageScaling = .scaleProportionallyUpOrDown
            iv.widthAnchor.constraint(equalToConstant: 28).isActive = true; iv.heightAnchor.constraint(equalToConstant: 28).isActive = true
            iv.image = Icons.image(b.icon); iconViews.append((iv, b.icon))
            let name = cell(b.name, 140, tag: i, sel: #selector(editName(_:)), bold: true, center: false)
            let sec = cell("\(b.seconds)", 56, tag: i, sel: #selector(editSec(_:)))
            let cool = cell("\(b.cooldown)", 62, tag: i, sel: #selector(editCool(_:)))
            let key = NSButton(title: b.key.isEmpty ? "눌러서 정하기" : KeyNames.pretty(b.key), target: self, action: #selector(captureKey(_:)))
            key.tag = i; key.bezelStyle = .rounded; key.widthAnchor.constraint(equalToConstant: 104).isActive = true
            if !b.key.isEmpty { key.font = .systemFont(ofSize: 13, weight: .bold) } else { key.font = .systemFont(ofSize: 11); key.contentTintColor = .secondaryLabelColor }
            keyButtons.append(key)
            let warn = cell("\(b.warn)", 62, tag: i, sel: #selector(editWarn(_:)))
            let hold = cell("\(b.holdSec)", 62, tag: i, sel: #selector(editHold(_:)))
            let share = pill(b.share ? "파티원과 같이" : "나만 보기", on: b.share, w: 92, tag: i, sel: #selector(togShare(_:)))
            let mute = pill(b.mute ? "무음" : "소리", on: !b.mute, w: 56, tag: i, sel: #selector(togMute(_:)), green: true)
            let del = NSButton(title: "✕", target: self, action: #selector(remove(_:))); del.tag = i; del.bezelStyle = .inline
            del.widthAnchor.constraint(equalToConstant: 26).isActive = true
            let r = RowView(row([iv, name, sec, cool, key, warn, hold, share, mute, del]), alt: i % 2 == 1)
            r.widthAnchor.constraint(equalToConstant: 760).isActive = true
            list.addArrangedSubview(r)
        }
        if iconViews.contains(where: { $0.0.image == nil && $0.1 > 0 }) { waitIcons(5) }
    }

    private var iconViews: [(NSImageView, Int)] = []
    /// 아이콘은 사이트에서 받아 오는 중일 수 있어 잠깐 뒤 다시 채움
    private func waitIcons(_ n: Int) {
        DispatchQueue.main.asyncAfter(deadline: .now() + 0.8) { [weak self] in
            guard let self = self else { return }
            var missing = false
            for (iv, id) in self.iconViews where iv.image == nil && id > 0 { iv.image = Icons.image(id); if iv.image == nil { missing = true } }
            if missing && n > 1 { self.waitIcons(n - 1) }
        }
    }
    /// 표 칸: 테두리 없이 글자만 (누르면 고침) — 윈도우판 표처럼
    private func cell(_ s: String, _ w: CGFloat, tag: Int, sel: Selector, bold: Bool = false, center: Bool = true) -> NSTextField {
        let f = field(s, w, tag: tag, sel: sel)
        f.isBordered = false; f.drawsBackground = false; f.focusRingType = .none
        f.alignment = center ? .center : .left
        f.font = bold ? .systemFont(ofSize: 13, weight: .bold) : .systemFont(ofSize: 13)
        return f
    }
    static let accent = NSColor(srgbRed: 0.76, green: 0.33, blue: 0.05, alpha: 1)
    /// 누를 때마다 바뀌는 둥근 버튼 (보기: 파티원과 같이 / 나만 보기 · 소리: 소리 / 무음)
    private func pill(_ title: String, on: Bool, w: CGFloat, tag: Int, sel: Selector, green: Bool = false) -> NSButton {
        let b = NSButton(title: title, target: self, action: sel); b.tag = tag; b.bezelStyle = .rounded
        b.font = .systemFont(ofSize: 11.5, weight: on ? .bold : .regular)
        if on { b.bezelColor = green ? NSColor.systemGreen.withAlphaComponent(0.25) : SettingsWindow.accent.withAlphaComponent(0.22)
                b.contentTintColor = green ? NSColor.systemGreen : SettingsWindow.accent }
        else { b.contentTintColor = .secondaryLabelColor }
        b.widthAnchor.constraint(equalToConstant: w).isActive = true
        return b
    }

    private func num(_ f: NSTextField, _ lo: Int, _ hi: Int) -> Int { max(lo, min(hi, Int(f.stringValue.trimmingCharacters(in: .whitespaces)) ?? 0)) }

    // MARK: 동작
    @objc func pickTheme(_ s: NSSegmentedControl) { cfg.dark = s.selectedSegment == 1 ? true : nil; onTheme?(s.selectedSegment == 1) }
    @objc func togEnabled(_ b: NSButton) { cfg.enabled = b.state == .on; changed() }
    @objc func togGame(_ b: NSButton) { cfg.gameOnly = b.state == .on; changed() }
    @objc func togParty(_ b: NSButton) { cfg.partyView = b.state == .on; changed() }
    @objc func togAlertOn(_ b: NSButton) { cfg.alertOn = b.state == .on ? nil : false; onAlertOn?(b.state == .on) }
    @objc func opacity(_ s: NSSlider) { cfg.opacity = Int(s.doubleValue); opTxt.stringValue = "\(cfg.opacity)"; changed() }
    @objc func opacityText(_ f: NSTextField) {
        let v = max(30, min(100, Int(f.stringValue.replacingOccurrences(of: "%", with: "").trimmingCharacters(in: .whitespaces)) ?? cfg.opacity))
        cfg.opacity = v; f.stringValue = "\(v)"; opSlider.doubleValue = Double(v); changed()
    }
    @objc func moveOverlay() { onMoveOverlay?() }
    @objc func testOverlay() { onTestOverlay?() }
    @objc func moveAlerts() { onMoveAlerts?() }
    @objc func testAlerts() { onTestAlerts?() }
    @objc func editName(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].name = f.stringValue.replacingOccurrences(of: "\t", with: " "); changed() }
    @objc func editSec(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].seconds = num(f, 0, 7200); f.stringValue = "\(cfg.buffs[f.tag].seconds)"; changed() }
    @objc func editWarn(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].warn = num(f, 0, 600); f.stringValue = "\(cfg.buffs[f.tag].warn)"; changed() }
    @objc func editCool(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; cfg.buffs[f.tag].cooldown = num(f, 0, 7200); f.stringValue = "\(cfg.buffs[f.tag].cooldown)"; changed() }
    @objc func editChatKeys(_ f: NSTextField) {
        let r = BuffConfig.parseChatKeys(f.stringValue)
        if !r.bad.isEmpty { statusLabel.stringValue = "‘채팅 여는 키’에 쓸 수 없는 키: \(r.bad.joined(separator: ", ")) (F1, F2, Tab … · Enter·Esc·F7~F9 는 안 됩니다)"; return }
        let v = f.stringValue.trimmingCharacters(in: .whitespaces)
        cfg.chatKeys = v.isEmpty ? nil : v; changed()
        statusLabel.stringValue = v.isEmpty ? "채팅 여는 키를 지웠습니다" : "채팅 여는 키: \(v)"
    }
    @objc func editHold(_ f: NSTextField) { guard f.tag < cfg.buffs.count else { return }; let v = num(f, 0, 7200); cfg.buffs[f.tag].hold = v > 0 ? v : nil; f.stringValue = "\(v)"; changed() }
    @objc func togShare(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs[b.tag].share.toggle(); changed(); rebuild() }
    @objc func togMute(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs[b.tag].mute.toggle(); changed(); rebuild() }
    @objc func remove(_ b: NSButton) { guard b.tag < cfg.buffs.count else { return }; cfg.buffs.remove(at: b.tag); changed(); rebuild() }

    @objc func addFromCatalog(_ it: NSMenuItem) {
        let all = Catalog.all
        guard it.tag >= 0, it.tag < all.count else { return }
        let e = all[it.tag]
        cfg.buffs.append(Buff(name: e.name, seconds: e.seconds, key: "", warn: e.seconds >= 60 ? 10 : 5, share: true, icon: e.id, cooldown: e.cooldown, mute: false))
        changed(); rebuild()
        statusLabel.stringValue = "‘\(e.name)’ 추가 — ‘키 정하기’를 눌러 게임에서 쓰는 키를 정하시기 바랍니다"
    }
    // MARK: 캐릭터 프리셋
    private func askName(_ title: String, _ value: String, copyOption: Bool) -> (String, Bool)? {
        let a = NSAlert(); a.messageText = title
        a.informativeText = "본캐·부캐 이름 (예: 본캐 비숍, 부캐 보마)"
        let f = NSTextField(string: value); f.frame = NSRect(x: 0, y: 0, width: 240, height: 24); f.placeholderString = "예: 본캐 비숍"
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
    @objc func pickChar(_ s: NSSegmentedControl) {
        window?.makeFirstResponder(nil); stopCapture()
        cfg.switchChar(s.selectedSegment); changed(); rebuild()
        statusLabel.stringValue = "‘\(cfg.charName)’ 버프로 바꿨습니다"
    }
    @objc func addChar() {
        window?.makeFirstResponder(nil); stopCapture()
        guard let r = askName("캐릭터 추가", "", copyOption: true) else { return }
        let (name, copy) = r
        cfg.addChar(name, copyBuffs: copy); changed(); rebuild()
        statusLabel.stringValue = "‘\(name)’ 추가 — 이 캐릭터의 버프를 넣으시기 바랍니다"
    }
    @objc func renameChar() {
        window?.makeFirstResponder(nil)
        guard let r = askName("캐릭터 이름 바꾸기", cfg.charName, copyOption: false) else { return }
        cfg.renameChar(r.0); changed(); rebuild()
    }
    @objc func delChar() {
        guard cfg.charList.count > 1 else { return }
        let a = NSAlert(); a.messageText = "‘\(cfg.charName)’ 캐릭터를 지우시겠습니까?"
        a.informativeText = "이 캐릭터의 버프 목록(\(cfg.buffs.count)개)도 같이 지워집니다."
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
        statusLabel.stringValue = "저장했습니다"
    }
    @objc func hideWindow() {
        window?.makeFirstResponder(nil)
        cfg.save(); onChange?(cfg)
        window?.performClose(nil)   // 창만 닫힘 — 프로그램은 메뉴 막대(아이콘)에서 계속 동작
    }
    @objc func openLink() {
        if let u = URL(string: SITE) { NSWorkspace.shared.open(u) }
        statusLabel.stringValue = "사이트의 파티 타이머 화면에서 ‘단축키 프로그램 켜기’를 누르면 연결됩니다"
    }
    @objc func openMeWatch() { if let u = URL(string: SITE + "/#me-watch") { NSWorkspace.shared.open(u) } }
    @objc func openSiteHome() { if let u = URL(string: SITE) { NSWorkspace.shared.open(u) } }
    @objc func openGit() { if let u = URL(string: "https://github.com/mapleland99/MapleSquadKeys") { NSWorkspace.shared.open(u) } }

    // MARK: 사냥터 · 자리 알림 (/api/keys/watch — 탭 줄: ON / W 번호 사냥터 자리 인원 파티 / S 자리 / A 지역 사냥터 줄임말)
    func loadWatch() {
        guard let tok = TokenStore.load() else { watchMsg.stringValue = "사이트와 연결해야 볼 수 있습니다 (아래 ‘연결’)"; return }
        watchMsg.stringValue = "불러오는 중…"
        Net.call("GET", "/api/keys/watch", token: tok) { [weak self] code, data in
            guard let self = self else { return }
            if code != 200 { self.watchMsg.stringValue = code == 401 ? "사이트와 다시 연결하시기 바랍니다" : "불러오지 못했습니다 — 잠시 뒤 다시 여시기 바랍니다\(Net.detail(data).map { " (\($0))" } ?? "")"; return }
            self.fillWatch(String(data: data ?? Data(), encoding: .utf8) ?? "")
        }
    }
    static let kinds = [["jjul", "쩔"], ["delivery", "배달심 (배달숍)"], ["leech", "심매미 (부캐심)"]]
    func fillWatch(_ text: String) {
        watchLoaded = true
        watchList.arrangedSubviews.forEach { $0.removeFromSuperview() }
        watchAreas = []; watchSeats = []
        var n = 0
        for raw in text.components(separatedBy: "\n") {
            let p = raw.trimmingCharacters(in: CharacterSet(charactersIn: "\r")).components(separatedBy: "\t")
            if p.first == "ON", p.count >= 2 { watchOn.state = p[1] == "1" ? .on : .off; watchOn.isEnabled = true }
            else if p.first == "S", p.count >= 2 { watchSeats.append(p[1]) }
            else if p.first == "A", p.count >= 3 { watchAreas.append([p[1], p[2], p.count >= 4 ? p[3] : ""]) }
            else if p.first == "W", p.count >= 5, let idx = Int(p[1]) {
                let area = p[2]
                var what = area + "  ·  " + (p[3].isEmpty ? "아무 자리나" : p[3].replacingOccurrences(of: ",", with: ", "))
                if !p[4].isEmpty { what += "  ·  " + p[4].components(separatedBy: ",").map { $0 == "1:1" ? $0 : $0 + "인" }.joined(separator: "·") }
                if p.count >= 6, !p[5].isEmpty { what += "  ·  " + p[5].components(separatedBy: ",").map { z in SettingsWindow.kinds.first(where: { $0[0] == z })?[1] ?? z }.joined(separator: "·") }
                let t = NSTextField(labelWithString: what); t.lineBreakMode = .byTruncatingTail
                t.widthAnchor.constraint(equalToConstant: 560).isActive = true
                let off = NSButton(title: "끄기", target: self, action: #selector(watchOff(_:))); off.tag = idx; off.identifier = NSUserInterfaceItemIdentifier(area)
                let del = NSButton(title: "지우기", target: self, action: #selector(watchDel(_:))); del.tag = idx; del.identifier = NSUserInterfaceItemIdentifier(area)
                watchList.addArrangedSubview(row([t, spacer(), off, del])); n += 1
            }
        }
        if n == 0 { let t = NSTextField(labelWithString: "켜 둔 사냥터 알림이 없습니다. ‘＋ 사냥터 추가’로 만드시기 바랍니다."); t.textColor = .tertiaryLabelColor; watchList.addArrangedSubview(t) }
        watchMsg.stringValue = n > 0 ? "켜진 알림 \(n)개" : ""
    }
    private static func js(_ s: String) -> String {
        let d = (try? JSONSerialization.data(withJSONObject: [s])) ?? Data()
        let t = String(data: d, encoding: .utf8) ?? "[\"\"]"
        return String(t.dropFirst().dropLast())
    }
    private func watchCall(_ path: String, _ body: [String: Any], _ ok: String) {
        guard let tok = TokenStore.load() else { watchMsg.stringValue = "사이트와 연결해야 합니다 (아래 ‘연결’)"; return }
        watchMsg.stringValue = "보내는 중…"
        Net.call("POST", path, body: body, token: tok) { [weak self] code, data in
            guard let self = self else { return }
            if code == 200 { self.loadWatch(); self.watchMsg.stringValue = ok }
            else { self.watchMsg.stringValue = "실패했습니다\(Net.detail(data).map { " (\($0))" } ?? "")" }
        }
    }
    @objc func togWatch(_ b: NSButton) { watchCall("/api/keys/watch/on", ["on": b.state == .on], b.state == .on ? "사냥터 알림을 켰습니다" : "사냥터 알림을 껐습니다") }
    @objc func watchOff(_ b: NSButton) { let a = b.identifier?.rawValue ?? ""; watchCall("/api/keys/watch/off", ["i": b.tag, "area": a], "‘\(a)’ 알림을 껐습니다") }
    @objc func watchDel(_ b: NSButton) {
        let a = b.identifier?.rawValue ?? ""
        let al = NSAlert(); al.messageText = "‘\(a)’ 알림을 지우시겠습니까?"; al.informativeText = "사이트의 저장한 필터에서도 지워집니다."
        al.addButton(withTitle: "지우기"); al.addButton(withTitle: "취소")
        guard al.runModal() == .alertFirstButtonReturn else { return }
        watchCall("/api/keys/watch/del", ["i": b.tag, "area": a], "‘\(a)’ 알림을 지웠습니다")
    }
    @objc func addWatch() {
        if watchAreas.isEmpty { loadWatch(); return }
        let sheet = WatchAddSheet(areas: watchAreas, seats: watchSeats)
        sheet.onOk = { [weak self] r in
            self?.watchCall("/api/keys/watch/add", ["area": r.area, "seats": r.seats, "sizes": r.sizes, "kinds": r.kinds], "‘\(r.area)’ 알림을 켰습니다")
        }
        window?.beginSheet(sheet.window!, completionHandler: nil)
        sheetRef = sheet
    }
    var sheetRef: WatchAddSheet?

    // 키 정하기: 다음에 누르는 키 (Esc = 취소, Delete = 지우기)
    //   1.0.11 커맨드 키 (아란 ↓↓+공격 등): 0.7초 안에 이어서 누르면 차례대로 이어 붙여 커맨드로 저장
    private var capSeq: [String] = []
    private var capTimer: Timer?
    private var capButton: NSButton?
    @objc func captureKey(_ b: NSButton) {
        stopCapture()
        captureIndex = b.tag
        capSeq = []; capButton = b
        b.title = "키를 누르시기 바랍니다…"
        statusLabel.stringValue = "커맨드(예: ↓ ↓ Ctrl)는 키를 이어서 누르면 됩니다 · Esc 취소"
        onCapture?(true)
        captureMonitor = NSEvent.addLocalMonitorForEvents(matching: [.keyDown, .flagsChanged]) { [weak self] e in
            guard let self = self, self.captureIndex >= 0 else { return e }
            if e.type == .keyDown && e.keyCode == 53 { self.stopCapture(); self.rebuild(); return nil }          // Esc
            if e.type == .keyDown && e.keyCode == 51 { self.setKey(""); return nil }                            // Backspace = 지우기
            guard let n = KeyNames.name(of: e) else { return e.type == .keyDown ? nil : e }
            if ["F7", "F8", "F9"].contains(n) { self.statusLabel.stringValue = "F7·F8·F9은 파티 타이머 단축키라 버프 키로 못 씁니다"; return nil }
            if let last = self.capSeq.last, n.hasPrefix(last + "+") { self.capSeq.removeLast() }   // Ctrl 누른 채 1 → ‘Ctrl+1’ 한 키
            if self.capSeq.count < 6 { self.capSeq.append(n) }
            self.capButton?.title = KeyNames.pretty(self.capSeq.joined(separator: ">")) + " …"
            self.capTimer?.invalidate()
            self.capTimer = Timer.scheduledTimer(withTimeInterval: 0.7, repeats: false) { [weak self] _ in
                guard let self = self, self.captureIndex >= 0, !self.capSeq.isEmpty else { return }
                let k = self.capSeq.joined(separator: ">")
                self.setKey(k)
                self.statusLabel.stringValue = KeyNames.isCombo(k) ? "커맨드 \(KeyNames.pretty(k)) 로 정했습니다 (키 사이 0.6초 안에 누르면 시작)" : "‘\(KeyNames.pretty(k))’ 키로 정했습니다"
            }
            return nil
        }
    }
    private func setKey(_ n: String) {
        if captureIndex >= 0 && captureIndex < cfg.buffs.count { cfg.buffs[captureIndex].key = n; changed() }
        stopCapture(); rebuild()
    }
    private func stopCapture() {
        capTimer?.invalidate(); capTimer = nil; capSeq = []; capButton = nil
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

extension SettingsWindow: NSTabViewDelegate {
    func tabView(_ tabView: NSTabView, didSelect tabViewItem: NSTabViewItem?) {
        if (tabViewItem?.identifier as? Int) == 2 && !watchLoaded { loadWatch() }
    }
}

/// 사냥터 알림 추가 (윈도우판 오른쪽 칸과 같은 내용): ① 사냥터 검색 · 지역 ② 자리 ③ 인원 ④ 무슨 파티
final class WatchAddSheet: NSWindowController, NSTableViewDataSource, NSTableViewDelegate, NSSearchFieldDelegate {
    struct Result { let area: String; let seats: [String]; let sizes: [String]; let kinds: [String] }
    var onOk: ((Result) -> Void)?
    private let areas: [[String]]
    private var shown: [[String]] = []
    private let search = NSSearchField()
    private let region = NSPopUpButton(frame: .zero, pullsDown: false)
    private let table = NSTableView()
    private let picked = NSTextField(labelWithString: "사냥터를 누르면 골라집니다")
    private var seatButtons: [NSButton] = [], sizeButtons: [NSButton] = [], kindButtons: [NSButton] = []
    private let seatRow = NSStackView(), seatRow2 = NSStackView()
    private let own = NSTextField(string: "")
    private var area: String?
    static let sizes = [["1:1", "1:1"], ["3", "3인"], ["4", "4인"], ["5", "5인"], ["6", "6인"]]

    init(areas: [[String]], seats: [String]) {
        self.areas = areas
        let w = NSWindow(contentRect: NSRect(x: 0, y: 0, width: 520, height: 600), styleMask: [.titled], backing: .buffered, defer: false)
        w.title = "사냥터 알림 추가"
        super.init(window: w)
        build(seats)
        fill()
    }
    required init?(coder: NSCoder) { fatalError() }

    private func head(_ s: String, _ note: String?) -> NSView {
        let t = NSTextField(labelWithString: s); t.font = .systemFont(ofSize: 13, weight: .bold)
        guard let n = note else { return t }
        let m = NSTextField(labelWithString: n); m.font = .systemFont(ofSize: 11); m.textColor = .secondaryLabelColor
        let r = NSStackView(views: [t, m]); r.spacing = 8; return r
    }
    private func pill(_ title: String, _ tag: String) -> NSButton {
        let b = NSButton(title: title, target: nil, action: nil); b.setButtonType(.pushOnPushOff); b.bezelStyle = .rounded
        b.identifier = NSUserInterfaceItemIdentifier(tag); return b
    }
    private func build(_ seats: [String]) {
        guard let content = window?.contentView else { return }
        let st = NSStackView(); st.orientation = .vertical; st.alignment = .leading; st.spacing = 10
        st.edgeInsets = NSEdgeInsets(top: 16, left: 18, bottom: 16, right: 18); st.translatesAutoresizingMaskIntoConstraints = false
        content.addSubview(st)
        NSLayoutConstraint.activate([st.leadingAnchor.constraint(equalTo: content.leadingAnchor), st.trailingAnchor.constraint(equalTo: content.trailingAnchor),
                                     st.topAnchor.constraint(equalTo: content.topAnchor), st.bottomAnchor.constraint(equalTo: content.bottomAnchor)])
        search.placeholderString = "예: 망4, 남용둥, 와이번"; search.delegate = self
        search.widthAnchor.constraint(equalToConstant: 320).isActive = true
        region.addItem(withTitle: "전체 지역")
        for a in areas where region.item(withTitle: a[0]) == nil { region.addItem(withTitle: a[0]) }
        region.target = self; region.action = #selector(regionChanged)
        let col = NSTableColumn(identifier: NSUserInterfaceItemIdentifier("a")); col.width = 460; table.addTableColumn(col)
        table.headerView = nil; table.dataSource = self; table.delegate = self; table.rowHeight = 22
        table.target = self; table.action = #selector(rowClicked)
        let sc = NSScrollView(); sc.documentView = table; sc.hasVerticalScroller = true; sc.borderType = .bezelBorder
        sc.translatesAutoresizingMaskIntoConstraints = false
        sc.heightAnchor.constraint(equalToConstant: 140).isActive = true; sc.widthAnchor.constraint(equalToConstant: 484).isActive = true
        picked.font = .systemFont(ofSize: 12, weight: .bold); picked.textColor = .secondaryLabelColor

        seatRow.spacing = 4; seatRow2.spacing = 4
        for (i, s) in seats.enumerated() { let b = pill(s, s); seatButtons.append(b); (i < 7 ? seatRow : seatRow2).addArrangedSubview(b) }
        own.placeholderString = "직접 (예: 좌34)"; own.widthAnchor.constraint(equalToConstant: 140).isActive = true
        let ownAdd = NSButton(title: "자리 추가", target: self, action: #selector(addOwn))
        let sizeRow = NSStackView(); sizeRow.spacing = 4
        for z in WatchAddSheet.sizes { let b = pill(z[1], z[0]); sizeButtons.append(b); sizeRow.addArrangedSubview(b) }
        let kindRow = NSStackView(); kindRow.spacing = 4
        for k in SettingsWindow.kinds { let b = pill(k[1], k[0]); kindButtons.append(b); kindRow.addArrangedSubview(b) }

        let cancel = NSButton(title: "취소", target: self, action: #selector(cancelIt)); cancel.keyEquivalent = "\u{1b}"
        let ok = NSButton(title: "🔔 알림 켜기", target: self, action: #selector(okIt)); ok.keyEquivalent = "\r"
        let sp = NSView(); sp.setContentHuggingPriority(.defaultLow, for: .horizontal)
        let bottom = NSStackView(views: [sp, cancel, ok]); bottom.spacing = 8
        for v in [head("① 어느 사냥터?", nil), NSStackView(views: [search, region]), sc, picked,
                  head("② 원하는 자리", "안 고르면 아무 자리나"), seatRow, seatRow2, NSStackView(views: [own, ownAdd]),
                  head("③ 몇 인 파티?", "안 고르면 다"), sizeRow,
                  head("④ 무슨 파티?", "안 고르면 다"), kindRow, bottom] as [NSView] { st.addArrangedSubview(v) }
        bottom.widthAnchor.constraint(equalToConstant: 484).isActive = true
    }

    /// 이름 · 줄임말에 들어 있거나, 첫 글자가 같고 글자가 순서대로 들어 있으면 (남용둥 → 남겨진 용의 둥지, 망4 → 망각의 길 4) — 사이트 · 윈도우판과 같은 규칙
    static func hit(_ a: [String], _ q0: String) -> Bool {
        let q = q0.lowercased()
        let nm = a[1].replacingOccurrences(of: " ", with: "").lowercased()
        if nm.contains(q) { return true }
        if a.count > 2 { for x in a[2].components(separatedBy: ",") where !x.isEmpty && x.replacingOccurrences(of: " ", with: "").lowercased().contains(q) { return true } }
        func tail(_ s: String) -> String { String(s.reversed().prefix { $0.isNumber }.reversed()) }
        let qn = tail(q), nn = tail(nm)
        let qb = Array(q.dropLast(qn.count)), nb = Array(nm.dropLast(nn.count))
        if !(qb.count >= 2 || (qb.count >= 1 && !qn.isEmpty)) { return false }
        if nb.isEmpty || qb[0] != nb[0] { return false }
        if !qn.isEmpty && qn != nn { return false }
        var i = 0
        for c in nb where i < qb.count && c == qb[i] { i += 1 }
        return i == qb.count
    }
    private func fill() {
        let q = search.stringValue.replacingOccurrences(of: " ", with: "")
        let rg = region.indexOfSelectedItem > 0 ? region.titleOfSelectedItem : nil
        shown = (q.isEmpty && rg == nil) ? [] : areas.filter { (rg == nil || $0[0] == rg) && (q.isEmpty || WatchAddSheet.hit($0, q)) }
        table.reloadData()
    }
    func controlTextDidChange(_ obj: Notification) { fill() }
    @objc func regionChanged() { fill() }
    func numberOfRows(in tableView: NSTableView) -> Int { shown.isEmpty ? 1 : shown.count }
    func tableView(_ tableView: NSTableView, viewFor tableColumn: NSTableColumn?, row: Int) -> NSView? {
        let t = NSTextField(labelWithString: "")
        if shown.isEmpty { t.stringValue = search.stringValue.isEmpty && region.indexOfSelectedItem == 0 ? "사냥터 이름을 치거나 지역을 고르시기 바랍니다" : "찾는 사냥터가 없습니다"; t.textColor = .tertiaryLabelColor }
        else { t.stringValue = "\(shown[row][1])    \(shown[row][0])" }
        return t
    }
    @objc func rowClicked() {
        let r = table.clickedRow
        guard r >= 0, r < shown.count else { return }
        area = shown[r][1]; picked.stringValue = "📍 " + shown[r][1]; picked.textColor = .systemOrange
    }
    @objc func addOwn() {
        let v = own.stringValue.trimmingCharacters(in: .whitespaces)
        if v.isEmpty { return }
        if let b = seatButtons.first(where: { $0.identifier?.rawValue == v }) { b.state = .on; own.stringValue = ""; return }
        let b = pill(v, v); b.state = .on; seatButtons.append(b); seatRow2.addArrangedSubview(b); own.stringValue = ""
    }
    @objc func okIt() {
        guard let a = area else { picked.stringValue = "↑ 사냥터를 먼저 고르시기 바랍니다"; picked.textColor = .systemRed; return }
        func on(_ l: [NSButton]) -> [String] { l.filter { $0.state == .on }.compactMap { $0.identifier?.rawValue } }
        let r = Result(area: a, seats: on(seatButtons), sizes: on(sizeButtons), kinds: on(kindButtons))
        if let w = window { w.sheetParent?.endSheet(w) }
        onOk?(r)
    }
    @objc func cancelIt() { if let w = window { w.sheetParent?.endSheet(w) } }
}

final class FlippedView: NSView { override var isFlipped: Bool { true } }

/// 버프 표 한 줄: 번갈아 옅은 배경 + 아래 줄
final class RowView: NSView {
    let alt: Bool
    init(_ content: NSStackView, alt: Bool) {
        self.alt = alt
        super.init(frame: .zero)
        translatesAutoresizingMaskIntoConstraints = false
        content.spacing = 6
        content.translatesAutoresizingMaskIntoConstraints = false
        addSubview(content)
        NSLayoutConstraint.activate([content.leadingAnchor.constraint(equalTo: leadingAnchor, constant: 8),
                                     content.trailingAnchor.constraint(lessThanOrEqualTo: trailingAnchor, constant: -8),
                                     content.topAnchor.constraint(equalTo: topAnchor, constant: 7),
                                     content.bottomAnchor.constraint(equalTo: bottomAnchor, constant: -7)])
    }
    required init?(coder: NSCoder) { fatalError() }
    override func draw(_ dirtyRect: NSRect) {
        (alt ? NSColor.controlBackgroundColor : NSColor.alternatingContentBackgroundColors.last ?? NSColor.controlBackgroundColor).setFill()
        bounds.fill()
        NSColor.separatorColor.setFill()
        NSRect(x: 0, y: 0, width: bounds.width, height: 1).fill()
    }
}

/// 카드: 둥근 테두리 + 배경 (화이트·블랙 테마 색을 그릴 때마다 맞춤). 안에 세로 스택
final class CardView: NSView {
    let stack = NSStackView()
    init(_ views: [NSView]) {
        super.init(frame: .zero)
        translatesAutoresizingMaskIntoConstraints = false
        stack.orientation = .vertical; stack.alignment = .leading; stack.spacing = 8
        for v in views { stack.addArrangedSubview(v) }
        stack.translatesAutoresizingMaskIntoConstraints = false
        addSubview(stack)
        NSLayoutConstraint.activate([stack.leadingAnchor.constraint(equalTo: leadingAnchor, constant: 14),
                                     stack.trailingAnchor.constraint(equalTo: trailingAnchor, constant: -14),
                                     stack.topAnchor.constraint(equalTo: topAnchor, constant: 10),
                                     stack.bottomAnchor.constraint(equalTo: bottomAnchor, constant: -10)])
    }
    required init?(coder: NSCoder) { fatalError() }
    override func draw(_ dirtyRect: NSRect) {
        let p = NSBezierPath(roundedRect: bounds.insetBy(dx: 0.5, dy: 0.5), xRadius: 10, yRadius: 10)
        NSColor.controlBackgroundColor.setFill(); p.fill()
        NSColor.separatorColor.setStroke(); p.lineWidth = 1; p.stroke()
    }
}
