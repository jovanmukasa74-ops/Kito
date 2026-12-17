import SwiftUI
import WebKit

enum Platform {
    case olymp, mt5
    var name: String { self == .olymp ? "Olymp Trade" : "MetaTrader 5" }
    var short: String { self == .olymp ? "Olymp" : "MT5" }
    var url: String { self == .olymp ? "https://olymptrade.com/platform" : "https://trade.mql5.com/trade" }
    var tag: String { self == .olymp ? "" : "_mt5" }
    // Each trading site keeps its own saved login (a separate website data store).
    var storeID: UUID { self == .olymp ? UUID(uuidString: "6B1B7C0A-6E5D-4F3B-9A11-0A0000000001")! : UUID(uuidString: "6B1B7C0A-6E5D-4F3B-9A11-0A0000000002")! }
}

// A web page that stays alive while the person moves between tabs, so the trading sites stay open and logged in.
@MainActor
final class WebModel: ObservableObject {
    let webView: WKWebView
    let home: URL?

    init(url: URL?, store: UUID?, desktop: Bool, embeddedFlag: Bool = false, fileAccess: URL? = nil) {
        let cfg = WKWebViewConfiguration()
        if let store = store { cfg.websiteDataStore = WKWebsiteDataStore(forIdentifier: store) }
        cfg.allowsInlineMediaPlayback = true
        if desktop { cfg.defaultWebpagePreferences.preferredContentMode = .desktop }
        if embeddedFlag {
            // The lesson page hides its own menu when it thinks it is inside the PC app.
            let s = WKUserScript(source: "window.chrome={webview:{}};", injectionTime: .atDocumentStart, forMainFrameOnly: true)
            cfg.userContentController.addUserScript(s)
        }
        webView = WKWebView(frame: .zero, configuration: cfg)
        webView.allowsBackForwardNavigationGestures = true
        webView.isOpaque = false
        webView.backgroundColor = UIColor(red: 0.043, green: 0.067, blue: 0.098, alpha: 1)
        if desktop { webView.customUserAgent = "Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/17.4 Safari/605.1.15" }
        home = url
        goHome(fileAccess: fileAccess)
    }

    func goHome(fileAccess: URL? = nil) {
        guard let u = home else { return }
        if u.isFileURL { webView.loadFileURL(u, allowingReadAccessTo: fileAccess ?? u.deletingLastPathComponent()) }
        else { webView.load(URLRequest(url: u)) }
    }

    func run(_ js: String) async -> String? {
        do { return try await webView.evaluateJavaScript(js) as? String } catch { return nil }
    }

    var ready: Bool { webView.url != nil }
}

struct WebHost: UIViewRepresentable {
    let model: WebModel
    func makeUIView(context: Context) -> WKWebView { model.webView }
    func updateUIView(_ uiView: WKWebView, context: Context) {}
}

// Terminal and lesson pages from the app's own Data folder.
@MainActor
enum Pages {
    static let dataDir: URL? = AppData.dataURL("lessons.json")?.deletingLastPathComponent()
    static let terminal = WebModel(url: AppData.dataURL("terminal.html"), store: nil, desktop: false, fileAccess: dataDir)
    static let lessons = WebModel(url: AppData.dataURL("lesson_viewer.html"), store: nil, desktop: false, embeddedFlag: true, fileAccess: dataDir)
    static func showLesson(_ id: Int) {
        guard let u = lessons.home else { return }
        if lessons.webView.url == nil || lessons.webView.isLoading {
            if let f = URL(string: u.absoluteString + "#\(id)") { lessons.webView.loadFileURL(f, allowingReadAccessTo: dataDir ?? u.deletingLastPathComponent()) }
        } else {
            Task { _ = await lessons.run("location.hash='#\(id)';'ok'") }
        }
    }
}
