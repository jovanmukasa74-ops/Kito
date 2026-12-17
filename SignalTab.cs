using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Text;
using System.Windows.Forms;

namespace NectorPC
{
    /// <summary>A chat window: type a pair ("EUR/USD") and the bot answers with a 1-minute BUY / SELL / WAIT reading.</summary>
    public class SignalTab : UserControl
    {
        private readonly RichTextBox log = new RichTextBox();
        private readonly TextBox input = new TextBox();
        private readonly Button send = Ui.GreenButton("Send");
        private bool busy;
        private readonly ChatSession chat = new ChatSession();
        private Bitmap pending;                       // screenshot waiting to be sent
        private readonly Panel preview = new Panel();
        private readonly PictureBox thumb = new PictureBox();
        private readonly Button attach = new Button();

        private static readonly string[] Majors = new string[] { "EURUSD", "GBPUSD", "USDJPY", "USDCHF", "AUDUSD", "USDCAD", "NZDUSD" };

        public SignalTab()
        {
            log.ReadOnly = true;
            log.Dock = DockStyle.Fill;
            log.BackColor = Theme.Panel;
            log.BorderStyle = BorderStyle.None;
            log.Font = Theme.F(10.5f);
            log.DetectUrls = false;
            log.Padding = new Padding(8);

            FlowLayoutPanel quick = new FlowLayoutPanel();
            quick.Dock = DockStyle.Bottom;
            quick.Height = 46;
            quick.Padding = new Padding(0, 8, 0, 0);
            AddQuick(quick, "EUR/USD");
            AddQuick(quick, "GBP/USD");
            AddQuick(quick, "USD/JPY");
            AddQuick(quick, "AUD/USD");
            AddQuick(quick, "Gold");
            AddQuick(quick, "Scan majors");
            AddQuick(quick, "Help");

            Panel bar = new Panel();
            bar.Dock = DockStyle.Bottom;
            bar.Height = 46;
            bar.Padding = new Padding(0, 8, 0, 0);
            input.Font = Theme.F(11);
            input.Dock = DockStyle.Fill;
            input.KeyDown += delegate(object o, KeyEventArgs e)
            {
                if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; Submit(); }
            };
            send.Dock = DockStyle.Right;
            send.AutoSize = false;
            send.Width = 100;
            send.Click += delegate { Submit(); };
            attach.Text = "Screenshot";
            attach.Dock = DockStyle.Left;
            attach.Width = 110;
            attach.Click += delegate { PickFile(); };
            input.KeyDown += delegate(object o, KeyEventArgs e)
            {
                // Ctrl+V with a picture on the clipboard (e.g. after Win+Shift+S) attaches it.
                if (e.Control && e.KeyCode == Keys.V && Clipboard.ContainsImage())
                {
                    e.SuppressKeyPress = true;
                    TryPaste();
                }
            };
            bar.Controls.Add(input);
            bar.Controls.Add(send);
            bar.Controls.Add(attach);

            // preview strip for the attached screenshot (hidden until one is attached)
            preview.Dock = DockStyle.Bottom;
            preview.Height = 96;
            preview.Visible = false;
            preview.BackColor = Theme.Panel;
            preview.Padding = new Padding(6);
            Label hint = new Label();
            hint.Text = "Screenshot ready. Add a note if you like (pair, timeframe), then press Send.";
            hint.Dock = DockStyle.Fill;
            hint.ForeColor = Theme.Fg;
            hint.Padding = new Padding(10, 0, 0, 0);
            hint.TextAlign = ContentAlignment.MiddleLeft;
            thumb.Dock = DockStyle.Left;
            thumb.Width = 150;
            thumb.SizeMode = PictureBoxSizeMode.Zoom;
            Button remove = new Button();
            remove.Text = "Remove";
            remove.Dock = DockStyle.Right;
            remove.Width = 90;
            remove.Click += delegate { ClearPending(); };
            preview.Controls.Add(hint);
            preview.Controls.Add(thumb);
            preview.Controls.Add(remove);

