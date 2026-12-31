// 메랜99 단축키 (macOS) — 메뉴 막대 앱
// - 사이트 파티 타이머 화면에서 ‘단축키 프로그램 켜기’ → maplesquadkeys://start/?t=토큰 으로 이 앱이 열리며 연결
// - 사이트 파티 타이머 화면이 열려 있으면 F9 전체 시작 · F8 전체 정지 · F7 전체 초기화
// - 버프 타이머: 정한 버프 키가 눌리면 게임 위 작은 창에 남은 시간 + 끝나기 전 음성 (사이트와 같은 서버 음성)
// - 파티 공유: 공유 체크한 버프는 사이트 ‘파티 버프’로 파티원에게, 파티원 버프·파티 타이머도 작은 창에 같이
import AppKit
import CoreServices
import UserNotifications

final class AppDelegate: NSObject, NSApplicationDelegate, NSMenuDelegate {
    private var status: NSStatusItem!
    private var cfg = BuffConfig.load()
    private let keys = KeyWatcher()
    private let overlay = Overlay()
    private let alertPanel = AlertPanel()     // 1.0.10 게임 위 알림 창
    private var recentAlerts: [AlertItem] = []   // 메뉴 ‘최근 알림’
    private var alertLast = -1                   // 받은 마지막 알림 번호 (-1 = 아직 처음)
    private var settings: SettingsWindow?
    private var running: [RunningBuff] = []
    private var party: [RunningBuff] = []
    private var armed = false, authFail = false, netFail = false
    private var timerCount = 0
    private var lastMsg = ""
    private var newVer = ""   // 사이트에 올라온 새 버전 (1.0.4: 윈도우판처럼 알림 + 메뉴 ‘새 버전 받기’)
    private var polling = false, pollN = 0
    private var lastShareWarn = Date.distantPast
    private var dmTarget: AlertItem?   // 1.0.11 ⌃⇧D 로 열 작성자 DM (자리 알림이 떠 있는 동안)

    // MARK: 시작
    func applicationWillFinishLaunching(_ notification: Notification) {
        // maplesquadkeys:// 링크로 열림
        NSAppleEventManager.shared().setEventHandler(self, andSelector: #selector(handleURL(_:reply:)),
                                                     forEventClass: AEEventClass(kInternetEventClass), andEventID: AEEventID(kAEGetURL))
    }

    func applicationDidFinishLaunching(_ notification: Notification) {
        if let i = CommandLine.arguments.firstIndex(of: "--shots"), i + 1 < CommandLine.arguments.count {   // 빌드 확인용 화면 사진 (GitHub Actions)
            Shots.run(dir: CommandLine.arguments[i + 1]); return
        }
        applyTheme()
        // 이미 켜져 있으면(같은 앱이 다른 곳에 또 있어 링크가 그쪽을 연 경우 등) 링크 토큰만 저장하고 끝냄 — 켜져 있는 쪽이 파일을 다시 읽음
        let me = ProcessInfo.processInfo.processIdentifier
        if let bid = Bundle.main.bundleIdentifier,
           NSRunningApplication.runningApplications(withBundleIdentifier: bid).contains(where: { $0.processIdentifier != me }) {
            DispatchQueue.main.asyncAfter(deadline: .now() + 1.5) { NSApp.terminate(nil) }
            return
        }
        NSApp.setActivationPolicy(.accessory)   // 독 아이콘 없이 메뉴 막대만
        status = NSStatusBar.system.statusItem(withLength: NSStatusItem.variableLength)
        if let img = NSImage(named: "AppIcon") ?? NSApp.applicationIconImage {
            let small = NSImage(size: NSSize(width: 18, height: 18))
            small.lockFocus(); img.draw(in: NSRect(x: 0, y: 0, width: 18, height: 18)); small.unlockFocus()
            status.button?.image = small
        } else { status.button?.title = "99" }
        let menu = NSMenu(); menu.delegate = self
        status.menu = menu

        Catalog.refresh()
        applyCfg()
        keys.onBuffKey = { [weak self] i in self?.startBuff(i) }
        keys.onPartyKey = { [weak self] cmd in self?.press(cmd) }
        keys.onDmKey = { [weak self] in
            guard let self = self, let a = self.dmTarget, Date().timeIntervalSince(a.at) <= a.sec else { return }
            self.dmTarget = nil; AppDelegate.openDm(a)
        }
        overlay.onMoved = { [weak self] o in
            guard let self = self else { return }
            self.cfg.x = Double(o.x); self.cfg.y = Double(o.y + self.overlay.frame.height)
            if self.cfg.x == -1 && self.cfg.y == -1 { self.cfg.x = 0 }   // (-1,-1) 은 ‘안 정함’ 표시라 피함
            self.cfg.save()
            self.settings?.cfg.x = self.cfg.x; self.settings?.cfg.y = self.cfg.y   // 열려 있는 설정 창 사본도 (1.0.3)
        }
        // 전체 화면 게임(다른 Space)으로 넘어가도 작은 창이 따라오게 — Space 가 바뀌면 다시 맨 앞으로 (유저 제보 1.0.3 ‘전체화면이면 창이 안 뜸’)
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.activeSpaceDidChangeNotification, object: nil, queue: .main) { [weak self] _ in
            guard let self = self, self.overlay.isVisible else { return }
            self.overlay.orderFrontRegardless()
        }
        NSWorkspace.shared.notificationCenter.addObserver(forName: NSWorkspace.didActivateApplicationNotification, object: nil, queue: .main) { [weak self] _ in
            guard let self = self, self.overlay.isVisible else { return }
            self.overlay.orderFrontRegardless()
        }

