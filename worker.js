// Nector bot worker
//   POST /       -> Telegram webhook (your existing setWebhook URL keeps working)
//   POST /chat   -> the Nector desktop app
// Replies are written by Cloudflare Workers AI (no Anthropic key needed).
// Live prices and indicators come from Twelve Data.
//
// Secrets to set (Worker > Settings > Variables and Secrets, type "Secret"):
//   TD_KEY      your Twelve Data API key
//   TG_TOKEN    your (new, revoked-and-reissued) Telegram bot token
//   TG_SECRET   the secret_token you gave to setWebhook
//   APP_SECRET  any long random string; the same value goes in the app's App.config
// Binding: Workers AI, variable name AI.  Optional: KV namespace bound as HISTORY (Telegram memory).

const MODEL = "@cf/meta/llama-3.3-70b-instruct-fp8-fast";
const MAJORS = ["EUR/USD", "GBP/USD", "USD/JPY", "AUD/USD", "USD/CAD", "USD/CHF"];
const CCY = new Set(["USD", "EUR", "GBP", "JPY", "AUD", "CAD", "CHF", "NZD", "XAU"]);

const SYSTEM =
  "You are Nector bot, the friendly assistant inside Nector, a study app for forex and short-term trading. " +
  "Chat naturally, like a knowledgeable coach talking to a friend. Answer any question: trading ideas, indicators, " +
  "risk management, how to read a signal, and general questions too. Plain text only: no markdown, no asterisks, no headings. " +
  "Short paragraphs. Keep answers under about 150 words unless the user asks for more.\n" +
  "HONESTY RULES: never promise or guarantee wins and never call a signal perfect or certain. Short-term trading " +
  "(1 to 5 minute trades) is risky and most retail traders lose money; say so plainly when it matters and encourage a demo " +
  "account, small stakes and a daily loss limit. You never place trades.\n" +
  "If 'LIVE DATA' is included, use only those numbers and never invent prices or readings. Say the reading is for the " +
  "forming 1-minute candle and goes stale within a minute. If the user wants a signal and no live data is included, " +
  "tell them to type a pair such as EUR/USD, or type scan.";

export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);
    if (request.method !== "POST") return new Response("Nector bot is running.");

    // ---- desktop app ----
    if (url.pathname === "/chat") {
      if (request.headers.get("x-nector-key") !== env.APP_SECRET) return json({ error: "Not authorised." }, 401);
      let body;
      try { body = await request.json(); } catch { return json({ error: "Bad request." }, 400); }
      const msgs = Array.isArray(body.messages) ? body.messages.slice(-20) : [];
      if (!msgs.length) return json({ error: "No message." }, 400);
      try {
        return json({ reply: await answer(env, msgs) });
      } catch (e) {
        return json({ error: "The bot could not answer: " + e.message }, 500);
      }
    }

    // ---- Telegram ----
    if (request.headers.get("x-telegram-bot-api-secret-token") !== env.TG_SECRET) return new Response("no", { status: 403 });
    let update;
    try { update = await request.json(); } catch { return new Response("ok"); }
    const m = update.message;
    if (m && m.text) ctx.waitUntil(handleTelegram(env, m.chat.id, m.text));
    return new Response("ok");   // answer Telegram at once so it does not retry
  },
};

async function handleTelegram(env, chatId, text) {
  try {
    if (text.startsWith("/start")) {
      return tgSend(env, chatId, "Hi, I'm the Nector bot. Ask me anything about trading, or type a pair like EUR/USD for a live reading, or type scan. Send /id to get the chat ID Nector needs for phone alerts.");
    }
    if (/^\/id\b/i.test(text)) {
      return tgSend(env, chatId, `Your chat ID is ${chatId}. In the Nector app (Signals tab) type:  telegram YOUR_BOT_TOKEN ${chatId}`);
    }
    await fetch(`https://api.telegram.org/bot${env.TG_TOKEN}/sendChatAction`, {
      method: "POST", headers: { "content-type": "application/json" },
      body: JSON.stringify({ chat_id: chatId, action: "typing" }),
    });
    let hist = [];
    if (env.HISTORY) { try { hist = JSON.parse((await env.HISTORY.get("c" + chatId)) || "[]"); } catch {} }
    hist.push({ role: "user", content: text });
    const reply = await answer(env, hist);
    hist.push({ role: "assistant", content: reply });
    if (env.HISTORY) await env.HISTORY.put("c" + chatId, JSON.stringify(hist.slice(-10)), { expirationTtl: 3600 });
    await tgSend(env, chatId, reply);
  } catch (e) {
    await tgSend(env, chatId, "Sorry, something went wrong: " + e.message);
  }
}

function tgSend(env, chatId, text) {
  return fetch(`https://api.telegram.org/bot${env.TG_TOKEN}/sendMessage`, {
    method: "POST", headers: { "content-type": "application/json" },
    body: JSON.stringify({ chat_id: chatId, text: text.slice(0, 4000) }),
  });
}

// ---------- AI + live data ----------

