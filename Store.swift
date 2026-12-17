import Foundation
import SwiftUI

struct TradeRecord: Codable, Identifiable {
    var id = UUID()
    var date: Date
    var source: String
    var direction: String
    var result: String?
}

private struct Saved: Codable {
    var name = ""
    var done: [Int] = []
    var checks: [String] = []
    var best = 0
    var trades: [TradeRecord] = []
}

// Everything the person saves on the phone: name, lessons read, practical checks, best quiz score, signal history.
final class Store: ObservableObject {
    @Published var tab = 0
    @Published var name: String { didSet { save() } }
    @Published var done: Set<Int> { didSet { save() } }
    @Published var checks: Set<String> { didSet { save() } }
    @Published var best: Int { didSet { save() } }
    @Published var trades: [TradeRecord] { didSet { save() } }

    private static let key = "nector.store.v1"

    init() {
        var s = Saved()
        if let d = UserDefaults.standard.data(forKey: Store.key), let v = try? JSONDecoder().decode(Saved.self, from: d) { s = v }
        name = s.name; done = Set(s.done); checks = Set(s.checks); best = s.best; trades = s.trades
    }

    private func save() {
        let s = Saved(name: name, done: Array(done), checks: Array(checks), best: best, trades: trades)
        if let d = try? JSONEncoder().encode(s) { UserDefaults.standard.set(d, forKey: Store.key) }
    }

    func isComplete(_ p: Practical) -> Bool {
        !p.checks.isEmpty && p.checks.indices.allSatisfy { checks.contains("\(p.id).\($0)") }
    }
    var practicalDone: Int { AppData.practicals.filter { isComplete($0) }.count }

    func setDone(_ id: Int, _ on: Bool) { if on { done.insert(id) } else { done.remove(id) } }
    func setCheck(_ key: String, _ on: Bool) { if on { checks.insert(key) } else { checks.remove(key) } }
    func setBest(_ pct: Int) { if pct > best { best = pct } }

    func addTrade(source: String, direction: String) {
        trades.insert(TradeRecord(date: Date(), source: String(source.prefix(40)), direction: direction, result: nil), at: 0)
    }
    // Marks the newest signal that has no result yet.
    func markLatest(_ outcome: String) -> Bool {
        guard let i = trades.firstIndex(where: { $0.result == nil }) else { return false }
        trades[i].result = outcome
        return true
    }
    var counts: (won: Int, lost: Int, open: Int) {
        (trades.filter { $0.result == "Won" }.count, trades.filter { $0.result == "Lost" }.count, trades.filter { $0.result == nil }.count)
    }
    func resetProgress() { done = []; checks = []; best = 0 }
}

enum Prefs {
    static func get(_ k: String) -> String { UserDefaults.standard.string(forKey: k) ?? "" }
    static func set(_ k: String, _ v: String) { UserDefaults.standard.set(v, forKey: k) }
    static var fastMode: Bool {
        get { UserDefaults.standard.bool(forKey: "nector.fast") }
        set { UserDefaults.standard.set(newValue, forKey: "nector.fast") }
    }
}

// Same server settings as the PC app's App.config.
enum Config {
    static let workerUrl = "https://nector-bot.kyombogen.workers.dev"
    static let workerKey = "yHlfk-UPFLKjqHiHDvrfI80A1m4YUHDno8f3vwfZXxc"
    static let autoScanOnOpen = true
    static let autoScanPlatform = "olymp"
}
