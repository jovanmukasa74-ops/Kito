import SwiftUI

// ---------- Learn ----------
struct LearnView: View {
    @EnvironmentObject var store: Store
    @State private var mode = 0

    var body: some View {
        NavigationStack {
            VStack(spacing: 0) {
                Picker("", selection: $mode) {
                    Text("Lessons (\(AppData.lessons.count))").tag(0)
                    Text("Practical (\(AppData.practicals.count))").tag(1)
                }.pickerStyle(.segmented).padding()
                List {
                    if mode == 0 {
                        ForEach(AppData.lessons) { l in
                            NavigationLink { LessonView(lesson: l) } label: {
                                HStack { Image(systemName: store.done.contains(l.id) ? "checkmark.circle.fill" : "circle").foregroundColor(Theme.accent); Text(l.t) }
                            }
                        }
                    } else {
                        ForEach(AppData.practicals) { p in
                            NavigationLink { PracticalView(p: p) } label: {
                                HStack { Image(systemName: store.isComplete(p) ? "checkmark.circle.fill" : "circle").foregroundColor(Theme.accent); Text(p.t) }
                            }
                        }
                    }
                }
            }
            .navigationTitle("Learn")
        }
    }
}

struct LessonView: View {
    let lesson: Lesson
    @EnvironmentObject var store: Store
    @State private var illustrated = true

    var body: some View {
        VStack(spacing: 0) {
            Picker("", selection: $illustrated) {
                Text("Illustrated").tag(true)
                Text("Text").tag(false)
            }.pickerStyle(.segmented).padding(.horizontal).padding(.vertical, 8)
            if illustrated {
                WebHost(model: Pages.lessons).onAppear { Pages.showLesson(lesson.id) }
            } else {
                ScrollView { Text(lesson.c).padding().frame(maxWidth: .infinity, alignment: .leading) }
            }
            Button(store.done.contains(lesson.id) ? "Mark as not read" : "Mark as read") {
                store.setDone(lesson.id, !store.done.contains(lesson.id))
            }.buttonStyle(.borderedProminent).padding()
        }
        .navigationTitle(lesson.t)
        .navigationBarTitleDisplayMode(.inline)
    }
}

struct PracticalView: View {
    let p: Practical
    @EnvironmentObject var store: Store

    var body: some View {
        ScrollView {
            VStack(alignment: .leading, spacing: 12) {
                Text(p.t).font(.title2.bold())
                Text("\(p.level)  -  about \(p.mins) minutes  -  \(p.tab) tab").font(.footnote).foregroundColor(Theme.muted)
                Text("GOAL").font(.caption.bold()).foregroundColor(Theme.muted)
                Text(p.goal)
                Text("STEPS").font(.caption.bold()).foregroundColor(Theme.muted)
                ForEach(Array(p.steps.enumerated()), id: \.offset) { i, s in Text("\(i + 1). \(s)") }
                if !p.example.isEmpty {
                    Text("EXAMPLE").font(.caption.bold()).foregroundColor(Theme.muted)
                    Text(p.example)
                }
                if let idx = tabTitles.firstIndex(of: p.tab) {
                    Button("Open the \(p.tab) tab") { store.tab = idx }.buttonStyle(.bordered)
                }
                Text("CHECK YOURSELF").font(.caption.bold()).foregroundColor(Theme.muted)
                ForEach(Array(p.checks.enumerated()), id: \.offset) { i, c in
                    Toggle(c, isOn: Binding(get: { store.checks.contains("\(p.id).\(i)") }, set: { store.setCheck("\(p.id).\(i)", $0) }))
                }
                if store.isComplete(p) { Text("\u{2713} Practical lesson complete").foregroundColor(Theme.accent).bold() }
            }.padding()
        }
        .navigationBarTitleDisplayMode(.inline)
    }
}

// ---------- Quiz ----------
struct QuizView: View {
    @EnvironmentObject var store: Store
    @State private var order: [Question] = AppData.questions.shuffled()
    @State private var idx = 0
    @State private var picked: Int?
    @State private var correct = 0
    @State private var finished = false

