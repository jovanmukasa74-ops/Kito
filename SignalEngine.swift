import Foundation

struct SignalResult {
    var symbol = ""
    var direction = "WAIT"
    var inst: Instrument?
    var strength = 0.0
    var grade = ""
    var score = 0
    var price = 0.0
    var lastBar = Date.distantPast
    var stale = false
    var reasons: [String] = []
    var error: String?
}

// Reads recent 1-minute candles and gives BUY or SELL only when the strict checks agree; otherwise WAIT.
// A rule-based indicator vote, not a prediction. Same rules as the PC app.
enum SignalEngine {
    static let gates = 7
    static var fast: Bool { Prefs.fastMode }

    // ---------- Twelve Data keys (one per line), rotated when one runs out ----------
    private static let lock = NSLock()
    private static var resting: [String: Date] = [:]
    private static var nextKey = 0

    static func loadKey() -> String { Prefs.get("nector.twelvedata") }
    static func splitKeys(_ text: String) -> [String] {
        var keys: [String] = []
        for k in text.components(separatedBy: CharacterSet(charactersIn: " ,;\t\r\n")) where !k.isEmpty && !keys.contains(k) { keys.append(k) }
        return keys
    }
    static func addKeys(_ text: String) -> Int {
        var keys = splitKeys(loadKey()); var added = 0
        for k in splitKeys(text) where k.count >= 8 && !keys.contains(k) { keys.append(k); added += 1 }
        if added > 0 { Prefs.set("nector.twelvedata", keys.joined(separator: "\n")) }
        lock.lock(); for k in splitKeys(text) { resting.removeValue(forKey: k) }; lock.unlock()
        return added
    }
    static func removeKey(_ number: Int) -> Bool {
        var keys = splitKeys(loadKey())
        guard number >= 1 && number <= keys.count else { return false }
        keys.remove(at: number - 1)
        Prefs.set("nector.twelvedata", keys.joined(separator: "\n"))
        return true
    }
    static func describeKeys() -> String {
        let keys = splitKeys(loadKey())
        if keys.isEmpty { return "No Twelve Data keys saved. Type:  key YOUR_KEY_HERE" }
        var s = "\(keys.count) key(s) saved:"
        lock.lock(); defer { lock.unlock() }
        let f = DateFormatter(); f.dateFormat = "HH:mm"
        for (i, k) in keys.enumerated() {
            var state = "ready"
            if let until = resting[k], until > Date() { state = "resting until " + f.string(from: until) }
            s += "\n  \(i + 1).  ..." + String(k.suffix(4)) + "   " + state
        }
        return s
    }

    private static func mustRest(_ body: Data) -> Date? {
        guard let j = try? JSONSerialization.jsonObject(with: body) as? [String: Any], j["code"] != nil else { return nil }
        let code = (j["code"] as? Int).map(String.init) ?? (j["code"] as? String) ?? ""
        let msg = ((j["message"] as? String) ?? "").lowercased()
        let now = Date()
        if code == "401" { return now.addingTimeInterval(3600) }
        if code != "429" { return nil }
        var cal = Calendar(identifier: .gregorian); cal.timeZone = TimeZone(identifier: "UTC")!
        if msg.contains("for the day") || msg.contains("daily") {
            return cal.startOfDay(for: now).addingTimeInterval(86400)
        }
        let minute = floor(now.timeIntervalSince1970 / 60) + 1
        return Date(timeIntervalSince1970: minute * 60)
    }

    private static func download(_ url: String) async -> (Data?, String?) {
        guard let u = URL(string: url) else { return (nil, "Bad address.") }
        var req = URLRequest(url: u); req.timeoutInterval = 15; req.setValue("Nector", forHTTPHeaderField: "User-Agent")
        do { let (d, _) = try await URLSession.shared.data(for: req); return (d, nil) }
        catch { return (nil, "No internet connection to the price service (\(error.localizedDescription)).") }
    }

