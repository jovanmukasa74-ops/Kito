using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;

namespace NectorPC
{
    public class ChatReply
    {
        public string Text;
        public string Error;    // non-null if it failed
    }

    /// <summary>
    /// Free conversation with the Nector bot (same kind of chat as talking to Claude).
    /// Talks to the Nector worker (Cloudflare) which writes the answers with AI and reads Twelve Data. Remembers the last turns of the conversation.
    /// </summary>
    public class ChatSession
    {
        private const int MaxTurns = 20;          // messages kept in memory (user + bot)
        private readonly List<string[]> turns = new List<string[]>();   // { role, text }

        public void Clear() { turns.Clear(); }

        public Task<ChatReply> AskAsync(string userText, string liveData)
        {
            string content = liveData != null && liveData.Length > 0 ? userText + "\n\nLIVE DATA (from the app, just now):\n" + liveData : userText;
            turns.Add(new string[] { "user", content });
            while (turns.Count > MaxTurns) turns.RemoveAt(0);
            while (turns.Count > 0 && turns[0][0] != "user") turns.RemoveAt(0);
            List<string[]> snapshot = new List<string[]>(turns);
            return Task.Run(() =>
            {
                ChatReply r = Send(snapshot);
                lock (turns)
                {
                    if (r.Error == null) turns.Add(new string[] { "assistant", r.Text });
                    else if (turns.Count > 0 && turns[turns.Count - 1][0] == "user") turns.RemoveAt(turns.Count - 1);   // let the user retry
                }
                return r;
            });
        }

        private static ChatReply Send(List<string[]> history)
        {
            ChatReply r = new ChatReply();
            try
            {
                string url = System.Configuration.ConfigurationManager.AppSettings["WorkerUrl"];
                string wkey = System.Configuration.ConfigurationManager.AppSettings["WorkerKey"];
                if (string.IsNullOrEmpty(url) || url.Contains("YOUR-WORKER")) { r.Error = "The chat worker address is not set. Put it in Nector.exe.config (WorkerUrl)."; return r; }
                System.Net.ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | (SecurityProtocolType)192;
                List<object> msgs = new List<object>();
                foreach (string[] t in history)
                {
                    Dictionary<string, object> m = new Dictionary<string, object>();
                    m["role"] = t[0];
                    m["content"] = t[1];
                    msgs.Add(m);
                }
                Dictionary<string, object> body = new Dictionary<string, object>();
                body["messages"] = msgs.ToArray();

                JavaScriptSerializer ser = new JavaScriptSerializer();
                ser.MaxJsonLength = int.MaxValue;
                byte[] payload = Encoding.UTF8.GetBytes(ser.Serialize(body));

                HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url.TrimEnd('/') + "/chat");
                req.Method = "POST";
                req.ContentType = "application/json";
                req.Headers["x-nector-key"] = wkey ?? "";
                req.Timeout = 60000;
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
                    if (wex.Response == null) { r.Error = "No internet connection to the chat service (" + wex.Message + ")."; return r; }
                    string errBody;
                    using (StreamReader sr = new StreamReader(wex.Response.GetResponseStream(), Encoding.UTF8)) errBody = sr.ReadToEnd();
                    HttpStatusCode code = ((HttpWebResponse)wex.Response).StatusCode;
                    if (code == HttpStatusCode.Unauthorized) { r.Error = "The chat worker refused the app key. Check WorkerKey in Nector.exe.config matches APP_SECRET on the worker."; return r; }
                    try
                    {
                        Dictionary<string, object> d = ser.DeserializeObject(errBody) as Dictionary<string, object>;
                        if (d != null && d.ContainsKey("error")) { r.Error = "The chat service said: " + d["error"]; return r; }
                    }
                    catch (Exception) { }
                    r.Error = "The chat service returned an error (" + (int)code + ").";
                    return r;
                }

                Dictionary<string, object> ans = ser.DeserializeObject(resp) as Dictionary<string, object>;
                string text = (ans != null && ans.ContainsKey("reply")) ? (ans["reply"] as string ?? "") : "";
                text = text.Replace("**", "").Replace("##", "").Trim();
                if (text.Length == 0) { r.Error = "The bot sent back an empty answer. Try again."; return r; }
                r.Text = text;
            }
            catch (Exception ex)
            {
                Exception e2 = ex;
                while (e2.InnerException != null) e2 = e2.InnerException;
                r.Error = "Could not reach the chat service: " + e2.Message;
            }
            return r;
        }

        /// <summary>One readable block describing a reading, for the bot to talk about.</summary>
        public static string Describe(SignalResult r)
        {
            if (r.Error != null) return r.Symbol + ": could not be read (" + r.Error + ")";
            StringBuilder sb = new StringBuilder();
            sb.Append(r.Symbol + " 1-minute: " + r.Direction + (r.Grade.Length > 0 ? " grade " + r.Grade : "") +
                      ", price " + r.Price.ToString("G6", System.Globalization.CultureInfo.InvariantCulture) +
                      ", last candle " + r.LastBarUtc.ToString("HH:mm", System.Globalization.CultureInfo.InvariantCulture) + " UTC" +
                      (r.Stale ? " (OLD: market closed or data delayed)" : "") + "\n");
            foreach (string line in r.Reasons) sb.Append("  " + line.Trim() + "\n");
            return sb.ToString();
        }
    }
}