    var body: some View {
        NavigationStack {
            Group {
                if order.isEmpty { Text("No questions found.").foregroundColor(Theme.muted) }
                else if finished {
                    let pct = Int((Double(correct) / Double(order.count) * 100).rounded())
                    VStack(spacing: 14) {
                        Text("\(correct) of \(order.count)").font(.largeTitle.bold())
                        Text("\(pct)%").font(.title2).foregroundColor(Theme.accent)
                        Text("Best score: \(store.best)%").foregroundColor(Theme.muted)
                        Button("Try again") { restart() }.buttonStyle(.borderedProminent)
                    }
                } else {
                    let q = order[idx]
                    ScrollView {
                        VStack(alignment: .leading, spacing: 12) {
                            Text("Question \(idx + 1) of \(order.count)").font(.footnote).foregroundColor(Theme.muted)
                            Text(q.q).font(.title3.bold())
                            ForEach(Array(q.o.enumerated()), id: \.offset) { i, o in
                                Button { choose(i, q) } label: {
                                    HStack { Text(o).multilineTextAlignment(.leading); Spacer() }
                                        .padding().background(color(i, q)).cornerRadius(10)
                                }.buttonStyle(.plain).disabled(picked != nil)
                            }
                            if picked != nil {
                                Button(idx + 1 == order.count ? "Finish" : "Next") { next() }.buttonStyle(.borderedProminent)
                            }
                        }.padding()
                    }
                }
            }
            .navigationTitle("Quiz")
        }
    }

    private func color(_ i: Int, _ q: Question) -> Color {
        guard let p = picked else { return Theme.panel }
        if i == q.a { return Theme.accent.opacity(0.35) }
        if i == p { return Theme.danger.opacity(0.35) }
        return Theme.panel
    }
    private func choose(_ i: Int, _ q: Question) { picked = i; if i == q.a { correct += 1 } }
    private func next() {
        if idx + 1 == order.count {
            finished = true
            store.setBest(Int((Double(correct) / Double(order.count) * 100).rounded()))
        } else { idx += 1; picked = nil }
    }
    private func restart() { order = AppData.questions.shuffled(); idx = 0; picked = nil; correct = 0; finished = false }
}

// ---------- Calculator ----------
struct CalcView: View {
    @State private var inst = Markets.all[0]
    @State private var price = CalcMath.priceText(Markets.all[0])
    @State private var q2usd = CalcMath.quoteText(Markets.all[0])
    @State private var pips = "20"
    @State private var lots = "0.10"
    @State private var leverage = "100"
    @State private var balance = "10000"
    @State private var riskPct = "1"
    @State private var stop = "20"

    var body: some View {
        let q = CalcMath.parse(q2usd)
        let pv = CalcMath.pipValue(inst, q)
        let lotsN = CalcMath.parse(lots)
        let risk = CalcMath.riskMoney(CalcMath.parse(balance), CalcMath.parse(riskPct))
        let unit = CalcMath.unit(inst)
        NavigationStack {
            Form {
                Section("Instrument") {
                    Picker("Instrument", selection: $inst) { ForEach(Markets.all) { Text($0.id).tag($0) } }
                    Text(inst.name + "  (" + inst.group + ")").font(.footnote).foregroundColor(Theme.muted)
                    field("Price (edit to the live price)", $price)
                    field("1 quote unit in USD", $q2usd)
                    Text("Starting prices are rough. Enter the current price and rate for accurate results. Check your broker's contract size.").font(.footnote).foregroundColor(Theme.muted)
                }
                Section("Profit or loss") {
                    field("Move in \(unit)", $pips)
                    field("Lots", $lots)
                    row("Value of 1 \(unit == "pips" ? "pip" : "point") per lot", CalcMath.money(pv))
                    row("Profit or loss", CalcMath.money(CalcMath.profit(pv, lotsN, CalcMath.parse(pips))), bold: true)
                    row("Margin needed", CalcMath.money(CalcMath.margin(inst, lotsN, CalcMath.parse(price), q, CalcMath.parse(leverage))))
                    field("Leverage 1:", $leverage)
                }
                Section("Position size from risk") {
                    field("Account balance ($)", $balance)
                    field("Risk per trade (%)", $riskPct)
                    field("Stop loss in \(unit)", $stop)
                    row("Money at risk", CalcMath.money(risk))
                    row("Lot size", String(format: "%.2f", CalcMath.sizeLots(risk, CalcMath.parse(stop), pv)), bold: true)
                }
            }
            .navigationTitle("Calculator")
            .onChange(of: inst) { _, i in price = CalcMath.priceText(i); q2usd = CalcMath.quoteText(i) }
        }
    }