async function answer(env, msgs) {
  const last = msgs[msgs.length - 1];
  let content = String(last.content || "");
  // If the desktop app already attached LIVE DATA, trust it; otherwise fetch from Twelve Data here.
  if (!content.includes("LIVE DATA") && env.TD_KEY) {
    const live = await liveData(env, content);
    if (live) content += "\n\nLIVE DATA (fetched just now from Twelve Data):\n" + live;
  } else if (!content.includes("LIVE DATA") && !env.TD_KEY && findPairs(content).length) {
    content += "\n\n(No price-data key is configured on the server, so no live reading is available.)";
  }
  const messages = [{ role: "system", content: SYSTEM }]
    .concat(msgs.slice(0, -1).map(x => ({ role: x.role, content: String(x.content) })))
    .concat([{ role: "user", content }]);
  const out = await env.AI.run(MODEL, { messages, max_tokens: 450 });
  const text = (out && (out.response || (out.result && out.result.response)) || "").toString()
    .replace(/\*\*/g, "").replace(/^#+\s*/gm, "").trim();
  if (!text) throw new Error("empty answer");
  return text;
}

function findPairs(text) {
  const found = [];
  const re = /\b([A-Za-z]{3})\s*[\/\-]?\s*([A-Za-z]{3})\b/g;
  let m;
  while ((m = re.exec(text))) {
    const a = m[1].toUpperCase(), b = m[2].toUpperCase();
    if (a !== b && CCY.has(a) && CCY.has(b)) {
      const p = a + "/" + b;
      if (!found.includes(p)) found.push(p);
    }
  }
  return found;
}

async function liveData(env, text) {
  let pairs = findPairs(text);
  if (!pairs.length && /\bscan\b/i.test(text)) pairs = MAJORS;
  if (!pairs.length) return "";
  pairs = pairs.slice(0, 6);   // free plan: 8 requests a minute
  const parts = await Promise.all(pairs.map(p => reading(env, p)));
  return parts.join("\n");
}

async function reading(env, pair) {
  try {
    const r = await fetch(`https://api.twelvedata.com/time_series?symbol=${encodeURIComponent(pair)}&interval=1min&outputsize=120&apikey=${env.TD_KEY}`);
    const d = await r.json();
    if (d.status === "error" || !d.values) return `${pair}: could not be read (${d.message || "no data"})`;
    const bars = d.values.slice().reverse().map(v => ({ t: v.datetime, c: +v.close, h: +v.high, l: +v.low }));
    const closes = bars.map(b => b.c);
    if (closes.length < 40) return `${pair}: not enough candles`;
    const n = closes.length, price = closes[n - 1];
    const e9 = ema(closes, 9), e21 = ema(closes, 21), e50 = ema(closes, 50);
    const e12 = ema(closes, 12), e26 = ema(closes, 26);
    const macdLine = e12.map((v, i) => v - e26[i]);
    const sig = ema(macdLine, 9);
    const hist = macdLine[n - 1] - sig[n - 1];
    const rsiV = rsi(closes, 14);
    const sl = closes.slice(-20), mean = sl.reduce((a, b) => a + b, 0) / 20;
    const sd = Math.sqrt(sl.reduce((a, b) => a + (b - mean) ** 2, 0) / 20);
    const upper = mean + 2 * sd, lower = mean - 2 * sd;
    const bull = [e9[n - 1] > e21[n - 1] && e21[n - 1] > e50[n - 1], e9[n - 1] > e9[n - 4], hist > 0, rsiV < 70, price < upper, closes[n - 1] > closes[n - 2]].filter(Boolean).length;
    const bear = [e9[n - 1] < e21[n - 1] && e21[n - 1] < e50[n - 1], e9[n - 1] < e9[n - 4], hist < 0, rsiV > 30, price > lower, closes[n - 1] < closes[n - 2]].filter(Boolean).length;
    const dec = pair.includes("JPY") ? 3 : 5;
    // Quick read of the last 5 and 15 closed minutes (the newest candle may still be forming, so skip it)
    const cl = closes.slice(0, -1), m = cl.length;
    let up5 = 0, dn5 = 0;
    for (let i = m - 5; i < m; i++) { if (cl[i] > cl[i - 1]) up5++; else if (cl[i] < cl[i - 1]) dn5++; }
    const net5 = cl[m - 1] - cl[m - 6], net15 = cl[m - 1] - cl[m - 16];
    const recent = `  last 5 min: ${up5} up / ${dn5} down candles, net ${net5 >= 0 ? "up" : "down"}; last 15 min: net ${net15 >= 0 ? "up" : "down"}`;
    const age = (Date.now() - Date.parse(bars[n - 1].t.replace(" ", "T") + "Z")) / 60000;
    return `${pair} 1-minute: price ${price.toFixed(dec)}, last candle ${bars[n - 1].t} UTC` + (age > 10 ? " (OLD: market closed or data delayed)" : "") + "\n" +
      `  EMA9 ${e9[n - 1].toFixed(dec)}, EMA21 ${e21[n - 1].toFixed(dec)}, EMA50 ${e50[n - 1].toFixed(dec)}\n` +
      `  MACD histogram ${hist.toFixed(6)}, RSI14 ${rsiV.toFixed(1)}, Bollinger ${lower.toFixed(dec)} to ${upper.toFixed(dec)}\n` +
      recent + "\n" +
      `  checks leaning up: ${bull} of 6, leaning down: ${bear} of 6 (a reading, not a prediction)`;
  } catch (e) {
    return `${pair}: could not be read (${e.message})`;
  }
}

function ema(a, p) {
  const k = 2 / (p + 1), out = [a[0]];
  for (let i = 1; i < a.length; i++) out.push(a[i] * k + out[i - 1] * (1 - k));
  return out;
}

function rsi(a, p) {
  let g = 0, l = 0;
  for (let i = 1; i <= p; i++) { const d = a[i] - a[i - 1]; if (d >= 0) g += d; else l -= d; }
  g /= p; l /= p;
  for (let i = p + 1; i < a.length; i++) {
    const d = a[i] - a[i - 1];
    g = (g * (p - 1) + Math.max(d, 0)) / p;
    l = (l * (p - 1) + Math.max(-d, 0)) / p;
  }
  return l === 0 ? 100 : 100 - 100 / (1 + g / l);
}

function json(o, status) {
  return new Response(JSON.stringify(o), { status: status || 200, headers: { "content-type": "application/json" } });
}
