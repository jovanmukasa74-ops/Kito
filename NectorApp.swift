import SwiftUI

@MainActor
final class Scans: ObservableObject {
    let olymp: ScanModel
    let mt5: ScanModel
    init(store: Store) {
        olymp = ScanModel(platform: .olymp, store: store)   // both trading sites open at launch and stay open and logged in
        mt5 = ScanModel(platform: .mt5, store: store)
    }
}

@main
struct NectorApp: App {
    @StateObject private var store: Store
    @StateObject private var scans: Scans

    init() {
        let s = Store()
        _store = StateObject(wrappedValue: s)
        _scans = StateObject(wrappedValue: Scans(store: s))
    }

    var body: some Scene {
        WindowGroup {
            ContentView()
                .environmentObject(store)
                .environmentObject(scans)
                .preferredColorScheme(.dark)
                .tint(Theme.accent)
                .task {
                    try? await Task.sleep(nanoseconds: 2_000_000_000)
                    scans.olymp.autoStartIfNeeded()
                    scans.mt5.autoStartIfNeeded()
                }
        }
    }
}

enum Theme {
    static let accent = Color(red: 0.180, green: 0.769, blue: 0.627)
    static let danger = Color(red: 0.941, green: 0.392, blue: 0.416)
    static let muted = Color(red: 0.541, green: 0.608, blue: 0.690)
    static let bg = Color(red: 0.043, green: 0.067, blue: 0.098)
    static let panel = Color(red: 0.071, green: 0.106, blue: 0.153)
}

let tabTitles = ["Learn", "Quiz", "Calculator", "Trade", "Signals", "Olymp Trade", "MetaTrader 5", "Profile"]

struct ContentView: View {
    @EnvironmentObject var store: Store
    @EnvironmentObject var scans: Scans

    var body: some View {
        TabView(selection: $store.tab) {
            LearnView().tabItem { Label("Learn", systemImage: "book") }.tag(0)
            QuizView().tabItem { Label("Quiz", systemImage: "checkmark.circle") }.tag(1)
            CalcView().tabItem { Label("Calculator", systemImage: "plusminus") }.tag(2)
            TradeView().tabItem { Label("Trade", systemImage: "chart.line.uptrend.xyaxis") }.tag(3)
            SignalsView().tabItem { Label("Signals", systemImage: "bell.badge") }.tag(4)
            PlatformView(model: scans.olymp).tabItem { Label("Olymp Trade", systemImage: "globe") }.tag(5)
            PlatformView(model: scans.mt5).tabItem { Label("MetaTrader 5", systemImage: "globe.europe.africa") }.tag(6)
            ProfileView().tabItem { Label("Profile", systemImage: "person.crop.circle") }.tag(7)
        }
    }
}
