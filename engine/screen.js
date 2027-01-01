// DraftDesk — распознавание героев напрямую с экрана (getDisplayMedia / скриншот)
// Использует локальные шаблоны templates/*.png и нормализованную RGB-корреляцию (NCC)

window.DotaScreenReader = (() => {
  const VEC_W = 24;
  const VEC_H = 14;
  const CAL_KEY = "draftdesk_screen_cal_v2";

  const DEFAULT_CAL = {
    rad: { x: 0.1104, y: 0.0056, w: 0.3146, h: 0.0593 },
    dire: { x: 0.5740, y: 0.0056, w: 0.3146, h: 0.0593 },
    gap: 0.148,
    minConf: 0.62
  };

  let cal = loadCal();
  let templates = []; // { hero, fullVec, cropVec }
  let templatesPromise = null;
  let loadProgress = { done: 0, total: 0 };

  let stream = null;
  let videoEl = null;
  let staticImg = null; // Image object when user loads a screenshot
  let sourceMode = "none"; // 'none' | 'screen' | 'image'
  let autoTimer = null;
  let onUpdateCb = null;
  let onProgressCb = null;
  let lastSig = "";

  // Scratch canvases
  const vecCanvas = document.createElement("canvas");
  vecCanvas.width = VEC_W;
  vecCanvas.height = VEC_H;
  const vecCtx = vecCanvas.getContext("2d", { willReadFrequently: true });

  const slotCanvas = document.createElement("canvas");
  slotCanvas.width = 64;
  slotCanvas.height = 36;
  const slotCtx = slotCanvas.getContext("2d", { willReadFrequently: true });

  function cloneCal(c) {
    return {
      rad: { ...c.rad },
      dire: { ...c.dire },
      gap: c.gap,
      minConf: c.minConf
    };
  }

  function loadCal() {
    try {
      const saved = JSON.parse(localStorage.getItem(CAL_KEY) || "null");
      if (saved && saved.rad && saved.dire) {
        return {
          rad: {
            x: clamp(saved.rad.x, 0, 0.95),
            y: clamp(saved.rad.y, 0, 0.95),
            w: clamp(saved.rad.w, 0.05, 1),
            h: clamp(saved.rad.h, 0.02, 0.5)
          },
          dire: {
            x: clamp(saved.dire.x, 0, 0.95),
            y: clamp(saved.dire.y, 0, 0.95),
            w: clamp(saved.dire.w, 0.05, 1),
            h: clamp(saved.dire.h, 0.02, 0.5)
          },
          gap: clamp(saved.gap ?? 0.05, 0, 0.35),
          minConf: clamp(saved.minConf ?? 0.56, 0.42, 0.85)
        };
      }
    } catch {
      // ignore
    }
    return cloneCal(DEFAULT_CAL);
  }

  function saveCal() {
    try {
      localStorage.setItem(CAL_KEY, JSON.stringify(cal));
    } catch {
      // ignore
    }
  }

  function clamp(v, min, max) {
    return Math.max(min, Math.min(max, Number(v) || 0));
  }

  function extractVector(src, sx, sy, sw, sh, cropFrac) {
    const cx = sx + sw * cropFrac;
    const cy = sy + sh * cropFrac;
    const cw = Math.max(4, sw * (1 - cropFrac * 2));
    const ch = Math.max(4, sh * (1 - cropFrac * 2));

    vecCtx.drawImage(src, cx, cy, cw, ch, 0, 0, VEC_W, VEC_H);
    const data = vecCtx.getImageData(0, 0, VEC_W, VEC_H).data;
    const nPx = VEC_W * VEC_H;
    const len = nPx * 3;
    const vec = new Float32Array(len);
    const weights = new Float32Array(len);

    let wSum = 0;
    let wTotal = 0;
    let lumSum = 0;
    let lumSq = 0;
    let j = 0;
    for (let y = 0; y < VEC_H; y++) {
      for (let x = 0; x < VEC_W; x++) {
        const i = (y * VEC_W + x) * 4;
        const r = data[i];
        const g = data[i + 1];
        const b = data[i + 2];

        // Mask Dota 2 corner badges: bottom-left (i) icon & top-right Dota+ level badge
        let wt = 1;
        if (x < 5 && y >= VEC_H - 5) wt = 0;
        else if (x >= VEC_W - 5 && y < 5) wt = 0;
        else if (y === 0 || y === VEC_H - 1) wt = 0.4;

        vec[j] = r; weights[j] = wt; j++;
        vec[j] = g; weights[j] = wt; j++;
        vec[j] = b; weights[j] = wt; j++;

        wSum += (r + g + b) * wt;
        wTotal += 3 * wt;

        const lum = 0.299 * r + 0.587 * g + 0.114 * b;
        lumSum += lum;
        lumSq += lum * lum;
      }
    }

    const lumMean = lumSum / nPx;
    const variance = lumSq / nPx - lumMean * lumMean;
    const mean = wTotal > 1e-4 ? wSum / wTotal : 0;

    let sq = 0;
    for (let i = 0; i < len; i++) {
      const d = (vec[i] - mean) * weights[i];
      vec[i] = d;
      sq += d * d;
    }
    const norm = Math.sqrt(sq);
    if (norm > 1e-4) {
      const inv = 1 / norm;
      for (let i = 0; i < len; i++) vec[i] *= inv;
    } else {
      vec.fill(0);
    }

    return { vec, variance };
  }

  function dot(a, b) {
    let s = 0;
    for (let i = 0; i < a.length; i++) s += a[i] * b[i];
    return s;
  }

  function loadImageEl(url) {
    return new Promise((resolve, reject) => {
      const img = new Image();
      img.crossOrigin = "anonymous";
      img.onload = () => resolve(img);
      img.onerror = reject;
      img.src = url;
    });
  }

  async function ensureTemplates(onProg) {
    if (templates.length >= 120) return templates;
    if (templatesPromise) return templatesPromise;

    const heroes = window.DOTA_HEROES || [];
    loadProgress = { done: 0, total: heroes.length };

    templatesPromise = (async () => {
      const loaded = [];
      const batch = 12;
      for (let i = 0; i < heroes.length; i += batch) {
        const chunk = heroes.slice(i, i + batch);
        await Promise.all(
          chunk.map(async hero => {
            try {
              const img = await loadImageEl(`templates/${hero.slug}.png`);
              const full = extractVector(img, 0, 0, img.width, img.height, 0);
              const crop = extractVector(img, 0, 0, img.width, img.height, 0.08);
              loaded.push({ hero, fullVec: full.vec, cropVec: crop.vec });
            } catch {
              // ignore single missing portrait
            } finally {
              loadProgress.done++;
              if (onProg) onProg(loadProgress.done, loadProgress.total);
              if (onProgressCb) onProgressCb(loadProgress.done, loadProgress.total);
            }
          })
        );
      }
      templates = loaded;
      return templates;
    })();

    return templatesPromise;
  }

  function matchRegionSlot(src, sx, sy, sw, sh, usedIds) {
    // Capture mini preview
    slotCtx.drawImage(src, sx, sy, sw, sh, 0, 0, slotCanvas.width, slotCanvas.height);
    const preview = slotCanvas.toDataURL("image/jpeg", 0.72);

    const qFull = extractVector(src, sx, sy, sw, sh, 0);
    if (qFull.variance < 160) {
      return { heroId: 0, name: "", conf: 0, preview };
    }
    const qCrop = extractVector(src, sx, sy, sw, sh, 0.06);

    let best = -1;
    let second = -1;
    let bestHero = null;

    for (const te of templates) {
      if (usedIds.has(te.hero.id)) continue;
      const s1 = dot(qFull.vec, te.fullVec);
      const s2 = dot(qCrop.vec, te.cropVec);
      const s3 = dot(qFull.vec, te.cropVec);
      const s4 = dot(qCrop.vec, te.fullVec);
      const score = Math.max(s1, s2, s3, s4);
      if (score > best) {
        second = best;
        best = score;
        bestHero = te.hero;
      } else if (score > second) {
        second = score;
      }
    }

    const gap = best - Math.max(0, second);
    const ok = bestHero && best >= cal.minConf && (gap >= 0.035 || best >= 0.72);
    return {
      heroId: ok ? bestHero.id : 0,
      name: ok ? bestHero.name : "",
      conf: best > 0 ? Math.round(best * 1000) / 10 : 0,
      preview
    };
  }

  function splitSlots(box, srcW, srcH, gapFrac) {
    const bx = box.x * srcW;
    const by = box.y * srcH;
    const bw = box.w * srcW;
    const bh = box.h * srcH;
    const slotW = bw / (5 + 4 * gapFrac);
    const gapW = slotW * gapFrac;
    const out = [];
    for (let i = 0; i < 5; i++) {
      out.push({
        sx: bx + i * (slotW + gapW),
        sy: by,
        sw: Math.max(4, slotW),
        sh: Math.max(4, bh)
      });
    }
    return out;
  }

  function getActiveSource() {
    if (sourceMode === "screen" && videoEl && videoEl.readyState >= 2 && videoEl.videoWidth > 0) {
      return { el: videoEl, w: videoEl.videoWidth, h: videoEl.videoHeight };
    }
    if (sourceMode === "image" && staticImg && staticImg.naturalWidth > 0) {
      return { el: staticImg, w: staticImg.naturalWidth, h: staticImg.naturalHeight };
    }
    return null;
  }

  function scanOnce(forceEmit = false) {
    const src = getActiveSource();
    if (!src || templates.length === 0) return null;

    const used = new Set();
    const radSlots = splitSlots(cal.rad, src.w, src.h, cal.gap).map(r => {
      const m = matchRegionSlot(src.el, r.sx, r.sy, r.sw, r.sh, used);
      if (m.heroId) used.add(m.heroId);
      return m;
    });
    const direSlots = splitSlots(cal.dire, src.w, src.h, cal.gap).map(r => {
      const m = matchRegionSlot(src.el, r.sx, r.sy, r.sw, r.sh, used);
      if (m.heroId) used.add(m.heroId);
      return m;
    });

    const radIds = radSlots.filter(s => s.heroId).map(s => s.heroId);
    const direIds = direSlots.filter(s => s.heroId).map(s => s.heroId);
    const sig = `${radIds.join(",")}|${direIds.join(",")}`;
    const changed = sig !== lastSig;

    const result = { radIds, direIds, radSlots, direSlots, changed, ts: Date.now() };
    if (forceEmit || (changed && (radIds.length > 0 || direIds.length > 0))) {
      lastSig = sig;
      if (onUpdateCb) onUpdateCb(result);
    }
    return result;
  }

  async function startScreenCapture(onUpdate, onEnded) {
    if (!navigator.mediaDevices || !navigator.mediaDevices.getDisplayMedia) {
      throw new Error("Ваш браузер не поддерживает захват экрана (getDisplayMedia).");
    }
    stopCapture();
    onUpdateCb = onUpdate || onUpdateCb;
    await ensureTemplates();

    const s = await navigator.mediaDevices.getDisplayMedia({
      video: { cursor: "never", frameRate: { ideal: 5, max: 15 } },
      audio: false
    });
    stream = s;
    videoEl = document.createElement("video");
    videoEl.muted = true;
    videoEl.playsInline = true;
    videoEl.srcObject = s;
    await videoEl.play();

    sourceMode = "screen";
    lastSig = "";

    const track = s.getVideoTracks()[0];
    if (track) {
      track.addEventListener("ended", () => {
        stopCapture();
        if (onEnded) onEnded();
      });
    }

    // Immediate first scan + continuous interval every 1.4s
    setTimeout(() => scanOnce(true), 250);
    autoTimer = setInterval(() => {
      if (sourceMode === "screen") scanOnce(false);
    }, 1400);

    return { width: videoEl.videoWidth, height: videoEl.videoHeight };
  }

  async function loadScreenshotFile(file, onUpdate) {
    onUpdateCb = onUpdate || onUpdateCb;
    await ensureTemplates();
    const url = URL.createObjectURL(file);
    try {
      const img = await loadImageEl(url);
      if (stream) stopCapture();
      staticImg = img;
      sourceMode = "image";
      lastSig = "";
      const res = scanOnce(true);
      return { width: img.naturalWidth, height: img.naturalHeight, result: res };
    } finally {
      URL.revokeObjectURL(url);
    }
  }

  function stopCapture() {
    if (autoTimer) {
      clearInterval(autoTimer);
      autoTimer = null;
    }
    if (stream) {
      stream.getTracks().forEach(t => t.stop());
      stream = null;
    }
    if (videoEl) {
      videoEl.srcObject = null;
      videoEl = null;
    }
    if (sourceMode === "screen") sourceMode = "none";
  }

  return {
    DEFAULT_CAL,
    ensureTemplates,
    getTemplatesCount: () => templates.length,
    getCal: () => cloneCal(cal),
    setCal: next => {
      cal = cloneCal(next);
      saveCal();
    },
    resetCal: () => {
      cal = cloneCal(DEFAULT_CAL);
      saveCal();
      return cloneCal(cal);
    },
    setProgressListener: fn => { onProgressCb = fn; },
    setUpdateListener: fn => { onUpdateCb = fn; },
    getSourceMode: () => sourceMode,
    getActiveSource,
    startScreenCapture,
    loadScreenshotFile,
    stopCapture,
    scanOnce,
    splitSlots,
    isSupported: () => Boolean(navigator.mediaDevices && navigator.mediaDevices.getDisplayMedia)
  };
})();