    private func field(_ label: String, _ b: Binding<String>) -> some View {
        HStack { Text(label); Spacer(); TextField("", text: b).keyboardType(.decimalPad).multilineTextAlignment(.trailing).frame(width: 110) }
    }
    private func row(_ label: String, _ v: String, bold: Bool = false) -> some View {
        HStack { Text(label); Spacer(); Text(v).bold(bold).foregroundColor(bold ? Theme.accent : .primary) }
    }
}

// ---------- Trade (practice terminal) ----------
struct TradeView: View {
    var body: some View {
        NavigationStack {
            VStack(spacing: 0) {
                WebHost(model: Pages.terminal)
                Text("Practice account only. This is education, not financial advice.").font(.caption).foregroundColor(Theme.muted).padding(6)
            }
            .navigationTitle("Trade")
            .navigationBarTitleDisplayMode(.inline)
        }
    }
}

// ---------- Signals (chat with the bot) ----------
struct ChatMsg: Identifiable { let id = UUID(); let text: String; let kind: LogLine.Kind; var big = false; var who = false }

@MainActor
final class SignalsModel: ObservableObject {
    @Published var msgs: [ChatMsg] = []
    @Published var busy = false
    private let chat = ChatSession()
    static let majors = ["EURUSD", "GBPUSD", "USDJPY", "USDCHF", "AUDUSD", "USDCAD", "NZDUSD"]

    init() { bot(help) }

    private var help: String {
        "What I can do:\n  EUR/USD   1-minute reading for one pair (also: GBPUSD, USDJPY, gold, btc ...)\n  EURUSD GBPUSD   several pairs at once\n  scan   check the 7 major pairs and list the clearest ones\n  key XXXXXXXX   add a Twelve Data key (or several, separated by spaces)\n  keys   list saved keys and which are resting\n  removekey 2   remove key number 2\n  telegram TOKEN CHATID   send GET READY and ENTER NOW alerts to your phone\n  Anything else   just chat with me: ask why, what if, how, or for ideas\n\nBUY or SELL appears only when at least 6 of 7 strict checks agree (grade B) or all 7 (grade A). Otherwise I say WAIT. A reading goes stale within a minute, so ask again before acting. No indicator set wins every time. Never risk money you cannot afford to lose."
    }

    private func bot(_ t: String, _ k: LogLine.Kind = .normal, big: Bool = false) { msgs.append(ChatMsg(text: t, kind: k, big: big)) }

