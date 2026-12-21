// 메랜99 단축키 (macOS) — 설정·버프 모델, 저장 위치
// Windows 판(keys/MapleSquadKeys.cs)과 같은 동작을 맥으로 옮긴 것. 서버 API(/api/keys/*)도 같음.
import Foundation
import AppKit

let SITE = "https://xn--99-718iy3g.com"          // 메랜99.com
let APP_NAME = "메랜99 단축키"
let APP_VERSION = (Bundle.main.infoDictionary?["CFBundleShortVersionString"] as? String) ?? "1.0.0"

/// ~/Library/Application Support/MapleSquad
let SUPPORT_DIR: URL = {
    let base = FileManager.default.urls(for: .applicationSupportDirectory, in: .userDomainMask).first
        ?? URL(fileURLWithPath: NSHomeDirectory()).appendingPathComponent("Library/Application Support")
    let d = base.appendingPathComponent("MapleSquad", isDirectory: true)
    try? FileManager.default.createDirectory(at: d, withIntermediateDirectories: true)
    return d
}()

// MARK: - 사이트 연결 토큰 (사이트 ‘단축키 프로그램 켜기’ → maplesquadkeys://start/?t=토큰)
// 이 맥 사용자만 읽을 수 있게 권한 600 파일로 둔다.
enum TokenStore {
    static var file: URL { SUPPORT_DIR.appendingPathComponent("keys.token") }
    static func load() -> String? {
        guard let s = try? String(contentsOf: file, encoding: .utf8) else { return nil }
        let t = s.trimmingCharacters(in: .whitespacesAndNewlines)
        return t.count >= 20 ? t : nil
    }
    static func save(_ t: String) {
        try? t.write(to: file, atomically: true, encoding: .utf8)
        try? FileManager.default.setAttributes([.posixPermissions: 0o600], ofItemAtPath: file.path)
    }
}

// MARK: - 버프
struct Buff: Codable, Equatable {
    var name: String = ""
    var seconds: Int = 200
    var key: String = "F5"
    var warn: Int = 10        // 끝나기 몇 초 전에 알릴지 (0 = 끝날 때만)
    var share: Bool = true    // 파티에 공유 (사이트 파티 타이머 화면의 ‘파티 버프’)
    var icon: Int = 0         // 스킬 ID (아이콘 = 사이트 /img/bufficons/<id>.png)
    var cooldown: Int = 0     // 재사용 대기(초, 누른 때부터)
    var mute: Bool = false    // 소리 끔 (작은 창에만)
    var hold: Int? = nil      // 1.0.7: 다시 눌러도 이만큼(초) 넘게 남았으면 그대로 (홀리심볼 보충). nil·0 = 늘 처음부터 (옵셔널 = 예전 설정 파일도 읽힘)
    var holdSec: Int { hold ?? 0 }
}

/// 캐릭터 프리셋 (1.0.5, 유저 2026-12-17): 본캐·부캐마다 버프 목록을 따로. 고른 캐릭터의 목록이 cfg.buffs 에 들어 있고,
/// 저장할 때 chars[cur].buffs 에도 같이 씀. chars 가 없던 예전 설정 파일 = ‘기본’ 캐릭터 하나 (예전 앱은 chars·cur 를 모르고 buffs 만 읽음)
struct CharProfile: Codable, Equatable {
    var name: String
    var buffs: [Buff]
}

struct BuffConfig: Codable {
    var enabled = true
    var gameOnly = true       // 메이플스토리 월드가 앞에 있을 때만 버프 키에 반응
    var partyView = true      // 사이트 파티 타이머·다른 파티원 버프도 작은 창에 같이 보기
    var opacity = 85          // %
    var x: Double = -1, y: Double = -1   // 작은 창 위치 (-1 = 화면 오른쪽 위)
    var buffs: [Buff] = []
    var chars: [CharProfile]? = nil   // 캐릭터 프리셋 (없으면 ‘기본’ 하나)
    var cur: Int? = nil               // 고른 캐릭터
    var chatKeys: String? = nil       // 1.0.9: 채팅 여는 키 (모두·파티·친구·길드·원정대에게 채팅 단축키, 쉼표로 여러 개). 누르면 채팅 시작, 다음 Enter·Esc 가 끝

