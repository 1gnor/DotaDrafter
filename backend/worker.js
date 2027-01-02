// DotaDrafter Sync & Feedback Worker (Cloudflare Workers + KV)
// Secrets (set via Dashboard -> Settings -> Variables and Secrets, NEVER commit):
//   RESEND_API_KEY       (optional) - sends /v1/feedback notifications via Resend email API
//   FEEDBACK_TO_EMAIL    (optional) - recipient email address for Resend (e.g. your Gmail)
//   DISCORD_WEBHOOK_URL  (optional) - forwards /v1/feedback messages to a private Discord channel

const DISCORD_API_ME = "https://discord.com/api/v10/users/@me";
const MAX_SETTINGS_BYTES = 16384;
const MAX_FEEDBACK_BYTES = 380000;
const MAX_SCREENSHOT_B64_LEN = 340000; // ~250 KB raw JPEG
const FEEDBACK_RATE_LIMIT = 5; // per hour per hashed IP
const FEEDBACK_CATEGORIES = new Set(["bug", "idea", "recognition", "other"]);

function jsonResp(obj, status) {
  return new Response(JSON.stringify(obj), {
    status: status || 200,
    headers: {
      "Content-Type": "application/json; charset=utf-8",
      "Cache-Control": "no-store",
      "X-Content-Type-Options": "nosniff"
    }
  });
}

function logJson(level, payload) {
  const line = JSON.stringify(payload);
  if (level === "error") console.error(line);
  else console.log(line);
}

function extractBearer(request) {
  const auth = request.headers.get("Authorization") || "";
  if (!auth.startsWith("Bearer ")) return "";
  const token = auth.slice(7).trim();
  return token.length >= 16 && token.length <= 512 ? token : "";
}

async function verifyDiscordUser(token) {
  if (!token) return null;
  try {
    const resp = await fetch(DISCORD_API_ME, {
      method: "GET",
      headers: {
        "Authorization": "Bearer " + token,
        "User-Agent": "DotaDrafter-Sync/1.0"
      }
    });
    if (!resp.ok) return null;
    const u = await resp.json();
    if (!u || typeof u.id !== "string" || !/^\d{15,22}$/.test(u.id)) return null;
    return {
      id: u.id,
      username: typeof u.username === "string" ? u.username.slice(0, 64) : "",
      global_name: typeof u.global_name === "string" ? u.global_name.slice(0, 64) : "",
      avatar: typeof u.avatar === "string" ? u.avatar.slice(0, 64) : ""
    };
  } catch (err) {
    logJson("error", { event: "discord_me_error", error: String(err && err.message || err) });
    return null;
  }
}

async function readJsonWithLimit(request, maxBytes) {
  const contentLen = Number(request.headers.get("Content-Length") || "0");
  if (contentLen > maxBytes) return { error: "payload_too_large" };
  if (!request.body) return { error: "empty_body" };

  const reader = request.body.getReader();
  const chunks = [];
  let total = 0;
  while (true) {
    const part = await reader.read();
    if (part.done) break;
    total += part.value.byteLength;
    if (total > maxBytes) {
      try { await reader.cancel(); } catch (_) {}
      return { error: "payload_too_large" };
    }
    chunks.push(part.value);
  }
  const merged = new Uint8Array(total);
  let off = 0;
  for (const c of chunks) {
    merged.set(c, off);
    off += c.byteLength;
  }
  try {
    const text = new TextDecoder("utf-8", { fatal: true }).decode(merged);
    return { data: JSON.parse(text) };
  } catch (_) {
    return { error: "invalid_json" };
  }
}

function clampNum(v, min, max, fallback) {
  if (v === null || v === undefined || v === "" || typeof v === "boolean" || typeof v === "object") {
    return fallback;
  }
  if (typeof v === "string" && v.trim() === "") return fallback;
  const n = Number(v);
  if (!Number.isFinite(n)) return fallback;
  return Math.max(min, Math.min(max, n));
}