            // drag a picture file onto the tab
            AllowDrop = true; log.AllowDrop = true; input.AllowDrop = true;
            DragEventHandler enter = delegate(object o, DragEventArgs e)
            {
                e.Effect = e.Data.GetDataPresent(DataFormats.FileDrop) ? DragDropEffects.Copy : DragDropEffects.None;
            };
            DragEventHandler drop = delegate(object o, DragEventArgs e)
            {
                string[] files = e.Data.GetData(DataFormats.FileDrop) as string[];
                if (files != null && files.Length > 0) LoadFile(files[0]);
            };
            DragEnter += enter; DragDrop += drop;
            log.DragEnter += enter; log.DragDrop += drop;
            input.DragEnter += enter; input.DragDrop += drop;

            Controls.Add(log);      // Fill first ...
            Controls.Add(preview);
            Controls.Add(quick);    // ... then the bottom ones (last added sits lowest)
            Controls.Add(bar);

            Bot("Hi, I'm the Nector bot. You can chat with me like you would with Claude: ask me anything about trading, your signals or the app.\r\n" +
                "For a quick reading just type a pair such as  EUR/USD  (or tap a button below). Type  scan  to check the 7 major pairs, or  help  for more.\r\n" +
                "You can also send me a screenshot of any chart: press the Screenshot button, paste with Ctrl+V, or drag a picture here.\r\n" +
                "I run seven strict checks on the latest 1-minute candles. That is a reading of what the chart is doing right now, not a prediction. " +
                "Test it on the practice terminal first.");
            if (SignalEngine.LoadKey().Length == 0)
                Bot("First I need a free price-data key from twelvedata.com (the same service the practice terminal uses). " +
                    "Sign up there, copy your API key, then type:  key YOUR_KEY_HERE");
        }

        private void AddQuick(FlowLayoutPanel p, string text)
        {
            Button b = new Button();
            b.Text = text;
            b.AutoSize = true;
            b.Padding = new Padding(8, 2, 8, 2);
            b.Click += delegate { input.Text = text; Submit(); };
            p.Controls.Add(b);
        }

        // ---------- chat helpers ----------

        private void Say(string text, Color color, bool bold, float size)
        {
            log.SelectionStart = log.TextLength;
            log.SelectionLength = 0;
            log.SelectionColor = color;
            log.SelectionFont = Theme.F(size, bold ? FontStyle.Bold : FontStyle.Regular);
            log.AppendText(text);
            log.SelectionStart = log.TextLength;
            log.ScrollToCaret();
        }

        private void You(string text)
        {
            Say("You\r\n", Theme.Accent, true, 9);
            Say(text + "\r\n\r\n", Theme.Fg, false, 10.5f);
        }

        private void Bot(string text)
        {
            Say("Nector bot\r\n", Theme.Muted, true, 9);
            Say(text + "\r\n\r\n", Theme.Fg, false, 10.5f);
        }

        // ---------- handling a message ----------

