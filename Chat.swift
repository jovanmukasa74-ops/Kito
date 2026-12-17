import Foundation

// Free conversation with the Nector bot (the same Cloudflare worker as the PC app).
final class ChatSession {
    private var turns: [(role: String, text: String)] = []

    func ask(_ userText: String, live: String) async -> (text: String?, error: String?) {
        let content = live.isEmpty ? userText : userText + "\n\nLIVE DATA (from the app, just now):\n" + live
        turns.append(("user", content))
        while turns.count > 20 { turns.removeFirst() }
        while let f = turns.first, f.role != "user" { turns.removeFirst() }
        let r = await send(turns)
        if let t = r.text { turns.append(("assistant", t)) }
        else if let l = turns.last, l.role == "user" { turns.removeLast() }
        return r
    }

    private func send(_ history: [(role: String, text: String)]) async -> (text: String?, error: String?) {
        guard let url = URL(string: Config.workerUrl.trimmingCharacters(in: CharacterSet(charactersIn: "/")) + "/chat") else { return (nil, "The chat worker address is not set.") }
        var req = URLRequest(url: url)
        req.httpMethod = "POST"
        req.timeoutInterval = 60
        req.setValue("application/json", forHTTPHeaderField: "Content-Type")
        req.setValue(Config.workerKey, forHTTPHeaderField: "x-nector-key")
        req.setValue("Nector", forHTTPHeaderField: "User-Agent")
        let msgs = history.map { ["role": $0.role, "content": $0.text] }
        req.httpBody = try? JSONSerialization.data(withJSONObject: ["messages": msgs])
        do {
            let (data, resp) = try await URLSession.shared.data(for: req)
            let code = (resp as? HTTPURLResponse)?.statusCode ?? 0
            let j = try? JSONSerialization.jsonObject(with: data) as? [String: Any]
            if code == 401 { return (nil, "The chat worker refused the app key. Check Config.workerKey matches APP_SECRET on the worker.") }
            if code >= 400 {
                if let e = j?["error"] { return (nil, "The chat service said: \(e)") }
                return (nil, "The chat service returned an error (\(code)).")
            }
            var text = (j?["reply"] as? String) ?? ""
            text = text.replacingOccurrences(of: "**", with: "").replacingOccurrences(of: "##", with: "").trimmingCharacters(in: .whitespacesAndNewlines)
            if text.isEmpty { return (nil, "The bot sent back an empty answer. Try again.") }
            return (text, nil)
        } catch {
            return (nil, "Could not reach the chat service: \(error.localizedDescription)")
        }
    }

    static func describe(_ r: SignalResult) -> String {
        if let e = r.error { return "\(r.symbol): could not be read (\(e))" }
        let f = DateFormatter(); f.dateFormat = "HH:mm"; f.timeZone = TimeZone(identifier: "UTC")
        var s = "\(r.symbol) 1-minute: \(r.direction)" + (r.grade.isEmpty ? "" : " grade \(r.grade)") +
            ", price \(r.price), last candle \(f.string(from: r.lastBar)) UTC" + (r.stale ? " (OLD: market closed or data delayed)" : "") + "\n"
        for l in r.reasons { s += "  " + l.trimmingCharacters(in: .whitespaces) + "\n" }
        return s
    }
}

// Alerts to the person's own Telegram bot. The token stays on this phone.
enum Telegram {
    static func connect(_ token: String, _ chatId: String?) async -> String? {
        var chat = (chatId ?? "").trimmingCharacters(in: .whitespaces)
        if chat.isEmpty {
            guard let url = URL(string: "https://api.telegram.org/bot\(token)/getUpdates") else { return "Check the token." }
            do {
                let (data, resp) = try await URLSession.shared.data(from: url)
                if (resp as? HTTPURLResponse)?.statusCode == 409 {
                    return "Your bot uses a webhook, so I cannot look up your chat. Send  /id  to your bot in Telegram, then type:  telegram YOUR_TOKEN YOUR_CHAT_ID"
                }
                let j = try? JSONSerialization.jsonObject(with: data) as? [String: Any]
                for u in (j?["result"] as? [[String: Any]]) ?? [] {
                    if let m = u["message"] as? [String: Any], let c = m["chat"] as? [String: Any], (c["type"] as? String) == "private", let id = c["id"] {
                        chat = "\(id)"
                    }
                }
            } catch { return "Telegram did not accept that (\(error.localizedDescription)). Check the token and your internet." }
        }
        if chat.isEmpty { return "Open your bot in Telegram, press Start, send it the word hi, then try again." }
        Prefs.set("nector.tg.token", token); Prefs.set("nector.tg.chat", chat)
        return await send("Nector is connected. Signal alerts will arrive here.")
    }

    // Returns nil when sent or when no phone is connected; otherwise an error text.
    static func send(_ text: String) async -> String? {
        let token = Prefs.get("nector.tg.token"), chat = Prefs.get("nector.tg.chat")
        if token.isEmpty || chat.isEmpty { return nil }
        guard let url = URL(string: "https://api.telegram.org/bot\(token)/sendMessage") else { return nil }
        var req = URLRequest(url: url)
        req.httpMethod = "POST"
        req.setValue("application/json", forHTTPHeaderField: "Content-Type")
        req.httpBody = try? JSONSerialization.data(withJSONObject: ["chat_id": chat, "text": text])
        do { _ = try await URLSession.shared.data(for: req); return nil }
        catch { return "The phone alert was not sent: \(error.localizedDescription)" }
    }
}