function sanitizeSettings(raw) {
  if (!raw || typeof raw !== "object" || Array.isArray(raw)) return null;

  const poolSet = new Set();
  if (Array.isArray(raw.myPool)) {
    for (const x of raw.myPool) {
      if (typeof x === "boolean" || x === null || x === undefined || x === "" || typeof x === "object") continue;
      if (typeof x === "string" && x.trim() === "") continue;
      const id = Number(x);
      if (Number.isInteger(id) && id > 0 && id < 500) {
        poolSet.add(id);
        if (poolSet.size >= 150) break;
      }
    }
  }

  const calRaw = raw.calibration && typeof raw.calibration === "object" && !Array.isArray(raw.calibration)
    ? raw.calibration
    : null;
  let calibration = null;
  if (calRaw) {
    const radX = clampNum(calRaw.RadX, 0, 0.9, 0.1104);
    const radY = clampNum(calRaw.RadY, 0, 0.5, 0.0056);
    let radW = clampNum(calRaw.RadW, 0.05, 0.6, 0.3146);
    let radH = clampNum(calRaw.RadH, 0.01, 0.3, 0.0593);
    if (radX + radW > 1.0) radW = Math.max(0.05, Math.min(radW, Number((1.0 - radX).toFixed(6))));
    if (radY + radH > 1.0) radH = Math.max(0.01, Math.min(radH, Number((1.0 - radY).toFixed(6))));

    const direX = clampNum(calRaw.DireX, 0.1, 0.95, 0.5740);
    const direY = clampNum(calRaw.DireY, 0, 0.5, 0.0056);
    let direW = clampNum(calRaw.DireW, 0.05, 0.6, 0.3146);
    let direH = clampNum(calRaw.DireH, 0.01, 0.3, 0.0593);
    if (direX + direW > 1.0) direW = Math.max(0.05, Math.min(direW, Number((1.0 - direX).toFixed(6))));
    if (direY + direH > 1.0) direH = Math.max(0.01, Math.min(direH, Number((1.0 - direY).toFixed(6))));

    calibration = {
      ScreenIndex: Math.floor(clampNum(calRaw.ScreenIndex, 0, 8, 0)),
      RadX: radX,
      RadY: radY,
      RadW: radW,
      RadH: radH,
      DireX: direX,
      DireY: direY,
      DireW: direW,
      DireH: direH,
      SlotGap: clampNum(calRaw.SlotGap, 0.0, 0.5, 0.148),
      MinConf: clampNum(calRaw.MinConf, 0.3, 0.95, 0.58)
    };
  }

  const hkLabel = typeof raw.hotkeyLabel === "string" && raw.hotkeyLabel.trim().length > 0
    ? raw.hotkeyLabel.trim().slice(0, 32)
    : "Ctrl+L";

  const overlayRaw = raw.overlay && typeof raw.overlay === "object" && !Array.isArray(raw.overlay)
    ? raw.overlay
    : null;
  const overlay = overlayRaw ? {
    left: clampNum(overlayRaw.left, -4000, 8000, -1),
    top: clampNum(overlayRaw.top, -4000, 8000, -1),
    width: clampNum(overlayRaw.width, 420, 1400, 680)
  } : null;

  return {
    hotkeyMods: Math.floor(clampNum(raw.hotkeyMods, 0, 15, 2)),
    hotkeyVk: Math.floor(clampNum(raw.hotkeyVk, 1, 255, 0x4C)),
    hotkeyLabel: hkLabel,
    myPool: Array.from(poolSet).sort((a, b) => a - b),
    mySide: raw.mySide === "dire" ? "dire" : "radiant",
    poolOnly: Boolean(raw.poolOnly),
    calibration,
    overlay,
    appVersion: typeof raw.appVersion === "string" ? raw.appVersion.slice(0, 24) : "",
    updatedAt: new Date().toISOString()
  };
}

async function sha256Hex(str) {
  const buf = await crypto.subtle.digest("SHA-256", new TextEncoder().encode(str));
  const bytes = new Uint8Array(buf);
  let out = "";
  for (let i = 0; i < bytes.length; i++) out += bytes[i].toString(16).padStart(2, "0");
  return out;
}

function isAllowedWebhook(url) {
  if (typeof url !== "string") return false;
  return url.startsWith("https://discord.com/api/webhooks/") ||
         url.startsWith("https://discordapp.com/api/webhooks/");
}