    func send(_ text: String) async {
        let t = text.trimmingCharacters(in: .whitespacesAndNewlines)
        if t.isEmpty { return }
        let lower = t.lowercased()
        if lower.hasPrefix("key ") || lower.hasPrefix("key:") {
            msgs.append(ChatMsg(text: "key ********", kind: .muted, who: true))
            let n = SignalEngine.addKeys(String(t.dropFirst(4)))
            bot((n > 0 ? "Saved. " : "Nothing new to save. ") + SignalEngine.describeKeys()); return
        }
        if lower == "keys" { msgs.append(ChatMsg(text: t, kind: .muted, who: true)); bot(SignalEngine.describeKeys()); return }
        if lower.hasPrefix("removekey ") {
            msgs.append(ChatMsg(text: t, kind: .muted, who: true))
            if let n = Int(t.dropFirst(10).trimmingCharacters(in: .whitespaces)), SignalEngine.removeKey(n) { bot(SignalEngine.describeKeys()) }
            else { bot("Type  keys  to see the numbers, then for example  removekey 2", .danger) }
            return
        }
        if lower.hasPrefix("telegram ") {
            msgs.append(ChatMsg(text: "telegram ********", kind: .muted, who: true))
            let tp = t.dropFirst(9).split(separator: " ").map(String.init)
            let problem = await Telegram.connect(tp.first ?? "", tp.count > 1 ? tp[1] : nil)
            bot(problem ?? "Phone connected. Check Telegram for the test message."); return
        }
        msgs.append(ChatMsg(text: t, kind: .muted, who: true))
        let words = t.split(separator: " ").count
        let greeting = lower == "hi" || lower == "hello" || lower == "hey"
        if busy { bot("One moment, I'm still working on your last request.", .muted); return }
        if words > 3 { await talk(t); return }
        if lower == "help" || lower == "?" || greeting { bot(help); return }
        if SignalEngine.loadKey().isEmpty { bot("I need your Twelve Data key first. Type:  key YOUR_KEY_HERE"); return }
        let scan = lower.contains("scan") || lower.contains("majors") || lower == "all" || lower == "best"
        var pairs: [Instrument] = scan ? SignalsModel.majors.compactMap { id in Markets.all.first { $0.id == id } } : SignalEngine.findPairs(t)
        if pairs.isEmpty { await talk(t); return }
        if pairs.count > 7 { pairs = Array(pairs.prefix(7)) }
        busy = true; defer { busy = false }
        var done: [SignalResult] = []
        for inst in pairs {
            bot("Reading \(SignalEngine.symbol(inst)) ...", .muted)
            let r = await SignalEngine.analyze(inst)
            done.append(r)
            show(r, detailed: !scan)
        }
        if scan {
            let strong = done.filter { $0.error == nil && $0.direction != "WAIT" }.map { "\($0.symbol) \($0.direction) (\(abs($0.score))/7)" }
            bot(strong.isEmpty ? "Scan finished: none of the majors passes the strict checks right now. Nothing clear, so WAIT and scan again in a few minutes."
                               : "Scan finished. Clearest right now: " + strong.joined(separator: ", ") + ".\nType a pair to see the reasons.")
        }
    }

    private func show(_ r: SignalResult, detailed: Bool) {
        if let e = r.error { bot("\(r.symbol): \(e)", .danger); return }
        let kind: LogLine.Kind = r.direction == "BUY" ? .buy : r.direction == "SELL" ? .sell : .muted
        let arrow = r.direction == "BUY" ? "  \u{25B2}" : r.direction == "SELL" ? "  \u{25BC}" : ""
        bot("\(r.symbol)  1 minute  \(r.direction)\(arrow)", kind, big: true)
        let f = DateFormatter(); f.dateFormat = "HH:mm"; f.timeZone = TimeZone(identifier: "UTC")
        let price = r.price < 10 ? String(format: "%.5f", r.price) : r.price < 1000 ? String(format: "%.3f", r.price) : String(format: "%.1f", r.price)
        bot("Price \(price)  |  indicators agreeing: \(abs(r.score)) of 7 " + (r.score > 0 ? "(bullish)" : r.score < 0 ? "(bearish)" : "") + "  |  candle " + f.string(from: r.lastBar) + " UTC", .muted)
        if r.stale { bot("The newest candle is old. The market may be closed or the data delayed, so treat this as outdated.", .danger) }
        if r.direction == "WAIT" { bot("No clear agreement between the indicators. Waiting is a valid choice.") }
        if detailed { bot(r.reasons.map { "   " + $0 }.joined(separator: "\n")) }
    }

    private func talk(_ t: String) async {
        busy = true; defer { busy = false }
        var live = ""
        let key = SignalEngine.loadKey()
        var named = SignalEngine.findPairs(t)
        if !named.isEmpty && !key.isEmpty {
            if named.count > 3 { named = Array(named.prefix(3)) }
            for i in named { live += ChatSession.describe(await SignalEngine.analyze(i)) }
        }
        bot("thinking...", .muted)
        let reply = await chat.ask(t, live: live)
        msgs.removeLast()
        if let e = reply.error { bot(e, .danger) } else if let r = reply.text { bot(r) }
    }
}