        private async void Submit()
        {
            string text = input.Text.Trim();
            if (text.Length == 0 && pending == null) return;
            input.Text = "";
            string lower = text.ToLowerInvariant();

            if (lower.StartsWith("claudekey ") || lower.StartsWith("claudekey:"))
            {
                You("claudekey ********");
                string ck = text.Substring(10).Trim();
                if (ck.Length < 20) { Bot("That key looks too short. Copy the whole key from console.anthropic.com."); return; }
                try { ChartVision.SaveKey(ck); Bot(pending != null ? "Saved on this PC. Press Send again to read your screenshot." : "Saved on this PC. Now attach a chart screenshot and press Send."); }
                catch (Exception ex) { Bot("I could not save the key: " + ex.Message); }
                return;
            }

            if (lower.StartsWith("key ") || lower.StartsWith("key:"))
            {
                You("key ********");
                string k = text.Substring(4).Trim();
                if (!SignalEngine.SplitKeys(k).Exists(x => x.Length >= 8)) { Bot("That key looks too short. Copy the whole API key from your twelvedata.com dashboard."); return; }
                try
                {
                    int added = SignalEngine.AddKeys(k);
                    Bot((added == 0 ? "Already saved. " : "Added " + added + " key(s). ") + SignalEngine.DescribeKeys());
                }
                catch (Exception ex) { Bot("I could not save the key: " + ex.Message); }
                return;
            }

            if (lower == "keys")
            {
                You(text);
                Bot(SignalEngine.DescribeKeys());
                return;
            }

            if (lower.StartsWith("removekey "))
            {
                You(text);
                int number;
                try
                {
                    if (int.TryParse(text.Substring(10).Trim(), out number) && SignalEngine.RemoveKey(number)) Bot(SignalEngine.DescribeKeys());
                    else Bot("Type  keys  to see the numbers, then for example  removekey 2");
                }
                catch (Exception ex) { Bot("I could not remove the key: " + ex.Message); }
                return;
            }

            if (lower.StartsWith("telegram "))
            {
                You("telegram ********");
                string[] tp = text.Substring(9).Trim().Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                string token = tp.Length > 0 ? tp[0] : "";
                string chatId = tp.Length > 1 ? tp[1] : null;
                string problem = await System.Threading.Tasks.Task.Run(() => Telegram.Connect(token, chatId));
                Bot(problem ?? "Phone connected. Check Telegram for the test message.");
                return;
            }

            if (pending != null) { await SendScreenshot(text); return; }

            You(text);

            int words = text.Split(new char[] { ' ', '\t' }, StringSplitOptions.RemoveEmptyEntries).Length;
            bool greeting = lower == "hi" || lower == "hello" || lower == "hey";
            if (busy && (words > 3 || greeting)) { Bot("One moment, I'm still working on your last request."); return; }
            if (words > 3 || (greeting && ChartVision.LoadKey().Length > 0)) { await Talk(text); return; }

            if (lower == "help" || lower == "?" || lower == "hi" || lower == "hello")
            {
                Bot("What I can do:\r\n" +
                    "  EUR/USD            1-minute reading for one pair (also: GBPUSD, USDJPY, gold, btc ...)\r\n" +
                    "  EURUSD GBPUSD      several pairs at once\r\n" +
                    "  scan               check the 7 major pairs and list the clearest ones\r\n" +
                    "  key XXXXXXXX       add a Twelve Data key (or several, separated by spaces)\r\n" +
                    "  keys               list saved keys and which are resting\r\n" +
                    "  removekey 2        remove key number 2\r\n" +
                    "  telegram TOKEN CHATID  send GET READY and ENTER NOW alerts to your phone\r\n" +
                    "  Screenshot         attach a chart picture (button, Ctrl+V or drag and drop) and press Send\r\n" +
                    "  claudekey XXXXXXXX save your Anthropic key, needed for chatting and screenshots\r\n" +
                    "  Anything else    just chat with me: ask why, what if, how, or for ideas (needs the Anthropic key)\r\n\r\n" +
                    "How to read it: BUY or SELL appears only when at least 6 of 7 strict checks agree (grade B) or all 7 (grade A). Otherwise I say WAIT. " +
                    "A reading is for the candle that is forming now and goes stale within a minute, so ask again before acting. " +
                    "No indicator set wins every time. Never risk money you cannot afford to lose.");
                return;
            }

            if (busy) { Bot("One moment, I'm still working on your last request."); return; }

            string key = SignalEngine.LoadKey();
            if (key.Length == 0)
            {
                Bot("I need your Twelve Data key first. Type:  key YOUR_KEY_HERE");
                return;
            }

            List<Instrument> pairs = new List<Instrument>();
            bool scan = lower.Contains("scan") || lower.Contains("majors") || lower == "all" || lower == "best";
            if (scan)
            {
                foreach (string id in Majors)
                    foreach (Instrument i in Markets.All) if (i.Id == id) pairs.Add(i);
            }
            else pairs = SignalEngine.FindPairs(text);

            if (pairs.Count == 0)
            {
                await Talk(text);
                return;
            }
            if (pairs.Count > 7) pairs = pairs.GetRange(0, 7);

            busy = true;
            send.Enabled = false;
            try
            {
                List<SignalResult> done = new List<SignalResult>();
                foreach (Instrument inst in pairs)
                {
                    Bot("Reading " + SignalEngine.Symbol(inst) + " ...");
                    SignalResult r = await SignalEngine.AnalyzeAsync(inst, key);
                    done.Add(r);
                    ShowResult(r, !scan);
                }
                if (scan) ShowScanSummary(done);
            }
            catch (Exception ex)
            {
                Bot("Something went wrong: " + ex.Message);
            }
            finally
            {
                busy = false;
                send.Enabled = true;
                input.Focus();
            }
        }

