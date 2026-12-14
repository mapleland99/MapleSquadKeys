// 메랜99 서버와 이야기 + 알림 음성 (사이트와 같은 서버 음성 /api/tts)
import Foundation
import AVFoundation
import CryptoKit

enum Net {
    /// 결과는 메인 스레드에서 (상태 코드, 본문). 연결 실패면 코드 0
    static func call(_ method: String, _ path: String, body: [String: Any]? = nil, token: String?,
                     done: ((Int, Data?) -> Void)? = nil) {
        guard let url = URL(string: SITE + path) else { return }
        var req = URLRequest(url: url, timeoutInterval: 6)
        req.httpMethod = method
        req.setValue("MapleSquadKeys-mac/\(APP_VERSION)", forHTTPHeaderField: "User-Agent")
        req.setValue(token ?? "", forHTTPHeaderField: "X-Keys-Token")
        if let body = body, let d = try? JSONSerialization.data(withJSONObject: body) {
            req.httpBody = d
            req.setValue("application/json", forHTTPHeaderField: "Content-Type")
        }
        URLSession.shared.dataTask(with: req) { data, resp, _ in
            let code = (resp as? HTTPURLResponse)?.statusCode ?? 0
            DispatchQueue.main.async { done?(code, data) }
        }.resume()
    }

    static func json(_ d: Data?) -> [String: Any] {
        guard let d = d, let o = try? JSONSerialization.jsonObject(with: d) as? [String: Any] else { return [:] }
        return o
    }
    static func detail(_ d: Data?) -> String? { json(d)["detail"] as? String }
}

/// 알림 음성: 사이트 파티 타이머와 같은 서버 음성만 (윈도우 판과 같음 — 맥 기본 음성은 목소리가 달라서 안 씀).
/// 받은 음성은 tts 폴더에 두고 다시 씀. 여러 개가 겹치면 차례대로.
final class Sound: NSObject, AVAudioPlayerDelegate {
    static let shared = Sound()
    private var queue: [String] = []
    private var player: AVAudioPlayer?
    private var busy = false
    private var dir: URL {
        let d = SUPPORT_DIR.appendingPathComponent("tts", isDirectory: true)
        try? FileManager.default.createDirectory(at: d, withIntermediateDirectories: true)
        return d
    }

    private func file(_ text: String) -> URL {
        let h = SHA256.hash(data: Data(text.utf8)).map { String(format: "%02x", $0) }.joined()
        return dir.appendingPathComponent(String(h.prefix(32)) + ".wav")
    }

    func say(_ text: String) {
        let t = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if t.isEmpty { return }
        queue.append(t)
        next()
    }

    /// 설정한 버프 이름 음성을 미리 받아 둠 (처음 울릴 때 늦지 않게)
    func prefetch(_ names: [String]) {
        var delay = 0.0
        for n in names where !FileManager.default.fileExists(atPath: file(n).path) {
            DispatchQueue.main.asyncAfter(deadline: .now() + delay) { self.fetch(n) { _ in } }
            delay += 0.4
        }
    }

    private func fetch(_ text: String, done: @escaping (URL?) -> Void) {
        let f = file(text)
        if FileManager.default.fileExists(atPath: f.path) { done(f); return }
        var c = URLComponents(string: SITE + "/api/tts")
        c?.queryItems = [URLQueryItem(name: "t", value: text)]
        guard let url = c?.url else { done(nil); return }
        URLSession.shared.dataTask(with: url) { data, resp, _ in
            var out: URL?
            if let data = data, (resp as? HTTPURLResponse)?.statusCode == 200, data.count > 44 {
                try? data.write(to: f, options: .atomic); out = f
            }
            DispatchQueue.main.async { done(out) }
        }.resume()
    }

    private func next() {
        if busy || queue.isEmpty { return }
        busy = true
        let t = queue.removeFirst()
        fetch(t) { [weak self] f in
            guard let self = self else { return }
            guard let f = f, let p = try? AVAudioPlayer(contentsOf: f) else { self.busy = false; self.next(); return }
            p.delegate = self
            p.volume = 1.0
            self.player = p
            if !p.play() { self.busy = false; self.next() }
        }
    }

    func audioPlayerDidFinishPlaying(_ player: AVAudioPlayer, successfully flag: Bool) {
        DispatchQueue.main.async { self.busy = false; self.player = nil; self.next() }
    }
    func audioPlayerDecodeErrorDidOccur(_ player: AVAudioPlayer, error: Error?) {
        DispatchQueue.main.async { self.busy = false; self.player = nil; self.next() }
    }
}
