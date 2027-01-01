// DraftDesk UI Controller

(() => {
  const HEROES = window.DOTA_HEROES;
  const K = window.DOTA_KNOWLEDGE;
  const A = window.DotaAnalyzer;

  const STORAGE_KEY = "draftdesk_state_v1";

  // Дефолтное состояние
  let state = {
    radiant: [],
    dire: [],
    radRoles: {},            // { [heroId]: 1..5 } (OCR or manual override)
    direRoles: {},           // { [heroId]: 1..5 } (OCR or manual override)
    bans: [],
    activeTarget: "radiant", // 'radiant' | 'dire'
    activeTab: "overview",   // 'overview' | 'recommend' | 'strengths' | 'items'
    viewSide: "radiant",     // 'radiant' | 'dire'
    roleFilter: "all",
    lastPickRoleOverride: 0, // 0 = auto missing role, 1..5 = manual override
    lastPickRoleSide: "",    // tracks which side the manual override belongs to
    bracket: "imm",          // 'pub' | 'imm' | 'pro'
    search: "",
    attrFilter: "all",
    syncing: false,
    syncStatus: "idle"       // 'idle' | 'loading' | 'online' | 'error'
  };

  try {
    const saved = JSON.parse(localStorage.getItem(STORAGE_KEY) || "null");
    if (saved && Array.isArray(saved.radiant) && Array.isArray(saved.dire)) {
      state.radiant = saved.radiant.filter(id => A.HERO_BY_ID.has(id)).slice(0, 5);
      state.dire = saved.dire.filter(id => A.HERO_BY_ID.has(id)).slice(0, 5);
      state.radRoles = saved.radRoles && typeof saved.radRoles === "object" ? saved.radRoles : {};
      state.direRoles = saved.direRoles && typeof saved.direRoles === "object" ? saved.direRoles : {};
      state.bans = [];
      state.bracket = "imm";
      if (["radiant", "dire"].includes(saved.viewSide)) state.viewSide = saved.viewSide;
    }
  } catch {
    // ignore invalid storage
  }

  function persistState() {
    try {
      localStorage.setItem(STORAGE_KEY, JSON.stringify({
        radiant: state.radiant,
        dire: state.dire,
        radRoles: state.radRoles,
        direRoles: state.direRoles,
        bans: state.bans,
        bracket: state.bracket,
        viewSide: state.viewSide
      }));
    } catch {
      // ignore storage errors
    }
  }

  // ===== DOM Refs =====
  const el = {
    hotkeyBtn: document.getElementById("hotkeyBtn"),
    hotkeyDot: document.getElementById("hotkeyDot"),
    hotkeyText: document.getElementById("hotkeyText"),
    clearBtn: document.getElementById("clearBtn"),
    radiantSlots: document.getElementById("radiantSlots"),
    direSlots: document.getElementById("direSlots"),
    radMeta: document.getElementById("radMeta"),
    direMeta: document.getElementById("direMeta"),
    radProb: document.getElementById("radProb"),
    direProb: document.getElementById("direProb"),
    tugFill: document.getElementById("tugFill"),
    verdictTitle: document.getElementById("verdictTitle"),
    verdictNote: document.getElementById("verdictNote"),
    lastPickBanner: document.getElementById("lastPickBanner"),
    heroSearch: document.getElementById("heroSearch"),
    heroGrid: document.getElementById("heroGrid"),
    tabContent: document.getElementById("tabContent"),
    sideSwitchWrap: document.getElementById("sideSwitchWrap"),
    toast: document.getElementById("toast")
  };

  let toastTimer = null;
  function showToast(msg) {
    el.toast.textContent = msg;
    el.toast.classList.add("show");
    clearTimeout(toastTimer);
    toastTimer = setTimeout(() => el.toast.classList.remove("show"), 2200);
  }

  function escapeHtml(str) {
    return String(str ?? "").replace(/[&<>"']/g, s => ({
      "&": "&amp;", "<": "&lt;", ">": "&gt;", '"': "&quot;", "'": "&#39;"
    })[s]);
  }

  function fmtCost(cost) {
    return Number(cost || 0).toString().replace(/\B(?=(\d{3})+(?!\d))/g, " ");
  }

  function fmtSigned(num, suffix = "") {
    const v = Math.round(num * 10) / 10;
    const sign = v > 0 ? "+" : "";
    return `${sign}${v.toFixed(1)}${suffix}`;
  }

  function getTeamHeroes(side) {
    return state[side].map(id => A.HERO_BY_ID.get(id)).filter(Boolean);
  }

  function getBanHeroes() {
    return state.bans.map(id => A.HERO_BY_ID.get(id)).filter(Boolean);
  }

  function getTakenIds() {
    return new Set([...state.radiant, ...state.dire, ...state.bans]);
  }

  // ===== Live OpenDota Matchup Sync =====
  let syncSeq = 0;
  async function syncDraftMatchups(force = false) {
    const pickedIds = [...new Set([...state.radiant, ...state.dire])];
    if (pickedIds.length === 0) {
      updateSyncUI();
      return;
    }

    const mySeq = ++syncSeq;
    state.syncing = true;
    state.syncStatus = "loading";
    updateSyncUI();

    let ok = 0;
    // Пачками по 3 чтобы не перегружать лимиты OpenDota
    for (let i = 0; i < pickedIds.length; i += 3) {
      if (mySeq !== syncSeq) return;
      const chunk = pickedIds.slice(i, i + 3);
      const results = await Promise.all(chunk.map(id => A.fetchMatchupsForHero(id, force)));
      ok += results.filter(Boolean).length;
    }

    if (mySeq !== syncSeq) return;
    state.syncing = false;
    state.syncStatus = ok > 0 ? "online" : "error";
    updateSyncUI();
    renderArenaAndTabs();
    if (force) {
      showToast(ok > 0 ? `Обновлены матч-апы для ${ok} героев` : "Не удалось подключиться к OpenDota (работает локальная база)");
    }
  }

  function updateSyncUI() {
    // Индикатор OpenDota скрыт; подгрузка продолжает работать в фоне
  }

  // ===== Actions =====
  function addHero(heroId, explicitSide = null) {
    const target = explicitSide || state.activeTarget;
    const taken = getTakenIds();
    if (taken.has(heroId)) {
      showToast("Этот герой уже в драфте или бане");
      return;
    }
    const hero = A.HERO_BY_ID.get(heroId);
    if (!hero) return;

    if (target === "ban") {
      if (state.bans.length >= 12) {
        showToast("Достигнут лимит банов (12)");
        return;
      }
      state.bans.push(heroId);
    } else {
      if (state[target].length >= 5) {
        showToast(`У команды ${target === "radiant" ? "Света" : "Тьмы"} уже 5 героев`);
        return;
      }
      state[target].push(heroId);
    }

    persistState();
    renderAll();
    if (target !== "ban") {
      A.fetchMatchupsForHero(heroId).then(data => {
        if (data) {
          state.syncStatus = "online";
          updateSyncUI();
          renderArenaAndTabs();
        }
      });
    }
  }

  function removeHero(side, heroId) {
    state[side] = state[side].filter(id => id !== heroId);
    if (side === "radiant") delete state.radRoles[heroId];
    if (side === "dire") delete state.direRoles[heroId];
    persistState();
    renderAll();
  }

  function cycleHeroRole(side, heroId) {
    const map = side === "radiant" ? state.radRoles : state.direRoles;
    const cur = Number(map[heroId]) || 0;
    const next = cur >= 5 ? 0 : cur + 1;
    if (next === 0) {
      delete map[heroId];
      showToast("Позиция: авто-подбор");
    } else {
      map[heroId] = next;
      showToast(`Позиция: ${next} (${K.POS_LABELS[next]})`);
    }
    persistState();
    renderArenaAndTabs();
  }

  function clearDraft() {
    state.radiant = [];
    state.dire = [];
    state.radRoles = {};
    state.direRoles = {};
    state.bans = [];
    state.lastPickRoleOverride = 0;
    persistState();
    renderAll();
    showToast("Драфт очищен");
  }

  // ===== Render Slots & Arena =====
  function renderTeamSlots(container, side, posInfo) {
    const list = getTeamHeroes(side);
    let html = "";
    for (let i = 0; i < 5; i++) {
      const hero = list[i];
      if (hero) {
        const pos = posInfo.assignment[i] || "";
        const isVerified = posInfo.sources && posInfo.sources[i] === "verified";
        const posTip = isVerified
          ? `Поз. ${pos}: ${K.POS_LABELS[pos] || ""} (подтверждено; клик — сменить)`
          : `Поз. ${pos}: ${K.POS_LABELS[pos] || ""} (авто; клик — сменить)`;
        html += `
          <div class="hero-slot ${side} filled" title="${escapeHtml(hero.name)} (${K.POS_LABELS[pos] || ""})">
            <img src="${hero.img}" alt="${escapeHtml(hero.name)}" loading="lazy" />
            <button type="button" class="slot-pos-tag ${isVerified ? "verified" : ""}" data-role-side="${side}" data-role-id="${hero.id}" title="${escapeHtml(posTip)}">${pos}</button>
            <span class="slot-name">${escapeHtml(hero.name)}</span>
            <button type="button" class="slot-remove" data-remove-side="${side}" data-remove-id="${hero.id}" aria-label="Убрать ${escapeHtml(hero.name)}">
              <svg width="10" height="10" viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="2.5" stroke-linecap="round"><path d="M18 6L6 18M6 6l12 12"/></svg>
            </button>
          </div>
        `;
      } else {
        const isNextTarget = state.activeTarget === side && i === list.length;
        html += `
          <button type="button" class="hero-slot ${side} ${isNextTarget ? "target" : ""}" data-select-target="${side}" aria-label="Выбрать слот ${i + 1}">
            <span class="slot-empty-label">Слот ${i + 1}</span>
          </button>
        `;
      }
    }
    container.innerHTML = html;
  }

  function renderBans() {
    // Панель банов отключена
  }

  // ===== Render Last-Pick Spotlight (4v4 / 4v5) =====
  function getLastPickContext(radCount, direCount) {
    if (radCount === 4 && direCount === 4) {
      return { active: true, bothFour: true, side: state.viewSide };
    }
    if (radCount === 4 && direCount === 5) {
      return { active: true, bothFour: false, side: "radiant" };
    }
    if (radCount === 5 && direCount === 4) {
      return { active: true, bothFour: false, side: "dire" };
    }
    return { active: false, bothFour: false, side: state.viewSide };
  }

  function renderLastPickBanner(matchup) {
    if (!el.lastPickBanner) return;
    const radCount = state.radiant.length;
    const direCount = state.dire.length;
    const ctx = getLastPickContext(radCount, direCount);

    if (!ctx.active) {
      if (state.lastPickRoleOverride !== 0) {
        state.lastPickRoleOverride = 0;
        state.lastPickRoleSide = "";
      }
      el.lastPickBanner.hidden = true;
      el.lastPickBanner.innerHTML = "";
      return;
    }

    const side = ctx.side;
    if (state.lastPickRoleSide && state.lastPickRoleSide !== side) {
      state.lastPickRoleOverride = 0;
      state.lastPickRoleSide = "";
    }
    const opp = side === "radiant" ? "dire" : "radiant";
    const allyHeroes = getTeamHeroes(side);
    const enemyHeroes = getTeamHeroes(opp);
    const allyRoles = side === "radiant" ? state.radRoles : state.direRoles;

    const lp = A.getLastPickAdvice(allyHeroes, enemyHeroes, getBanHeroes(), {
      bracket: state.bracket,
      allyRoles,
      overrideRole: state.lastPickRoleOverride,
      limit: 3
    });

    const sideGen = side === "radiant" ? "Света" : "Тьмы";
    const roleHint = lp.roleSource === "exact"
      ? `свободная роль: ${lp.roleLabel}`
      : lp.roleSource === "manual"
        ? `выбрана роль: ${lp.roleLabel}`
        : `основная свободная роль: ${lp.roleLabel}`;

    const missingSet = new Set(lp.missingRoles);
    const rolePills = [1, 2, 3, 4, 5].map(pos => {
      const isAct = pos === lp.role;
      const isMiss = missingSet.has(pos);
      return `<button type="button" class="lp-role-pill ${isAct ? "active" : ""} ${isMiss && !isAct ? "missing" : ""}" data-lp-role="${pos}" title="Ластпик на роль ${pos}: ${escapeHtml(K.POS_LABELS[pos])}">${pos}</button>`;
    }).join("");

    const cardsHtml = lp.top.map((item, idx) => {
      const isPrimary = idx === 0;
      const reasonTxt = item.goodReasons.length
        ? item.goodReasons.slice(0, isPrimary ? 2 : 1).map(r => r.text).join(" • ")
        : `Лучший баланс на роль ${lp.roleLabel.toLowerCase()} и винрейт ${item.wr.toFixed(1)}%.`;
      return `
        <div class="lp-card ${isPrimary ? "primary" : ""}">
          <img class="lp-portrait" src="${item.hero.img}" alt="${escapeHtml(item.hero.name)}" loading="lazy" />
          <div class="lp-body">
            <div class="lp-name-row">
              <span class="lp-rank">#${idx + 1}</span>
              <span class="lp-name">${escapeHtml(item.hero.name)}</span>
              <span class="lp-meta">WR ${item.wr.toFixed(1)}%</span>
            </div>
            <div class="lp-reasons">${escapeHtml(reasonTxt)}</div>
          </div>
          <div class="lp-actions">
            <span class="score-badge good">${fmtSigned(item.score)}</span>
            <button type="button" class="pick-btn" data-quick-pick="${item.hero.id}" data-quick-side="${side}">+ В пик</button>
          </div>
        </div>
      `;
    }).join("");

    el.lastPickBanner.hidden = false;
    el.lastPickBanner.innerHTML = `
      <div class="lp-head">
        <div class="lp-head-left">
          <span class="lp-badge">Ластпик</span>
          <span class="lp-title">Рекомендация для ${sideGen}</span>
          <span class="lp-role-note">• ${escapeHtml(roleHint)}</span>
        </div>
        <div class="lp-head-right">
          ${ctx.bothFour ? `
            <div class="lp-side-switch" role="group" aria-label="Сторона для ластпика">
              <button type="button" class="lp-side-btn radiant ${side === "radiant" ? "active" : ""}" data-lp-side="radiant">Свет</button>
              <button type="button" class="lp-side-btn dire ${side === "dire" ? "active" : ""}" data-lp-side="dire">Тьма</button>
            </div>
          ` : ""}
          <div class="lp-role-pills" role="group" aria-label="Роль ластпика">
            ${rolePills}
          </div>
          <button type="button" class="lp-all-btn" data-lp-all-side="${side}" data-lp-all-role="${lp.role}">Все варианты →</button>
        </div>
      </div>
      <div class="lp-picks">${cardsHtml}</div>
    `;
  }

  // ===== Render Hero Picker Grid =====
  function renderHeroGrid() {
    const q = state.search.trim().toLowerCase();
    const taken = getTakenIds();
    const attrMap = { str: "str", agi: "agi", int: "int", uni: "all" };

    const filtered = HEROES.filter(h => {
      if (state.attrFilter !== "all" && h.attr !== attrMap[state.attrFilter]) return false;
      if (!q) return true;
      if (h.name.toLowerCase().includes(q) || h.slug.toLowerCase().includes(q)) return true;
      const p = K.getProfile(h);
      return p.ru.some(alias => alias.toLowerCase().includes(q));
    });

    el.heroGrid.innerHTML = filtered.map(h => {
      const isTaken = taken.has(h.id);
      const wr = A.getHeroWinrate(h, state.bracket).toFixed(1);
      const pos = K.getProfile(h).pos.join("/");
      return `
        <button type="button" class="hero-tile ${isTaken ? "taken" : ""}" data-pick-id="${h.id}" ${isTaken ? "disabled" : ""} title="${escapeHtml(h.name)} • Поз. ${pos} • WR ${wr}%">
          <img src="${h.img}" alt="${escapeHtml(h.name)}" loading="lazy" />
          <span class="tile-name">${escapeHtml(h.name)}</span>
        </button>
      `;
    }).join("");
  }

  // ===== SVG Timing Curve Chart =====
  function buildTimingChart(radTiming, direTiming) {
    const W = 440;
    const H = 176;
    const padL = 36, padR = 16, padT = 16, padB = 30;
    const iw = W - padL - padR;
    const ih = H - padT - padB;
    const xs = [padL, padL + iw * 0.5, padL + iw];
    const yMap = v => padT + ih - ((Math.max(10, Math.min(100, v)) - 10) / 90) * ih;

    const rPts = [radTiming.early, radTiming.mid, radTiming.late].map((v, i) => [xs[i], yMap(v)]);
    const dPts = [direTiming.early, direTiming.mid, direTiming.late].map((v, i) => [xs[i], yMap(v)]);

    const smoothPath = pts => {
      const [p0, p1, p2] = pts;
      return `M ${p0[0]},${p0[1]} C ${(p0[0]+p1[0])/2},${p0[1]} ${(p0[0]+p1[0])/2},${p1[1]} ${p1[0]},${p1[1]} C ${(p1[0]+p2[0])/2},${p1[1]} ${(p1[0]+p2[0])/2},${p2[1]} ${p2[0]},${p2[1]}`;
    };

    const gridLines = [25, 50, 75, 100].map(val => {
      const y = yMap(val);
      return `<line x1="${padL}" y1="${y}" x2="${W - padR}" y2="${y}" stroke="rgba(235,238,242,0.07)" stroke-dasharray="3 3" />
              <text x="${padL - 8}" y="${y + 4}" text-anchor="end" fill="#68717f" font-family="JetBrains Mono, monospace" font-size="10">${val}</text>`;
    }).join("");

    const labels = ["0–20 мин", "20–35 мин", "35+ мин"].map((lbl, i) => {
      const anchor = i === 0 ? "start" : i === 2 ? "end" : "middle";
      return `<text x="${xs[i]}" y="${H - 8}" text-anchor="${anchor}" fill="#9ba3af" font-size="11">${lbl}</text>`;
    }).join("");

    const dots = (pts, color) => pts.map(([x, y]) =>
      `<circle cx="${x}" cy="${y}" r="4" fill="#15181d" stroke="${color}" stroke-width="2" />`
    ).join("");

    return `
      <svg class="timing-svg" viewBox="0 0 ${W} ${H}" preserveAspectRatio="xMidYMid meet" role="img" aria-label="Пики силы по времени">
        ${gridLines}
        <path d="${smoothPath(dPts)}" fill="none" stroke="#c95c4e" stroke-width="2.2" />
        <path d="${smoothPath(rPts)}" fill="none" stroke="#5ea86d" stroke-width="2.2" />
        ${dots(dPts, "#c95c4e")}
        ${dots(rPts, "#5ea86d")}
        ${labels}
      </svg>
    `;
  }

  // ===== Render Tab: Overview =====
  function renderOverview(matchup) {
    const rad = getTeamHeroes("radiant");
    const dire = getTeamHeroes("dire");
    const axesRows = K.AXES.map(ax => {
      const rv = matchup.radiant.axes[ax.key];
      const dv = matchup.dire.axes[ax.key];
      const rRaw = matchup.radiant.axesRaw[ax.key];
      const dRaw = matchup.dire.axesRaw[ax.key];
      const leadR = rv > dv + 3;
      const leadD = dv > rv + 3;
      return `
        <div class="axis-row">
          <span class="axis-val left ${leadR ? "lead-r" : ""}">${rad.length ? rRaw.toFixed(1) : "–"}</span>
          <div class="axis-track"><div class="axis-bar radiant" style="width:${rv}%"></div></div>
          <span class="axis-label">${ax.label}</span>
          <div class="axis-track"><div class="axis-bar dire" style="width:${dv}%"></div></div>
          <span class="axis-val right ${leadD ? "lead-d" : ""}">${dire.length ? dRaw.toFixed(1) : "–"}</span>
        </div>
      `;
    }).join("");

    const pairHtml = (c, side) => {
      const fromH = A.HERO_BY_NAME.get(c.from);
      const toH = A.HERO_BY_NAME.get(c.to);
      return `
        <div class="pair-item">
          <div class="pair-avatars">
            ${fromH ? `<img class="mini-avatar" src="${fromH.img}" alt="${escapeHtml(c.from)}" />` : ""}
            <span class="pair-arrow">→</span>
            ${toH ? `<img class="mini-avatar" src="${toH.img}" alt="${escapeHtml(c.to)}" />` : ""}
          </div>
          <div>
            <div class="pair-head">
              <span class="${side === "radiant" ? "tag-r" : "tag-d"}">${escapeHtml(c.from)}</span> против ${escapeHtml(c.to)}
            </div>
            <div class="pair-reason">${escapeHtml(c.reason)}</div>
          </div>
        </div>
      `;
    };

    return `
      <div class="grid-overview-top">
        <div class="card">
          <div class="section-head">
            <h2 class="section-title">Сравнение сторон драфта</h2>
          </div>
          <div class="axes-list">${axesRows}</div>
        </div>

        <div class="card timing-wrap">
          <div class="section-head" style="margin-bottom:0">
            <h2 class="section-title">Пики силы по времени</h2>
            <div class="timing-legend">
              <span class="legend-item"><span class="legend-line radiant"></span>Свет</span>
              <span class="legend-item"><span class="legend-line dire"></span>Тьма</span>
            </div>
          </div>
          ${buildTimingChart(matchup.radiant.timing, matchup.dire.timing)}
        </div>
      </div>

      <div class="grid-2">
        <div class="card">
          <div class="section-head">
            <h2 class="section-title">Контрпики Света</h2>
            <span class="section-sub mono">${matchup.radCounters.length}</span>
          </div>
          ${matchup.radCounters.length
            ? `<div class="pair-list">${matchup.radCounters.slice(0, 5).map(c => pairHtml(c, "radiant")).join("")}</div>`
            : `<div class="empty-state">Явных курируемых контрпиков Света пока нет.</div>`}
        </div>

        <div class="card">
          <div class="section-head">
            <h2 class="section-title">Контрпики Тьмы</h2>
            <span class="section-sub mono">${matchup.direCounters.length}</span>
          </div>
          ${matchup.direCounters.length
            ? `<div class="pair-list">${matchup.direCounters.slice(0, 5).map(c => pairHtml(c, "dire")).join("")}</div>`
            : `<div class="empty-state">Явных курируемых контрпиков Тьмы пока нет.</div>`}
        </div>
      </div>

      ${(matchup.plans.radiant.length || matchup.plans.dire.length) ? `
      <div class="grid-2">
        <div class="card">
          <div class="section-head">
            <h2 class="section-title">План на игру: Свет</h2>
          </div>
          <ul class="plan-list">
            ${matchup.plans.radiant.map(p => `<li><span class="plan-dot radiant"></span><span>${escapeHtml(p)}</span></li>`).join("")}
          </ul>
        </div>
        <div class="card">
          <div class="section-head">
            <h2 class="section-title">План на игру: Тьма</h2>
          </div>
          <ul class="plan-list">
            ${matchup.plans.dire.map(p => `<li><span class="plan-dot dire"></span><span>${escapeHtml(p)}</span></li>`).join("")}
          </ul>
        </div>
      </div>` : ""}
    `;
  }

  // ===== Render Tab: Recommendations =====
  function renderRecommendations() {
    const side = state.viewSide;
    const opp = side === "radiant" ? "dire" : "radiant";
    const allyHeroes = getTeamHeroes(side);
    const enemyHeroes = getTeamHeroes(opp);
    const banHeroes = getBanHeroes();
    const allyRoles = side === "radiant" ? state.radRoles : state.direRoles;
    const lpCtx = getLastPickContext(state.radiant.length, state.dire.length);
    const isLpForSide = lpCtx.active && lpCtx.side === side;

    const recs = A.recommendHeroes(allyHeroes, enemyHeroes, banHeroes, {
      roleFilter: state.roleFilter,
      bracket: state.bracket,
      limit: 10,
      allyRoles,
      isLastPick: isLpForSide && state.roleFilter !== "all"
    });

    const isFull = allyHeroes.length >= 5;
    const sideLabel = side === "radiant" ? "Света" : "Тьмы";
    const lpSuggestedRole = isLpForSide
      ? A.pickLastPickRole(A.assignPositions(allyHeroes, allyRoles), state.lastPickRoleOverride).role
      : 0;

    const posFilters = [
      { id: "all", label: "Все позиции" },
      { id: "1", label: "Керри" },
      { id: "2", label: "Мид" },
      { id: "3", label: "Оффлейн" },
      { id: "4", label: "Четверка" },
      { id: "5", label: "Пятерка" }
    ];

    const renderCard = (item, mode) => {
      const reasons = mode === "good" ? item.goodReasons : item.badReasons;
      const fallback = mode === "good"
        ? `Хороший мета-винрейт (${item.wr.toFixed(1)}%) и нейтральная посадка в драфт.`
        : `Низкий винрейт в выбранном срезе (${item.wr.toFixed(1)}%) или слабое соответствие драфту.`;
      const posList = [...item.profile.pos];
      if (state.roleFilter !== "all") {
        const target = Number(state.roleFilter);
        posList.sort((a, b) => (a === target ? -1 : b === target ? 1 : 0));
      }
      const posTxt = posList.map(p => K.POS_LABELS[p]).slice(0, 3).join(", ");
      return `
        <div class="rec-card">
          <img class="rec-portrait" src="${item.hero.img}" alt="${escapeHtml(item.hero.name)}" loading="lazy" />
          <div>
            <div class="rec-top">
              <span class="rec-name">${escapeHtml(item.hero.name)}</span>
              <span class="rec-meta">${posTxt} • WR ${item.wr.toFixed(1)}%</span>
            </div>
            <ul class="rec-reasons">
              ${reasons.length
                ? reasons.map(r => `<li><span class="reason-dot ${r.type === "synergy" ? "synergy" : mode === "good" ? "good" : "bad"}"></span><span>${escapeHtml(r.text)}</span></li>`).join("")
                : `<li><span class="reason-dot ${mode === "good" ? "good" : "bad"}"></span><span>${escapeHtml(fallback)}</span></li>`}
            </ul>
          </div>
          <div class="rec-right">
            <span class="score-badge ${mode === "good" ? "good" : "bad"}">${fmtSigned(item.score)}</span>
            ${!isFull ? `<button type="button" class="pick-btn" data-quick-pick="${item.hero.id}" data-quick-side="${side}">+ В пик</button>` : ""}
          </div>
        </div>
      `;
    };

    return `
      <div class="filter-row">
        <div class="pos-chips">
          ${posFilters.map(f => `<button type="button" class="pos-chip ${state.roleFilter === f.id ? "active" : ""}" data-role-filter="${f.id}">${f.label}</button>`).join("")}
        </div>
        ${lpSuggestedRole && state.roleFilter !== String(lpSuggestedRole)
          ? `<button type="button" class="lp-rec-hint" data-role-filter="${lpSuggestedRole}">Ластпик: ${escapeHtml(K.POS_LABELS[lpSuggestedRole])} →</button>`
          : ""}
      </div>

      <div class="grid-2">
        <div class="card">
          <div class="section-head">
            <h2 class="section-title">Хорошо подойдут</h2>
          </div>
          <div class="rec-list">${recs.good.map(r => renderCard(r, "good")).join("")}</div>
        </div>

        <div class="card">
          <div class="section-head">
            <h2 class="section-title">Плохо подойдут</h2>
          </div>
          <div class="rec-list">${recs.bad.map(r => renderCard(r, "bad")).join("")}</div>
        </div>
      </div>
    `;
  }

  // ===== Render Tab: Strengths & Weaknesses (compact, low-noise layout) =====
  function renderStrengths(matchup) {
    const levelRank = { high: 0, mid: 1, low: 2 };
    const sortByLevel = arr => [...arr].sort((a, b) => (levelRank[a.level] ?? 1) - (levelRank[b.level] ?? 1));

    const renderColumn = (title, dotClass, analysis) => {
      if (analysis.count === 0) {
        return `
          <div class="card sw-card">
            <div class="sw-col-head">
              <h2 class="section-title sw-col-title"><span class="team-dot ${dotClass}"></span>${title}</h2>
            </div>
            <div class="sw-empty-inline">Добавьте героев, чтобы увидеть разбор драфта.</div>
          </div>
        `;
      }

      const roleLine = [1, 2, 3, 4, 5].map(pos => {
        const covered = analysis.posInfo.covered.has(pos);
        const warn = covered ? "" : `<span class="sw-role-warn" aria-hidden="true">!</span>`;
        return `<span class="sw-role ${covered ? "covered" : "missing"}" title="${covered ? "Роль закрыта" : "Роль не закрыта"}">${pos} ${K.POS_LABELS[pos]}${warn}</span>`;
      }).join("");

      const topStrengths = sortByLevel(analysis.strengths).slice(0, 4);
      const topWeaknesses = sortByLevel(analysis.weaknesses).slice(0, 4);
      const topSynergies = analysis.synergies.slice(0, 3);

      return `
        <div class="card sw-card">
          <div class="sw-col-head">
            <h2 class="section-title sw-col-title"><span class="team-dot ${dotClass}"></span>${title}</h2>
          </div>

          <div class="sw-roles-inline">${roleLine}</div>

          <div class="sw-section">
            <div class="sw-sec-head">
              <span class="sw-sec-label">Сильные стороны</span>
              <span class="sw-sec-count mono">${topStrengths.length}</span>
            </div>
            ${topStrengths.length
              ? `<ul class="sw-rows">${topStrengths.map(s => `
                  <li class="sw-row">
                    <span class="sw-dot strength"></span>
                    <div class="sw-row-body">
                      <span class="sw-row-title">${escapeHtml(s.title)}</span>
                      <span class="sw-row-detail">${escapeHtml(s.detail)}</span>
                    </div>
                  </li>
                `).join("")}</ul>`
              : `<div class="sw-empty-inline">Добавьте больше героев для оценки.</div>`}
          </div>

          <div class="sw-section">
            <div class="sw-sec-head">
              <span class="sw-sec-label">Слабые стороны</span>
              <span class="sw-sec-count mono">${topWeaknesses.length}</span>
            </div>
            ${topWeaknesses.length
              ? `<ul class="sw-rows">${topWeaknesses.map(w => `
                  <li class="sw-row ${w.level === "high" ? "critical" : ""}">
                    <span class="sw-dot weakness"></span>
                    <div class="sw-row-body">
                      <span class="sw-row-title">${escapeHtml(w.title)}${w.level === "high" ? ` <span class="sw-crit-dot" title="Важный риск">•</span>` : ""}</span>
                      <span class="sw-row-detail">${escapeHtml(w.detail)}</span>
                    </div>
                  </li>
                `).join("")}</ul>`
              : `<div class="sw-empty-inline">Критичных пробелов не найдено.</div>`}
          </div>

          <div class="sw-section">
            <div class="sw-sec-head">
              <span class="sw-sec-label">Синергии</span>
              <span class="sw-sec-count mono">${topSynergies.length}</span>
            </div>
            ${topSynergies.length
              ? `<div class="sw-syn-rows">${topSynergies.map(s => {
                  const ha = A.HERO_BY_NAME.get(s.a);
                  const hb = A.HERO_BY_NAME.get(s.b);
                  return `
                    <div class="sw-syn-row">
                      <div class="sw-syn-icons">
                        ${ha ? `<img src="${ha.img}" alt="${escapeHtml(s.a)}" loading="lazy" />` : ""}
                        ${hb ? `<img src="${hb.img}" alt="${escapeHtml(s.b)}" loading="lazy" />` : ""}
                      </div>
                      <div class="sw-syn-text">
                        <span class="sw-syn-names">${escapeHtml(s.a)} + ${escapeHtml(s.b)}</span>
                        <span class="sw-syn-reason">${escapeHtml(s.reason)}</span>
                      </div>
                    </div>
                  `;
                }).join("")}</div>`
              : `<div class="sw-empty-inline">Явных комбо внутри команды нет.</div>`}
          </div>
        </div>
      `;
    };

    return `
      <div class="grid-2 sw-grid">
        ${renderColumn("Свет (Radiant)", "radiant", matchup.radiant)}
        ${renderColumn("Тьма (Dire)", "dire", matchup.dire)}
      </div>
    `;
  }

  // ===== Render Tab: Item Advice =====
  function renderItems() {
    const side = state.viewSide;
    const opp = side === "radiant" ? "dire" : "radiant";
    const enemyTeam = getTeamHeroes(opp);
    const sideLabel = side === "radiant" ? "Света" : "Тьмы";
    const oppLabel = opp === "radiant" ? "Света" : "Тьмы";

    if (enemyTeam.length === 0) {
      return `<div class="empty-state">Добавьте героев в команду ${oppLabel}, чтобы получить советы по предметам для ${sideLabel}.</div>`;
    }

    const advice = A.getItemAdvice(enemyTeam);
    const prioLabel = { must: "Обязательно", team: "На команду", sit: "Ситуативно" };

    return `
      <div class="card">
        <div class="section-head">
          <h2 class="section-title">Приоритетные командные предметы для ${sideLabel}</h2>
          <span class="section-sub">Против состава ${oppLabel}</span>
        </div>
        ${advice.teamItems.length
          ? `<div class="team-items-grid">
              ${advice.teamItems.map(entry => `
                <div class="team-item-card">
                  <img class="item-icon" src="${entry.item.img}" alt="${escapeHtml(entry.item.name)}" loading="lazy" />
                  <div class="item-info">
                    <span class="item-name">${escapeHtml(entry.item.name)}</span>
                    <span class="item-against" title="Против: ${escapeHtml(entry.against.join(", "))}">Против: ${escapeHtml(entry.against.join(", "))}</span>
                  </div>
                </div>
              `).join("")}
            </div>`
          : `<div class="empty-state">Добавьте больше героев противника для сводных рекомендаций на команду.</div>`}
      </div>

      <div class="enemy-items-list">
        ${advice.perHero.map(block => `
          <div class="enemy-item-block">
            <div class="enemy-head">
              <img class="enemy-portrait" src="${block.enemy.img}" alt="${escapeHtml(block.enemy.name)}" loading="lazy" />
              <div>
                <div class="enemy-name">Против ${escapeHtml(block.enemy.name)}</div>
                <div class="section-sub">Рекомендуемые контр-предметы</div>
              </div>
              <div class="threat-tags">
                ${block.threats.map(t => `<span class="threat-tag">${escapeHtml(t)}</span>`).join("")}
              </div>
            </div>

            ${block.items.length
              ? `<div class="enemy-recs-grid">
                  ${block.items.map(it => `
                    <div class="counter-item-row">
                      <img class="item-icon-sm" src="${it.img}" alt="${escapeHtml(it.name)}" loading="lazy" />
                      <div style="min-width:0">
                        <div class="ci-top">
                          <span class="item-name">${escapeHtml(it.name)}</span>
                          <span class="prio-tag ${it.prio}">${prioLabel[it.prio]}</span>
                        </div>
                        <div class="ci-why">${escapeHtml(it.why)}</div>
                        <div class="ci-who">Кто собирает: ${escapeHtml(it.who)}</div>
                      </div>
                    </div>
                  `).join("")}
                </div>`
              : `<div class="empty-state">Специфичных контр-предметов не требуется — берите базовую сборку.</div>`}
          </div>
        `).join("")}
      </div>
    `;
  }

  // ===== Master Render =====
  function renderArenaAndTabs() {
    const radiant = getTeamHeroes("radiant");
    const dire = getTeamHeroes("dire");
    const matchup = A.analyzeMatchup(radiant, dire, state.bracket, state.radRoles, state.direRoles);

    el.radMeta.textContent = `${radiant.length}/5 героев`;
    el.direMeta.textContent = `${dire.length}/5 героев`;
    renderTeamSlots(el.radiantSlots, "radiant", matchup.radiant.posInfo);
    renderTeamSlots(el.direSlots, "dire", matchup.dire.posInfo);
    renderBans();

    el.radProb.textContent = `${matchup.radWinProb.toFixed(1)}%`;
    el.direProb.textContent = `${matchup.direWinProb.toFixed(1)}%`;
    el.tugFill.style.width = `${matchup.radWinProb}%`;
    el.verdictTitle.textContent = matchup.verdictTitle;
    el.verdictNote.textContent = matchup.verdictNote;
    renderLastPickBanner(matchup);

    // Показываем переключатель стороны там, где он нужен
    el.sideSwitchWrap.style.visibility =
      state.activeTab === "recommend" || state.activeTab === "items" ? "visible" : "hidden";

    if (state.activeTab === "overview") {
      el.tabContent.innerHTML = renderOverview(matchup);
    } else if (state.activeTab === "recommend") {
      el.tabContent.innerHTML = renderRecommendations();
    } else if (state.activeTab === "strengths") {
      el.tabContent.innerHTML = renderStrengths(matchup);
    } else if (state.activeTab === "items") {
      el.tabContent.innerHTML = renderItems();
    }
  }

  function renderAll() {
    document.querySelectorAll(".target-pill").forEach(b => {
      b.classList.toggle("active", b.dataset.target === state.activeTarget);
    });
    document.querySelectorAll("[data-bracket]").forEach(b => {
      b.classList.toggle("active", b.dataset.bracket === state.bracket);
    });
    document.querySelectorAll("[data-tab]").forEach(b => {
      b.classList.toggle("active", b.dataset.tab === state.activeTab);
    });
    document.querySelectorAll("[data-view-side]").forEach(b => {
      b.classList.toggle("active", b.dataset.viewSide === state.viewSide);
    });
    document.querySelectorAll("[data-attr]").forEach(b => {
      b.classList.toggle("active", b.dataset.attr === state.attrFilter);
    });

    renderHeroGrid();
    renderArenaAndTabs();
    updateSyncUI();
  }

  // ===== Event Listeners =====
  function bindEvents() {
    el.clearBtn.addEventListener("click", clearDraft);

    document.querySelectorAll(".target-pill").forEach(btn => {
      btn.addEventListener("click", () => {
        state.activeTarget = btn.dataset.target;
        renderAll();
      });
    });

    document.querySelectorAll("[data-attr]").forEach(btn => {
      btn.addEventListener("click", () => {
        state.attrFilter = btn.dataset.attr;
        renderHeroGrid();
        document.querySelectorAll("[data-attr]").forEach(b =>
          b.classList.toggle("active", b.dataset.attr === state.attrFilter)
        );
      });
    });

    el.heroSearch.addEventListener("input", e => {
      state.search = e.target.value;
      renderHeroGrid();
    });

    el.heroGrid.addEventListener("click", e => {
      const tile = e.target.closest("[data-pick-id]");
      if (!tile || tile.disabled) return;
      addHero(Number(tile.dataset.pickId));
    });

    document.querySelectorAll("[data-tab]").forEach(btn => {
      btn.addEventListener("click", () => {
        state.activeTab = btn.dataset.tab;
        renderAll();
      });
    });

    document.querySelectorAll("[data-view-side]").forEach(btn => {
      btn.addEventListener("click", () => {
        state.viewSide = btn.dataset.viewSide;
        persistState();
        renderAll();
      });
    });

    // Delegated clicks inside arena (remove / role cycle / target slot / last-pick controls)
    document.querySelector(".arena").addEventListener("click", e => {
      const lpSide = e.target.closest("[data-lp-side]");
      if (lpSide) {
        state.viewSide = lpSide.dataset.lpSide;
        state.lastPickRoleOverride = 0;
        persistState();
        renderAll();
        return;
      }
      const lpRole = e.target.closest("[data-lp-role]");
      if (lpRole) {
        const ctx = getLastPickContext(state.radiant.length, state.dire.length);
        state.lastPickRoleOverride = Number(lpRole.dataset.lpRole) || 0;
        state.lastPickRoleSide = ctx.side;
        renderArenaAndTabs();
        return;
      }
      const lpAll = e.target.closest("[data-lp-all-side]");
      if (lpAll) {
        state.viewSide = lpAll.dataset.lpAllSide;
        state.roleFilter = String(lpAll.dataset.lpAllRole || "all");
        state.activeTab = "recommend";
        persistState();
        renderAll();
        return;
      }
      const lpPick = e.target.closest("[data-quick-pick]");
      if (lpPick) {
        addHero(Number(lpPick.dataset.quickPick), lpPick.dataset.quickSide);
        return;
      }
      const roleBtn = e.target.closest("[data-role-id]");
      if (roleBtn) {
        e.stopPropagation();
        cycleHeroRole(roleBtn.dataset.roleSide, Number(roleBtn.dataset.roleId));
        return;
      }
      const rm = e.target.closest("[data-remove-side]");
      if (rm) {
        e.stopPropagation();
        removeHero(rm.dataset.removeSide, Number(rm.dataset.removeId));
        return;
      }
      const targetBtn = e.target.closest("[data-select-target]");
      if (targetBtn) {
        state.activeTarget = targetBtn.dataset.selectTarget;
        renderAll();
        el.heroSearch.focus();
      }
    });

    // Delegated clicks inside analysis panel (role filter / quick pick)
    el.tabContent.addEventListener("click", e => {
      const rf = e.target.closest("[data-role-filter]");
      if (rf) {
        state.roleFilter = rf.dataset.roleFilter;
        renderArenaAndTabs();
        return;
      }
      const qp = e.target.closest("[data-quick-pick]");
      if (qp) {
        addHero(Number(qp.dataset.quickPick), qp.dataset.quickSide);
      }
    });
  }

  // ===== Timed 3-Minute Screen Scanning via Global Hotkey (every 2s, no second press needed) =====
  let desktopMode = false;
  let lastScreenRev = -1;
  let lastScanning = null;
  let listeningHotkey = false;
  let currentHotkeyLabel = "Ctrl+L";

  function fmtMmSs(sec) {
    const s = Math.max(0, Math.floor(sec || 0));
    return `${Math.floor(s / 60)}:${String(s % 60).padStart(2, "0")}`;
  }

  function applyDesktopStatus(data, silent = false) {
    if (!data || typeof data.revision !== "number") return;
    if (data.hotkey) currentHotkeyLabel = data.hotkey;
    const isScanning = Boolean(data.scanning);
    const rem = Number(data.remainingSec) || 0;

    if (!listeningHotkey && el.hotkeyText) {
      el.hotkeyText.innerHTML = isScanning
        ? `Скан: <span class="mono">${fmtMmSs(rem)}</span>`
        : `Скан: <span class="mono">${escapeHtml(currentHotkeyLabel)}</span>`;
    }
    if (!listeningHotkey && el.hotkeyDot) {
      el.hotkeyDot.className = "sync-dot" + (isScanning ? " online" : "");
    }
    if (lastScanning !== null && isScanning !== lastScanning && !silent) {
      showToast(isScanning ? "Сканирование запущено на 3 минуты (раз в 2 сек)" : "Сканирование завершено");
    }
    lastScanning = isScanning;

    if (data.revision === lastScreenRev) return;
    const isInitial = lastScreenRev === -1;
    lastScreenRev = data.revision;
    if (isInitial && data.revision === 0) return;

    const rIds = Array.isArray(data.radiant) ? data.radiant.filter(id => A.HERO_BY_ID.has(id)).slice(0, 5) : [];
    const dIds = Array.isArray(data.dire) ? data.dire.filter(id => A.HERO_BY_ID.has(id)).slice(0, 5) : [];
    if (rIds.length === 0 && dIds.length === 0) return;

    state.radiant = rIds;
    state.dire = dIds;
    const newRadRoles = {};
    const newDireRoles = {};
    if (Array.isArray(data.radRoles)) {
      rIds.forEach((id, i) => {
        const rv = Number(data.radRoles[i]) || 0;
        if (rv >= 1 && rv <= 5) newRadRoles[id] = rv;
      });
    }
    if (Array.isArray(data.direRoles)) {
      dIds.forEach((id, i) => {
        const rv = Number(data.direRoles[i]) || 0;
        if (rv >= 1 && rv <= 5) newDireRoles[id] = rv;
      });
    }
    state.radRoles = newRadRoles;
    state.direRoles = newDireRoles;
    persistState();
    renderAll();
    syncDraftMatchups(false);
    if (!silent) {
      const rCount = Object.keys(newRadRoles).length + Object.keys(newDireRoles).length;
      showToast(rCount > 0
        ? `С экрана: Свет ${rIds.length}/5 • Тьма ${dIds.length}/5 • Ролей: ${rCount}`
        : `С экрана: Свет ${rIds.length}/5 • Тьма ${dIds.length}/5`);
    }
  }

  function formatHotkeyEvent(e) {
    const ignored = new Set(["Control", "Shift", "Alt", "Meta"]);
    if (ignored.has(e.key)) return null;
    let mods = 0;
    const parts = [];
    if (e.ctrlKey) { mods |= 0x0002; parts.push("Ctrl"); }
    if (e.altKey) { mods |= 0x0001; parts.push("Alt"); }
    if (e.shiftKey) { mods |= 0x0004; parts.push("Shift"); }

    const vk = e.keyCode || 0;
    if (!vk) return null;

    // Require at least one modifier unless it's a function/special key (F1..F12, Insert, Pause, Home, End)
    const isFnOrSpecial = (vk >= 112 && vk <= 123) || [19, 33, 34, 35, 36, 45, 145].includes(vk);
    if (mods === 0 && !isFnOrSpecial) return { invalid: true };

    let keyName = e.code?.startsWith("Key") ? e.code.slice(3)
      : e.code?.startsWith("Digit") ? e.code.slice(5)
      : e.key.length === 1 ? e.key.toUpperCase()
      : e.key;
    parts.push(keyName);
    return { mods, vk, label: parts.join("+") };
  }

  async function initAutoDesktop() {
    if (!window.location.protocol.startsWith("http")) return;
    try {
      const res = await fetch("/api/status", { cache: "no-store" });
      if (!res.ok) return;
      const st = await res.json();
      if (!st || !st.desktop) return;

      desktopMode = true;
      lastScreenRev = st.revision || 0;
      el.hotkeyBtn.hidden = false;
      applyDesktopStatus(st, true);

      // Click hotkey pill to rebind shortcut to any key combination (pauses global poller while recording)
      const setListening = active => {
        listeningHotkey = active;
        fetch(`/api/hotkey-pause?p=${active ? 1 : 0}`, { cache: "no-store" }).catch(() => {});
        if (active) {
          el.hotkeyDot.className = "sync-dot loading";
          el.hotkeyText.textContent = "Нажмите клавиши... (Esc — отмена)";
        } else {
          el.hotkeyDot.className = "sync-dot" + (lastScanning ? " online" : "");
          el.hotkeyText.innerHTML = `Скан: <span class="mono">${escapeHtml(currentHotkeyLabel)}</span>`;
        }
      };

      el.hotkeyBtn.addEventListener("click", () => setListening(!listeningHotkey));

      window.addEventListener("keydown", async e => {
        if (!listeningHotkey) return;
        e.preventDefault();
        e.stopPropagation();

        if (e.key === "Escape") {
          setListening(false);
          return;
        }

        const parsed = formatHotkeyEvent(e);
        if (!parsed) return;
        if (parsed.invalid) {
          showToast("Используйте F1–F12 или сочетание с Ctrl / Alt / Shift");
          return;
        }

        setListening(false);
        try {
          const r = await fetch("/api/hotkey", {
            method: "POST",
            headers: { "Content-Type": "application/json" },
            body: JSON.stringify(parsed)
          });
          if (r.ok) {
            const data = await r.json();
            applyDesktopStatus(data, true);
            showToast(data.message || `Клавиша сохранена: ${parsed.label}`);
          }
        } catch {
          showToast("Не удалось сохранить горячую клавишу");
        }
      }, true);

      // Lightweight revision/countdown poll (NO screenshots triggered by browser!)
      setInterval(async () => {
        if (!desktopMode) return;
        try {
          const r = await fetch("/api/detected", { cache: "no-store" });
          if (r.ok) applyDesktopStatus(await r.json(), false);
        } catch {
          // ignore transient errors
        }
      }, 900);
    } catch {
      // Opened standalone in browser without kiruyhadraft.exe
    }
  }

  bindEvents();
  renderAll();
  syncDraftMatchups(false);
  initAutoDesktop();
})();