func logColor(_ k: LogLine.Kind) -> Color {
    switch k {
    case .normal: return .primary
    case .muted: return Theme.muted
    case .buy: return Theme.accent
    case .sell, .danger: return Theme.danger
    }
}

struct SignalsView: View {
    @StateObject private var model = SignalsModel()
    @State private var input = ""

    var body: some View {
        NavigationStack {
            VStack(spacing: 0) {
                ScrollViewReader { proxy in
                    ScrollView {
                        LazyVStack(alignment: .leading, spacing: 8) {
                            ForEach(model.msgs) { m in
                                Text(m.who ? "You: " + m.text : m.text)
                                    .font(m.big ? .title3.bold() : .callout)
                                    .foregroundColor(logColor(m.kind))
                                    .frame(maxWidth: .infinity, alignment: .leading)
                                    .id(m.id)
                            }
                        }.padding()
                    }
                    .onChange(of: model.msgs.count) { _, _ in if let l = model.msgs.last { proxy.scrollTo(l.id, anchor: .bottom) } }
                    .scrollDismissesKeyboard(.interactively)
                }
                HStack {
                    TextField("EUR/USD, scan, or ask anything", text: $input).textFieldStyle(.roundedBorder).submitLabel(.send).onSubmit(send)
                    Button("Send", action: send).buttonStyle(.borderedProminent).disabled(model.busy)
                }.padding()
            }
            .navigationTitle("Signals")
            .navigationBarTitleDisplayMode(.inline)
        }
    }

    private func send() { let t = input; input = ""; Task { await model.send(t) } }
}

// ---------- Olymp Trade / MetaTrader 5 ----------
struct PlatformView: View {
    @ObservedObject var model: ScanModel
    @EnvironmentObject var store: Store
    @State private var input = ""
    @State private var showPairs = false
    @State private var showHistory = false

    var body: some View {
        VStack(spacing: 0) {
            ScrollView(.horizontal, showsIndicators: false) {
                HStack(spacing: 6) {
                    chip(model.planActive ? "Cancel" : model.auto ? "Auto: ON" : "Auto: off") { model.autoButton() }
                    chip(model.signalsOnly ? "Signals only: ON" : "Signals only: off") { model.signalsOnly.toggle() }
                    chip(model.setupPair ? "Set up pair: ON" : "Set up pair: off") { model.setupPair.toggle() }
                    chip("Pairs") { showPairs = true }
                    chip("Won") { model.mark("Won") }
                    chip("Lost") { model.mark("Lost") }
                    chip("History") { showHistory = true }
                    chip(model.platform.name + " home") { model.web.goHome() }
                }.padding(.horizontal, 8).padding(.vertical, 6)
            }
            Text(model.status.isEmpty ? "Sign in, then keep this open. Signals open the pair for you." : model.status)
                .font(.caption).foregroundColor(Theme.muted).frame(maxWidth: .infinity, alignment: .leading).padding(.horizontal, 10).padding(.bottom, 4)
            WebHost(model: model.web).frame(minHeight: 220)
            ScrollViewReader { proxy in
                ScrollView {
                    LazyVStack(alignment: .leading, spacing: 4) {
                        ForEach(model.log) { l in
                            Text(l.text).font(l.big ? .subheadline.bold() : .caption).foregroundColor(logColor(l.kind))
                                .frame(maxWidth: .infinity, alignment: .leading).id(l.id)
                        }
                    }.padding(8)
                }
                .frame(height: 140).background(Theme.panel)
                .onChange(of: model.log.count) { _, _ in if let l = model.log.last { proxy.scrollTo(l.id, anchor: .bottom) } }
            }
            HStack {
                TextField("Ask Nector", text: $input).textFieldStyle(.roundedBorder).submitLabel(.send).onSubmit(send)
                Button("Ask", action: send).buttonStyle(.borderedProminent).disabled(model.chatBusy)
            }.padding(8)
        }
        .sheet(isPresented: $showPairs) { PairsSheet(model: model) }
        .sheet(isPresented: $showHistory) { HistoryView() }
    }