        if !KeyWatcher.trusted(prompt: true) {
            lastMsg = "손쉬운 사용 권한을 켜 주시기 바랍니다 (시스템 설정 → 개인정보 보호 및 보안 → 손쉬운 사용 → 메랜99 단축키)"
        }
        keys.start()
        Timer.scheduledTimer(withTimeInterval: 1.5, repeats: true) { [weak self] _ in self?.poll() }
        Timer.scheduledTimer(withTimeInterval: 0.25, repeats: true) { [weak self] _ in self?.tick() }
        Timer.scheduledTimer(withTimeInterval: 1, repeats: true) { [weak self] _ in guard let self = self else { return }; if self.alertPanel.isVisible || !self.alertPanel.view.items.isEmpty { self.alertPanel.refresh(cfg: self.cfg) } }
        alertPanel.onMoved = { [weak self] o in
            guard let self = self else { return }
            self.cfg.ax = Double(o.x); self.cfg.ay = Double(o.y + self.alertPanel.frame.height); self.cfg.save()
            self.settings?.cfg.ax = self.cfg.ax; self.settings?.cfg.ay = self.cfg.ay
        }
        // 권한을 나중에 켜면 감시를 다시 걸어야 키가 들어옴
        Timer.scheduledTimer(withTimeInterval: 5, repeats: true) { [weak self] _ in
            guard let self = self else { return }
            if KeyWatcher.trusted(prompt: false) && self.lastMsg.hasPrefix("손쉬운 사용") { self.lastMsg = ""; self.keys.start() }
        }
        checkUpdate()
        if cfg.buffs.isEmpty { openSettings() }
    }

    @objc func handleURL(_ event: NSAppleEventDescriptor, reply: NSAppleEventDescriptor) {
        guard let s = event.paramDescriptor(forKeyword: AEKeyword(keyDirectObject))?.stringValue,
              let c = URLComponents(string: s), let t = c.queryItems?.first(where: { $0.name == "t" })?.value, t.count >= 20 else { return }
        TokenStore.save(t)
        authFail = false
        lastMsg = "사이트와 연결됐습니다"
        poll()
    }

    // MARK: 메뉴 (열 때마다 새로)
    func menuNeedsUpdate(_ menu: NSMenu) {
        menu.removeAllItems()
        func info(_ s: String) { let i = NSMenuItem(title: s, action: nil, keyEquivalent: ""); i.isEnabled = false; menu.addItem(i) }
        info("\(APP_NAME) \(APP_VERSION)")
        if TokenStore.load() == nil || authFail { info("⚠ 사이트와 연결 안 됨 — 파티 타이머 화면에서 ‘단축키 프로그램 켜기’") }
        else if netFail { info("⚠ 서버에 잠깐 연결이 안 됩니다") }
        else if armed { info("● 파티 타이머 화면 열림 — F9 시작 · F8 정지 · F7 초기화 (타이머 \(timerCount)개)") }
        else { info("○ 사이트와 연결됨 · 파티 타이머 화면이 열리면 F7·F8·F9 사용") }
        if !KeyWatcher.trusted(prompt: false) { info("⚠ 손쉬운 사용 권한이 꺼져 있어서 버프 키를 못 봅니다") }
        let (game, front) = KeyWatcher.frontIsGame()
        if cfg.gameOnly { info(game ? "게임 감지됨: \(front)" : "앞 화면: \(front.isEmpty ? "-" : front) (게임 아님)") }
        if !lastMsg.isEmpty { info(lastMsg) }
        if keys.chatting {   // 1.0.8: 채팅 중으로 보고 버프 키를 쉬는 중이면 알려 주고 바로 풀 수 있게
            info("💬 게임 채팅 중으로 보고 버프 키를 쉬는 중 (Enter·Esc 로 풀림)")
            menu.addItem(withTitle: "채팅 상태 풀기", action: #selector(clearChat), keyEquivalent: "").target = self
        }
        menu.addItem(.separator())
        if !newVer.isEmpty {
            menu.addItem(withTitle: "⬆ 새 버전 \(newVer) 받기", action: #selector(openUpdate), keyEquivalent: "").target = self
            menu.addItem(.separator())
        }
        // 캐릭터 프리셋 (1.0.5): 본캐·부캐 버프 목록 바꾸기
        let chars = cfg.charList, ci = cfg.charIndex(chars.count)
        let cm = NSMenuItem(title: "캐릭터: \(chars[ci].name)", action: nil, keyEquivalent: "")
        let sub = NSMenu()
        for (i, c) in chars.enumerated() {
            let it = NSMenuItem(title: "\(c.name)  (버프 \(c.buffs.count))", action: #selector(pickChar(_:)), keyEquivalent: "")
            it.target = self; it.tag = i; it.state = i == ci ? .on : .off
            sub.addItem(it)
        }
        sub.addItem(.separator())
        sub.addItem(withTitle: "캐릭터 추가·이름 바꾸기…", action: #selector(openSettings), keyEquivalent: "").target = self
        cm.submenu = sub
        menu.addItem(cm)
        // 1.0.11 단축키 ON/OFF (윈도우판 상태 창 스위치와 같음): 끄면 프로그램은 켜진 채 버프 키·F7·F8·F9 만 무시
        let pw = NSMenuItem(title: keys.off ? "단축키 OFF — 눌러서 켜기" : "단축키 ON", action: #selector(togglePower), keyEquivalent: "")
        pw.target = self; pw.state = keys.off ? .off : .on; menu.addItem(pw)
        menu.addItem(withTitle: "설정…", action: #selector(openSettings), keyEquivalent: ",").target = self
        let mv = NSMenuItem(title: overlay.view.moveMode ? "작은 창 위치 옮기기 끝" : "작은 창 위치 옮기기", action: #selector(toggleMove), keyEquivalent: "")
        mv.target = self; menu.addItem(mv)
        // 1.0.10 게임 위 알림: 켜고 끄기 · 위치 옮기기 · 알림 받을 사냥터 고르기 · 최근 알림
        let am = NSMenuItem(title: "게임 위 알림", action: nil, keyEquivalent: "")
        let asub = NSMenu()
        asub.addItem(withTitle: alertPanel.view.moveMode ? "알림 창 위치 옮기기 끝" : "알림 창 위치 옮기기", action: #selector(toggleAlertMove), keyEquivalent: "").target = self
        asub.addItem(withTitle: "알림 창 미리 보기", action: #selector(testAlerts), keyEquivalent: "").target = self
        asub.addItem(withTitle: "알림 받을 사냥터·자리 고르기 (사이트)…", action: #selector(openWatch), keyEquivalent: "").target = self
        asub.addItem(.separator())
        if recentAlerts.isEmpty { let n = NSMenuItem(title: "최근 알림 없음", action: nil, keyEquivalent: ""); n.isEnabled = false; asub.addItem(n) }
        let tf = DateFormatter(); tf.dateFormat = "HH:mm"
        for a in recentAlerts.reversed() {
            let t = a.text.count > 40 ? String(a.text.prefix(40)) + "…" : a.text
            let it = NSMenuItem(title: "\(tf.string(from: a.at))  \(t)", action: #selector(openAlert(_:)), keyEquivalent: "")
            it.target = self; it.representedObject = a.link; asub.addItem(it)
            if a.dm != nil {
                let d = NSMenuItem(title: "      └ 작성자에게 디스코드 DM" + (a.apply.isEmpty ? "" : " (지원 문구 복사)"), action: #selector(dmFromMenu(_:)), keyEquivalent: "")
                d.target = self; d.tag = a.id; asub.addItem(d)
            }
        }
        am.submenu = asub
        // ‘파티 기능 켜기’ (유저 2026-12-30): 켠 사람에게만 ‘게임 위 알림’ 메뉴가 보이고 알림을 받음. 기본은 켜짐
        let pon = NSMenuItem(title: "파티 기능 켜기 (게임 위 알림)", action: #selector(toggleAlerts), keyEquivalent: "")
        pon.target = self; pon.state = cfg.alertOn != false ? .on : .off
        menu.addItem(pon)
        if cfg.alertOn != false { menu.addItem(am) }
        menu.addItem(withTitle: "메랜99 열기", action: #selector(openSite), keyEquivalent: "").target = self
        if !KeyWatcher.trusted(prompt: false) {
            menu.addItem(withTitle: "손쉬운 사용 권한 열기…", action: #selector(openAccessibility), keyEquivalent: "").target = self
        }
        menu.addItem(.separator())
        menu.addItem(withTitle: "끝내기", action: #selector(quit), keyEquivalent: "q").target = self
    }

    @objc func openSettings() {
        if settings == nil {
            let s = SettingsWindow(cfg: cfg)
            s.onChange = { [weak self] c in
                guard let self = self else { return }
                var n = c; n.x = self.cfg.x; n.y = self.cfg.y          // 위치는 작은 창이 정한 값 그대로
                n.ax = self.cfg.ax; n.ay = self.cfg.ay; n.alertOn = self.cfg.alertOn   // 1.0.10 알림 창 위치·켜기는 메뉴가 정한 값 그대로
                n.dark = self.cfg.dark
                if n.x != c.x || n.y != c.y { n.save(); self.settings?.cfg.x = n.x; self.settings?.cfg.y = n.y }
                self.cfg = n; self.applyCfg()
            }
            s.onClose = { [weak self] in self?.settings = nil }
            s.onCapture = { [weak self] on in self?.keys.paused = on }
            s.onTheme = { [weak self] dark in
                guard let self = self else { return }
                self.cfg.dark = dark ? true : nil; self.cfg.save(); self.applyTheme()
            }
            s.onMoveOverlay = { [weak self] in self?.toggleMove() }
            s.onTestOverlay = { [weak self] in self?.testOverlay() }
            s.onMoveAlerts = { [weak self] in self?.toggleAlertMove() }
            s.onTestAlerts = { [weak self] in self?.testAlerts() }
            s.onAlertOn = { [weak self] on in
                guard let self = self else { return }
                if (self.cfg.alertOn != false) != on { self.toggleAlerts() }
            }
            settings = s
        }
        NSApp.activate(ignoringOtherApps: true)
        settings?.showWindow(nil)
        settings?.window?.makeKeyAndOrderFront(nil)
    }
    @objc func clearChat() { keys.clearChat(); lastMsg = "채팅 상태를 풀었습니다 — 버프 키가 다시 먹습니다" }
    @objc func pickChar(_ it: NSMenuItem) {
        cfg.switchChar(it.tag); cfg.save(); applyCfg()
        settings?.reload(cfg)
        lastMsg = "캐릭터: \(cfg.charName)"
    }
    @objc func toggleMove() { overlay.setMoveMode(!overlay.view.moveMode); updateOverlay() }
    @objc func openSite() { if let u = URL(string: SITE) { NSWorkspace.shared.open(u) } }
    @objc func openAccessibility() {
        if let u = URL(string: "x-apple.systempreferences:com.apple.preference.security?Privacy_Accessibility") { NSWorkspace.shared.open(u) }
    }
    @objc func quit() { clearShared(); DispatchQueue.main.asyncAfter(deadline: .now() + 0.4) { NSApp.terminate(nil) } }

    private func applyCfg() {
        keys.buffs = cfg.enabled ? cfg.buffs : []
        keys.gameOnly = cfg.gameOnly
        keys.chatKeys = BuffConfig.parseChatKeys(cfg.chatKeys).keys
        var names: [String] = []
        for b in cfg.buffs where !b.name.isEmpty { names.append(b.name); if b.cooldown > 0 { names.append(b.name + " 사용 가능") } }
        Sound.shared.prefetch(names)
        updateOverlay()
    }

    // MARK: 버프
    private func startBuff(_ i: Int) {
        guard i >= 0, i < cfg.buffs.count else { return }
        let b = cfg.buffs[i], now = Date()
        // 쿨타임이 다 돌기 전엔 다시 눌러도 무시 (게임에서도 안 나감)
        if let cur = running.first(where: { $0.buff.name == b.name }), cur.hasCool, cur.coolLeft(now) > 0 { return }
        // 1.0.7 (유저 2026-12-17 ‘홀리심볼 못 받은 사람한테 다시 주면 초기화됨’): 아직 ‘유지(초)’보다 많이 남았으면 보충으로 보고 시간 그대로 (공유도 안 함)
        if b.holdSec > 0, let cur = running.first(where: { $0.buff.name == b.name && $0.kind == 0 }), cur.left(now) > Double(b.holdSec) { return }
        running.removeAll { $0.buff.name == b.name }   // 다시 누르면 처음부터
        let r = RunningBuff(buff: b, end: now.addingTimeInterval(Double(b.seconds)), coolEnd: b.cooldown > 0 ? now.addingTimeInterval(Double(b.cooldown)) : nil)
        r.ended = b.seconds <= 0
        running.append(r)
        sortRunning()
        updateOverlay()
        if b.share { shareBuff(b) }
    }

    private func shareBuff(_ b: Buff) {
        guard let tok = TokenStore.load() else {
            lastMsg = "버프 공유 안 됨: 사이트 파티 타이머 화면에서 ‘단축키 프로그램 켜기’를 한 번 눌러 주시기 바랍니다"; return
        }
        Net.call("POST", "/api/keys/buff", body: ["name": b.name, "seconds": b.seconds, "pre": b.warn, "icon": b.icon, "cool": b.cooldown], token: tok) { [weak self] code, data in
            self?.lastMsg = code == 200 ? "파티에 공유: \(b.name)" : "버프 공유 안 됨: \(Net.detail(data) ?? "서버 응답 \(code)")"
        }
    }
    private func clearShared() {
        guard let tok = TokenStore.load() else { return }
        Net.call("POST", "/api/keys/buff/clear", body: [:], token: tok)
    }

    private func sortRunning() {
        let now = Date()
        func key(_ r: RunningBuff) -> Double { r.left(now) > 0 ? r.left(now) : 100000 + r.coolLeft(now) }
        running.sort { key($0) < key($1) }
    }

    private func alert(_ text: String) { Sound.shared.say(text) }

    private func tick() {
        let now = Date()
        if running.isEmpty && party.isEmpty && !overlay.view.moveMode { if overlay.isVisible { overlay.orderOut(nil) }; return }
        var resort = false
        for r in running {
            let left = r.left(now), loud = !r.buff.mute
            if !r.warned && r.buff.warn > 0 && left <= Double(r.buff.warn) && left > 0 { r.warned = true; if loud { alert(r.buff.name) } }
            if !r.ended && left <= 0 { r.ended = true; resort = true; if loud { alert(r.buff.name) } }
            if r.hasCool && !r.ready && r.coolLeft(now) <= 0 { r.ready = true; if loud { alert(r.buff.name + " 사용 가능") } }
        }
        if resort { sortRunning() }
        for p in party {
            let left = p.left(now)
            if p.kind == 1 {   // 사이트 파티 타이머
                if !p.warned && p.buff.warn > 0 && left <= Double(p.buff.warn) && left > 0 { p.warned = true; alert(p.buff.name) }
                if !p.ended && left <= 0 { p.ended = true; p.warned = true; alert(p.buff.name) }
                continue
            }
            if p.kind != 2 { continue }
            let say = p.say ?? p.buff.name
            if !p.warned && p.buff.warn > 0 && p.buff.seconds > 0 && left <= Double(p.buff.warn) && left > 0 { p.warned = true; alert(say) }
            if !p.ended && p.buff.seconds > 0 && left <= 0 { p.ended = true; p.warned = true; alert(say) }
            if p.hasCool && !p.ready && p.coolLeft(now) <= 0 { p.ready = true; alert(say + " 사용 가능") }
        }
        running.removeAll { $0.gone(now) }
        updateOverlay()
    }

    private func updateOverlay() {
        let now = Date()
        var all = running
        all += party.filter { $0.kind == 2 && !$0.gone(now) }
        all += party.filter { $0.kind == 1 }
        overlay.view.items = all
        if all.isEmpty && !overlay.view.moveMode { if overlay.isVisible { overlay.orderOut(nil) }; return }
        overlay.place(count: all.count, cfg: cfg)
        if !overlay.isVisible { overlay.orderFrontRegardless() }
        overlay.view.needsDisplay = true
    }

    // MARK: 서버
    private func press(_ cmd: String) {
        guard armed, let tok = TokenStore.load() else { return }   // 사이트 파티 타이머 화면이 열려 있을 때만
        let what = cmd == "start" ? "전체 시작" : cmd == "stop" ? "전체 정지" : "전체 초기화"
        Net.call("POST", "/api/keys/press", body: ["cmd": cmd], token: tok) { [weak self] code, data in
            let n = Net.json(data)["changed"] as? Int ?? 0
            self?.lastMsg = code == 200 ? "\(what) (타이머 \(n)개)" : "키를 보냈지만 실패했습니다: \(Net.detail(data) ?? "서버 응답 \(code)")"
        }
    }

    private func poll() {
        if polling { return }
        guard let tok = TokenStore.load() else { authFail = true; armed = false; return }
        polling = true
        Net.call("GET", "/api/keys/status" + (cfg.partyView ? "?pv=1" : ""), token: tok) { [weak self] code, data in
            guard let self = self else { return }
            self.polling = false
            if code == 200 {
                let j = Net.json(data)
                self.authFail = false; self.netFail = false
                self.armed = j["armed"] as? Bool ?? false
                self.timerCount = j["count"] as? Int ?? 0
                self.pollN += 1
                if self.pollN % 2 == 0 { self.pollParty(tok) }
                if self.pollN % 5 == 0 && self.cfg.alertOn != false { self.pollAlerts(tok) }   // 1.0.10: 7.5초마다 사이트 알림
            } else if code == 401 { self.authFail = true; self.armed = false }
            else { self.netFail = true }
        }
    }

    /// 1.0.10 사이트 알림 (/api/keys/alerts, 탭 줄: LAST 번호 / A 번호 종류 글 링크) → 게임 위 알림 창 + 소리. 처음엔 마지막 번호만 받음
    private func pollAlerts(_ tok: String) {
        Net.call("GET", "/api/keys/alerts?after=\(max(0, alertLast))", token: tok) { [weak self] code, data in
            guard let self = self, code == 200, let data = data, let text = String(data: data, encoding: .utf8) else { return }
            var last = self.alertLast, got: [AlertItem] = []
            for raw in text.components(separatedBy: "\n") {
                let p = raw.trimmingCharacters(in: CharacterSet(charactersIn: "\r")).components(separatedBy: "\t")
                if p.first == "LAST", p.count >= 2, let n = Int(p[1]) { if self.alertLast < 0 { last = n } }
                else if p.first == "A", p.count >= 5, let n = Int(p[1]), self.alertLast >= 0 {
                    let dm = p.count >= 6 && !p[5].isEmpty && p[5].allSatisfy({ $0.isNumber }) ? p[5] : nil
                    got.append(AlertItem(id: n, kind: p[2], text: p[3], link: p[4], at: Date(), dm: dm, apply: p.count >= 7 ? p[6] : "")); last = max(last, n)
                }
            }
            self.alertLast = max(last, 0)
            if got.isEmpty { return }
            for a in got { self.alertPanel.add(a); self.recentAlerts.append(a); if a.dm != nil { self.dmTarget = a } }
            if self.recentAlerts.count > 10 { self.recentAlerts.removeFirst(self.recentAlerts.count - 10) }
            self.alertPanel.refresh(cfg: self.cfg)
            NSSound(named: "Glass")?.play()
        }
    }

    @objc func toggleAlerts() {
        cfg.alertOn = !(cfg.alertOn ?? true); cfg.save(); settings?.cfg.alertOn = cfg.alertOn
        if cfg.alertOn == false { if alertPanel.view.moveMode { alertPanel.setMoveMode(false) }; alertPanel.view.items = []; alertPanel.refresh(cfg: cfg) }
        else { alertLast = -1 }   // 다시 켜면 처음처럼 마지막 번호만 받음
    }
    @objc func toggleAlertMove() { alertPanel.setMoveMode(!alertPanel.view.moveMode); alertPanel.refresh(cfg: cfg) }
    @objc func openWatch() { if let u = URL(string: SITE + "/#me-watch") { NSWorkspace.shared.open(u) } }   // 1.0.11 내 정보의 자리 알림으로

    // MARK: 1.0.11 윈도우판과 맞춘 것
    func applyTheme() { NSApp.appearance = NSAppearance(named: cfg.dark == true ? .darkAqua : .aqua) }   // 테마 화이트(기본) / 블랙
    @objc func togglePower() { keys.off.toggle(); lastMsg = keys.off ? "단축키 OFF — 버프 키·F7·F8·F9 에 반응하지 않습니다" : "단축키 ON" }
    /// 작성자 디스코드 DM 열기 + 내 지원 문구를 클립보드에 (보내기는 사람이 붙여 넣어서 — 대신 보내지 않음)
    static func openDm(_ a: AlertItem) {
        guard let id = a.dm, !id.isEmpty, id.allSatisfy({ $0.isNumber }) else { return }
        if !a.apply.isEmpty { NSPasteboard.general.clearContents(); NSPasteboard.general.setString(a.apply, forType: .string) }
        if let app = URL(string: "discord://-/users/\(id)"), NSWorkspace.shared.urlForApplication(toOpen: app) != nil { NSWorkspace.shared.open(app) }
        else if let web = URL(string: "https://discord.com/users/\(id)") { NSWorkspace.shared.open(web) }
    }
    @objc func dmFromMenu(_ it: NSMenuItem) { if let a = recentAlerts.first(where: { $0.id == it.tag }) { AppDelegate.openDm(a) } }
    /// 알림 창 미리 보기: 1초 간격으로 한 장씩 → 새 카드가 위에서 밀고 들어오고 3장째에 맨 아래가 밀려 나감 (각 4초)
    @objc func testAlerts() {
        let demo = [AlertItem(id: -1, kind: "applied", text: "[미리 보기] 철수님이 ‘망4 파티 구합니다’에 신청했습니다", link: SITE, at: Date(), life: 4),
                    AlertItem(id: -2, kind: "watch", text: "[미리 보기] [배달] 망4 배달심 구합니다 · 내 자리 우4 · 지참비 -1,000", link: SITE, at: Date(), dm: "0", life: 4),
                    AlertItem(id: -3, kind: "accepted", text: "[미리 보기] ‘혼테일 원정’ 파티에 수락됐습니다", link: SITE, at: Date(), life: 4)]
        for (i, d) in demo.enumerated() {
            DispatchQueue.main.asyncAfter(deadline: .now() + Double(i) * 1.1) { [weak self] in
                guard let self = self else { return }
                var a = d; a.at = Date(); self.alertPanel.add(a); self.alertPanel.refresh(cfg: self.cfg)
            }
        }
        NSSound(named: "Glass")?.play()
    }
    /// 버프 창 미리 보기 (10초): 내 버프로 잠깐 띄워 봄
    func testOverlay() {
        let now = Date()
        let list = cfg.buffs.isEmpty ? [Buff(name: "샤프 아이즈", seconds: 300, key: "", warn: 10, share: true, icon: 3121002, cooldown: 0, mute: true)] : cfg.buffs
        for (i, b) in list.prefix(4).enumerated() {
            var t = b; t.mute = true
            running.append(RunningBuff(buff: t, end: now.addingTimeInterval(10 + Double(i) * 3), coolEnd: nil))
        }
        updateOverlay()
    }
    @objc func openAlert(_ sender: NSMenuItem) { if let s = sender.representedObject as? String, let u = URL(string: s) { NSWorkspace.shared.open(u) } }

    /// 사이트 파티 타이머(T 줄) + 다른 파티원이 공유한 버프(B 줄) — 탭으로 나눈 줄
    private func pollParty(_ tok: String) {
        if !cfg.partyView { if !party.isEmpty { party = []; updateOverlay() }; return }
        Net.call("GET", "/api/keys/party", token: tok) { [weak self] code, data in
            guard let self = self, code == 200, let data = data, let text = String(data: data, encoding: .utf8) else { return }
            let now = Date()
            var list: [RunningBuff] = []
            for raw in text.components(separatedBy: "\n") {
                let p = raw.trimmingCharacters(in: CharacterSet(charactersIn: "\r")).components(separatedBy: "\t")
                if p.first == "T", p.count >= 6, let l = Double(p[1]), let sec = Int(p[2]), let warn = Int(p[3]) {
                    let r = RunningBuff(buff: Buff(name: p[5], seconds: sec, key: "", warn: warn, share: false, icon: 0, cooldown: 0, mute: false),
                                        end: now.addingTimeInterval(l), coolEnd: nil, kind: 1)
                    r.repeats = p[4] == "1"
                    list.append(r)
                } else if p.first == "B", p.count >= 9, let l = Double(p[1]), let cl = Double(p[2]), let sec = Int(p[3]), let cool = Int(p[4]),
                          let icon = Int(p[5]), let warn = Int(p[6]) {
                    let nick = p[7], name = p[8]
                    let r = RunningBuff(buff: Buff(name: name + (nick.isEmpty ? "" : " (\(nick))"), seconds: sec, key: "", warn: warn, share: true, icon: icon, cooldown: cool, mute: false),
                                        end: now.addingTimeInterval(l), coolEnd: cool > 0 ? now.addingTimeInterval(cl) : nil, kind: 2)
                    r.say = name
                    list.append(r)
                }
            }
            // 3초마다 새 목록 → ‘이미 울림’ 표시를 이어 받음 (같은 이름이고 끝 시각이 3초 안쪽이면 같은 것)
            for n in list {
                if let o = self.party.first(where: { $0.kind == n.kind && $0.buff.name == n.buff.name && abs($0.end.timeIntervalSince(n.end)) < 3 }) {
                    n.warned = o.warned; n.ended = o.ended; n.ready = o.ready
                } else {   // 처음 본 것은 이미 지난 알림을 울리지 않게
                    let left = n.left(now)
                    n.warned = left <= Double(n.buff.warn); n.ended = left <= 0; n.ready = n.hasCool && n.coolLeft(now) <= 0
                }
            }
            self.party = list
            self.updateOverlay()
        }
    }

    /// 새 버전 알림 (윈도우판과 같게, 1.0.4): 켜고 30초 뒤 + 6시간마다 사이트 /data/keys_mac_version.txt 첫 줄을 읽어
    /// 지금보다 높으면 ① 맥 알림(버전마다 한 번) ② 메뉴 막대 아이콘에 ‘⬆’ ③ 메뉴 맨 위 ‘⬆ 새 버전 … 받기’
    private func checkUpdate() {
        DispatchQueue.main.asyncAfter(deadline: .now() + 30) { self.fetchVersion() }
        Timer.scheduledTimer(withTimeInterval: 6 * 3600, repeats: true) { [weak self] _ in self?.fetchVersion() }
    }
    private func fetchVersion() {
        guard let url = URL(string: SITE + "/data/keys_mac_version.txt") else { return }
        URLSession.shared.dataTask(with: url) { data, resp, _ in
            guard (resp as? HTTPURLResponse)?.statusCode == 200, let d = data, let s = String(data: d, encoding: .utf8)?
                    .components(separatedBy: "\n").first?.trimmingCharacters(in: .whitespaces), !s.isEmpty,
                  s.compare(APP_VERSION, options: .numeric) == .orderedDescending else { return }
            DispatchQueue.main.async {
                self.newVer = s
                self.lastMsg = "새 버전 \(s) 이 나왔습니다 — 아래 ‘새 버전 받기’"
                self.status.button?.title = " ⬆"
                self.status.button?.imagePosition = .imageLeft
                let key = "notifiedVersion"
                if UserDefaults.standard.string(forKey: key) != s {
                    UserDefaults.standard.set(s, forKey: key)
                    self.notifyUpdate(s)
                }
            }
        }.resume()
    }
    private func notifyUpdate(_ v: String) {
        let c = UNUserNotificationCenter.current()
        c.requestAuthorization(options: [.alert, .sound]) { ok, _ in
            guard ok else { return }
            let n = UNMutableNotificationContent()
            n.title = "\(APP_NAME) 새 버전 \(v)"
            n.body = "메뉴 막대의 메랜99 아이콘 → ‘새 버전 받기’로 받아 주시기 바랍니다."
            c.add(UNNotificationRequest(identifier: "update-\(v)", content: n, trigger: nil))
        }
    }
    @objc func openUpdate() {
        if let u = URL(string: SITE + "/#notice/keys") { NSWorkspace.shared.open(u) }   // 공지사항 > 단축키 프로그램 (맥용 받기 버튼)
    }
}

let app = NSApplication.shared
let delegate = AppDelegate()
app.delegate = delegate
app.run()