        // ---------- free chat ----------

        // Answers any message in conversation. Pairs named in the message are read live first, so the answer uses real data.
        private async System.Threading.Tasks.Task Talk(string text)
        {
            busy = true;
            send.Enabled = false;
            int mark = log.TextLength;
            Say("Nector bot\r\n", Theme.Muted, true, 9);
            Say("thinking...\r\n", Theme.Muted, false, 10);
            try
            {
                StringBuilder live = new StringBuilder();
                string dkey = SignalEngine.LoadKey();
                List<Instrument> named = SignalEngine.FindPairs(text);
                if (named.Count > 0 && dkey.Length > 0)
                {
                    if (named.Count > 3) named = named.GetRange(0, 3);
                    foreach (Instrument inst in named)
                    {
                        SignalResult r = await SignalEngine.AnalyzeAsync(inst, dkey);
                        live.Append(ChatSession.Describe(r));
                    }
                }
                ChatReply reply = await chat.AskAsync(text, live.ToString());
                log.Select(mark, log.TextLength - mark);
                log.SelectedText = "";
                if (reply.Error != null) Say("Nector bot\r\n", Theme.Muted, true, 9);
                if (reply.Error != null) Say(reply.Error + "\r\n\r\n", Theme.Danger, false, 10.5f);
                else Bot(reply.Text);
            }
            catch (Exception ex)
            {
                Say("Something went wrong: " + ex.Message + "\r\n\r\n", Theme.Danger, false, 10);
            }
            finally
            {
                busy = false;
                send.Enabled = true;
                input.Focus();
            }
        }

        // ---------- screenshots ----------

        private void Attach(Bitmap bmp)
        {
            if (pending != null) pending.Dispose();
            pending = bmp;
            thumb.Image = pending;
            preview.Visible = true;
            input.Focus();
        }

        private void ClearPending()
        {
            thumb.Image = null;
            if (pending != null) { pending.Dispose(); pending = null; }
            preview.Visible = false;
        }

        private void PickFile()
        {
            using (OpenFileDialog d = new OpenFileDialog())
            {
                d.Filter = "Pictures|*.png;*.jpg;*.jpeg;*.bmp;*.gif|All files|*.*";
                if (d.ShowDialog(this) == DialogResult.OK) LoadFile(d.FileName);
            }
        }

        private void LoadFile(string path)
        {
            try
            {
                using (Image im = Image.FromFile(path)) Attach(new Bitmap(im));
            }
            catch (Exception) { Bot("I could not open that file as a picture. Use a PNG or JPG screenshot."); }
        }

        private void TryPaste()
        {
            try
            {
                Image im = Clipboard.GetImage();
                if (im != null) { Attach(new Bitmap(im)); im.Dispose(); }
            }
            catch (Exception) { Bot("I could not read a picture from the clipboard."); }
        }

        private async System.Threading.Tasks.Task SendScreenshot(string note)
        {
            string ckey = ChartVision.LoadKey();
            if (ckey.Length == 0)
            {
                You("[screenshot attached] " + note);
                Bot("To read screenshots I need an Anthropic API key (free to create at console.anthropic.com, API keys). " +
                    "Type:  claudekey YOUR_KEY_HERE  then press Send again. Your screenshot stays attached.");
                return;
            }
            if (busy) { Bot("One moment, I'm still working on your last request."); return; }

            You("[screenshot attached] " + note);
            Bitmap shot = pending;
            pending = null;
            thumb.Image = null;
            preview.Visible = false;

            busy = true;
            send.Enabled = false;
            attach.Enabled = false;
            Bot("Reading your screenshot ...");
            try
            {
                ChartReading r = await ChartVision.ReadAsync(shot, note, ckey);
                ShowChartReading(r);
            }
            catch (Exception ex)
            {
                Bot("Something went wrong: " + ex.Message);
            }
            finally
            {
                shot.Dispose();
                busy = false;
                send.Enabled = true;
                attach.Enabled = true;
                input.Focus();
            }
        }