async function forwardFeedbackEmail(apiKey, toEmail, entry, screenshotBase64) {
  try {
    const labels = {
      bug: "Ошибка",
      idea: "Идея",
      recognition: "Распознавание",
      other: "Другое"
    };
    const safeCat = String(labels[entry.category] || entry.category).replace(/[\r\n]+/g, " ").trim();
    const safeVersion = entry.appVersion ? String(entry.appVersion).replace(/[\r\n]+/g, " ").trim() : "";
    const lines = [
      "Категория: " + safeCat,
      safeVersion ? ("Версия: " + safeVersion) : "",
      entry.mode ? ("Режим: " + entry.mode) : "",
      entry.discordTag ? ("Discord: " + entry.discordTag + (entry.discordId ? " (" + entry.discordId + ")" : "")) : "",
      entry.contact ? ("Контакт: " + entry.contact) : "",
      "Дата: " + entry.createdAt,
      screenshotBase64 ? "Вложение: draft_panel.jpg" : "",
      "",
      "Сообщение:",
      entry.message
    ].filter(Boolean);

    const payload = {
      from: "DotaDrafter <onboarding@resend.dev>",
      to: [toEmail],
      subject: "[DotaDrafter] " + safeCat + (safeVersion ? " (v" + safeVersion + ")" : ""),
      text: lines.join("\n")
    };
    if (screenshotBase64) {
      payload.attachments = [{
        filename: "draft_panel.jpg",
        content: screenshotBase64
      }];
    }

    const resp = await fetch("https://api.resend.com/emails", {
      method: "POST",
      headers: {
        "Authorization": "Bearer " + apiKey,
        "Content-Type": "application/json"
      },
      body: JSON.stringify(payload)
    });
    if (!resp.ok) {
      logJson("error", { event: "resend_failed", status: resp.status });
    } else {
      logJson("info", { event: "resend_sent", id: entry.id });
    }
  } catch (err) {
    logJson("error", { event: "resend_error", error: String(err && err.message || err) });
  }
}

async function forwardFeedbackWebhook(webhookUrl, entry) {
  try {
    const labels = {
      bug: "Ошибка",
      idea: "Идея",
      recognition: "Распознавание",
      other: "Другое"
    };
    const fields = [];
    if (entry.appVersion) fields.push({ name: "Версия", value: entry.appVersion, inline: true });
    if (entry.mode) fields.push({ name: "Режим", value: entry.mode, inline: true });
    if (entry.discordTag) fields.push({ name: "Discord", value: entry.discordTag, inline: true });
    if (entry.contact) fields.push({ name: "Контакт", value: entry.contact, inline: true });

    const body = {
      username: "DotaDrafter Feedback",
      embeds: [{
        title: "Обратная связь: " + (labels[entry.category] || entry.category),
        description: entry.message.slice(0, 2000),
        color: entry.category === "bug" ? 0xE05252 : entry.category === "idea" ? 0x3BA55D : 0x5865F2,
        fields: fields,
        timestamp: entry.createdAt
      }]
    };
    const resp = await fetch(webhookUrl, {
      method: "POST",
      headers: { "Content-Type": "application/json" },
      body: JSON.stringify(body)
    });
    if (!resp.ok) {
      logJson("error", { event: "webhook_failed", status: resp.status });
    }
  } catch (err) {
    logJson("error", { event: "webhook_error", error: String(err && err.message || err) });
  }
}

