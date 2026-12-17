using System;
using System.Threading.Tasks;
using System.IO;
using System.Text;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace NectorPC
{
    /// <summary>
    /// Shows the Olymp Trade web platform inside Nector (Edge WebView2). You sign in on Olymp Trade's own page,
    /// so Nector never sees your password. "Analyze this chart" takes a picture of what is on screen and the
    /// screenshot reader gives a BUY / SELL / WAIT reading. Nector never places trades.
    /// </summary>
    // Finds the green and red candle bodies in a picture of the chart. Values are pixel heights
    // (higher = higher price), oldest first. It reads colours only, so it works for any asset, OTC too.
    public static class ScreenCandles
    {
        public static List<double> Closes(Bitmap b, Rectangle area)
        {
            area.Intersect(new Rectangle(0, 0, b.Width, b.Height));
            List<double> closes = new List<double>(), widths = new List<double>();
            List<int> tops = new List<int>(), bottoms = new List<int>();
            int colour = 0;                                  // 1 green, -1 red, 0 gap
            for (int x = area.Left; x <= area.Right; x++)
            {
                int g = 0, r = 0, gTop = 0, gBot = 0, rTop = 0, rBot = 0;
                for (int y = area.Top; x < area.Right && y < area.Bottom; y++)
                {
                    Color p = b.GetPixel(x, y);
                    if (p.G > 130 && p.R < 110 && p.B < 160) { if (g++ == 0) gTop = y; gBot = y; }
                    else if (p.R > 180 && p.G < 130 && p.B < 150) { if (r++ == 0) rTop = y; rBot = y; }
                }
                int now = g == 0 && r == 0 ? 0 : g >= r ? 1 : -1;
                if (now != colour && colour != 0)            // a candle just ended
                {
                    if (tops.Count >= 2 && tops.Count <= 30)
                    {
                        tops.Sort(); bottoms.Sort();         // the median skips the thin wick
                        closes.Add(-(colour == 1 ? tops[tops.Count / 2] : bottoms[bottoms.Count / 2]));
                        widths.Add(tops.Count);
                    }
                    tops.Clear(); bottoms.Clear();
                }
                colour = now;
                if (now != 0) { tops.Add(now == 1 ? gTop : rTop); bottoms.Add(now == 1 ? gBot : rBot); }
            }
            if (widths.Count == 0) return closes;
            List<double> sorted = new List<double>(widths);
            sorted.Sort();
            double usual = sorted[sorted.Count / 2];
            List<double> kept = new List<double>();          // drop icons and labels of other widths
            for (int i = 0; i < closes.Count; i++)
                if (widths[i] >= usual * 0.5 && widths[i] <= usual * 1.7) kept.Add(closes[i]);
            return kept;
        }
    }

    public class OlympTab : UserControl
    {
        private readonly Session s;
        private TradeHistoryForm history;
        private readonly Panel host = new Panel();
        private readonly RichTextBox result = new RichTextBox();
        private readonly Label status = new Label();
        private readonly Button analyze = Ui.GreenButton("Analyze this chart");
        private readonly Button home = new Button();
        private readonly ComboBox pair = new ComboBox();   // used with the Twelve Data key
        private Control wv;
        private const string ScanItem = "Scan pairs";
        private static readonly string[] DefaultWatch = { "EURUSD", "GBPUSD", "USDJPY", "AUDUSD", "USDCAD", "BTCUSD", "ETHUSD", "XAUUSD" };
        private List<string> watch;      // pairs the scan visits, chosen with the Pairs button

        private string WatchPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "watch" + tag + ".txt");
            }
        }

        private List<string> LoadWatch()
        {
            try
            {
                if (File.Exists(WatchPath))
                {
                    List<string> ids = new List<string>();
                    foreach (string line in File.ReadAllLines(WatchPath))
                        if (line.Trim().Length > 0) ids.Add(line.Trim());
                    return ids;       // may be empty: the person ticked nothing
                }
            }
            catch (Exception) { }
            return new List<string>(DefaultWatch);
        }

        private void ChoosePairs()
        {
            using (Form f = new Form())
            {
                f.Text = "Pairs to scan";
                f.Size = new Size(420, 520);
                f.StartPosition = FormStartPosition.CenterParent;
                f.ShowInTaskbar = false;
                f.BackColor = Theme.Bg;
                f.ForeColor = Theme.Fg;
                f.Font = Theme.F(10);
                Label hint = new Label();
                hint.Dock = DockStyle.Top;
                hint.Height = 54;
                hint.Padding = new Padding(10, 8, 10, 0);
                hint.ForeColor = Theme.Muted;
                hint.Text = "Tick only the pairs you can open and trade in " + platform + ". The platform may use another name (Gold = XAU/USD or GOLD).";
                CheckedListBox list = new CheckedListBox();
                list.Dock = DockStyle.Fill;
                list.BackColor = Theme.Panel;
                list.ForeColor = Theme.Fg;
                list.BorderStyle = BorderStyle.None;
                list.CheckOnClick = true;
                foreach (Instrument i in Markets.All)
                    if (SignalEngine.Supported(i)) list.Items.Add(i, watch.Contains(i.Id));
                Button save = Ui.GreenButton("Save");
                save.Dock = DockStyle.Bottom;
                save.Height = 40;
                save.Click += delegate { f.DialogResult = DialogResult.OK; };
                f.Controls.Add(list);
                f.Controls.Add(save);
                f.Controls.Add(hint);
                list.Format += delegate(object sender, ListControlConvertEventArgs e)
                {
                    Instrument i = e.ListItem as Instrument;
                    if (i != null) e.Value = SignalEngine.Symbol(i) + "   " + i.Name;
                };
                if (f.ShowDialog(FindForm()) != DialogResult.OK) return;
                List<string> chosen = new List<string>();
                foreach (object o in list.CheckedItems) chosen.Add(((Instrument)o).Id);
                watch = chosen;
                next = 0;
                try { File.WriteAllLines(WatchPath, chosen.ToArray()); }
                catch (Exception ex) { Say("Could not save the pair list: " + ex.Message + "\r\n", Theme.Danger, false, 10); }
                Say("Scan list: " + (chosen.Count == 0 ? "no pairs ticked" : string.Join(", ", chosen.ToArray())) + "\r\n\r\n", Theme.Fg, false, 10);
            }
        }
        private int next;             // which watched pair is checked next
        private readonly System.Windows.Forms.Timer countdown = new System.Windows.Forms.Timer();
        private string planName, planDirection;   // signal waiting for its entry time
        private Instrument planItem;              // null when it was read from the screen
        private DateTime entryAt;
        private readonly System.Windows.Forms.Timer timer = new System.Windows.Forms.Timer();
        private readonly Button auto = new Button();
        private string seen = "";     // direction found by the previous automatic check
        private string lastPicture = "";        // candles at the previous check
        private DateTime lastMove = DateTime.MinValue;   // when the chart last changed
        private object core;
        private bool started;
        private bool busy;
        private bool signalsOnly;                  // compact output: only the signal lines
        private int lastScanKey = -1;              // minute of the last fast scan
        private readonly Dictionary<string, DateTime> cooldown = new Dictionary<string, DateTime>();
        private readonly Button onlyBtn = new Button();
        private readonly ChatSession chat = new ChatSession();
        private readonly TextBox chatInput = new TextBox();
        private readonly Button chatSend = Ui.GreenButton("Ask Nector");
        private readonly List<string> recent = new List<string>();     // latest signal events, so the bot can talk about them

        private string ShortName { get { return tag.Length == 0 ? "Olymp" : "MT5"; } }

        // ---------- pair set-up: a signal opens its pair on BOTH sites, but never trades ----------

        // Raised when a scan finds a signal for a pair. Every trading tab (Olymp Trade and MetaTrader 5) listens.
        private static event Action<Instrument, string, string> PairSignal;   // pair, direction, name of the tab that found it
        private bool setupPair = true;
        private Button setupBtn;
        private int setupToken;

        private void OnPairSignal(Instrument inst, string direction, string from)
        {
            if (!setupPair || inst == null) return;
            if (InvokeRequired) { BeginInvoke(new Action<Instrument, string, string>(OnPairSignal), inst, direction, from); return; }
            SetUpPair(inst, direction, from);
        }

        private static string Js(string s)
        {
            return s.Replace("\\", "\\\\").Replace("'", "\\'");
        }

        // The page scripts only ever open the pair and select it. They are written to skip anything that says
        // Buy / Sell / Up / Down / Higher / Lower / Trade / Invest, so nothing can be traded from here.
        private const string JsCommon =
            "var norm=function(t){return (t||'').toUpperCase().replace(/[^A-Z0-9]/g,'');};" +
            "var BAD=/(^|[^A-Z])(BUY|SELL|UP|DOWN|HIGHER|LOWER|INVEST|TRADE|CONFIRM|DEPOSIT|WITHDRAW|PLACE|ORDER|CLOSE)([^A-Z]|$)/;" +
            "var vis=function(e){var r=e.getBoundingClientRect();return r.width>4&&r.height>4&&r.bottom>0&&r.right>0&&r.top<window.innerHeight;};" +
            "var press=function(e,n){var t=['pointerdown','mousedown','pointerup','mouseup','click'];if(n===2)t.push('dblclick');" +
            "t.forEach(function(k){e.dispatchEvent(new MouseEvent(k,{bubbles:true,cancelable:true,view:window}));});};" +
            "var leaves=function(){return Array.prototype.filter.call(document.querySelectorAll('body *'),function(e){return e.children.length<=2&&vis(e)&&(e.textContent||'').length<70;});};";

        private async void SetUpPair(Instrument inst, string direction, string from)
        {
            if (core == null) { return; }
            int token = ++setupToken;
            string name = SignalEngine.Symbol(inst);
            string want = Js(name.Replace("/", ""));
            string typed = Js(name);
            string label = from == ShortName ? "" : " (signal from " + from + ")";
            try
            {
                string r;
                if (tag.Length == 0)
                {
                    // Olymp Trade: open the asset list, search the pair, pick it.
                    r = await WebView2Setup.RunScriptAsync(core, "(function(){" + JsCommon + "var want='" + want + "';" +
                        "var top=leaves().filter(function(e){var r=e.getBoundingClientRect();return r.top<190&&r.left<650;});" +
                        "for(var i=0;i<top.length;i++){if(norm(top[i].textContent)===want)return 'already';}" +
                        "var c=top.filter(function(e){var n=norm(e.textContent);return /^[A-Z]{6}(OTC)?$/.test(n)||/^[A-Z]{3,12}$/.test(n)&&n.length>=5&&!BAD.test(e.textContent.toUpperCase());})" +
                        ".sort(function(a,b){return a.getBoundingClientRect().width*a.getBoundingClientRect().height-b.getBoundingClientRect().width*b.getBoundingClientRect().height;});" +
                        "if(!c.length)return 'noselector';press(c[0],1);return 'opened';})()");
                    if (token != setupToken) return;
                    if (r != null && r.Contains("already")) { Say("Pair already open in " + platform + ": " + name + label + ". Nothing traded.\r\n", Theme.Muted, false, 9.5f); return; }
                    if (r == null || r.Contains("noselector")) { Say("Could not find the asset button in " + platform + ". Open " + name + " yourself" + label + ".\r\n", Theme.Muted, false, 9.5f); return; }
                    await Task.Delay(600);
                    if (token != setupToken) return;
                    await WebView2Setup.RunScriptAsync(core, "(function(){" + JsCommon + "var i=Array.prototype.filter.call(document.querySelectorAll('input'),vis)[0];" +
                        "if(!i)return 'noinput';i.focus();var set=Object.getOwnPropertyDescriptor(HTMLInputElement.prototype,'value').set;" +
                        "set.call(i,'" + typed + "');i.dispatchEvent(new Event('input',{bubbles:true}));return 'typed';})()");
                    await Task.Delay(800);
                    if (token != setupToken) return;
                    r = await WebView2Setup.RunScriptAsync(core, "(function(){" + JsCommon + "var want='" + want + "';" +
                        "var c=leaves().filter(function(e){var r=e.getBoundingClientRect();var n=norm(e.textContent);" +
                        "return r.top>90&&n.indexOf(want)===0&&n.indexOf('OTC')<0&&!BAD.test((e.textContent||'').toUpperCase());})" +
                        ".sort(function(a,b){return a.getBoundingClientRect().top-b.getBoundingClientRect().top;});" +
                        "if(!c.length)return 'notfound';press(c[0],1);return 'picked';})()");
                    await Task.Delay(900);
                    if (token != setupToken) return;
                    r = await WebView2Setup.RunScriptAsync(core, "(function(){" + JsCommon + "var want='" + want + "';" +
                        "var t=leaves().filter(function(e){var r=e.getBoundingClientRect();return r.top<190&&r.left<650;});" +
                        "for(var i=0;i<t.length;i++){if(norm(t[i].textContent)===want)return 'ok';}return 'unsure';})()");
                    if (r != null && r.Contains("ok")) Say("Pair set up in " + platform + ": " + name + " " + direction + label + ". Nothing traded: you press the button.\r\n", Theme.Accent, true, 10);
                    else Say("Tried to open " + name + " in " + platform + label + ", but could not confirm it. Check the pair before you trade.\r\n", Theme.Muted, false, 9.5f);
                }
                else
                {
                    // MetaTrader 5: select the symbol in Market Watch and open its order window (symbol filled in, nothing sent).
                    r = await WebView2Setup.RunScriptAsync(core, "(function(){" + JsCommon + "var want='" + want + "';" +
                        "var c=leaves().filter(function(e){var n=norm(e.textContent);return n.indexOf(want)===0&&n.length<=want.length+8&&!BAD.test((e.textContent||'').toUpperCase());})" +
                        ".sort(function(a,b){return a.getBoundingClientRect().left-b.getBoundingClientRect().left;});" +
                        "if(!c.length)return 'notfound';press(c[0],2);return 'picked';})()");
                    if (token != setupToken) return;
                    if (r != null && r.Contains("picked")) Say("Pair set up in " + platform + ": " + name + " " + direction + label + " selected and its order window opened. Nothing traded: you press the button.\r\n", Theme.Accent, true, 10);
                    else Say(name + " was not found in the " + platform + " Market Watch" + label + ". Add it there, or open it yourself.\r\n", Theme.Muted, false, 9.5f);
                }
            }
            catch (Exception ex) { Say("Could not set up " + name + " in " + platform + ": " + ex.Message + "\r\n", Theme.Muted, false, 9.5f); }
        }

        private void Remember(string line)
        {
            recent.Add(DateTime.Now.ToString("HH:mm:ss") + "  [" + ShortName + "] " + line);
            while (recent.Count > 10) recent.RemoveAt(0);
        }

        // Chat with the bot from this tab: the bot also sees what the scan has been doing.
        private async void AskBot()
        {
            string text = chatInput.Text.Trim();
            if (text.Length == 0) return;
            chatInput.Text = "";
            string lower = text.ToLowerInvariant();
            Say("You\r\n", Theme.Accent, true, 9);
            if (lower.StartsWith("claudekey ") || lower.StartsWith("claudekey:"))
            {
                Say("claudekey ********\r\n\r\n", Theme.Fg, false, 10);
                string ck = text.Substring(10).Trim();
                if (ck.Length < 20) { Say("That key looks too short. Copy the whole key from console.anthropic.com.\r\n\r\n", Theme.Danger, false, 10); return; }
                try { ChartVision.SaveKey(ck); Say("Saved on this PC. You can chat with me now.\r\n\r\n", Theme.Fg, false, 10); }
                catch (Exception ex) { Say("I could not save the key: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10); }
                return;
            }
            // Key commands are handled here, so a key is never sent to the chat service.
            if (lower == "keys" || lower.StartsWith("key ") || lower.StartsWith("key:") || lower.StartsWith("removekey "))
            {
                bool adding = lower.StartsWith("key ") || lower.StartsWith("key:");
                Say((adding ? "key ********" : text) + "\r\n\r\n", Theme.Fg, false, 10);
                try
                {
                    int number;
                    if (adding) SignalEngine.AddKeys(text.Substring(4));
                    else if (lower.StartsWith("removekey ") && !(int.TryParse(text.Substring(10).Trim(), out number) && SignalEngine.RemoveKey(number)))
                        Say("Type  keys  to see the numbers, then for example  removekey 2\r\n", Theme.Danger, false, 10);
                    Say(SignalEngine.DescribeKeys() + "\r\n\r\n", Theme.Fg, false, 10);
                }
                catch (Exception ex) { Say("I could not change the keys: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10); }
                return;
            }
            Say(text + "\r\n\r\n", Theme.Fg, false, 10);
            if (chatBusy) { Say("One moment, I'm still answering your last message.\r\n\r\n", Theme.Muted, false, 10); return; }
            chatBusy = true;
            chatSend.Enabled = false;
            int mark = result.TextLength;
            Say("Nector bot\r\n", Theme.Muted, true, 9);
            Say("thinking...\r\n", Theme.Muted, false, 10);
            try
            {
                StringBuilder live = new StringBuilder();
                live.Append("App state: scan " + (timer.Enabled ? "ON" : "off") +
                            (ScanItem.Equals(pair.SelectedItem) ? " (scanning pairs: " + string.Join(", ", watch.ToArray()) + ")" : "") +
                            ", Signals only " + (signalsOnly ? "ON" : "off") + ".\n");
                if (planName != null) live.Append("Waiting signal: " + planName + " " + planDirection + " at " + entryAt.ToString("HH:mm") + ".\n");
                if (recent.Count > 0) live.Append("Recent events:\n" + string.Join("\n", recent.ToArray()) + "\n");
                string dkey = SignalEngine.LoadKey();
                List<Instrument> named = SignalEngine.FindPairs(text);
                if (named.Count > 0 && dkey.Length > 0)
                {
                    if (named.Count > 3) named = named.GetRange(0, 3);
                    foreach (Instrument inst in named)
                        live.Append(ChatSession.Describe(await SignalEngine.AnalyzeAsync(inst, dkey)));
                }
                ChatReply reply = await chat.AskAsync(text, live.ToString());
                result.Select(mark, result.TextLength - mark);
                result.SelectedText = "";
                Say("Nector bot\r\n", Theme.Muted, true, 9);
                if (reply.Error != null) Say(reply.Error + "\r\n\r\n", Theme.Danger, false, 10);
                else Say(reply.Text + "\r\n\r\n", Theme.Fg, false, 10);
            }
            catch (Exception ex) { Say("Something went wrong: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10); }
            finally { chatBusy = false; chatSend.Enabled = true; chatInput.Focus(); }
        }
        private bool chatBusy;

        // How many pairs one fast scan checks (each costs one Twelve Data credit; free plan = 8 a minute).
        // A paid plan can raise it by putting a number in %LocalAppData%\Nector\batch.txt.
        private static int LoadBatch()
        {
            try
            {
                string f = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector", "batch.txt");
                int v;
                if (File.Exists(f) && int.TryParse(File.ReadAllText(f).Trim(), out v) && v >= 1 && v <= 50) return v;
            }
            catch (Exception) { }
            return 6;
        }

        private readonly string platform, url, tag;   // which trading site this tab shows ("" tag = Olymp Trade, "_mt5" = MetaTrader 5)
        private readonly bool chartCheck;               // true: the entry-time check also reads the chart on screen (tuned for Olymp Trade)
        private readonly bool autoHere;                 // true: this tab starts scanning by itself when Nector opens

        // Which tab scans on open: "olymp" (default) or "mt5". Only one, so the Twelve Data credits are not used twice.
        public static string AutoScanPlatform
        {
            get
            {
                string v = System.Configuration.ConfigurationManager.AppSettings["AutoScanPlatform"];
                return v != null && v.Trim().Equals("mt5", StringComparison.OrdinalIgnoreCase) ? "mt5" : "olymp";
            }
        }

        public OlympTab(Session session) : this(session, "Olymp Trade", "https://olymptrade.com/platform", "", false) { }

        public OlympTab(Session session, string platformName, string platformUrl, string fileTag, bool screenCheck)
        {
            s = session;
            platform = platformName;
            url = platformUrl;
            tag = fileTag;
            chartCheck = screenCheck;
            autoHere = AutoScanOnOpen && AutoScanPlatform == (fileTag.Length == 0 ? "olymp" : "mt5");
            watch = LoadWatch();
            PairSignal += OnPairSignal;
            Disposed += delegate { PairSignal -= OnPairSignal; };
            host.Dock = DockStyle.Fill;
            host.BackColor = Theme.Bg;

            result.ReadOnly = true;
            result.Dock = DockStyle.Bottom;
            result.Height = 170;
            result.BackColor = Theme.Panel;
            result.BorderStyle = BorderStyle.None;
            result.Font = Theme.F(10);
            result.DetectUrls = false;

            Panel top = new Panel();
            top.Dock = DockStyle.Top;
            top.Height = 52;
            top.Padding = new Padding(10, 8, 10, 8);
            status.Dock = DockStyle.Fill;
            status.ForeColor = Theme.Muted;
            status.TextAlign = ContentAlignment.MiddleLeft;
            status.Padding = new Padding(12, 0, 0, 0);
            status.Text = "Loading " + platform + "...";
            analyze.AutoSize = false;
            analyze.Dock = DockStyle.Left;
            analyze.Width = 190;
            analyze.Click += delegate { Analyze(); };
            home.Text = platform + " home";
            home.Dock = DockStyle.Left;
            home.Width = 150;
            home.Click += delegate
            {
                if (core != null) { try { WebView2Setup.Navigate(core, url); } catch (Exception) { } }
            };
            top.Controls.Add(status);
            top.Controls.Add(home);
            Button hist = new Button();                       // sits next to Won / Lost
            hist.Text = "History";
            hist.Dock = DockStyle.Left;
            hist.Width = 75;
            hist.FlatStyle = FlatStyle.Flat;
            hist.ForeColor = Theme.Fg;
            hist.Click += delegate { ShowHistory(); };
            top.Controls.Add(hist);
            foreach (string outcome in new string[] { "Lost", "Won" })   // Dock Left: added first sits further right
            {
                Button mark = new Button();
                mark.Text = outcome;
                mark.Dock = DockStyle.Left;
                mark.Width = 65;
                mark.FlatStyle = FlatStyle.Flat;
                mark.ForeColor = outcome == "Won" ? Theme.Accent : Theme.Danger;
                string chosen = outcome;
                mark.Click += delegate { Mark(chosen); };
                top.Controls.Add(mark);
            }
            pair.DropDownStyle = ComboBoxStyle.DropDownList;
            foreach (Instrument i in Markets.All)
                if (SignalEngine.Supported(i)) pair.Items.Add(i);
            if (chartCheck) { pair.Items.Insert(0, "On screen"); pair.Items.Insert(1, ScanItem); }
            else pair.Items.Insert(0, ScanItem);
            pair.SelectedIndex = 0;
            pair.SelectedIndexChanged += delegate { if (timer.Enabled || planName != null) { CancelPlan(); SetAuto(false); } };
            auto.Text = "Auto: off";
            auto.Dock = DockStyle.Left;
            auto.Width = 85;
            auto.FlatStyle = FlatStyle.Flat;
            auto.ForeColor = Theme.Fg;
            auto.Click += delegate
            {
                if (planName != null) { CancelPlan(); SetAuto(false); }
                else SetAuto(!timer.Enabled);
            };
            countdown.Interval = 1000;
            countdown.Tick += delegate { CountDown(); };
            timer.Interval = 2000;
            timer.Tick += delegate { AutoCheck(); };
            top.Controls.Add(auto);
            onlyBtn.Text = "Signals only: off";
            onlyBtn.Dock = DockStyle.Left;
            onlyBtn.Width = 125;
            onlyBtn.FlatStyle = FlatStyle.Flat;
            onlyBtn.ForeColor = Theme.Fg;
            onlyBtn.Click += delegate
            {
                signalsOnly = !signalsOnly;
                onlyBtn.Text = signalsOnly ? "Signals only: ON" : "Signals only: off";
                if (signalsOnly) result.Clear();
            };
            top.Controls.Add(onlyBtn);
            setupBtn = new Button();
            setupBtn.Text = "Set up pair: ON";
            setupBtn.Dock = DockStyle.Left;
            setupBtn.Width = 125;
            setupBtn.FlatStyle = FlatStyle.Flat;
            setupBtn.ForeColor = Theme.Fg;
            setupBtn.Click += delegate
            {
                setupPair = !setupPair;
                setupBtn.Text = setupPair ? "Set up pair: ON" : "Set up pair: off";
            };
            top.Controls.Add(setupBtn);
            Button pairs = new Button();
            pairs.Text = "Pairs";
            pairs.Dock = DockStyle.Left;
            pairs.Width = 60;
            pairs.FlatStyle = FlatStyle.Flat;
            pairs.ForeColor = Theme.Fg;
            pairs.Click += delegate { ChoosePairs(); };
            top.Controls.Add(pairs);
            // A drop-down list cannot be stretched by docking, so it sits centred in its own slot, level with the buttons.
            Panel pairSlot = new Panel();
            pairSlot.Dock = DockStyle.Left;
            pairSlot.Width = 130;
            pair.Dock = DockStyle.None;
            pair.Width = 114;
            pairSlot.Layout += delegate { pair.Location = new Point(8, Math.Max(0, (pairSlot.Height - pair.Height) / 2)); };
            pairSlot.Controls.Add(pair);
            top.Controls.Add(pairSlot);
            top.Controls.Add(analyze);

            Panel chatBar = new Panel();           // sits under the log: type here to talk to the bot
            chatBar.Dock = DockStyle.Bottom;
            chatBar.Height = 50;
            chatBar.Padding = new Padding(10, 6, 10, 6);
            chatInput.Font = Theme.F(11);
            chatInput.Dock = DockStyle.Fill;
            chatInput.KeyDown += delegate(object o2, KeyEventArgs e2)
            {
                if (e2.KeyCode == Keys.Enter) { e2.SuppressKeyPress = true; AskBot(); }
            };
            chatSend.AutoSize = false;
            chatSend.Dock = DockStyle.Right;
            chatSend.Width = 160;          // wide enough for "Ask Nector" on one line
            chatSend.Click += delegate { AskBot(); };
            chatBar.Controls.Add(chatInput);
            chatBar.Controls.Add(chatSend);

            Controls.Add(host);     // Fill first ...
            Controls.Add(result);   // ... then Bottom ...
            Controls.Add(chatBar);  // ... the chat box sits lowest ...
            Controls.Add(top);      // ... then Top

            Say("Nector bot\r\n", Theme.Muted, true, 9);
            Say("Sign in on the " + platform + " page above (you type your details on " + platform + "'s own page; Nector never sees them), " +
                "open the pair you want, then press  Analyze this chart.\r\n" +
                "Leave the box on  On screen  to read the candles of whatever asset is open (set the chart to 1m). It never places trades for you.\r\n" +
                "You can also chat with me in the box at the bottom: ask why a signal was cancelled, what to do next, or anything about trading.\r\n", Theme.Fg, false, 10);

            try { Db.ImportCsv(s.User.Id, LegacyLogPath); } catch (Exception) { }   // old signals.csv -> database, once

            VisibleChanged += delegate
            {
                if (Visible && !started) { started = true; StartWebView(); }
            };
        }

        // True unless App.config sets AutoScanOnOpen to false.
        public static bool AutoScanOnOpen
        {
            get
            {
                string v = System.Configuration.ConfigurationManager.AppSettings["AutoScanOnOpen"];
                return v == null || !v.Trim().Equals("false", StringComparison.OrdinalIgnoreCase);
            }
        }

        // When Nector opens: Scan pairs + Signals only + Auto ON, so signals keep coming without pressing anything.
        private void AutoStartScan()
        {
            if (!autoHere || timer.Enabled || planName != null) return;
            pair.SelectedItem = ScanItem;
            if (!signalsOnly) { signalsOnly = true; onlyBtn.Text = "Signals only: ON"; result.Clear(); }
            SetAuto(true);
            Say("Auto-scan started when Nector opened. Sign in to " + platform + " and keep a 1m chart in view.\r\n\r\n", Theme.Muted, false, 9.5f);
        }

        // Loads the site even while this page is hidden, so it is ready and stays open.
        public void Preload()
        {
            if (!started) { started = true; StartWebView(); }
        }

        // Puts the keyboard and mouse wheel back in the site after switching to it.
        public void FocusSite()
        {
            if (wv != null) wv.Focus();
        }

        private async void StartWebView()
        {
            try
            {
                status.Text = "Loading " + platform + "...";
                if (!await WebView2Setup.EnsureAsync(this))
                {
                    status.Text = "Needs the one-time WebView2 download. Open the Trade tab, press the setup button, then come back here.";
                    started = false;
                    return;
                }
                Tuple<Control, object> r = await WebView2Setup.CreateViewAsync(host, Theme.Bg, tag.Length == 0 ? "" : "mt5");   // each site keeps its own login
                wv = r.Item1;
                core = r.Item2;
                WebView2Setup.Navigate(core, url);
                status.Text = "Sign in, open your chart, then press Analyze.";
                AutoStartScan();
            }
            catch (Exception ex)
            {
                Exception e = ex;
                while (e.InnerException != null) e = e.InnerException;
                status.Text = "Could not start the browser: " + e.Message;
                started = false;
            }
        }

        private void Say(string text, Color color, bool bold, float size)
        {
            result.SelectionStart = result.TextLength;
            result.SelectionLength = 0;
            result.SelectionColor = color;
            result.SelectionFont = Theme.F(size, bold ? FontStyle.Bold : FontStyle.Regular);
            result.AppendText(text);
            result.SelectionStart = result.TextLength;
            result.ScrollToCaret();
        }

        private async void Analyze()
        {
            if (busy) return;
            string key = ChartVision.LoadKey();
            if (ScanItem.Equals(pair.SelectedItem)) { Say("To scan pairs, press the Auto button.\r\n\r\n", Theme.Muted, false, 10); return; }
            if (pair.SelectedItem is Instrument) { await AnalyzePrices(); return; }   // Twelve Data
            if (wv == null) { Say(platform + " is not loaded yet. Wait for the page to appear.\r\n\r\n", Theme.Danger, false, 10); return; }

            Bitmap shot = null;
            busy = true;
            analyze.Enabled = false;
            status.Text = "Reading the chart...";
            try
            {
                Rectangle rc = wv.RectangleToScreen(wv.ClientRectangle);
                if (rc.Width < 100 || rc.Height < 100) throw new Exception("The chart area is too small to read. Make the window bigger.");
                shot = new Bitmap(rc.Width, rc.Height);
                using (Graphics g = Graphics.FromImage(shot)) g.CopyFromScreen(rc.Location, Point.Empty, rc.Size);

                if (key.Length == 0) { ReadCandles(shot); return; }   // free, no key needed
                ChartReading r = await ChartVision.ReadAsync(shot,
                    "This is the " + platform + " platform. The chart timeframe and the trade expiry are what I will trade on.", key);
                Show(r);
                status.Text = "Done at " + DateTime.Now.ToString("HH:mm:ss") + ". Press Analyze again for a fresh reading.";
            }
            catch (Exception ex)
            {
                Say("Something went wrong: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
                status.Text = "Failed. Try again.";
            }
            finally
            {
                if (shot != null) shot.Dispose();
                busy = false;
                analyze.Enabled = true;
            }
        }

        // ---------- automatic watching ----------

        private void SetAuto(bool on)
        {
            seen = "";
            lastPicture = "";
            lastMove = DateTime.MinValue;
            timer.Enabled = on;
            auto.Text = on ? "Auto: ON" : "Auto: off";
            status.Text = on ? "Watching the chart..." : "Auto stopped.";
            // Scanning checks the whole batch of pairs at once, once per minute just after the candle closes.
            timer.Interval = ScanItem.Equals(pair.SelectedItem) ? 1000 : 2000;
            if (on && ScanItem.Equals(pair.SelectedItem))
            {
                lastScanKey = DateTime.Now.Hour * 60 + DateTime.Now.Minute;
                ScanBatch();
            }
        }

        // Reads the screen every 2 seconds and stops at the first BUY / SELL seen twice in a row.
        private void AutoCheck()
        {
            if (ScanItem.Equals(pair.SelectedItem)) { FastTick(); return; }
            Form window = FindForm();
            if (busy || wv == null || !Visible || window == null || Form.ActiveForm != window)
            {
                seen = "";
                status.Text = "Auto paused: keep this tab open and in front.";
                return;
            }
            try
            {
                Rectangle area = wv.RectangleToScreen(wv.ClientRectangle);
                if (area.Width < 500 || area.Height < 300) { status.Text = "Auto: make the window bigger."; return; }
                List<double> closes;
                using (Bitmap picture = new Bitmap(area.Width, area.Height))
                {
                    using (Graphics g = Graphics.FromImage(picture)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                    closes = ScreenCandles.Closes(picture, Rectangle.FromLTRB(60, 125, picture.Width - 300, picture.Height - 60));
                }
                // A closed market keeps its old candles on screen, so only trust a chart that is moving.
                string now = string.Join(";", closes);
                if (lastPicture.Length > 0 && now != lastPicture) lastMove = DateTime.Now;
                lastPicture = now;
                if ((DateTime.Now - lastMove).TotalSeconds > 20)
                {
                    seen = "";
                    status.Text = "Waiting: chart is not moving (market closed?)";
                    return;
                }
                if (closes.Count > 0) closes.RemoveAt(closes.Count - 1);   // newest candle is still forming
                if (closes.Count < 50) { seen = ""; status.Text = "Auto: only " + closes.Count + " candles, zoom out."; return; }

                SignalResult found = SignalEngine.FromCloses(closes.ToArray());
                bool confirmed = found.Direction != "WAIT" && found.Direction == seen;
                seen = found.Direction;
                if (!confirmed) { status.Text = "Watching... " + DateTime.Now.ToString("HH:mm:ss"); return; }

                Prepare("This chart", found, null);
            }
            catch (Exception ex)
            {
                SetAuto(false);
                Say("Auto stopped: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
            }
        }

        // Runs one fast scan a couple of seconds after every new minute starts, so every candle is freshly closed.
        private void FastTick()
        {
            DateTime now = DateTime.Now;
            if (busy) return;
            int key = now.Hour * 60 + now.Minute;
            if (now.Second < 2 || key == lastScanKey)
            {
                if (key == lastScanKey) status.Text = "Scanning again at " + now.AddMinutes(1).ToString("HH:mm") + ":02";
                return;
            }
            lastScanKey = key;
            ScanBatch();
        }

        // Fetches a whole batch of pairs with ONE request, grades them all, and picks the best signal.
        private async void ScanBatch()
        {
            if (busy) return;
            string dataKey = SignalEngine.LoadKey();
            if (dataKey.Length == 0)
            {
                SetAuto(false);
                Say("Save your Twelve Data key in the Signals tab first.\r\n\r\n", Theme.Danger, false, 10);
                return;
            }
            if (watch.Count == 0)
            {
                SetAuto(false);
                Say("No pairs are ticked. Press Pairs and tick the ones you can trade in " + platform + ".\r\n\r\n", Theme.Danger, false, 10);
                return;
            }
            List<Instrument> batch = new List<Instrument>();
            int want = Math.Min(LoadBatch(), watch.Count);
            for (int k = 0; k < watch.Count && batch.Count < want; k++)
            {
                string id = watch[(next + k) % watch.Count];
                Instrument it = Markets.All.Find(delegate(Instrument i) { return i.Id == id; });
                if (it != null && SignalEngine.Supported(it) && !batch.Contains(it)) batch.Add(it);
            }
            next += Math.Max(1, want);
            if (batch.Count == 0) return;

            busy = true;
            System.Diagnostics.Stopwatch clock = System.Diagnostics.Stopwatch.StartNew();   // scan start -> signal, shown in the alert
            try
            {
                status.Text = "Scanning " + batch.Count + " pairs...";
                List<SignalResult> results = await Task.Run(() => SignalEngine.AnalyzeBatch(batch, dataKey));
                if (!timer.Enabled) return;            // stopped while waiting

                List<SignalResult> found = new List<SignalResult>();
                string firstError = null;
                foreach (SignalResult r in results)
                {
                    if (r.Error != null) { if (firstError == null) firstError = r.Symbol + ": " + r.Error; continue; }
                    DateTime until;
                    if (cooldown.TryGetValue(r.Symbol, out until) && DateTime.Now < until) continue;   // just signalled
                    if (!r.Stale && r.Direction != "WAIT") found.Add(r);
                }
                if (firstError != null && found.Count == 0)
                {
                    Say(firstError + "\r\n", Theme.Muted, false, 9);
                    if (firstError.Contains("API credits")) SetAuto(false);
                }
                // best first: grade A before B, then the cleaner trend
                found.Sort(delegate(SignalResult x, SignalResult y)
                {
                    int g = string.CompareOrdinal(x.Grade, y.Grade);
                    return g != 0 ? g : y.Strength.CompareTo(x.Strength);
                });
                if (found.Count == 0) { status.Text = "No signal in " + results.Count + " pairs. Next scan at " + DateTime.Now.AddMinutes(1).ToString("HH:mm") + ":02"; return; }

                int tried = 0;
                foreach (SignalResult res in found)
                {
                    if (tried++ >= 2) break;           // each 5-minute check costs a credit
                    string higher = SignalEngine.Fast ? res.Direction : await Task.Run(() => { string why; return SignalEngine.HigherTrend(res.Inst, dataKey, out why); });
                    if (!timer.Enabled) return;
                    if (higher != res.Direction)
                    {
                        if (!signalsOnly) Say(res.Symbol + ": skipped " + res.Direction + " because the 5-minute trend does not agree.\r\n", Theme.Muted, false, 9);
                        continue;
                    }
                    if (!SignalEngine.Fast) res.Reasons.Add("+1  5-minute trend agrees (" + higher + ")");
                    res.Reasons.Add("    Grade " + res.Grade + (res.Grade == "A" ? " (all checks agree)" : " (one non-core check missing)"));
                    cooldown[res.Symbol] = DateTime.Now.AddMinutes(SignalEngine.Fast ? 1 : 5);
                    foundIn = clock.Elapsed.TotalSeconds;
                    Prepare(res.Symbol, res, res.Inst);   // GET READY goes out at once; ENTER NOW only after the entry-time re-check
                    return;
                }
                status.Text = "Signals found but the 5-minute trend disagreed. Next scan at " + DateTime.Now.AddMinutes(1).ToString("HH:mm") + ":02";
            }
            catch (Exception ex)
            {
                SetAuto(false);
                Say("Scan stopped: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
            }
            finally { busy = false; }
        }

        // In Signals-only mode the scan carries on by itself after each signal is confirmed or cancelled.
        private void ResumeScan()
        {
            if (signalsOnly && ScanItem.Equals(pair.SelectedItem) && !timer.Enabled && planName == null) SetAuto(true);
        }

        // Checks one watched pair with Twelve Data prices and stops at the first BUY / SELL.
        private async void ScanNext()
        {
            if (busy) return;
            string dataKey = SignalEngine.LoadKey();
            if (dataKey.Length == 0)
            {
                SetAuto(false);
                Say("Save your Twelve Data key in the Signals tab first.\r\n\r\n", Theme.Danger, false, 10);
                return;
            }
            if (watch.Count == 0)
            {
                SetAuto(false);
                Say("No pairs are ticked. Press Pairs and tick the ones you can trade in " + platform + ".\r\n\r\n", Theme.Danger, false, 10);
                return;
            }
            string wanted = watch[next % watch.Count];
            Instrument item = Markets.All.Find(delegate(Instrument i) { return i.Id == wanted; });
            if (item == null) { next++; return; }
            next++;
            busy = true;
            try
            {
                status.Text = "Scanning " + SignalEngine.Symbol(item) + "...";
                SignalResult res = await SignalEngine.AnalyzeAsync(item, dataKey);
                if (!timer.Enabled) return;            // stopped while waiting
                if (res.Error != null)
                {
                    Say(res.Symbol + ": " + res.Error + "\r\n", Theme.Muted, false, 9);
                    if (res.Error.Contains("API credits")) SetAuto(false);
                    return;
                }
                if (res.Stale || res.Direction == "WAIT") return;

                // The 1-minute chart says BUY or SELL. The 5-minute trend must point the same way, or it is skipped.
                string higher = SignalEngine.Fast ? res.Direction : await Task.Run(() => { string why; return SignalEngine.HigherTrend(item, dataKey, out why); });
                if (!timer.Enabled) return;
                if (higher != res.Direction)
                {
                    Say(res.Symbol + ": skipped " + res.Direction + " because the 5-minute trend does not agree.\r\n", Theme.Muted, false, 9);
                    return;
                }
                if (!SignalEngine.Fast) res.Reasons.Add("+1  5-minute trend agrees (" + higher + ")");
                res.Reasons.Add("    Grade " + res.Grade + (res.Grade == "A" ? " (all checks agree)" : " (one non-core check missing)"));

                Prepare(res.Symbol, res, item);
            }
            catch (Exception ex)
            {
                SetAuto(false);
                Say("Scan stopped: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
            }
            finally { busy = false; }
        }

        private double foundIn;                    // seconds the last scan took, shown in the GET READY alert

        // ---------- get ready, then confirm ----------

        // First alert: names the pair and an entry time 1.5 to 2.5 minutes ahead.
        private void Prepare(string name, SignalResult signal, Instrument item)
        {
            SetAuto(false);
            planName = name;
            planDirection = signal.Direction;
            planItem = item;
            // Entry is the start of a fresh candle, 40 to 100 seconds from now: just enough time to open the pair and set the amount.
            DateTime later = DateTime.Now.AddSeconds(SignalEngine.Fast ? 12 : 40);
            entryAt = later.AddSeconds(-later.Second).AddMilliseconds(-later.Millisecond).AddMinutes(1);
            System.Media.SystemSounds.Exclamation.Play();
            if (!signalsOnly) foreach (string line in signal.Reasons) Say("   " + line + "\r\n", Theme.Fg, false, 9.5f);
            if (signalsOnly)
                Say("GET READY (" + platform + "): " + planName + "  " + planDirection + (signal.Grade.Length > 0 ? " [" + signal.Grade + "]" : "") + " at " + entryAt.ToString("HH:mm") + "\r\n",
                    planDirection == "BUY" ? Theme.Accent : Theme.Danger, true, 12);
            else Say("GET READY (" + platform + "): " + planName + "  " + planDirection + (signal.Grade.Length > 0 ? " [grade " + signal.Grade + "]" : "") + " at " + entryAt.ToString("HH:mm") +
                "\r\nOpen the pair and set your amount. Do NOT trade yet.\r\n" +
                (item != null ? (chartCheck ? "Keep this tab in front with the same pair open on a 1m chart: at entry time Twelve Data and your chart must both agree.\r\n" : "At entry time the signal is read again from fresh Twelve Data prices and only then confirmed.\r\n") : "") +
                "\r\n", Theme.Fg, true, 14);
            auto.Text = "Cancel";
            countdown.Start();
            if (item != null && PairSignal != null) PairSignal(item, signal.Direction, ShortName);   // both sites open the pair, nobody trades
            Remember("GET READY " + planName + " " + planDirection + (signal.Grade.Length > 0 ? " grade " + signal.Grade : "") + " for " + entryAt.ToString("HH:mm"));
            Notify("GET READY: " + planName + " " + planDirection + (signal.Grade.Length > 0 ? " [" + signal.Grade + "]" : "") + " at " + entryAt.ToString("HH:mm") +
                   (foundIn > 0 ? " (found in " + foundIn.ToString("0") + "s)" : "") + ". Do not trade yet. A second message will say ENTER NOW or CANCELLED at " + entryAt.ToString("HH:mm") + ".");
        }

        private void CancelPlan()
        {
            countdown.Stop();
            planName = null;
            auto.Text = "Auto: off";
        }

        // At the entry time the signal is read again and is only given if it still holds.
        // A pair from Twelve Data must hold in the Twelve Data prices AND on the chart on screen.
        private async void CountDown()
        {
            if (planName == null) return;
            int left = (int)Math.Ceiling((entryAt - DateTime.Now).TotalSeconds);
            if (left > 0)
            {
                status.Text = "Get ready: " + planName + " " + planDirection + " in " + left + "s";
                return;
            }
            countdown.Stop();
            string name = planName, wanted = planDirection;
            bool fromScreen = planItem == null;
            try
            {
                SignalResult data = null;
                if (!fromScreen) data = await SignalEngine.AnalyzeAsync(planItem, SignalEngine.LoadKey());
                string screenWhy = null;
                SignalResult screen = chartCheck ? ReadScreenNow(out screenWhy) : null;
                if (planName == null) return;          // cancelled while waiting
                CancelPlan();

                bool holds = (!chartCheck || Agrees(screen, wanted)) && (fromScreen || Agrees(data, wanted));
                string detail = (fromScreen ? "" : "   Twelve Data: " + Describe(data, null) + "\r\n") +
                                (chartCheck ? "   Your chart:  " + Describe(screen, screenWhy) + "\r\n" : "");
                Notify(holds ? "ENTER NOW: " + name + " " + wanted + " " + DateTime.Now.ToString("HH:mm:ss")
                             : "CANCELLED: " + name + " " + wanted + ". Do not trade.\n" + detail.Replace("\r\n", "\n").Trim());
                System.Media.SystemSounds.Exclamation.Play();
                if (!signalsOnly || !holds) Say(detail, Theme.Muted, false, 9.5f);
                Remember((holds ? "ENTER NOW " : "CANCELLED ") + name + " " + wanted + "  | " + detail.Replace("\r\n", " ").Trim());
                if (!holds)
                {
                    status.Text = "CANCELLED (" + platform + "): " + name;
                    Say("CANCELLED (" + platform + "): " + name + " no longer shows " + wanted + (fromScreen || !chartCheck ? "" : " on both") + ". Do not trade.\r\n\r\n",
                        Theme.Danger, true, 14);
                    ResumeScan();
                    return;
                }
                LogSignal(name, wanted);
                status.Text = "ENTER NOW (" + platform + "): " + name + " " + wanted;
                Say("ENTER NOW (" + platform + "): " + name + "  " + wanted + "  " + DateTime.Now.ToString("HH:mm:ss") + "\r\n\r\n",
                    wanted == "BUY" ? Theme.Accent : Theme.Danger, true, 18);
                ResumeScan();
            }
            catch (Exception ex)
            {
                CancelPlan();
                Say("Could not confirm, so do not trade: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
                ResumeScan();
            }
        }

        private static bool Agrees(SignalResult r, string wanted)
        {
            return r != null && r.Error == null && !r.Stale && r.Direction == wanted;
        }

        // Says why a reading counted or did not count.
        private static string Describe(SignalResult r, string whyMissing)
        {
            if (r == null) return "could not be read (" + (whyMissing ?? "unknown reason") + ")";
            if (r.Error != null) return r.Error;
            if (r.Stale) return "data is old (market closed or delayed)";
            return r.Direction + " (score " + r.Score + (r.Grade.Length > 0 ? ", grade " + r.Grade : "") + ")";
        }

        // Sends the same alert to the phone, if one is connected.
        private async void Notify(string text)
        {
            string problem = await System.Threading.Tasks.Task.Run(() => Telegram.Send("[" + platform.ToUpperInvariant() + "]\n" + text));
            if (problem != null) Say(problem + "\r\n", Theme.Danger, false, 10);
        }

        // Reads the chart on screen; null (with the reason in why) if it cannot be seen properly.
        private SignalResult ReadScreenNow(out string why)
        {
            why = null;
            Form window = FindForm();
            if (wv == null) { why = platform + " is not loaded"; return null; }
            if (!Visible || window == null || Form.ActiveForm != window) { why = "keep this tab open and in front"; return null; }
            Rectangle area = wv.RectangleToScreen(wv.ClientRectangle);
            if (area.Width < 500 || area.Height < 300) { why = "the window is too small"; return null; }
            using (Bitmap picture = new Bitmap(area.Width, area.Height))
            {
                using (Graphics g = Graphics.FromImage(picture)) g.CopyFromScreen(area.Location, Point.Empty, area.Size);
                List<double> closes = ScreenCandles.Closes(picture, Rectangle.FromLTRB(60, 125, picture.Width - 300, picture.Height - 60));
                if (closes.Count > 0) closes.RemoveAt(closes.Count - 1);
                if (closes.Count < 50) { why = "only " + closes.Count + " candles visible, zoom out with the - button"; return null; }
                return SignalEngine.FromCloses(closes.ToArray());
            }
        }

        // Free reading of the candles visible on screen.
        private void ReadCandles(Bitmap shot)
        {
            // Leave out Olymp Trade's menus, header and the Up / Down panel (sizes at 100% Windows scaling).
            List<double> closes = ScreenCandles.Closes(shot,
                Rectangle.FromLTRB(60, 125, shot.Width - 300, shot.Height - 60));
            if (closes.Count > 0) closes.RemoveAt(closes.Count - 1);   // newest candle is still forming
            if (closes.Count < 50)
            {
                Say("I can only see " + closes.Count + " candles and need 50. Zoom out with the  -  button, " +
                    "close any popups and try again.\r\n\r\n", Theme.Danger, false, 10);
                status.Text = "Not enough candles.";
                return;
            }
            SignalResult r = SignalEngine.FromCloses(closes.ToArray());
            Color col = r.Direction == "BUY" ? Theme.Accent : r.Direction == "SELL" ? Theme.Danger : Theme.Muted;
            Say(closes.Count + " closed candles read. This is for 1 minute only if your chart is set to 1m.\r\n", Theme.Fg, false, 10);
            foreach (string line in r.Reasons) Say("   " + line + "\r\n", Theme.Fg, false, 9.5f);
            Say("Untested indicator reading, not a prediction. Use it on the demo account.\r\n", Theme.Muted, false, 9);
            LogSignal("Screen", r.Direction);

            // Enter at the start of the next minute; skip one if it is less than 10 seconds away.
            DateTime entry = DateTime.Now.AddSeconds(70);
            string headline = r.Direction == "BUY" ? "BUY \u25B2  (Up) at " + entry.ToString("HH:mm")
                            : r.Direction == "SELL" ? "SELL \u25BC  (Down) at " + entry.ToString("HH:mm")
                            : "WAIT  (no trade)";
            Say(headline + "\r\n\r\n", col, true, 18);   // last, so it stays in view
            status.Text = headline;
        }

        // Indicator reading from Twelve Data 1-minute candles. It does not look at the chart on screen.
        private async System.Threading.Tasks.Task AnalyzePrices()
        {
            string key = SignalEngine.LoadKey();
            if (key.Length == 0)
            {
                Say("Save your free key first: open the Signals tab and type  key YOUR_TWELVE_DATA_KEY\r\n\r\n", Theme.Danger, false, 10);
                return;
            }
            Instrument inst = pair.SelectedItem as Instrument;
            if (inst == null)
            {
                Say("Choose the pair shown on your chart in the box next to the button, then press Analyze. " +
                    "Do not use this for OTC charts.\r\n\r\n", Theme.Danger, false, 10);
                return;
            }

            busy = true;
            analyze.Enabled = false;
            status.Text = "Getting prices...";
            try
            {
                SignalResult r = await SignalEngine.AnalyzeAsync(inst, key);
                if (r.Error != null)
                {
                    Say(r.Symbol + ": " + r.Error + "\r\n\r\n", Theme.Danger, false, 10);
                    status.Text = "Failed. Try again.";
                    return;
                }
                string dir = r.Stale ? "WAIT" : r.Direction;
                Color col = dir == "BUY" ? Theme.Accent : dir == "SELL" ? Theme.Danger : Theme.Muted;
                Say(r.Symbol + "  1 minute  " + dir + "\r\n", col, true, 15);
                if (r.Stale) Say("The newest candle is old (market closed or data delayed), so no signal.\r\n", Theme.Danger, false, 10);
                Say("Twelve Data price " + r.Price.ToString("0.#####", System.Globalization.CultureInfo.InvariantCulture) +
                    ". If your chart's price is clearly different, ignore this reading.\r\n", Theme.Fg, false, 10);
                foreach (string line in r.Reasons) Say("   " + line + "\r\n", Theme.Fg, false, 9.5f);
                Say("An indicator reading, not a prediction.\r\n", Theme.Muted, false, 9);
                LogSignal(r.Symbol, dir);
                Say("\r\n", Theme.Fg, false, 9);
                status.Text = "Done at " + DateTime.Now.ToString("HH:mm:ss") + ".";
            }
            catch (Exception ex)
            {
                Say("Something went wrong: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
                status.Text = "Failed. Try again.";
            }
            finally
            {
                busy = false;
                analyze.Enabled = true;
            }
        }

        // ---------- signal log (MySQL, see the History button) ----------

        private static string LegacyLogPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector");
                return Path.Combine(dir, "signals.csv");
            }
        }

        private void ShowHistory()
        {
            if (history != null && !history.IsDisposed) { history.Activate(); return; }
            history = new TradeHistoryForm(s);
            history.Show(FindForm());
        }

        // Every BUY / SELL is saved with the time, pair and direction. WAIT is not a trade.
        private void LogSignal(string source, string direction)
        {
            if (direction != "BUY" && direction != "SELL") return;
            try
            {
                string tagged = ShortName + " " + source;
                Db.AddTrade(s.User.Id, tagged.Length > 40 ? tagged.Substring(0, 40) : tagged, direction);
                Say("Saved. When the trade ends press Won or Lost, before the next Analyze.\r\n", Theme.Muted, false, 9);
            }
            catch (Exception ex) { Say("Could not save the signal: " + Db.Describe(ex) + "\r\n", Theme.Danger, false, 10); }
        }

        // Marks the newest signal that has no result yet, then shows the totals.
        private void Mark(string outcome)
        {
            try
            {
                if (!Db.MarkLatest(s.User.Id, outcome))
                {
                    Say("There is no new signal to mark.\r\n\r\n", Theme.Muted, false, 10);
                    return;
                }
                int won, lost, open;
                Db.TradeCounts(s.User.Id, out won, out lost, out open);
                Say(outcome + ". Total: " + won + " won, " + lost + " lost (" +
                    (won + lost == 0 ? "-" : (100.0 * won / (won + lost)).ToString("F1")) +
                    "% wins), " + open + " never marked.\r\nAt an 85% payout you need more than 54.1% just to break even" +
                    (won + lost < 100 ? ", and under 100 results tells you very little." : ".") + "\r\n\r\n", Theme.Fg, false, 10);
            }
            catch (Exception ex) { Say("Could not update the history: " + Db.Describe(ex) + "\r\n\r\n", Theme.Danger, false, 10); }
        }

        private void Show(ChartReading r)
        {
            Say("Nector bot  " + DateTime.Now.ToString("HH:mm:ss") + "\r\n", Theme.Muted, true, 9);
            if (r.Error != null) { Say(r.Error + "\r\n\r\n", Theme.Danger, false, 10); return; }
            Color col = r.Direction == "BUY" ? Theme.Accent : r.Direction == "SELL" ? Theme.Danger : Theme.Muted;
            string arrow = r.Direction == "BUY" ? "  \u25B2" : r.Direction == "SELL" ? "  \u25BC" : "";
            Say(r.Direction + arrow + "\r\n", col, true, 15);
            Say(r.Text + "\r\n", Theme.Fg, false, 10);
            LogSignal("AI", r.Direction);
            Say("A reading of the chart on screen, not a prediction. It goes stale quickly.\r\n\r\n", Theme.Muted, false, 9);
        }
    }
}