    // NSLock cannot be used directly inside async code, so the key bookkeeping lives in these plain functions.
    private static func readyKeys(_ keys: [String]) -> (ready: [String], start: Int) {
        lock.lock(); defer { lock.unlock() }
        var ready: [String] = []
        for k in keys { if let u = resting[k], u > Date() { continue }; ready.append(k) }
        let start = nextKey
        nextKey += 1
        return (ready, start)
    }
    private static func rest(_ key: String, until: Date) { lock.lock(); resting[key] = until; lock.unlock() }
    private static func soonestRest(_ keys: [String]) -> Date? { lock.lock(); defer { lock.unlock() }; return keys.compactMap { resting[$0] }.min() }

    private static func downloadWithKeys(_ urlNoKey: String) async -> (Data?, String?) {
        let keys = splitKeys(loadKey())
        let (ready, start) = readyKeys(keys)
        for n in 0..<ready.count {
            let key = ready[(start + n) % ready.count]
            let enc = key.addingPercentEncoding(withAllowedCharacters: .alphanumerics) ?? key
            let (body, err) = await download(urlNoKey + "&apikey=" + enc)
            if let err = err { return (nil, err) }
            guard let body = body else { continue }
            if let until = mustRest(body) { rest(key, until: until); continue }
            return (body, nil)
        }
        if let s = soonestRest(keys), s <= Date().addingTimeInterval(120) { return (nil, "All Twelve Data keys are busy for this minute. Trying again shortly.") }
        return (nil, "No Twelve Data key has API credits left (or the keys were refused). Type  keys  in the Signals tab to check.")
    }

    // ---------- instruments the chat can analyse ----------
    static func supported(_ i: Instrument) -> Bool {
        if i.group == "Oil, indices, crypto" { return i.id == "BTCUSD" || i.id == "ETHUSD" }
        return true
    }
    static func symbol(_ i: Instrument) -> String { String(i.id.prefix(3)) + "/" + String(i.id.dropFirst(3).prefix(3)) }

    static func findPairs(_ text: String) -> [Instrument] {
        var t = String(text.uppercased().filter { $0.isLetter || $0.isNumber })
        for (a, b) in [("EURO", "EUR"), ("POUND", "GBP"), ("YEN", "JPY"), ("FRANC", "CHF"), ("BITCOIN", "BTCUSD"), ("ETHEREUM", "ETHUSD"), ("SILVER", "XAGUSD"), ("GOLD", "XAUUSD")] {
            t = t.replacingOccurrences(of: a, with: b)
        }
        if t.contains("BTC") && !t.contains("BTCUSD") { t = t.replacingOccurrences(of: "BTC", with: "BTCUSD") }
        if t.contains("ETH") && !t.contains("ETHUSD") { t = t.replacingOccurrences(of: "ETH", with: "ETHUSD") }
        var found: [(Int, Instrument)] = []
        for i in Markets.all where supported(i) {
            if let r = t.range(of: i.id) { found.append((t.distance(from: t.startIndex, to: r.lowerBound), i)) }
        }
        return found.sorted { $0.0 < $1.0 }.map { $0.1 }
    }

    // ---------- analysis ----------
    static func analyze(_ inst: Instrument) async -> SignalResult {
        var r = SignalResult(); r.symbol = symbol(inst); r.inst = inst
        let (body, err) = await downloadWithKeys("https://api.twelvedata.com/time_series?symbol=" + enc(r.symbol) + "&interval=1min&outputsize=120&timezone=UTC")
        if let err = err { r.error = err; return r }
        guard let body = body, let j = try? JSONSerialization.jsonObject(with: body) as? [String: Any] else { r.error = "The price service sent an empty answer."; return r }
        let p = parseSeries(j, r.symbol)
        if let e = p.error { r.error = e; return r }
        finish(&r, p.closes, p.last)
        return r
    }

    private static func enc(_ s: String) -> String { s.addingPercentEncoding(withAllowedCharacters: .alphanumerics) ?? s }

    private static func finish(_ r: inout SignalResult, _ closesIn: [Double], _ last: Date) {
        var closes = closesIn
        if closes.count < 60 { r.error = "Only \(closes.count) candles came back; I need at least 60."; return }
        r.lastBar = last
        r.stale = Date().timeIntervalSince(last) / 60 > 5
        r.price = closes[closes.count - 1]
        if Date().timeIntervalSince(last) < 60 { closes.removeLast() }   // newest candle may still be forming
        evaluate(closes, &r)
    }