export default {
  async fetch(request, env, ctx) {
    const url = new URL(request.url);
    const path = url.pathname;
    const method = request.method.toUpperCase();

    if (path === "/health" && method === "GET") {
      return jsonResp({ ok: true, service: "dotadrafter-sync", version: "1.0" });
    }

    if (path === "/v1/settings") {
      const token = extractBearer(request);
      const user = await verifyDiscordUser(token);
      if (!user) return jsonResp({ ok: false, error: "unauthorized" }, 401);

      const kvKey = "u:" + user.id;

      if (method === "GET") {
        let stored = null;
        try {
          stored = await env.SETTINGS_KV.get(kvKey, "json");
        } catch (err) {
          logJson("error", { event: "settings_kv_corrupt", userId: user.id, error: String(err && err.message || err) });
          stored = null;
        }
        logJson("info", { event: "settings_get", userId: user.id, found: Boolean(stored) });
        return jsonResp({ ok: true, user: user, settings: stored || null });
      }

      if (method === "PUT" || method === "POST") {
        const parsed = await readJsonWithLimit(request, MAX_SETTINGS_BYTES);
        if (parsed.error) {
          return jsonResp({ ok: false, error: parsed.error }, parsed.error === "payload_too_large" ? 413 : 400);
        }
        const clean = sanitizeSettings(parsed.data);
        if (!clean) return jsonResp({ ok: false, error: "invalid_settings" }, 400);
        await env.SETTINGS_KV.put(kvKey, JSON.stringify(clean));
        logJson("info", { event: "settings_put", userId: user.id, poolSize: clean.myPool.length });
        return jsonResp({ ok: true, updatedAt: clean.updatedAt, settings: clean });
      }

      if (method === "DELETE") {
        await env.SETTINGS_KV.delete(kvKey);
        logJson("info", { event: "settings_delete", userId: user.id });
        return jsonResp({ ok: true, deleted: true });
      }

      return jsonResp({ ok: false, error: "method_not_allowed" }, 405);
    }

    if (path === "/v1/feedback" && method === "POST") {
      const parsed = await readJsonWithLimit(request, MAX_FEEDBACK_BYTES);
      if (parsed.error) {
        return jsonResp({ ok: false, error: parsed.error }, parsed.error === "payload_too_large" ? 413 : 400);
      }
      const d = parsed.data;
      if (!d || typeof d !== "object" || Array.isArray(d)) return jsonResp({ ok: false, error: "invalid_feedback" }, 400);

      const message = typeof d.message === "string" ? d.message.trim() : "";
      if (message.length < 3 || message.length > 2000) {
        return jsonResp({ ok: false, error: "message_length" }, 400);
      }
      const category = FEEDBACK_CATEGORIES.has(d.category) ? d.category : "other";
      const contact = typeof d.contact === "string" ? d.contact.trim().slice(0, 120) : "";
      const appVersion = typeof d.appVersion === "string" ? d.appVersion.replace(/[\r\n]+/g, " ").trim().slice(0, 32) : "";
      const mode = typeof d.mode === "string" ? d.mode.replace(/[\r\n]+/g, " ").trim().slice(0, 32) : "";

      const cfIp = (request.headers.get("CF-Connecting-IP") || "").trim();
      const xff = (request.headers.get("X-Forwarded-For") || "").split(",")[0].trim();
      const ip = cfIp || xff;
      if (ip) {
        const ipHash = (await sha256Hex("dd-fb:" + ip)).slice(0, 24);
        const rlKey = "rl:" + ipHash;
        const curCount = Number(await env.SETTINGS_KV.get(rlKey) || "0");
        const safeCount = Number.isFinite(curCount) && curCount > 0 ? curCount : 0;
        if (safeCount >= FEEDBACK_RATE_LIMIT) {
          return jsonResp({ ok: false, error: "rate_limited" }, 429);
        }
        await env.SETTINGS_KV.put(rlKey, String(safeCount + 1), { expirationTtl: 3600 });
      }

      const token = extractBearer(request);
      const user = token ? await verifyDiscordUser(token) : null;

      let screenshotBase64 = "";
      if (typeof d.screenshotBase64 === "string" && d.screenshotBase64.length > 100 && d.screenshotBase64.length <= MAX_SCREENSHOT_B64_LEN) {
        const cleaned = d.screenshotBase64.trim();
        if (cleaned.length > 100 &&
            cleaned.length <= MAX_SCREENSHOT_B64_LEN &&
            cleaned.length % 4 === 0 &&
            cleaned.startsWith("/9j/") &&
            /^[A-Za-z0-9+/]+={0,2}$/.test(cleaned)) {
          screenshotBase64 = cleaned;
        }
      }

      const id = crypto.randomUUID();
      const entry = {
        id: id,
        category: category,
        message: message,
        contact: contact,
        appVersion: appVersion,
        mode: mode,
        hasScreenshot: Boolean(screenshotBase64),
        discordId: user ? user.id : "",
        discordTag: user ? (user.global_name || user.username) : "",
        createdAt: new Date().toISOString()
      };

      const fbKey = "fb:" + entry.createdAt + "_" + id;
      await env.SETTINGS_KV.put(fbKey, JSON.stringify(entry));
      logJson("info", { event: "feedback_saved", id: id, category: category, hasUser: Boolean(user), hasScreenshot: Boolean(screenshotBase64) });

      if (isAllowedWebhook(env.DISCORD_WEBHOOK_URL)) {
        ctx.waitUntil(forwardFeedbackWebhook(env.DISCORD_WEBHOOK_URL, entry));
      }
      if (typeof env.RESEND_API_KEY === "string" && env.RESEND_API_KEY.trim().length > 8 &&
          typeof env.FEEDBACK_TO_EMAIL === "string" && env.FEEDBACK_TO_EMAIL.includes("@")) {
        ctx.waitUntil(forwardFeedbackEmail(env.RESEND_API_KEY.trim(), env.FEEDBACK_TO_EMAIL.trim(), entry, screenshotBase64));
      }

      return jsonResp({ ok: true, id: id });
    }

    return jsonResp({ ok: false, error: "not_found" }, 404);
  }
};
