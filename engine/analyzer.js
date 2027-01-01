// Аналитический движок драфта Dota 2

window.DotaAnalyzer = (() => {
  const K = window.DOTA_KNOWLEDGE;
  const ITEMS = window.DOTA_ITEMS;
  const HEROES = window.DOTA_HEROES;

  const HERO_BY_ID = new Map(HEROES.map(h => [h.id, h]));
  const HERO_BY_NAME = new Map(HEROES.map(h => [h.name, h]));

  // Быстрые индексы синергий и контрпиков
  const SYNERGY_MAP = new Map();
  for (const [a, b, w, reason] of K.SYNERGY_PAIRS) {
    if (!SYNERGY_MAP.has(a)) SYNERGY_MAP.set(a, []);
    if (!SYNERGY_MAP.has(b)) SYNERGY_MAP.set(b, []);
    SYNERGY_MAP.get(a).push({ partner: b, weight: w, reason });
    SYNERGY_MAP.get(b).push({ partner: a, weight: w, reason });
  }

  const COUNTERS_MAP = new Map(); // hero -> who it counters
  const COUNTERED_BY_MAP = new Map(); // hero -> who counters it
  for (const [good, bad, w, reason] of K.COUNTER_PAIRS) {
    if (!COUNTERS_MAP.has(good)) COUNTERS_MAP.set(good, []);
    if (!COUNTERED_BY_MAP.has(bad)) COUNTERED_BY_MAP.set(bad, []);
    COUNTERS_MAP.get(good).push({ target: bad, weight: w, reason });
    COUNTERED_BY_MAP.get(bad).push({ counter: good, weight: w, reason });
  }

  // ===== Live OpenDota Matchups Cache =====
  const CACHE_KEY = "dota_matchups_cache_v1";
  const CACHE_TTL = 1000 * 60 * 60 * 24; // 24 часа
  let matchupCache = {};
  const inflight = new Map();

  try {
    const saved = localStorage.getItem(CACHE_KEY);
    if (saved) matchupCache = JSON.parse(saved) || {};
  } catch {
    matchupCache = {};
  }

  function saveCache() {
    try {
      localStorage.setItem(CACHE_KEY, JSON.stringify(matchupCache));
    } catch {
      // ignore quota errors
    }
  }

  async function fetchMatchupsForHero(heroId, force = false) {
    const cached = matchupCache[heroId];
    if (!force && cached && Date.now() - cached.ts < CACHE_TTL) {
      return cached.data;
    }
    if (inflight.has(heroId)) return inflight.get(heroId);

    const p = (async () => {
      try {
        const res = await fetch(`https://api.opendota.com/api/heroes/${heroId}/matchups`);
        if (!res.ok) throw new Error(`HTTP ${res.status}`);
        const rows = await res.json();
        const compact = {};
        for (const r of rows) {
          if (r.games_played >= 20) {
            compact[r.hero_id] = [r.games_played, r.wins];
          }
        }
        matchupCache[heroId] = { ts: Date.now(), data: compact };
        saveCache();
        return compact;
      } catch {
        return null;
      } finally {
        inflight.delete(heroId);
      }
    })();

    inflight.set(heroId, p);
    return p;
  }

  function getCachedMatchupCount() {
    return Object.keys(matchupCache).filter(k => matchupCache[k]?.data).length;
  }

  // Возвращает сглаженное преимущество героя A против B в процентных пунктах (с учетом базовых WR)
  function getOpenDotaAdvantage(heroA, heroB, bracket = "imm") {
    const entryA = matchupCache[heroA.id]?.data;
    const entryB = matchupCache[heroB.id]?.data;
    let rawAdv = null;

    if (entryA && entryA[heroB.id]) {
      const [g, w] = entryA[heroB.id];
      if (g >= 30) {
        const wr = ((w + 10) / (g + 20)) * 100;
        const baseA = getHeroWinrate(heroA, bracket);
        const baseB = getHeroWinrate(heroB, bracket);
        rawAdv = wr - (50 + (baseA - 50) * 0.5 - (baseB - 50) * 0.5);
      }
    } else if (entryB && entryB[heroA.id]) {
      const [g, w] = entryB[heroA.id];
      if (g >= 30) {
        const wrB = ((w + 10) / (g + 20)) * 100;
        const wrA = 100 - wrB;
        const baseA = getHeroWinrate(heroA, bracket);
        const baseB = getHeroWinrate(heroB, bracket);
        rawAdv = wrA - (50 + (baseA - 50) * 0.5 - (baseB - 50) * 0.5);
      }
    }

    if (rawAdv === null) return null;
    return Math.max(-7.5, Math.min(7.5, Math.round(rawAdv * 10) / 10));
  }

  function getHeroWinrate(hero, bracket = "imm") {
    if (!hero) return 50;
    if (bracket === "pub") return hero.pubWr ?? 50;
    if (bracket === "pro") return hero.proWr ?? hero.immWr ?? 50;
    return hero.immWr ?? hero.pubWr ?? 50;
  }

  // ===== Подсчет покрытия ролей 1-5 (с учетом распознанных/ручных позиций) =====
  function assignPositions(heroes, roleOverrides = {}) {
    const used = new Set();
    const assignment = new Array(heroes.length).fill(null);
    const sources = new Array(heroes.length).fill("auto");
    const profiles = heroes.map(h => K.getProfile(h));

    // 1. Сначала закрепляем позиции, считанные с экрана или заданные вручную
    for (let i = 0; i < heroes.length; i++) {
      const ov = roleOverrides ? Number(roleOverrides[heroes[i].id]) : 0;
      if (ov >= 1 && ov <= 5) {
        assignment[i] = ov;
        sources[i] = "verified";
        used.add(ov);
      }
    }

    // 2. Остальных героев распределяем по свободным позициям
    const order = heroes
      .map((_, idx) => idx)
      .filter(idx => assignment[idx] === null)
      .sort((a, b) => profiles[a].pos.length - profiles[b].pos.length);

    for (const idx of order) {
      const prefs = profiles[idx].pos;
      const free = prefs.find(p => !used.has(p));
      if (free) {
        used.add(free);
        assignment[idx] = free;
      } else {
        assignment[idx] = prefs[0];
      }
    }
    return { covered: used, assignment, sources, missing: [1, 2, 3, 4, 5].filter(p => !used.has(p)) };
  }

  function countTag(heroes, tag) {
    let c = 0;
    for (const h of heroes) {
      if (K.getProfile(h).t.includes(tag)) c++;
    }
    return c;
  }

  function heroesWithTag(heroes, tag) {
    return heroes.filter(h => K.getProfile(h).t.includes(tag)).map(h => h.name);
  }

  function hasAnyTag(hero, tags) {
    const t = K.getProfile(hero).t;
    return tags.some(x => t.includes(x));
  }

  // ===== Анализ одной команды =====
  function analyzeTeam(heroes, enemies = [], bracket = "imm", roleOverrides = {}) {
    const n = heroes.length;
    if (n === 0) {
      return {
        count: 0,
        axes: { ctrl: 0, tf: 0, push: 0, early: 0, late: 0, phys: 0, magic: 0, surv: 0 },
        axesRaw: { ctrl: 0, tf: 0, push: 0, early: 0, late: 0, phys: 0, magic: 0, surv: 0 },
        timing: { early: 50, mid: 50, late: 50 },
        strengths: [],
        weaknesses: [],
        synergies: [],
        posInfo: { covered: new Set(), assignment: [], missing: [1, 2, 3, 4, 5] },
        avgWr: 50,
        tags: {},
        balanceScore: 0
      };
    }

    const keys = K.AXES.map(a => a.key);
    const sums = {};
    keys.forEach(k => (sums[k] = 0));

    const tags = {};
    let wrSum = 0;

    for (const h of heroes) {
      const p = K.getProfile(h);
      keys.forEach((k, i) => (sums[k] += p.s[i]));
      for (const t of p.t) {
        if (!tags[t]) tags[t] = [];
        tags[t].push(h.name);
      }
      wrSum += getHeroWinrate(h, bracket);
    }

    // Нормализация к 0..100 с учетом размера команды (полная сила на 5 героях)
    const axes = {};
    const axesRaw = {};
    keys.forEach(k => {
      const avg = sums[k] / n;
      axesRaw[k] = Math.round(avg * 10) / 10;
      axes[k] = Math.round(Math.min(100, (avg / 9.2) * 100));
    });

    // Кривая силы по времени (0-20, 20-35, 35+)
    const earlyVal = axesRaw.early;
    const midVal = (axesRaw.early * 0.35 + axesRaw.tf * 0.35 + axesRaw.push * 0.15 + axesRaw.ctrl * 0.15);
    const lateVal = (axesRaw.late * 0.68 + axesRaw.phys * 0.16 + axesRaw.surv * 0.16);

    const timing = {
      early: Math.round(Math.min(98, Math.max(15, (earlyVal / 9.2) * 100))),
      mid: Math.round(Math.min(98, Math.max(15, (midVal / 9.2) * 100))),
      late: Math.round(Math.min(98, Math.max(15, (lateVal / 9.2) * 100)))
    };

    // Активные синергии внутри команды
    const synergies = [];
    const seenPair = new Set();
    for (let i = 0; i < heroes.length; i++) {
      const list = SYNERGY_MAP.get(heroes[i].name) || [];
      for (const s of list) {
        const j = heroes.findIndex(h => h.name === s.partner);
        if (j > i) {
          const pk = [heroes[i].name, heroes[j].name].sort().join("|");
          if (!seenPair.has(pk)) {
            seenPair.add(pk);
            synergies.push({
              a: heroes[i].name,
              b: heroes[j].name,
              weight: s.weight,
              reason: s.reason
            });
          }
        }
      }
    }
    synergies.sort((a, b) => b.weight - a.weight);

    const posInfo = assignPositions(heroes, roleOverrides);
    const strengths = [];
    const weaknesses = [];

    const topNames = (axisIdx, limit = 2) =>
      [...heroes]
        .sort((a, b) => K.getProfile(b).s[axisIdx] - K.getProfile(a).s[axisIdx])
        .slice(0, limit)
        .map(h => h.name)
        .join(", ");

    // === Сильные стороны ===
    if (n >= 2 && axesRaw.ctrl >= 6.4) {
      strengths.push({
        title: "Сильный контроль",
        detail: `Надежная фиксация целей и цепочка дизейблов (${topNames(0)}).`,
        level: axesRaw.ctrl >= 7.3 ? "high" : "mid"
      });
    }
    if (n >= 2 && axesRaw.tf >= 6.8) {
      strengths.push({
        title: "Мощный тимфайт",
        detail: `Опасные командные ультимейты и драка 5x5 (${topNames(1)}).`,
        level: axesRaw.tf >= 7.8 ? "high" : "mid"
      });
    }
    if (n >= 2 && axesRaw.push >= 6.6) {
      strengths.push({
        title: "Быстрый пуш строений",
        detail: `Высокое давление на вышки после выигранных драк (${topNames(2)}).`,
        level: axesRaw.push >= 7.5 ? "high" : "mid"
      });
    }
    if (n >= 2 && axesRaw.early >= 7.2) {
      strengths.push({
        title: "Сильная ранняя игра и линии",
        detail: `Комфортный темп на первых 15 минутах (${topNames(3)}).`,
        level: "high"
      });
    }
    if (n >= 2 && axesRaw.late >= 7.3) {
      strengths.push({
        title: "Высокий потенциал в лейте",
        detail: `Драфт уверенно масштабируется к 35+ минуте (${topNames(4)}).`,
        level: "high"
      });
    }
    if (n >= 2 && axesRaw.surv >= 7.0) {
      strengths.push({
        title: "Хорошая выживаемость и сейв",
        detail: `Сложно быстро сфокусить и забрать ключевых героев (${topNames(7)}).`,
        level: "mid"
      });
    }
    if (n >= 3 && Math.abs(axesRaw.phys - axesRaw.magic) <= 1.8 && (axesRaw.phys >= 5.2 && axesRaw.magic >= 5.2)) {
      strengths.push({
        title: "Сбалансированный урон",
        detail: "Сочетание физ. и маг. урона усложняет врагу сборку защитных предметов.",
        level: "mid"
      });
    }
    if (tags.bkb_pierce?.length >= 2) {
      strengths.push({
        title: "Контроль сквозь BKB",
        detail: `Способности игнорируют невосприимчивость к магии (${tags.bkb_pierce.slice(0, 3).join(", ")}).`,
        level: "high"
      });
    }
    if (tags.global?.length >= 2) {
      strengths.push({
        title: "Глобальное присутствие",
        detail: `Быстрое подключение к любой драке на карте (${tags.global.join(", ")}).`,
        level: "mid"
      });
    }
    if (tags.roshan?.length >= 2) {
      strengths.push({
        title: "Быстрый Рошан",
        detail: `Легкий контроль Аэгиса в мидгейме (${tags.roshan.slice(0, 3).join(", ")}).`,
        level: "mid"
      });
    }
    if (tags.save?.length >= 2) {
      strengths.push({
        title: "Сильные сейвы",
        detail: `Можно вытаскивать коров из фокуса (${tags.save.slice(0, 3).join(", ")}).`,
        level: "mid"
      });
    }

    // === Слабые стороны ===
    if (n >= 2 && axesRaw.ctrl <= 4.6) {
      weaknesses.push({
        title: "Недостаток контроля",
        detail: "Мало станов и фиксации — мобильные герои соперника будут играть свободно.",
        level: "high"
      });
    }
    if (n >= 3 && axesRaw.push <= 4.5) {
      weaknesses.push({
        title: "Слабый пуш",
        detail: "Сложно быстро ломать вышки и заканчивать игру после выигранного замеса.",
        level: "mid"
      });
    }
    if (n >= 3 && axesRaw.early <= 5.4) {
      weaknesses.push({
        title: "Уязвимая ранняя игра",
        detail: "Риск проиграть линии и потерять карту до выхода коров в предметы.",
        level: axesRaw.early <= 4.7 ? "high" : "mid"
      });
    }
    if (n >= 3 && axesRaw.late <= 5.4) {
      weaknesses.push({
        title: "Слабый лейтгейм",
        detail: "Драфт должен выигрывать до 35 минуты, иначе соперник перескейлит.",
        level: axesRaw.late <= 4.7 ? "high" : "mid"
      });
    }
    if (n >= 3 && !tags.tank?.length && axesRaw.surv <= 5.2) {
      weaknesses.push({
        title: "Нет плотного фронтлайна",
        detail: "Команда хрупкая — сложно принимать инициацию и стоять впереди.",
        level: "high"
      });
    }
    if (n >= 3 && axesRaw.phys - axesRaw.magic >= 2.8) {
      weaknesses.push({
        title: "Перекос в физический урон",
        detail: "Враги легко закроют урон через броню, Crimson Guard, Halberd и Ghost.",
        level: "mid"
      });
    }
    if (n >= 3 && axesRaw.magic - axesRaw.phys >= 2.8) {
      weaknesses.push({
        title: "Перекос в магический урон",
        detail: "Драфт сильно просядет против BKB, Pipe of Insight и Eternal Shroud.",
        level: "high"
      });
    }
    if (n >= 3 && !tags.initiation?.length && !tags.aoe_control?.length) {
      weaknesses.push({
        title: "Нет явной инициации",
        detail: "Трудно первым навязывать выгодные драки и открывать карту.",
        level: "mid"
      });
    }
    if (n >= 3 && (tags.illusions?.length >= 1) && (tags.anti_illusion?.length === 0)) {
      // не слабость самой команды, проверяется относительно врагов ниже
    }
    if (n >= 3 && !tags.save?.length && !tags.heal?.length && axesRaw.surv < 6) {
      weaknesses.push({
        title: "Мало сейвов и лечения",
        detail: "При неудачном заходе сложно спасти фокус-цель от берста.",
        level: "low"
      });
    }
    if (n >= 4 && posInfo.missing.length >= 2) {
      weaknesses.push({
        title: "Конфликт позиций",
        detail: `Не закрыты роли: ${posInfo.missing.map(p => K.POS_LABELS[p]).join(", ")}.`,
        level: "mid"
      });
    }

    // === Уязвимости относительно текущего вражеского драфта ===
    if (enemies.length > 0) {
      const eIllus = enemies.filter(e => K.getProfile(e).t.includes("illusions") || K.getProfile(e).t.includes("summons"));
      if (eIllus.length > 0 && !tags.anti_illusion?.length && !tags.waveclear?.some(() => false)) {
        const wcCount = countTag(heroes, "waveclear");
        if (wcCount <= 1) {
          weaknesses.push({
            title: "Нечем чистить иллюзии и саммонов",
            detail: `Против ${eIllus.map(x => x.name).join(", ")} не хватает массового урона (нужен Mjollnir / Shiva's).`,
            level: "high"
          });
        }
      }
      const eHeal = enemies.filter(e => K.getProfile(e).t.includes("high_regen"));
      if (eHeal.length > 0 && !tags.anti_heal?.length) {
        weaknesses.push({
          title: "Нет встроенного анти-хила",
          detail: `Против ${eHeal.map(x => x.name).join(", ")} потребуются Spirit Vessel / Skadi / Shiva's.`,
          level: eHeal.length >= 2 ? "high" : "mid"
        });
      }
      const eInvis = enemies.filter(e => K.getProfile(e).t.includes("invis"));
      if (eInvis.length > 0 && !tags.anti_invis?.length) {
        weaknesses.push({
          title: "Нет героев против невидимости",
          detail: `Против ${eInvis.map(x => x.name).join(", ")} придется активно тратить золото на Dust и Sentry.`,
          level: eInvis.length >= 2 ? "high" : "low"
        });
      }
      const ePassive = enemies.filter(e => K.getProfile(e).t.includes("passive") && ["Bristleback", "Phantom Assassin", "Spectre", "Timbersaw", "Huskar", "Dragon Knight"].includes(e.name));
      if (ePassive.length > 0 && !tags.break?.length && !tags.anti_passive?.length) {
        weaknesses.push({
          title: "Нет встроенного Break",
          detail: `Против пассивок (${ePassive.map(x => x.name).join(", ")}) стоит запланировать Silver Edge.`,
          level: "mid"
        });
      }
      const eMob = enemies.filter(e => K.getProfile(e).t.includes("mobility") && K.getProfile(e).t.includes("escape"));
      if (eMob.length >= 2 && axesRaw.ctrl < 6.0 && !tags.instant_stun?.length) {
        weaknesses.push({
          title: "Сложно ловить мобильных героев",
          detail: `Против ${eMob.map(x => x.name).join(", ")} не хватает мгновенного контроля или сайленса.`,
          level: "high"
        });
      }
    }

    // Оценка внутреннего баланса команды (0..100)
    let bal = 50;
    bal += synergies.reduce((acc, s) => acc + s.weight * 2.4, 0);
    bal += (axesRaw.ctrl - 5.2) * 2.2;
    bal += (axesRaw.tf - 5.5) * 1.4;
    bal += (axesRaw.push - 5.0) * 1.1;
    bal += (axesRaw.surv - 5.5) * 1.2;
    if (n >= 3 && Math.abs(axesRaw.phys - axesRaw.magic) <= 2.0) bal += 3.5;
    if (n >= 3 && Math.abs(axesRaw.phys - axesRaw.magic) >= 3.2) bal -= 4.0;
    if (n >= 3 && !tags.tank?.length && axesRaw.surv < 5.0) bal -= 4.0;
    if (n >= 4 && posInfo.missing.length >= 2) bal -= posInfo.missing.length * 2.0;

    return {
      count: n,
      axes,
      axesRaw,
      timing,
      strengths: strengths.slice(0, 6),
      weaknesses: weaknesses.slice(0, 6),
      synergies,
      posInfo,
      avgWr: Math.round((wrSum / n) * 10) / 10,
      tags,
      balanceScore: Math.round(Math.max(15, Math.min(95, bal)) * 10) / 10
    };
  }

  // ===== Полный сравнительный анализ 5v5 =====
  function analyzeMatchup(radiant, dire, bracket = "imm", radRoles = {}, direRoles = {}) {
    const radAnalysis = analyzeTeam(radiant, dire, bracket, radRoles);
    const direAnalysis = analyzeTeam(dire, radiant, bracket, direRoles);

    // Прямые контрпики из базы знаний
    const radCounters = [];
    const direCounters = [];
    let curatedCounterDelta = 0;

    for (const r of radiant) {
      const list = COUNTERS_MAP.get(r.name) || [];
      for (const c of list) {
        if (dire.some(d => d.name === c.target)) {
          radCounters.push({ from: r.name, to: c.target, weight: c.weight, reason: c.reason, source: "tactic" });
          curatedCounterDelta += c.weight * 1.35;
        }
      }
    }
    for (const d of dire) {
      const list = COUNTERS_MAP.get(d.name) || [];
      for (const c of list) {
        if (radiant.some(r => r.name === c.target)) {
          direCounters.push({ from: d.name, to: c.target, weight: c.weight, reason: c.reason, source: "tactic" });
          curatedCounterDelta -= c.weight * 1.35;
        }
      }
    }

    radCounters.sort((a, b) => b.weight - a.weight);
    direCounters.sort((a, b) => b.weight - a.weight);

    // Статистические матч-апы из OpenDota (если загружены)
    let liveDelta = 0;
    let livePairs = 0;
    const totalPairs = radiant.length * dire.length;

    for (const r of radiant) {
      for (const d of dire) {
        const adv = getOpenDotaAdvantage(r, d, bracket);
        if (adv !== null) {
          liveDelta += adv;
          livePairs++;
        }
      }
    }
    const avgLiveAdv = livePairs > 0 ? liveDelta / Math.max(1, Math.sqrt(livePairs)) : 0;

    // Разница по компонентам (положительная = лучше для Radiant)
    const balanceDelta = (radAnalysis.balanceScore - direAnalysis.balanceScore) * 0.25;
    const wrDelta = radiant.length && dire.length ? (radAnalysis.avgWr - direAnalysis.avgWr) * 0.9 : 0;
    const timingDelta = radiant.length && dire.length
      ? ((radAnalysis.timing.early - direAnalysis.timing.early) * 0.3 +
         (radAnalysis.timing.mid - direAnalysis.timing.mid) * 0.35 +
         (radAnalysis.timing.late - direAnalysis.timing.late) * 0.35) * 0.08
      : 0;

    // Итоговый сдвиг вероятности победы Света (50% = равный драфт)
    const totalEdge = (curatedCounterDelta * 0.55) + (avgLiveAdv * 0.75) + balanceDelta + wrDelta + timingDelta;
    const radWinProb = Math.round(Math.max(30, Math.min(70, 50 + totalEdge)) * 10) / 10;
    const direWinProb = Math.round((100 - radWinProb) * 10) / 10;
    const edge = Math.round((radWinProb - 50) * 10) / 10;

    let winner = "even";
    let verdictTitle = "Равный драфт";
    let verdictNote = "У обеих сторон сопоставимые шансы — исход решит исполнение на линиях и реализация таймингов.";
    if (radiant.length === 0 && dire.length === 0) {
      verdictTitle = "Добавьте героев для анализа";
      verdictNote = "Выберите героев за Свет и Тьму, чтобы увидеть сравнение драфтов, рекомендации и советы по предметам.";
    } else if (radiant.length === 0 || dire.length === 0) {
      verdictTitle = "Неполный драфт";
      verdictNote = "Добавьте героев в обе команды, чтобы рассчитать преимущество по контрпикам и общему балансу.";
    } else if (edge >= 4.5) {
      winner = "radiant";
      verdictTitle = "Заметное преимущество у Света";
      verdictNote = "Драфт Света сильнее по совокупности контрпиков, синергий и баланса состава.";
    } else if (edge >= 1.6) {
      winner = "radiant";
      verdictTitle = "Небольшое преимущество у Света";
      verdictNote = "Свет выглядит комфортнее по драфту, но Тьма сохраняет рабочие окна для победы.";
    } else if (edge <= -4.5) {
      winner = "dire";
      verdictTitle = "Заметное преимущество у Тьмы";
      verdictNote = "Драфт Тьмы лучше отвечает на ключевые угрозы и увереннее контролирует ход игры.";
    } else if (edge <= -1.6) {
      winner = "dire";
      verdictTitle = "Небольшое преимущество у Тьмы";
      verdictNote = "Тьма немного впереди по драфту — многое решат линии и правильные предметы.";
    }

    // Генерация краткого плана на игру для обеих команд
    const buildPlan = (own, opp, ownCounters, oppName) => {
      if (own.count === 0) return [];
      const points = [];
      if (opp.count > 0) {
        if (own.timing.early - opp.timing.early >= 10) {
          points.push("Реализуйте сильные линии и ранний темп: забирайте внешние вышки и Рошана до 25 минуты.");
        } else if (own.timing.late - opp.timing.late >= 10) {
          points.push("Играйте аккуратно в ранней игре и защищайте вышки — после 35 минуты ваш драфт заметно сильнее.");
        } else if (own.timing.mid - opp.timing.mid >= 8) {
          points.push("Ваш главный пик — мидгейм (20–35 мин). Группируйтесь под ключевые ультимейты и предметы.");
        }
        if (ownCounters.length > 0) {
          const topC = ownCounters[0];
          points.push(`Используйте ключевую связку: ${topC.from} против ${topC.to}.`);
        }
        if (opp.axesRaw.tf >= 7.5 && own.axesRaw.push >= 6.8) {
          points.push(`Избегайте лобовых драк 5x5 против ${oppName} — растягивайте карту сплит-пушем.`);
        } else if (own.axesRaw.tf >= 7.5) {
          points.push("Навязывайте командные драки за объекты (Рошан, вышки), где ваши AoE-ультимейты решают исход.");
        }
        if (own.weaknesses.length > 0) {
          points.push(`Главный риск: ${own.weaknesses[0].title.toLowerCase()}.`);
        }
      }
      return points.slice(0, 3);
    };

    return {
      radiant: radAnalysis,
      dire: direAnalysis,
      radCounters,
      direCounters,
      radWinProb,
      direWinProb,
      edge,
      winner,
      verdictTitle,
      verdictNote,
      livePairs,
      totalPairs,
      breakdown: {
        counters: Math.round((curatedCounterDelta * 0.55) * 10) / 10,
        liveStats: Math.round((avgLiveAdv * 0.75) * 10) / 10,
        balance: Math.round(balanceDelta * 10) / 10,
        meta: Math.round(wrDelta * 10) / 10
      },
      plans: {
        radiant: buildPlan(radAnalysis, direAnalysis, radCounters, "Тьмы"),
        dire: buildPlan(direAnalysis, radAnalysis, direCounters, "Света")
      }
    };
  }

  // ===== Рекомендации героев (хорошо / плохо подходят) =====
  function recommendHeroes(allyTeam, enemyTeam, bans = [], options = {}) {
    const { roleFilter = "all", bracket = "imm", limit = 10, allyRoles = {} } = options;
    const taken = new Set([
      ...allyTeam.map(h => h.id),
      ...enemyTeam.map(h => h.id),
      ...bans.map(h => h.id)
    ]);

    const allyAnalysis = analyzeTeam(allyTeam, enemyTeam, bracket, allyRoles);
    const missingPos = new Set(allyAnalysis.posInfo.missing);

    const needsCtrl = allyTeam.length >= 1 && allyAnalysis.axesRaw.ctrl < 5.5;
    const needsPush = allyTeam.length >= 2 && allyAnalysis.axesRaw.push < 5.2;
    const needsTank = allyTeam.length >= 2 && !allyAnalysis.tags.tank?.length && allyAnalysis.axesRaw.surv < 5.8;
    const needsPhys = allyTeam.length >= 2 && allyAnalysis.axesRaw.magic - allyAnalysis.axesRaw.phys >= 2.2;
    const needsMagic = allyTeam.length >= 2 && allyAnalysis.axesRaw.phys - allyAnalysis.axesRaw.magic >= 2.2;

    const enemyHasIllus = enemyTeam.some(e => hasAnyTag(e, ["illusions", "summons"]));
    const enemyHasHeal = enemyTeam.some(e => hasAnyTag(e, ["high_regen"]));
    const enemyHasInvis = enemyTeam.some(e => hasAnyTag(e, ["invis"]));
    const enemyHasBreakTarget = enemyTeam.some(e => ["Bristleback", "Phantom Assassin", "Spectre", "Timbersaw", "Huskar", "Dragon Knight"].includes(e.name));
    const enemyHasMobile = enemyTeam.filter(e => hasAnyTag(e, ["mobility", "escape"])).length >= 2;
    const enemyHasBkbBackline = enemyTeam.some(e => ["Sniper", "Drow Ranger", "Zeus", "Tinker"].includes(e.name));

    const results = [];

    for (const hero of HEROES) {
      if (taken.has(hero.id)) continue;
      const profile = K.getProfile(hero);
      if (roleFilter !== "all" && !profile.pos.includes(Number(roleFilter))) continue;

      let score = 0;
      const goodReasons = [];
      const badReasons = [];

      // 1. Контрпики против врага (курируемые)
      const cList = COUNTERS_MAP.get(hero.name) || [];
      for (const c of cList) {
        if (enemyTeam.some(e => e.name === c.target)) {
          score += c.weight * 4.2;
          goodReasons.push({ type: "counter", text: `Контрит ${c.target}: ${c.reason}` });
        }
      }

      // 2. Уязвимость к врагам (курируемые)
      const cbList = COUNTERED_BY_MAP.get(hero.name) || [];
      for (const cb of cbList) {
        if (enemyTeam.some(e => e.name === cb.counter)) {
          score -= cb.weight * 4.6;
          badReasons.push({ type: "countered", text: `Контрится ${cb.counter}: ${cb.reason}` });
        }
      }

      // 3. Live OpenDota статистика матч-апов (только в расчёте оценки)
      let odSum = 0;
      let odCount = 0;
      for (const e of enemyTeam) {
        const adv = getOpenDotaAdvantage(hero, e, bracket);
        if (adv !== null) {
          odSum += adv;
          odCount++;
        }
      }
      if (odCount > 0) {
        score += odSum * 1.1;
      }

      // 4. Синергии с союзниками
      const sList = SYNERGY_MAP.get(hero.name) || [];
      for (const s of sList) {
        if (allyTeam.some(a => a.name === s.partner)) {
          score += s.weight * 2.8;
          goodReasons.push({ type: "synergy", text: `Связка с ${s.partner}: ${s.reason}` });
        }
      }

      // 5. Закрытие пробелов драфта
      if (allyTeam.length > 0 && allyTeam.length < 5) {
        const fillsPos = profile.pos.some(p => missingPos.has(p));
        if (fillsPos) {
          score += 2.2;
        } else if (roleFilter === "all") {
          score -= 2.8;
          badReasons.push({ type: "role", text: "Дублирует уже занятые позиции в команде" });
        }
      }

      // Приоритет профильной роли (особенно важно для ластпика)
      if (roleFilter !== "all") {
        const posIdx = profile.pos.indexOf(Number(roleFilter));
        if (posIdx === 0) {
          score += options.isLastPick ? 2.0 : 0.8;
        } else if (posIdx === 1) {
          score += options.isLastPick ? 0.6 : 0.2;
        } else if (posIdx >= 2) {
          score -= options.isLastPick ? 1.4 : 0.4;
        }
      }

      if (needsCtrl && profile.s[0] >= 7) {
        score += 2.6;
        goodReasons.push({ type: "gap", text: "Закрывает нехватку контроля в драфте" });
      }
      if (needsPush && profile.s[2] >= 7) {
        score += 2.0;
        goodReasons.push({ type: "gap", text: "Добавляет необходимый урон по строениям" });
      }
      if (needsTank && profile.t.includes("tank")) {
        score += 2.4;
        goodReasons.push({ type: "gap", text: "Дает команде плотный фронтлайн" });
      }
      if (needsPhys && profile.s[5] >= 8) {
        score += 1.9;
        goodReasons.push({ type: "gap", text: "Балансирует драфт физическим уроном" });
      }
      if (needsMagic && profile.s[6] >= 8) {
        score += 1.9;
        goodReasons.push({ type: "gap", text: "Добавляет недостающий магический урон" });
      }

      // 6. Тактические потребности против состава врага
      if (enemyHasIllus && profile.t.includes("anti_illusion")) {
        score += 2.8;
        if (!goodReasons.some(r => r.text.includes("иллюз"))) {
          goodReasons.push({ type: "gap", text: "Отлично зачищает иллюзии и саммонов врага" });
        }
      }
      if (enemyHasHeal && profile.t.includes("anti_heal")) {
        score += 2.5;
      }
      if (enemyHasInvis && profile.t.includes("anti_invis")) {
        score += 2.2;
      }
      if (enemyHasBreakTarget && profile.t.includes("break")) {
        score += 2.2;
      }
      if (enemyHasMobile && (profile.t.includes("instant_stun") || profile.t.includes("anti_mobility"))) {
        score += 1.8;
      }
      if (enemyHasBkbBackline && profile.t.includes("anti_backline")) {
        score += 2.0;
      }

      // 7. Штрафы за усугубление слабостей
      if (needsCtrl && profile.s[0] <= 2 && enemyHasMobile) {
        score -= 2.2;
        badReasons.push({ type: "gap", text: "Не решает нехватку контроля против мобильных врагов" });
      }
      if (needsTank && profile.t.includes("glass_cannon")) {
        score -= 2.0;
        badReasons.push({ type: "gap", text: "Делает команду еще более хрупкой без фронтлайна" });
      }

      // 8. Мета-винрейт патча (мягкий вклад)
      const wr = getHeroWinrate(hero, bracket);
      score += (wr - 50) * 0.45;

      results.push({
        hero,
        profile,
        wr,
        score: Math.round(score * 10) / 10,
        goodReasons: goodReasons.slice(0, 3),
        badReasons: badReasons.slice(0, 3)
      });
    }

    const good = [...results]
      .sort((a, b) => b.score - a.score)
      .slice(0, limit);

    const bad = [...results]
      .sort((a, b) => a.score - b.score)
      .slice(0, limit);

    return { good, bad };
  }

  // ===== Советы по предметам против конкретных героев =====
  function getItemAdvice(enemyTeam) {
    const perHero = [];
    const aggregate = new Map();

    const prioWeight = { must: 3, team: 2, sit: 1 };

    for (const enemy of enemyTeam) {
      const profile = K.getProfile(enemy);
      const recs = new Map();

      // Сначала индивидуальные правила (высший приоритет)
      const overrides = K.HERO_ITEM_OVERRIDES[enemy.name] || [];
      for (const r of overrides) {
        if (ITEMS[r.key]) {
          recs.set(r.key, { ...ITEMS[r.key], prio: r.prio, who: r.who, why: r.why });
        }
      }

      // Затем правила по тегам механик
      for (const rule of K.TAG_ITEM_RULES) {
        if (profile.t.includes(rule.tag)) {
          for (const r of rule.items) {
            if (!recs.has(r.key) && ITEMS[r.key]) {
              recs.set(r.key, { ...ITEMS[r.key], prio: r.prio, who: r.who, why: r.why });
            }
          }
        }
      }

      const itemsList = [...recs.values()]
        .sort((a, b) => prioWeight[b.prio] - prioWeight[a.prio] || a.cost - b.cost)
        .slice(0, 5);

      for (const it of itemsList) {
        if (!aggregate.has(it.key)) {
          aggregate.set(it.key, {
            item: ITEMS[it.key],
            score: 0,
            against: [],
            prio: it.prio,
            who: it.who
          });
        }
        const entry = aggregate.get(it.key);
        entry.score += prioWeight[it.prio];
        entry.against.push(enemy.name);
        if (prioWeight[it.prio] > prioWeight[entry.prio]) entry.prio = it.prio;
      }

      // Короткий список угроз героя
      const threats = [];
      if (profile.t.includes("invis")) threats.push("Невидимость");
      if (profile.t.includes("illusions")) threats.push("Иллюзии");
      if (profile.t.includes("summons")) threats.push("Саммоны");
      if (profile.t.includes("high_regen")) threats.push("Сильный реген");
      if (profile.t.includes("evasion")) threats.push("Уклонение");
      if (profile.t.includes("bkb_pierce")) threats.push("Контроль сквозь BKB");
      if (profile.t.includes("burst_magic")) threats.push("Маг. прокаст");
      if (profile.t.includes("burst_phys")) threats.push("Физ. бурст");
      if (profile.t.includes("silence")) threats.push("Сайленс");
      if (profile.t.includes("mobility") && profile.t.includes("escape")) threats.push("Мобильность");
      if (profile.t.includes("passive")) threats.push("Сильная пассивка");
      if (profile.t.includes("dispellable_buff")) threats.push("Баффы (снимаются)");
      if (profile.t.includes("armor_red")) threats.push("Минус-броня");
      if (profile.t.includes("save")) threats.push("Сейвы");

      perHero.push({
        enemy,
        threats: threats.slice(0, 4),
        items: itemsList
      });
    }

    const teamItems = [...aggregate.values()]
      .filter(x => x.against.length >= 2 || x.score >= 4)
      .sort((a, b) => b.against.length - a.against.length || b.score - a.score)
      .slice(0, 10);

    return { perHero, teamItems };
  }

  // ===== Определение роли и рекомендация ластпика (4v4 / 4v5) =====
  function pickLastPickRole(posInfo, overrideRole = 0) {
    const missing = Array.isArray(posInfo?.missing) ? posInfo.missing : [];
    const ov = Number(overrideRole) || 0;
    if (ov >= 1 && ov <= 5) {
      return { role: ov, source: "manual", missing };
    }
    if (missing.length === 1) {
      return { role: missing[0], source: "exact", missing };
    }
    if (missing.length > 1) {
      // Если открыто несколько ролей, для ластпика приоритет: мид -> керри -> оффлейн -> 4 -> 5
      const prio = [2, 1, 3, 4, 5];
      const chosen = prio.find(p => missing.includes(p)) || missing[0];
      return { role: chosen, source: "inferred", missing };
    }
    return { role: 2, source: "inferred", missing: [] };
  }

  function getLastPickAdvice(allyTeam, enemyTeam, bans = [], options = {}) {
    const { bracket = "imm", allyRoles = {}, overrideRole = 0, limit = 3 } = options;
    const posInfo = assignPositions(allyTeam, allyRoles);
    const roleMeta = pickLastPickRole(posInfo, overrideRole);
    const recs = recommendHeroes(allyTeam, enemyTeam, bans, {
      roleFilter: String(roleMeta.role),
      bracket,
      limit,
      allyRoles,
      isLastPick: true
    });
    return {
      role: roleMeta.role,
      roleSource: roleMeta.source,
      missingRoles: roleMeta.missing,
      roleLabel: K.POS_LABELS[roleMeta.role] || `Поз. ${roleMeta.role}`,
      top: recs.good,
      avoid: recs.bad
    };
  }

  return {
    HERO_BY_ID,
    HERO_BY_NAME,
    fetchMatchupsForHero,
    getCachedMatchupCount,
    getOpenDotaAdvantage,
    getHeroWinrate,
    assignPositions,
    analyzeTeam,
    analyzeMatchup,
    recommendHeroes,
    pickLastPickRole,
    getLastPickAdvice,
    getItemAdvice
  };
})();