    private func send() { let t = input; input = ""; Task { await model.ask(t) } }
    private func chip(_ t: String, _ a: @escaping () -> Void) -> some View {
        Button(t, action: a).font(.footnote).buttonStyle(.bordered).controlSize(.small)
    }
}

struct PairsSheet: View {
    @ObservedObject var model: ScanModel
    @Environment(\.dismiss) var dismiss
    @State private var chosen: Set<String> = []

    var body: some View {
        NavigationStack {
            List {
                Section(footer: Text("Tick only the pairs you can open and trade in \(model.platform.name). The platform may use another name (Gold = XAU/USD or GOLD).")) {
                    ForEach(Markets.all.filter { SignalEngine.supported($0) }) { i in
                        Toggle(SignalEngine.symbol(i) + "   " + i.name, isOn: Binding(
                            get: { chosen.contains(i.id) },
                            set: { if $0 { chosen.insert(i.id) } else { chosen.remove(i.id) } }))
                    }
                }
            }
            .navigationTitle("Pairs to scan")
            .toolbar { ToolbarItem(placement: .confirmationAction) { Button("Save") {
                model.setWatch(Markets.all.map { $0.id }.filter { chosen.contains($0) }); dismiss()
            } } }
        }
        .onAppear { chosen = Set(model.watch) }
    }
}

struct HistoryView: View {
    @EnvironmentObject var store: Store
    @Environment(\.dismiss) var dismiss

    var body: some View {
        NavigationStack {
            let c = store.counts
            List {
                Section {
                    Text("\(c.won) won, \(c.lost) lost, \(c.open) never marked" + (c.won + c.lost == 0 ? "" : String(format: "  (%.1f%% wins)", 100.0 * Double(c.won) / Double(c.won + c.lost))))
                    Text("At an 85% payout you need more than 54.1% just to break even, and under 100 results tells you very little.").font(.footnote).foregroundColor(Theme.muted)
                }
                Section {
                    ForEach(store.trades) { t in
                        HStack {
                            VStack(alignment: .leading) {
                                Text(t.source).bold()
                                Text(t.date.formatted(date: .abbreviated, time: .shortened)).font(.caption).foregroundColor(Theme.muted)
                            }
                            Spacer()
                            Text(t.direction).foregroundColor(t.direction == "BUY" ? Theme.accent : Theme.danger)
                            Text(t.result ?? "-").frame(width: 48, alignment: .trailing)
                        }
                    }
                }
            }
            .navigationTitle("History")
            .toolbar { ToolbarItem(placement: .confirmationAction) { Button("Done") { dismiss() } } }
        }
    }
}

// ---------- Profile ----------
struct ProfileView: View {
    @EnvironmentObject var store: Store
    @State private var fast = Prefs.fastMode
    @State private var confirmReset = false

    var body: some View {
        NavigationStack {
            Form {
                Section("Your account") {
                    TextField("Your name", text: $store.name)
                }
                Section("Progress") {
                    HStack { Text("Lessons read"); Spacer(); Text("\(store.done.count) of \(AppData.lessons.count)") }
                    HStack { Text("Practical lessons complete"); Spacer(); Text("\(store.practicalDone) of \(AppData.practicals.count)") }
                    HStack { Text("Best quiz score"); Spacer(); Text("\(store.best)%") }
                    let c = store.counts
                    HStack { Text("Signals won / lost"); Spacer(); Text("\(c.won) / \(c.lost)") }
                }
                Section(footer: Text("Strict (default): only the best setups, fewer signals. Fast: 3 of 4 quick votes, more signals, lower quality.")) {
                    Toggle("Fast signals", isOn: $fast).onChange(of: fast) { _, v in Prefs.fastMode = v }
                }
                Section {
                    Button("Reset lessons and quiz progress", role: .destructive) { confirmReset = true }
                }
            }
            .navigationTitle("Profile")
            .alert("Reset progress?", isPresented: $confirmReset) {
                Button("Reset", role: .destructive) { store.resetProgress() }
                Button("Cancel", role: .cancel) {}
            }
        }
    }
}