        private void ShowChartReading(ChartReading r)
        {
            Say("Nector bot\r\n", Theme.Muted, true, 9);
            if (r.Error != null)
            {
                Say(r.Error + "\r\n\r\n", Theme.Danger, false, 10.5f);
                return;
            }
            Color col = r.Direction == "BUY" ? Theme.Accent : r.Direction == "SELL" ? Theme.Danger : Theme.Muted;
            string arrow = r.Direction == "BUY" ? "  \u25B2" : r.Direction == "SELL" ? "  \u25BC" : "";
            Say("Screenshot  " + r.Direction + arrow + "\r\n", col, true, 15);
            Say(r.Text + "\r\n", Theme.Fg, false, 10);
            Say("A reading of the picture you sent, not a prediction. Test ideas on the practice terminal first.\r\n\r\n", Theme.Muted, false, 9);
        }

        private void ShowResult(SignalResult r, bool detailed)
        {
            if (r.Error != null)
            {
                Say("Nector bot\r\n", Theme.Muted, true, 9);
                Say(r.Symbol + ": " + r.Error + "\r\n\r\n", Theme.Danger, false, 10.5f);
                return;
            }

            Color col = r.Direction == "BUY" ? Theme.Accent : r.Direction == "SELL" ? Theme.Danger : Theme.Muted;
            string arrow = r.Direction == "BUY" ? "  \u25B2" : r.Direction == "SELL" ? "  \u25BC" : "";
            string head = r.Symbol + "  1 minute  " + r.Direction + arrow;

            Say("Nector bot\r\n", Theme.Muted, true, 9);
            Say(head + "\r\n", col, true, 15);
            string price = r.Price < 10 ? r.Price.ToString("F5", CultureInfo.InvariantCulture)
                         : r.Price < 1000 ? r.Price.ToString("F3", CultureInfo.InvariantCulture)
                         : r.Price.ToString("F1", CultureInfo.InvariantCulture);
            Say("Price " + price + "   |   indicators agreeing: " + Math.Abs(r.Score) + " of 7 " +
                (r.Score > 0 ? "(bullish)" : r.Score < 0 ? "(bearish)" : "") +
                "   |   candle " + r.LastBarUtc.ToString("HH:mm", CultureInfo.InvariantCulture) + " UTC\r\n", Theme.Muted, false, 9.5f);

            if (r.Stale)
                Say("The newest candle is old. The market may be closed or the data delayed, so treat this as outdated.\r\n", Theme.Danger, false, 9.5f);
            if (r.Direction == "WAIT")
                Say("No clear agreement between the indicators. Waiting is a valid choice.\r\n", Theme.Fg, false, 10);

            if (detailed)
            {
                Say("\r\n", Theme.Fg, false, 6);
                foreach (string line in r.Reasons) Say("   " + line + "\r\n", Theme.Fg, false, 9.5f);
            }
            Say("\r\n", Theme.Fg, false, 8);
        }

        private void ShowScanSummary(List<SignalResult> all)
        {
            List<string> strong = new List<string>();
            foreach (SignalResult r in all)
                if (r.Error == null && r.Direction != "WAIT")
                    strong.Add(r.Symbol + " " + r.Direction + " (" + Math.Abs(r.Score) + "/7)");
            Bot(strong.Count == 0
                ? "Scan finished: none of the majors passes the strict checks right now. Nothing clear, so WAIT and scan again in a few minutes."
                : "Scan finished. Clearest right now: " + string.Join(", ", strong.ToArray()) + ".\r\nType a pair to see the reasons.");
        }
    }
}