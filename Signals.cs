using System;
using System.Collections;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace NectorPC
{
    /// <summary>Sends alerts to the user's own Telegram bot. The token stays on this PC.</summary>
    public static class Telegram
    {
        private static string FilePath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "telegram.txt");
            }
        }

        // Finds the chat that last wrote to the bot, saves it and sends a test. Returns an error text, or null when OK.
        public static string Connect(string token) { return Connect(token, null); }

        // With a chat id (send /id to your bot to get it) nothing needs to be looked up. Without one, getUpdates is used,
        // which Telegram refuses while the bot has a webhook (the Nector worker uses one).
        public static string Connect(string token, string chatId)
        {
            try
            {
                SignalEngine.LoadKey();   // makes sure TLS 1.2 is switched on
                string chat = null;
                if (!string.IsNullOrEmpty(chatId)) chat = chatId.Trim();
                else
                {
                string body;
                try { using (WebClient web = new WebClient()) body = web.DownloadString("https://api.telegram.org/bot" + token + "/getUpdates"); }
                catch (WebException wex)
                {
                    if (wex.Message.Contains("409")) return "Your bot uses a webhook, so I cannot look up your chat. Send  /id  to your bot in Telegram, then type:  telegram YOUR_TOKEN YOUR_CHAT_ID";
                    throw;
                }
                Dictionary<string, object> answer = new JavaScriptSerializer().Deserialize<Dictionary<string, object>>(body);
                foreach (object update in (ArrayList)answer["result"])
                {
                    object message, room;
                    if (!((Dictionary<string, object>)update).TryGetValue("message", out message)) continue;
                    if (!((Dictionary<string, object>)message).TryGetValue("chat", out room)) continue;
                    Dictionary<string, object> c = (Dictionary<string, object>)room;
                    if (Convert.ToString(c["type"]) == "private") chat = Convert.ToString(c["id"], CultureInfo.InvariantCulture);
                }
                }
                if (chat == null) return "Open your bot in Telegram, press Start, send it the word hi, then try again.";
                File.WriteAllText(FilePath, token + "\n" + chat);
                return Send("Nector is connected. Signal alerts will arrive here.");
            }
            catch (Exception ex) { return "Telegram did not accept that (" + ex.Message + "). Check the token and your internet."; }
        }

        // Returns null when sent or when no phone is connected; otherwise an error text.
        public static string Send(string text)
        {
            try
            {
                if (!File.Exists(FilePath)) return null;
                string[] saved = File.ReadAllLines(FilePath);
                SignalEngine.LoadKey();
                System.Collections.Specialized.NameValueCollection form = new System.Collections.Specialized.NameValueCollection();
                form["chat_id"] = saved[1];
                form["text"] = text;
                using (WebClient web = new WebClient()) web.UploadValues("https://api.telegram.org/bot" + saved[0] + "/sendMessage", form);
                return null;
            }
            catch (Exception ex) { return "The phone alert was not sent: " + ex.Message; }
        }
    }

    public class SignalResult
    {
        public string Symbol;          // e.g. EUR/USD
        public string Direction;       // BUY, SELL or WAIT
        public Instrument Inst;        // the pair this reading belongs to
        public double Strength;        // trend efficiency 0..1, used to rank signals
        public string Grade = "";     // A = all checks agree, B = one non-core check missing
        public int Score;              // -7 .. +7 (gates passed for BUY minus gates passed for SELL)
        public double Price;
        public DateTime LastBarUtc;
        public bool Stale;             // last candle is old: market closed or data delayed
        public List<string> Reasons = new List<string>();
        public string Error;           // non-null if the analysis failed
    }

    /// <summary>
    /// Reads recent 1-minute candles and gives BUY or SELL only when seven strict checks all agree; otherwise WAIT.
    /// This is a rule-based indicator vote. It does not predict the next candle.
    /// </summary>
    public static class SignalEngine
    {
        /// <summary>Number of strict checks. A BUY or SELL is only given when ALL of them agree.</summary>
        public const int Gates = 7;

        /// <summary>Fast mode (optional): 3 of 4 quick votes. The default is strict (best signals only): 7 checks + the last 5-15 minutes + the 5-minute trend. Set SignalMode=fast in App.config for more signals.</summary>
        public static bool Fast
        {
            get
            {
                string v = System.Configuration.ConfigurationManager.AppSettings["SignalMode"];
                return v != null && v.Trim().Equals("fast", StringComparison.OrdinalIgnoreCase);
            }
        }

        static SignalEngine()
        {
            // .NET 4.5 does not enable TLS 1.2 by default; Twelve Data requires it.
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
        }

        // ---------- API keys (one per line in twelvedata.key) ----------

        private static string KeyPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "twelvedata.key");
            }
        }

        public static string LoadKey()
        {
            try { return File.Exists(KeyPath) ? File.ReadAllText(KeyPath).Trim() : ""; }
            catch { return ""; }
        }

        public static List<string> SplitKeys(string text)
        {
            List<string> keys = new List<string>();
            foreach (string k in (text ?? "").Split(new char[] { ' ', ',', ';', '\t', '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                if (!keys.Contains(k)) keys.Add(k);
            return keys;
        }

        /// <summary>Adds keys to the saved ones (duplicates are ignored). Returns how many were new.</summary>
        public static int AddKeys(string text)
        {
            List<string> keys = SplitKeys(LoadKey());
            int added = 0;
            foreach (string k in SplitKeys(text))
                if (k.Length >= 8 && !keys.Contains(k)) { keys.Add(k); added++; }
            if (added > 0) File.WriteAllText(KeyPath, string.Join("\r\n", keys.ToArray()));
            lock (resting) foreach (string k in SplitKeys(text)) resting.Remove(k);   // re-entering a key retries it
            return added;
        }

        public static bool RemoveKey(int number)
        {
            List<string> keys = SplitKeys(LoadKey());
            if (number < 1 || number > keys.Count) return false;
            keys.RemoveAt(number - 1);
            File.WriteAllText(KeyPath, string.Join("\r\n", keys.ToArray()));
            return true;
        }

        /// <summary>A numbered list showing only the last 4 characters of each key, and whether it is resting.</summary>
        public static string DescribeKeys()
        {
            List<string> keys = SplitKeys(LoadKey());
            if (keys.Count == 0) return "No Twelve Data keys saved. Type:  key YOUR_KEY_HERE";
            StringBuilder sb = new StringBuilder(keys.Count + " key(s) saved:");
            lock (resting)
                for (int i = 0; i < keys.Count; i++)
                {
                    DateTime until;
                    string state = "ready";
                    if (resting.TryGetValue(keys[i], out until) && until > DateTime.UtcNow)
                        state = "resting until " + until.ToLocalTime().ToString("HH:mm");
                    sb.Append("\r\n  " + (i + 1) + ".  ..." + keys[i].Substring(Math.Max(0, keys[i].Length - 4)) + "   " + state);
                }
            return sb.ToString();
        }

        // ---------- key rotation ----------

        private static readonly Dictionary<string, DateTime> resting = new Dictionary<string, DateTime>();   // key -> usable again (UTC)
        private static int nextKey;

        // Sends the request with the saved keys in turn. A key that is out of credits or refused is rested
        // and the next one is tried, so the caller only sees an error when no key can answer.
        private static string DownloadWithKeys(string urlWithoutKey, string keyText, out string body)
        {
            body = null;
            List<string> keys = SplitKeys(keyText);
            List<string> ready = new List<string>();
            int start;
            lock (resting)
            {
                foreach (string k in keys)
                {
                    DateTime until;
                    if (!resting.TryGetValue(k, out until) || until <= DateTime.UtcNow) ready.Add(k);
                }
                start = nextKey++ & 0x7fffffff;        // take turns among the keys that are ready
            }
            for (int n = 0; n < ready.Count; n++)
            {
                string key = ready[(int)(((long)start + n) % ready.Count)];
                string err = Download(urlWithoutKey + "&apikey=" + Uri.EscapeDataString(key), out body);
                if (err != null) return err;          // no internet: changing key will not help
                DateTime rest;
                if (!MustRest(body, DateTime.UtcNow, out rest)) return null;
                lock (resting) resting[key] = rest;
            }

            // Every key is resting. "API credits" in the text makes Auto switch off, so only say it when
            // waiting a minute will not help.
            DateTime soonest = DateTime.MaxValue;
            lock (resting)
                foreach (string k in keys)
                {
                    DateTime until;
                    if (resting.TryGetValue(k, out until) && until < soonest) soonest = until;
                }
            if (soonest != DateTime.MaxValue && soonest <= DateTime.UtcNow.AddMinutes(2))
                return "All Twelve Data keys are busy for this minute. Trying again shortly.";
            return "No Twelve Data key has API credits left (or the keys were refused). Type  keys  in the Signals tab to check.";
        }

        // True when this answer means "use another key", with the time the key can be tried again.
        private static bool MustRest(string body, DateTime now, out DateTime until)
        {
            until = now;
            Dictionary<string, object> j;
            try
            {
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                j = ser.Deserialize<Dictionary<string, object>>(body);
            }
            catch { return false; }
            object code, msg;
            if (j == null || !j.TryGetValue("code", out code)) return false;
            string c = Convert.ToString(code);
            j.TryGetValue("message", out msg);
            string m = Convert.ToString(msg).ToLowerInvariant();
            if (c == "401") { until = now.AddHours(1); return true; }
            if (c != "429") return false;
            if (m.Contains("for the day") || m.Contains("daily")) until = now.Date.AddDays(1);        // resets 00:00 UTC
            else until = now.Date.AddMinutes(Math.Floor(now.TimeOfDay.TotalMinutes) + 1);             // next minute
            return true;
        }

        // ---------- instruments the chat can analyse ----------

        public static bool Supported(Instrument i)
        {
            if (i.Group == "Oil, indices, crypto") return i.Id == "BTCUSD" || i.Id == "ETHUSD";
            return true;
        }

        public static string Symbol(Instrument i) { return i.Id.Substring(0, 3) + "/" + i.Id.Substring(3, 3); }

        /// <summary>Finds every supported pair mentioned in a chat message ("eur/usd", "Gold", "gbpusd and usdjpy").</summary>
        public static List<Instrument> FindPairs(string text)
        {
            StringBuilder sb = new StringBuilder();
            foreach (char ch in text.ToUpperInvariant()) if (char.IsLetterOrDigit(ch)) sb.Append(ch);
            string t = sb.ToString();
            t = t.Replace("EURO", "EUR").Replace("POUND", "GBP").Replace("YEN", "JPY").Replace("FRANC", "CHF")
                 .Replace("BITCOIN", "BTCUSD").Replace("ETHEREUM", "ETHUSD").Replace("SILVER", "XAGUSD").Replace("GOLD", "XAUUSD");
            if (t.Contains("BTC") && !t.Contains("BTCUSD")) t = t.Replace("BTC", "BTCUSD");
            if (t.Contains("ETH") && !t.Contains("ETHUSD")) t = t.Replace("ETH", "ETHUSD");

            SortedDictionary<int, Instrument> found = new SortedDictionary<int, Instrument>();
            foreach (Instrument i in Markets.All)
            {
                if (!Supported(i)) continue;
                int at = t.IndexOf(i.Id, StringComparison.Ordinal);
                if (at >= 0) found[at] = i;
            }
            return new List<Instrument>(found.Values);
        }

        // ---------- analysis ----------

        public static Task<SignalResult> AnalyzeAsync(Instrument inst, string apiKey)
        {
            return Task.Run(() => Analyze(inst, apiKey));
        }

        public static SignalResult Analyze(Instrument inst, string apiKey)
        {
            SignalResult r = new SignalResult();
            r.Symbol = Symbol(inst);
            r.Inst = inst;
            try
            {
                List<double> closes = new List<double>();
                DateTime last = DateTime.MinValue;
                string err = Fetch(r.Symbol, apiKey, "1min", closes, out last);
                if (err != null) { r.Error = err; return r; }
                Finish(r, closes, last, inst);
            }
            catch (Exception ex) { r.Error = "Could not get market data: " + Root(ex); }
            return r;
        }

        private static string Root(Exception ex)
        {
            Exception e = ex;
            while (e.InnerException != null) e = e.InnerException;
            return e.Message;
        }

        // Turns downloaded closes into a reading (shared by single and batch requests).
        private static void Finish(SignalResult r, List<double> closes, DateTime last, Instrument inst)
        {
            if (closes.Count < 60) { r.Error = "Only " + closes.Count + " candles came back; I need at least 60."; return; }
            r.LastBarUtc = last;
            r.Stale = (DateTime.UtcNow - last).TotalMinutes > 5;
            r.Price = closes[closes.Count - 1];
            // The newest candle may still be forming. The screen reader ignores it, so do the same here.
            if ((DateTime.UtcNow - last).TotalSeconds < 60) closes.RemoveAt(closes.Count - 1);
            Evaluate(closes.ToArray(), r, inst);
        }

        /// <summary>
        /// Analyses many pairs with ONE web request (much faster than one request per pair).
        /// Twelve Data still charges one credit per pair, so the free plan allows about 8 pairs a minute.
        /// </summary>
        public static List<SignalResult> AnalyzeBatch(List<Instrument> insts, string apiKey)
        {
            List<SignalResult> all = new List<SignalResult>();
            try
            {
                StringBuilder syms = new StringBuilder();
                foreach (Instrument i in insts) { if (syms.Length > 0) syms.Append(","); syms.Append(Symbol(i)); }
                string url = "https://api.twelvedata.com/time_series?symbol=" + Uri.EscapeDataString(syms.ToString()) +
                             "&interval=1min&outputsize=120&timezone=UTC";
                string body, err = DownloadWithKeys(url, apiKey, out body);
                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                Dictionary<string, object> j = err == null ? ser.Deserialize<Dictionary<string, object>>(body) : null;
                if (err == null && j == null) err = "The price service sent an empty answer.";
                object st, msg;
                if (err == null && j.TryGetValue("status", out st) && Convert.ToString(st) == "error")
                {
                    j.TryGetValue("message", out msg);
                    err = "Price service: " + Convert.ToString(msg);
                }
                foreach (Instrument inst in insts)
                {
                    SignalResult r = new SignalResult();
                    r.Symbol = Symbol(inst);
                    r.Inst = inst;
                    all.Add(r);
                    if (err != null) { r.Error = err; continue; }
                    try
                    {
                        Dictionary<string, object> one = j;
                        if (insts.Count > 1)
                        {
                            object o;
                            if (!j.TryGetValue(r.Symbol, out o) || !(o is Dictionary<string, object>)) { r.Error = "The price service sent no data for " + r.Symbol + "."; continue; }
                            one = (Dictionary<string, object>)o;
                        }
                        List<double> closes = new List<double>();
                        DateTime last;
                        string perr = ParseSeries(one, r.Symbol, closes, out last);
                        if (perr != null) { r.Error = perr; continue; }
                        Finish(r, closes, last, inst);
                    }
                    catch (Exception ex) { r.Error = "Could not read " + r.Symbol + ": " + Root(ex); }
                }
            }
            catch (Exception ex)
            {
                all.Clear();
                foreach (Instrument inst in insts)
                {
                    SignalResult r = new SignalResult();
                    r.Symbol = Symbol(inst);
                    r.Inst = inst;
                    r.Error = "Could not get market data: " + Root(ex);
                    all.Add(r);
                }
            }
            return all;
        }

        // Direction of the 5-minute trend: BUY, SELL or WAIT (no clear trend). Costs one extra price request,
        // so the scan only asks for it when the 1-minute chart already shows a signal.
        public static string HigherTrend(Instrument inst, string apiKey, out string why)
        {
            why = null;
            try
            {
                List<double> closes = new List<double>();
                DateTime last;
                string err = Fetch(Symbol(inst), apiKey, "5min", closes, out last);
                if (err != null) { why = err; return "WAIT"; }
                if (closes.Count < 60) { why = "Not enough 5-minute candles."; return "WAIT"; }
                if ((DateTime.UtcNow - last).TotalMinutes > 10) { why = "5-minute data is old."; return "WAIT"; }
                if ((DateTime.UtcNow - last).TotalSeconds < 300) closes.RemoveAt(closes.Count - 1);   // still forming
                double[] c = closes.ToArray();
                int n = c.Length;
                double[] e9 = Ema(c, 9), e21 = Ema(c, 21), e50 = Ema(c, 50);
                if (e9[n - 1] > e21[n - 1] && e21[n - 1] > e50[n - 1] && c[n - 1] > e21[n - 1]) return "BUY";
                if (e9[n - 1] < e21[n - 1] && e21[n - 1] < e50[n - 1] && c[n - 1] < e21[n - 1]) return "SELL";
                why = "5-minute chart has no clear trend.";
                return "WAIT";
            }
            catch (Exception ex) { why = ex.Message; return "WAIT"; }
        }

        // Same strict checks for candle closes read from the screen (any price scale works).
        public static SignalResult FromCloses(double[] closes)
        {
            SignalResult r = new SignalResult();
            Evaluate(closes, r, null);
            return r;
        }

        // Downloads up to 120 candles. Returns an error text, or null when OK. Closes are oldest -> newest.
        private static string Fetch(string symbol, string apiKey, string interval, List<double> closes, out DateTime lastBar)
        {
            lastBar = DateTime.MinValue;
            string url = "https://api.twelvedata.com/time_series?symbol=" + Uri.EscapeDataString(symbol) +
                         "&interval=" + interval + "&outputsize=120&timezone=UTC";
            string body, err = DownloadWithKeys(url, apiKey, out body);
            if (err != null) return err;
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            Dictionary<string, object> j = ser.Deserialize<Dictionary<string, object>>(body);
            if (j == null) return "The price service sent an empty answer.";
            return ParseSeries(j, symbol, closes, out lastBar);
        }

        private static string Download(string url, out string body)
        {
            body = null;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Timeout = 15000;
            req.UserAgent = "Nector";
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                using (StreamReader sr = new StreamReader(resp.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd();
            }
            catch (WebException wex)
            {
                if (wex.Response == null) return "No internet connection to the price service (" + wex.Message + ").";
                using (StreamReader sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8)) body = sr.ReadToEnd();
            }
            return null;
        }

        private static string ParseSeries(Dictionary<string, object> j, string symbol, List<double> closes, out DateTime lastBar)
        {
            lastBar = DateTime.MinValue;
            object status;
            if (j.TryGetValue("status", out status) && Convert.ToString(status) == "error")
            {
                object msg;
                j.TryGetValue("message", out msg);
                return "Price service: " + Convert.ToString(msg);
            }
            object vals;
            if (!j.TryGetValue("values", out vals) || !(vals is ArrayList)) return "The price service sent no candles for " + symbol + ".";

            ArrayList list = (ArrayList)vals;       // newest first
            for (int i = list.Count - 1; i >= 0; i--)
            {
                Dictionary<string, object> row = (Dictionary<string, object>)list[i];
                closes.Add(double.Parse(Convert.ToString(row["close"]), CultureInfo.InvariantCulture));
                if (i == 0)
                    DateTime.TryParse(Convert.ToString(row["datetime"]), CultureInfo.InvariantCulture,
                        DateTimeStyles.AssumeUniversal | DateTimeStyles.AdjustToUniversal, out lastBar);
            }
            return null;
        }

        private static void Evaluate(double[] c, SignalResult r, Instrument inst)
        {
            int n = c.Length;
            double[] e9 = Ema(c, 9), e21 = Ema(c, 21), e50 = Ema(c, 50);
            double price = c[n - 1];
            CultureInfo inv = CultureInfo.InvariantCulture;

            // --- measurements ---
            double[] e12 = Ema(c, 12), e26 = Ema(c, 26);
            double[] macd = new double[n];
            for (int i = 0; i < n; i++) macd[i] = e12[i] - e26[i];
            double[] sig = Ema(macd, 9);
            double h = macd[n - 1] - sig[n - 1], hPrev = macd[n - 2] - sig[n - 2];
            double rsi = Rsi(c, 14);

            double mean = 0;
            for (int i = n - 20; i < n; i++) mean += c[i];
            mean /= 20;
            double sq = 0;
            for (int i = n - 20; i < n; i++) sq += (c[i] - mean) * (c[i] - mean);
            double sd = Math.Sqrt(sq / 20);
            double pb = sd > 0 ? (price - (mean - 2 * sd)) / (4 * sd) : 0.5;

            // Efficiency ratio over 20 candles: 1 = straight line, 0 = pure chop. Trend signals fail in chop.
            double path = 0;
            for (int i = n - 20; i < n; i++) path += Math.Abs(c[i] - c[i - 1]);
            double er = path > 0 ? Math.Abs(c[n - 1] - c[n - 21]) / path : 0;

            // --- the seven gates, counted for each side ---
            bool[] up = new bool[Gates], dn = new bool[Gates];
            string[] name = new string[Gates];
            string[] note = new string[Gates];

            name[0] = "Trend order";
            up[0] = e9[n - 1] > e21[n - 1] && e21[n - 1] > e50[n - 1];
            dn[0] = e9[n - 1] < e21[n - 1] && e21[n - 1] < e50[n - 1];
            note[0] = up[0] ? "EMA 9 > EMA 21 > EMA 50 (clean up-trend)" : dn[0] ? "EMA 9 < EMA 21 < EMA 50 (clean down-trend)" : "EMAs are tangled (no clean trend)";

            name[1] = "Trend slope";
            up[1] = e21[n - 1] > e21[n - 4] && e50[n - 1] >= e50[n - 4] && price > e21[n - 1];
            dn[1] = e21[n - 1] < e21[n - 4] && e50[n - 1] <= e50[n - 4] && price < e21[n - 1];
            note[1] = up[1] ? "EMA 21 is rising and price is above it" : dn[1] ? "EMA 21 is falling and price is below it" : "EMA 21 is flat or price is on the wrong side";

            name[2] = "MACD momentum";
            up[2] = h > 0 && h > hPrev;
            dn[2] = h < 0 && h < hPrev;
            note[2] = up[2] ? "MACD histogram positive and rising" : dn[2] ? "MACD histogram negative and falling" : "MACD momentum is fading or mixed";

            name[3] = "RSI room";
            up[3] = rsi >= 50 && rsi <= 68;
            dn[3] = rsi <= 50 && rsi >= 32;
            note[3] = "RSI " + rsi.ToString("F0", inv) + (up[3] ? " (bullish, not overbought)" : dn[3] ? " (bearish, not oversold)" : " (wrong side, or already stretched)");

            name[4] = "Bollinger room";
            up[4] = pb > 0.5 && pb < 0.92;
            dn[4] = pb < 0.5 && pb > 0.08;
            note[4] = up[4] ? "Price is in the upper half of the bands with room left" : dn[4] ? "Price is in the lower half of the bands with room left" : "Price is on the wrong side or touching a band edge";

            name[5] = "Trend strength";
            up[5] = dn[5] = er >= 0.30;
            note[5] = "Efficiency " + er.ToString("F2", inv) + (er >= 0.30 ? " (market is trending)" : " (choppy: signals fail here)");

            name[6] = "Candle follow-through";
            up[6] = c[n - 1] > c[n - 2] && c[n - 2] > c[n - 3];
            dn[6] = c[n - 1] < c[n - 2] && c[n - 2] < c[n - 3];
            note[6] = up[6] ? "Last two closed candles both closed higher" : dn[6] ? "Last two closed candles both closed lower" : "Last two candles do not agree";

            int bull = 0, bear = 0;
            for (int i = 0; i < Gates; i++) { if (up[i]) bull++; if (dn[i]) bear++; }
            r.Score = bull - bear;
            r.Strength = er;

            // A = every check agrees. B = one check is missing, but trend order, slope, MACD and trend strength must all agree.
            bool coreUp = up[0] && up[1] && up[2] && up[5], coreDn = dn[0] && dn[1] && dn[2] && dn[5];
            bool buy = bull == Gates || (bull == Gates - 1 && coreUp);
            bool sell = bear == Gates || (bear == Gates - 1 && coreDn);

            // --- quick read of the last 5 and 15 minutes: how the closed 1-minute candles have actually been moving ---
            // The signal is only kept if the recent candles lean the same way (net move, candle count and slope).
            int up5 = 0, dn5 = 0;
            for (int i = n - 5; i < n; i++) { if (c[i] > c[i - 1]) up5++; else if (c[i] < c[i - 1]) dn5++; }
            double net5 = c[n - 1] - c[n - 6], net15 = c[n - 1] - c[n - 16];
            const int M = 15;
            double sx = 0, sy = 0, sxy = 0, sxx = 0;
            for (int k = 0; k < M; k++) { double y = c[n - M + k]; sx += k; sy += y; sxy += k * y; sxx += (double)k * k; }
            double slope15 = (M * sxy - sx * sy) / (M * sxx - sx * sx);
            bool recentUp = net5 > 0 && up5 >= 3 && net15 > 0 && slope15 > 0;
            bool recentDn = net5 < 0 && dn5 >= 3 && net15 < 0 && slope15 < 0;
            string recentNote = "Last 5 min: " + up5 + " up / " + dn5 + " down candles, " + (net5 >= 0 ? "net up" : "net down") +
                                ". Last 15 min: " + (net15 >= 0 ? "net up" : "net down") + ", slope " + (slope15 >= 0 ? "rising" : "falling") + ".";
            bool blocked = false;
            if (buy && !recentUp) { buy = false; blocked = true; }
            if (sell && !recentDn) { sell = false; blocked = true; }

            int vu = 0, vd = 0;
            if (Fast)
            {
                // Quick votes: how the last 5 and 15 closed candles moved, the EMA 9/21 order and the MACD histogram.
                if (net5 > 0 && up5 >= 3) vu++;
                if (net5 < 0 && dn5 >= 3) vd++;
                if (net15 > 0 && slope15 > 0) vu++;
                if (net15 < 0 && slope15 < 0) vd++;
                if (e9[n - 1] > e21[n - 1]) vu++; else if (e9[n - 1] < e21[n - 1]) vd++;
                if (h > 0) vu++; else if (h < 0) vd++;
                buy = vu >= 3 && vu > vd;
                sell = vd >= 3 && vd > vu;
                blocked = false;
            }
            r.Direction = buy ? "BUY" : sell ? "SELL" : "WAIT";
            if (buy) r.Grade = (Fast ? vu == 4 : bull == Gates) ? "A" : "B";
            if (sell) r.Grade = (Fast ? vd == 4 : bear == Gates) ? "A" : "B";
            if (Fast) r.Strength = Math.Max(vu, vd) + Math.Min(1.0, Math.Abs(net5) / (path / 20.0 * 5.0 + 1e-12)) * 0.5;

            bool lean = bull >= bear;      // which side to explain when the answer is WAIT
            for (int i = 0; i < Gates; i++)
            {
                bool ok = (buy || (!sell && lean)) ? up[i] : dn[i];
                r.Reasons.Add((ok ? "+1  " : " 0  ") + name[i] + ": " + note[i]);
            }
            if (Fast) r.Reasons.Add((buy || sell ? "+1  " : " 0  ") + "Quick vote: " + vu + " up, " + vd + " down (of 4: last 5 min, last 15 min, EMA 9/21, MACD). A signal needs 3.");
            r.Reasons.Add((buy && recentUp || sell && recentDn ? "+1  " : " 0  ") + "Recent 5-15 minutes: " + recentNote);
            if (blocked) r.Reasons.Add(" -  WAIT: the indicators agree, but the last 5 to 15 minutes of candles do not move the same way.");
            else if (r.Direction == "WAIT")
                r.Reasons.Add(" -  WAIT: only " + Math.Max(bull, bear) + " of " + Gates + " checks agree. A signal needs at least " + (Gates - 1) + " (with the core trend checks).");
        }

        private static double[] Ema(double[] v, int n)
        {
            double[] r = new double[v.Length];
            double k = 2.0 / (n + 1);
            r[0] = v[0];
            for (int i = 1; i < v.Length; i++) r[i] = v[i] * k + r[i - 1] * (1 - k);
            return r;
        }

        private static double Rsi(double[] c, int n)
        {
            double gain = 0, loss = 0;
            for (int i = 1; i <= n; i++)
            {
                double d = c[i] - c[i - 1];
                if (d > 0) gain += d; else loss -= d;
            }
            gain /= n; loss /= n;
            for (int i = n + 1; i < c.Length; i++)
            {
                double d = c[i] - c[i - 1];
                gain = (gain * (n - 1) + (d > 0 ? d : 0)) / n;
                loss = (loss * (n - 1) + (d < 0 ? -d : 0)) / n;
            }
            if (loss == 0) return 100;
            return 100 - 100 / (1 + gain / loss);
        }
    }
}