    // One web request for many pairs. Twelve Data still charges one credit per pair.
    static func analyzeBatch(_ insts: [Instrument]) async -> [SignalResult] {
        var all: [SignalResult] = []
        let syms = insts.map { symbol($0) }.joined(separator: ",")
        let (body, err0) = await downloadWithKeys("https://api.twelvedata.com/time_series?symbol=" + enc(syms) + "&interval=1min&outputsize=120&timezone=UTC")
        var err = err0
        var j: [String: Any]?
        if err == nil {
            j = (body.flatMap { try? JSONSerialization.jsonObject(with: $0) }) as? [String: Any]
            if j == nil { err = "The price service sent an empty answer." }
            else if (j?["status"] as? String) == "error" { err = "Price service: " + ((j?["message"] as? String) ?? "") }
        }
        for inst in insts {
            var r = SignalResult(); r.symbol = symbol(inst); r.inst = inst
            if let err = err { r.error = err; all.append(r); continue }
            var one = j!
            if insts.count > 1 {
                guard let o = j![r.symbol] as? [String: Any] else { r.error = "The price service sent no data for \(r.symbol)."; all.append(r); continue }
                one = o
            }
            let p = parseSeries(one, r.symbol)
            if let e = p.error { r.error = e } else { finish(&r, p.closes, p.last) }
            all.append(r)
        }
        return all
    }

    // Direction of the 5-minute trend. Costs one extra request, so it is only asked when 1 minute already shows a signal.
    static func higherTrend(_ inst: Instrument) async -> String {
        let sym = symbol(inst)
        let (body, err) = await downloadWithKeys("https://api.twelvedata.com/time_series?symbol=" + enc(sym) + "&interval=5min&outputsize=120&timezone=UTC")
        guard err == nil, let body = body, let j = try? JSONSerialization.jsonObject(with: body) as? [String: Any] else { return "WAIT" }
        let p = parseSeries(j, sym)
        if p.error != nil || p.closes.count < 60 { return "WAIT" }
        if Date().timeIntervalSince(p.last) / 60 > 10 { return "WAIT" }
        var c = p.closes
        if Date().timeIntervalSince(p.last) < 300 { c.removeLast() }
        let n = c.count
        let e9 = ema(c, 9), e21 = ema(c, 21), e50 = ema(c, 50)
        if e9[n - 1] > e21[n - 1] && e21[n - 1] > e50[n - 1] && c[n - 1] > e21[n - 1] { return "BUY" }
        if e9[n - 1] < e21[n - 1] && e21[n - 1] < e50[n - 1] && c[n - 1] < e21[n - 1] { return "SELL" }
        return "WAIT"
    }

    private static func parseSeries(_ j: [String: Any], _ symbol: String) -> (closes: [Double], last: Date, error: String?) {
        if (j["status"] as? String) == "error" { return ([], .distantPast, "Price service: " + ((j["message"] as? String) ?? "")) }
        guard let vals = j["values"] as? [[String: Any]] else { return ([], .distantPast, "The price service sent no candles for \(symbol).") }
        var closes: [Double] = []
        var last = Date.distantPast
        let f = DateFormatter(); f.locale = Locale(identifier: "en_US_POSIX"); f.timeZone = TimeZone(identifier: "UTC"); f.dateFormat = "yyyy-MM-dd HH:mm:ss"
        for (i, row) in vals.enumerated().reversed() {   // newest first in the feed
            if let c = Double("\(row["close"] ?? "")") { closes.append(c) }
            if i == 0, let d = f.date(from: "\(row["datetime"] ?? "")") { last = d }
        }
        return (closes, last, nil)
    }