    /// 채팅 여는 키 이름들 (모르는 키·Enter·Esc·F7~F9 는 bad 로)
    static func parseChatKeys(_ s: String?) -> (keys: Set<String>, bad: [String]) {
        var keys = Set<String>(), bad: [String] = []
        let known = Set(KeyNames.byCode.values)
        for raw in (s ?? "").components(separatedBy: CharacterSet(charactersIn: ", /")) {
            let t = raw.trimmingCharacters(in: .whitespaces)
            if t.isEmpty { continue }
            let n = t.count <= 3 && (t.hasPrefix("f") || t.hasPrefix("F")) ? t.uppercased() : (t.count == 1 ? t.uppercased() : t)
            if !known.contains(n) || ["Enter", "Esc", "F7", "F8", "F9"].contains(n) { bad.append(t) } else { keys.insert(n) }
        }
        return (keys, bad)
    }

    var active: Bool { enabled && !buffs.isEmpty }

    /// 캐릭터 목록 (지금 고른 캐릭터의 버프 = buffs 로 맞춘 것)
    var charList: [CharProfile] {
        var l = chars ?? []
        if l.isEmpty { l = [CharProfile(name: "기본", buffs: buffs)] }
        l[charIndex(l.count)].buffs = buffs
        return l
    }
    func charIndex(_ n: Int) -> Int { max(0, min(n - 1, cur ?? 0)) }
    var charName: String { let l = charList; return l[charIndex(l.count)].name }

    mutating func switchChar(_ i: Int) {
        var l = charList
        guard i >= 0, i < l.count else { return }
        l[charIndex(l.count)].buffs = buffs
        chars = l; cur = i; buffs = l[i].buffs
    }
    mutating func addChar(_ name: String, copyBuffs: Bool) {
        var l = charList
        l.append(CharProfile(name: name, buffs: copyBuffs ? buffs : []))
        chars = l
        switchChar(l.count - 1)
    }
    mutating func renameChar(_ name: String) {
        var l = charList; l[charIndex(l.count)].name = name; chars = l
    }
    mutating func removeChar() {
        var l = charList
        guard l.count > 1 else { return }
        l.remove(at: charIndex(l.count))
        chars = l; cur = 0; buffs = l[0].buffs
    }
    static var file: URL { SUPPORT_DIR.appendingPathComponent("buffs.json") }

    static func load() -> BuffConfig {
        guard let d = try? Data(contentsOf: file), let c = try? JSONDecoder().decode(BuffConfig.self, from: d) else { return BuffConfig() }
        return c
    }
    func save() {
        let enc = JSONEncoder(); enc.outputFormatting = [.prettyPrinted]
        var c = self; let l = charList; c.chars = l; c.cur = charIndex(l.count)
        if let d = try? enc.encode(c) { try? d.write(to: BuffConfig.file, options: .atomic) }
    }
}

/// 작은 창에 보이는 한 줄: 0 = 내 버프, 1 = 사이트 파티 타이머, 2 = 다른 파티원 버프
final class RunningBuff {
    var buff: Buff
    var end: Date
    var coolEnd: Date?
    var warned = false, ended = false, ready = false
    var kind = 0
    var say: String?          // 다른 파티원 버프 알림에 읽을 이름 (닉 빼고)
    var repeats = false       // 파티 타이머 반복

    init(buff: Buff, end: Date, coolEnd: Date?, kind: Int = 0) {
        self.buff = buff; self.end = end; self.coolEnd = coolEnd; self.kind = kind
    }
    func left(_ now: Date) -> Double {
        var l = end.timeIntervalSince(now)
        if repeats && buff.seconds > 0 { while l <= 0 { l += Double(buff.seconds) } }
        return l
    }
    var hasCool: Bool { coolEnd != nil }
    func coolLeft(_ now: Date) -> Double { coolEnd.map { $0.timeIntervalSince(now) } ?? 0 }
    /// 끝나고 5초(쿨타임 있으면 ‘사용 가능’ 5초) 뒤 사라짐
    func gone(_ now: Date) -> Bool { hasCool ? (coolLeft(now) < -5 && left(now) < -5) : left(now) < -5 }
}

// MARK: - 버프 목록 (사이트 /data/buffs.txt — 없으면 프로그램에 든 목록)
enum Catalog {
    static var cacheFile: URL { SUPPORT_DIR.appendingPathComponent("buffs_catalog.txt") }
    private(set) static var remote: [CatalogEntry]?
    static var all: [CatalogEntry] { (remote?.isEmpty == false ? remote : nil) ?? BUFF_CATALOG }

