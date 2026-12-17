using System;
using System.Collections;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace NectorPC
{
    public class ChartReading
    {
        public string Direction;   // BUY, SELL or WAIT
        public string Text;        // the explanation
        public string Error;       // non-null if it failed
    }

    /// <summary>
    /// Reads a screenshot of a price chart (any broker, any pair) by sending it to the Claude API.
    /// Needs an Anthropic API key, saved once on this PC. No Twelve Data key is needed for screenshots.
    /// </summary>
    public static class ChartVision
    {
        private const string Model = "claude-sonnet-5-5";

        static ChartVision()
        {
            ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
        }

        private static string KeyPath
        {
            get
            {
                string dir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "Nector");
                Directory.CreateDirectory(dir);
                return Path.Combine(dir, "anthropic.key");
            }
        }

        public static string LoadKey()
        {
            try { return File.Exists(KeyPath) ? File.ReadAllText(KeyPath).Trim() : ""; }
            catch (Exception) { return ""; }
        }

        public static void SaveKey(string key) { File.WriteAllText(KeyPath, key.Trim()); }

        public static Task<ChartReading> ReadAsync(Bitmap shot, string note, string apiKey)
        {
            Bitmap copy = new Bitmap(shot);   // the caller may dispose its own bitmap right away
            return Task.Run(() => Read(copy, note, apiKey));
        }

        private static ChartReading Read(Bitmap shot, string note, string apiKey)
        {
            ChartReading r = new ChartReading();
            try
            {
                string mediaType;
                byte[] bytes = Encode(shot, out mediaType);
                shot.Dispose();

                string prompt =
                    "You are the chart-reading helper inside Nector, a trading education app. The picture is a screenshot of a price chart. " +
                    "Read it like a careful technical analyst: say which instrument and timeframe you can see (say 'not visible' if unclear), " +
                    "describe the trend and the last few candles, name nearby support and resistance, and mention any indicators drawn on the chart " +
                    "(moving averages, RSI, MACD, Bollinger Bands and so on). Then give a reading. " +
                    "FORMAT: the first line is exactly one word: BUY, SELL or WAIT. After it write 4 to 7 short plain-text lines of reasons " +
                    "(no markdown, no asterisks; a leading '-' is fine). Choose WAIT if the picture is unclear, is not a price chart, or the signs conflict. " +
                    "Never claim certainty: this is a reading of what the screenshot shows, not a prediction. " +
                    "The user's note (may be empty): " + note;

                Dictionary<string, object> source = new Dictionary<string, object>();
                source["type"] = "base64";
                source["media_type"] = mediaType;
                source["data"] = Convert.ToBase64String(bytes);
                Dictionary<string, object> img = new Dictionary<string, object>();
                img["type"] = "image";
                img["source"] = source;
                Dictionary<string, object> txt = new Dictionary<string, object>();
                txt["type"] = "text";
                txt["text"] = prompt;
                Dictionary<string, object> msg = new Dictionary<string, object>();
                msg["role"] = "user";
                msg["content"] = new object[] { img, txt };
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["model"] = Model;
                body["max_tokens"] = 900;
                body["messages"] = new object[] { msg };

                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                byte[] payload = Encoding.UTF8.GetBytes(ser.Serialize(body));

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://api.anthropic.com/v1/messages");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Headers["x-api-key"] = apiKey;
                req.Headers["anthropic-version"] = "2023-06-01";
                req.Timeout = 90000;
                req.UserAgent = "Nector";
                using (Stream rs = req.GetRequestStream()) rs.Write(payload, 0, payload.Length);

                string resp;
                try
                {
                    using (HttpWebResponse hr = (HttpWebResponse)req.GetResponse())
                    using (StreamReader sr = new StreamReader(hr.GetResponseStream(), Encoding.UTF8)) resp = sr.ReadToEnd();
                }
                catch (WebException wex)
                {
                    if (wex.Response == null) { r.Error = "No internet connection to the screenshot reader (" + wex.Message + ")."; return r; }
                    string errBody;
                    using (StreamReader sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8)) errBody = sr.ReadToEnd();
                    r.Error = ErrorText(ser, errBody, ((HttpWebResponse)wex.Response).StatusCode);
                    return r;
                }

                Dictionary<string, object> d = ser.DeserializeObject(resp) as Dictionary<string, object>;
                StringBuilder sb = new StringBuilder();
                if (d != null && d.ContainsKey("content"))
                {
                    IEnumerable items = d["content"] as IEnumerable;
                    if (items != null)
                        foreach (object o in items)
                        {
                            Dictionary<string, object> block = o as Dictionary<string, object>;
                            if (block != null && block.ContainsKey("type") && (block["type"] as string) == "text" && block.ContainsKey("text"))
                                sb.Append(block["text"] as string);
                        }
                }
                string all = sb.ToString().Trim();
                if (all.Length == 0) { r.Error = "The reader sent back an empty answer. Try again."; return r; }

                string[] lines = all.Replace("\r", "").Split('\n');
                string first = lines[0].Trim().ToUpperInvariant().Trim('*', '#', ' ', '.', ':');
                if (first == "BUY" || first == "SELL" || first == "WAIT")
                {
                    r.Direction = first;
                    r.Text = string.Join("\r\n", lines, 1, lines.Length - 1).Trim();
                }
                else
                {
                    r.Direction = "WAIT";
                    r.Text = all;
                }
            }
            catch (Exception ex)
            {
                Exception e = ex;
                while (e.InnerException != null) e = e.InnerException;
                r.Error = "Could not read the screenshot: " + e.Message;
            }
            return r;
        }

        private static string ErrorText(JavaScriptSerializer ser, string body, HttpStatusCode code)
        {
            if (code == HttpStatusCode.Unauthorized)
                return "The Anthropic key was not accepted. Type  claudekey YOUR_KEY_HERE  to replace it.";
            try
            {
                Dictionary<string, object> d = ser.DeserializeObject(body) as Dictionary<string, object>;
                Dictionary<string, object> e = (d != null && d.ContainsKey("error")) ? d["error"] as Dictionary<string, object> : null;
                if (e != null && e.ContainsKey("message")) return "The screenshot reader said: " + e["message"];
            }
            catch (Exception) { }
            return "The screenshot reader returned an error (" + (int)code + ").";
        }

        // Shrinks big screenshots (longest side 1600 px) and encodes as PNG, or JPEG if still too large.
        private static byte[] Encode(Bitmap src, out string mediaType)
        {
            int w = src.Width, h = src.Height;
            double scale = Math.Min(1.0, 1600.0 / Math.Max(w, h));
            int nw = Math.Max(1, (int)(w * scale));
            int nh = Math.Max(1, (int)(h * scale));
            using (Bitmap b = new Bitmap(nw, nh, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(b))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.Clear(Color.White);
                    g.DrawImage(src, 0, 0, nw, nh);
                }
                using (MemoryStream ms = new MemoryStream())
                {
                    b.Save(ms, ImageFormat.Png);
                    if (ms.Length <= 4000000) { mediaType = "image/png"; return ms.ToArray(); }
                }
                using (MemoryStream ms2 = new MemoryStream())
                {
                    b.Save(ms2, ImageFormat.Jpeg);
                    mediaType = "image/jpeg";
                    return ms2.ToArray();
                }
            }
        }
    }
}