    // ---------- the seven gates ----------
    private static func evaluate(_ c: [Double], _ r: inout SignalResult) {
        let n = c.count
        let e9 = ema(c, 9), e21 = ema(c, 21), e50 = ema(c, 50)
        let price = c[n - 1]
        let e12 = ema(c, 12), e26 = ema(c, 26)
        var macd = [Double](repeating: 0, count: n)
        for i in 0..<n { macd[i] = e12[i] - e26[i] }
        let sig = ema(macd, 9)
        let h = macd[n - 1] - sig[n - 1], hPrev = macd[n - 2] - sig[n - 2]
        let rsiV = rsi(c, 14)

        var mean = 0.0
        for i in (n - 20)..<n { mean += c[i] }
        mean /= 20
        var sq = 0.0
        for i in (n - 20)..<n { sq += (c[i] - mean) * (c[i] - mean) }
        let sd = (sq / 20).squareRoot()
        let pb = sd > 0 ? (price - (mean - 2 * sd)) / (4 * sd) : 0.5

        var path = 0.0
        for i in (n - 20)..<n { path += abs(c[i] - c[i - 1]) }
        let er = path > 0 ? abs(c[n - 1] - c[n - 21]) / path : 0

        var up = [Bool](repeating: false, count: gates), dn = [Bool](repeating: false, count: gates)
        var name = [String](repeating: "", count: gates), note = [String](repeating: "", count: gates)

        name[0] = "Trend order"
        up[0] = e9[n - 1] > e21[n - 1] && e21[n - 1] > e50[n - 1]
        dn[0] = e9[n - 1] < e21[n - 1] && e21[n - 1] < e50[n - 1]
        note[0] = up[0] ? "EMA 9 > EMA 21 > EMA 50 (clean up-trend)" : dn[0] ? "EMA 9 < EMA 21 < EMA 50 (clean down-trend)" : "EMAs are tangled (no clean trend)"

        name[1] = "Trend slope"
        up[1] = e21[n - 1] > e21[n - 4] && e50[n - 1] >= e50[n - 4] && price > e21[n - 1]
        dn[1] = e21[n - 1] < e21[n - 4] && e50[n - 1] <= e50[n - 4] && price < e21[n - 1]
        note[1] = up[1] ? "EMA 21 is rising and price is above it" : dn[1] ? "EMA 21 is falling and price is below it" : "EMA 21 is flat or price is on the wrong side"

        name[2] = "MACD momentum"
        up[2] = h > 0 && h > hPrev
        dn[2] = h < 0 && h < hPrev
        note[2] = up[2] ? "MACD histogram positive and rising" : dn[2] ? "MACD histogram negative and falling" : "MACD momentum is fading or mixed"

        name[3] = "RSI room"
        up[3] = rsiV >= 50 && rsiV <= 68
        dn[3] = rsiV <= 50 && rsiV >= 32
        note[3] = "RSI " + String(format: "%.0f", rsiV) + (up[3] ? " (bullish, not overbought)" : dn[3] ? " (bearish, not oversold)" : " (wrong side, or already stretched)")

        name[4] = "Bollinger room"
        up[4] = pb > 0.5 && pb < 0.92
        dn[4] = pb < 0.5 && pb > 0.08
        note[4] = up[4] ? "Price is in the upper half of the bands with room left" : dn[4] ? "Price is in the lower half of the bands with room left" : "Price is on the wrong side or touching a band edge"

        name[5] = "Trend strength"
        up[5] = er >= 0.30; dn[5] = er >= 0.30
        note[5] = "Efficiency " + String(format: "%.2f", er) + (er >= 0.30 ? " (market is trending)" : " (choppy: signals fail here)")

        name[6] = "Candle follow-through"
        up[6] = c[n - 1] > c[n - 2] && c[n - 2] > c[n - 3]
        dn[6] = c[n - 1] < c[n - 2] && c[n - 2] < c[n - 3]
        note[6] = up[6] ? "Last two closed candles both closed higher" : dn[6] ? "Last two closed candles both closed lower" : "Last two candles do not agree"

        var bull = 0, bear = 0
        for i in 0..<gates { if up[i] { bull += 1 }; if dn[i] { bear += 1 } }
        r.score = bull - bear
        r.strength = er

        let coreUp = up[0] && up[1] && up[2] && up[5], coreDn = dn[0] && dn[1] && dn[2] && dn[5]
        var buy = bull == gates || (bull == gates - 1 && coreUp)
        var sell = bear == gates || (bear == gates - 1 && coreDn)

        var up5 = 0, dn5 = 0
        for i in (n - 5)..<n { if c[i] > c[i - 1] { up5 += 1 } else if c[i] < c[i - 1] { dn5 += 1 } }
        let net5 = c[n - 1] - c[n - 6], net15 = c[n - 1] - c[n - 16]
        let m = 15
        var sx = 0.0, sy = 0.0, sxy = 0.0, sxx = 0.0
        for k in 0..<m { let y = c[n - m + k]; sx += Double(k); sy += y; sxy += Double(k) * y; sxx += Double(k * k) }
        let slope15 = (Double(m) * sxy - sx * sy) / (Double(m) * sxx - sx * sx)
        let recentUp = net5 > 0 && up5 >= 3 && net15 > 0 && slope15 > 0
        let recentDn = net5 < 0 && dn5 >= 3 && net15 < 0 && slope15 < 0
        let recentNote = "Last 5 min: \(up5) up / \(dn5) down candles, " + (net5 >= 0 ? "net up" : "net down") +
            ". Last 15 min: " + (net15 >= 0 ? "net up" : "net down") + ", slope " + (slope15 >= 0 ? "rising" : "falling") + "."
        var blocked = false
        if buy && !recentUp { buy = false; blocked = true }
        if sell && !recentDn { sell = false; blocked = true }

        var vu = 0, vd = 0
        if fast {
            if net5 > 0 && up5 >= 3 { vu += 1 }
            if net5 < 0 && dn5 >= 3 { vd += 1 }
            if net15 > 0 && slope15 > 0 { vu += 1 }
            if net15 < 0 && slope15 < 0 { vd += 1 }
            if e9[n - 1] > e21[n - 1] { vu += 1 } else if e9[n - 1] < e21[n - 1] { vd += 1 }
            if h > 0 { vu += 1 } else if h < 0 { vd += 1 }
            buy = vu >= 3 && vu > vd
            sell = vd >= 3 && vd > vu
            blocked = false
        }
        r.direction = buy ? "BUY" : sell ? "SELL" : "WAIT"
        if buy { r.grade = (fast ? vu == 4 : bull == gates) ? "A" : "B" }
        if sell { r.grade = (fast ? vd == 4 : bear == gates) ? "A" : "B" }
        if fast { r.strength = Double(max(vu, vd)) + min(1.0, abs(net5) / (path / 20.0 * 5.0 + 1e-12)) * 0.5 }

        let lean = bull >= bear
        for i in 0..<gates {
            let ok = (buy || (!sell && lean)) ? up[i] : dn[i]
            r.reasons.append((ok ? "+1  " : " 0  ") + name[i] + ": " + note[i])
        }
        if fast { r.reasons.append((buy || sell ? "+1  " : " 0  ") + "Quick vote: \(vu) up, \(vd) down (of 4: last 5 min, last 15 min, EMA 9/21, MACD). A signal needs 3.") }
        r.reasons.append(((buy && recentUp) || (sell && recentDn) ? "+1  " : " 0  ") + "Recent 5-15 minutes: " + recentNote)
        if blocked { r.reasons.append(" -  WAIT: the indicators agree, but the last 5 to 15 minutes of candles do not move the same way.") }
        else if r.direction == "WAIT" { r.reasons.append(" -  WAIT: only \(max(bull, bear)) of \(gates) checks agree. A signal needs at least \(gates - 1) (with the core trend checks).") }
    }

    private static func ema(_ v: [Double], _ n: Int) -> [Double] {
        var r = [Double](repeating: 0, count: v.count)
        let k = 2.0 / Double(n + 1)
        r[0] = v[0]
        for i in 1..<v.count { r[i] = v[i] * k + r[i - 1] * (1 - k) }
        return r
    }

    private static func rsi(_ c: [Double], _ n: Int) -> Double {
        var gain = 0.0, loss = 0.0
        for i in 1...n { let d = c[i] - c[i - 1]; if d > 0 { gain += d } else { loss -= d } }
        gain /= Double(n); loss /= Double(n)
        for i in (n + 1)..<c.count {
            let d = c[i] - c[i - 1]
            gain = (gain * Double(n - 1) + (d > 0 ? d : 0)) / Double(n)
            loss = (loss * Double(n - 1) + (d < 0 ? -d : 0)) / Double(n)
        }
        if loss == 0 { return 100 }
        return 100 - 100 / (1 + gain / loss)
    }
}