    static func parse(_ text: String) -> [CatalogEntry] {
        var out: [CatalogEntry] = []
        for raw in text.replacingOccurrences(of: "\r", with: "").components(separatedBy: "\n") {
            let line = raw.trimmingCharacters(in: CharacterSet(charactersIn: "\u{FEFF}"))
            if line.trimmingCharacters(in: .whitespaces).isEmpty || line.hasPrefix("#") { continue }
            let f = line.components(separatedBy: "\t")
            guard f.count >= 5, let id = Int(f[1].trimmingCharacters(in: .whitespaces)),
                  let sec = Int(f[3].trimmingCharacters(in: .whitespaces)), let cool = Int(f[4].trimmingCharacters(in: .whitespaces)) else { continue }
            let name = f[2].trimmingCharacters(in: .whitespaces)
            if name.isEmpty || sec < 0 || cool < 0 || (sec == 0 && cool == 0) { continue }
            out.append(CatalogEntry(group: f[0].trimmingCharacters(in: .whitespaces), id: id, name: name, seconds: sec, cooldown: cool))
        }
        return out
    }

    struct Change { let id: Int; let oldSec: Int; let newSec: Int; let oldCool: Int; let newCool: Int }
    /// 1.0.10: 사이트 목록에서 시간·쿨타임이 바뀐 버프 (메인 스레드에서 부름) — 유저 2026-12-21 ‘메소 가드 180초’
    static var onChanged: (([Change]) -> Void)?

    /// 저장된 버프 중 스킬 ID 가 같고 값이 예전 목록 값 그대로인 것만 새 값으로 (직접 고친 시간은 그대로). 바뀐 게 있으면 true
    static func apply(_ buffs: inout [Buff], _ changes: [Change]) -> Bool {
        var any = false
        for i in buffs.indices {
            for c in changes where buffs[i].icon == c.id {
                if buffs[i].seconds == c.oldSec && c.newSec != c.oldSec { buffs[i].seconds = c.newSec; any = true }
                if buffs[i].cooldown == c.oldCool && c.newCool != c.oldCool { buffs[i].cooldown = c.newCool; any = true }
            }
        }
        return any
    }

    static func refresh() {
        if Catalog.remote == nil, let t = try? String(contentsOf: Catalog.cacheFile, encoding: .utf8) { Catalog.remote = Catalog.parse(t) }
        guard let url = URL(string: SITE + "/data/buffs.txt") else { return }
        URLSession.shared.dataTask(with: url) { data, resp, _ in
            guard let data = data, (resp as? HTTPURLResponse)?.statusCode == 200, let text = String(data: data, encoding: .utf8) else { return }
            let list = Catalog.parse(text)
            if list.isEmpty { return }
            DispatchQueue.main.async {
                let before = Catalog.all
                Catalog.remote = list
                var changed: [Change] = []
                for e in list where e.id > 0 {
                    if let o = before.first(where: { $0.id == e.id }), o.seconds != e.seconds || o.cooldown != e.cooldown {
                        changed.append(Change(id: e.id, oldSec: o.seconds, newSec: e.seconds, oldCool: o.cooldown, newCool: e.cooldown))
                    }
                }
                if !changed.isEmpty { Catalog.onChanged?(changed) }
            }
            try? text.write(to: Catalog.cacheFile, atomically: true, encoding: .utf8)
        }.resume()
    }
}

// MARK: - 버프 아이콘 (사이트 그림을 받아 둠)
enum Icons {
    static var dir: URL {
        let d = SUPPORT_DIR.appendingPathComponent("icons", isDirectory: true)
        try? FileManager.default.createDirectory(at: d, withIntermediateDirectories: true)
        return d
    }
    private static var mem: [Int: NSImage] = [:]
    private static var loading: Set<Int> = []

    /// 있으면 바로, 없으면 받아 오고 다음 그리기 때 보임
    static func image(_ id: Int) -> NSImage? {
        if id <= 0 { return nil }
        if let i = mem[id] { return i }
        let f = dir.appendingPathComponent("\(id).png")
        if let i = NSImage(contentsOf: f) { mem[id] = i; return i }
        if loading.contains(id) { return nil }
        loading.insert(id)
        guard let url = URL(string: "\(SITE)/img/bufficons/\(id).png") else { return nil }
        URLSession.shared.dataTask(with: url) { data, resp, _ in
            DispatchQueue.main.async {
                Icons.loading.remove(id)
                guard let data = data, (resp as? HTTPURLResponse)?.statusCode == 200, data.count > 8, data[1] == 0x50 else { return }
                try? data.write(to: f)
                if let i = NSImage(data: data) { Icons.mem[id] = i }
            }
        }.resume()
        return nil
    }
}
