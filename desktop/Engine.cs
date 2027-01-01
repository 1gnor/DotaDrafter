using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace KiruyhaDraft
{
    public class HeroData
    {
        public int id;
        public string slug;
        public string name;
        public string attr;
        public string attackType;
        public List<string> roles;
        public string img;
        public string icon;
        public double pubWr;
        public double immWr;
        public double proWr;
    }

    public class ItemData
    {
        public string key;
        public string name;
        public int cost;
        public string img;
    }

    public class HeroProfile
    {
        public List<int> pos = new List<int>();
        public List<double> s = new List<double>();
        public List<string> t = new List<string>();
        public List<string> ru = new List<string>();
    }

    public class SynergyEntry
    {
        public string a;
        public string b;
        public double w;
        public string reason;
    }

    public class CounterEntry
    {
        public string from;
        public string to;
        public double w;
        public string reason;
    }

    public class ItemRuleSpec
    {
        public string key;
        public string prio;
        public string who;
        public string why;
    }

    public class TagItemRule
    {
        public string tag;
        public List<ItemRuleSpec> items;
    }

    public class AxisDef
    {
        public string key;
        public string label;
    }

    public class PositionInfo
    {
        public HashSet<int> Covered = new HashSet<int>();
        public List<int> Assignment = new List<int>();
        public List<string> Sources = new List<string>();
        public List<int> Missing = new List<int>();
    }

    public class InsightItem
    {
        public string Title;
        public string Detail;
        public string Level; // high | mid | low
    }

    public class TeamAnalysis
    {
        public int Count;
        public Dictionary<string, double> Axes = new Dictionary<string, double>();
        public Dictionary<string, double> AxesRaw = new Dictionary<string, double>();
        public double EarlyTiming = 50;
        public double MidTiming = 50;
        public double LateTiming = 50;
        public List<InsightItem> Strengths = new List<InsightItem>();
        public List<InsightItem> Weaknesses = new List<InsightItem>();
        public List<SynergyEntry> Synergies = new List<SynergyEntry>();
        public PositionInfo PosInfo = new PositionInfo();
        public double AvgWr = 50;
        public Dictionary<string, List<string>> Tags = new Dictionary<string, List<string>>();
        public double BalanceScore = 0;
    }

    public class MatchupAnalysis
    {
        public TeamAnalysis Radiant;
        public TeamAnalysis Dire;
        public List<CounterEntry> RadCounters = new List<CounterEntry>();
        public List<CounterEntry> DireCounters = new List<CounterEntry>();
        public double RadWinProb = 50;
        public double DireWinProb = 50;
        public double Edge = 0;
        public string VerdictTitle = "";
        public string VerdictNote = "";
        public List<string> RadPlan = new List<string>();
        public List<string> DirePlan = new List<string>();
    }

    public class ReasonEntry
    {
        public string Type; // counter | countered | synergy | gap | role
        public string Text;
    }

    public class HeroRecommendation
    {
        public HeroData Hero;
        public HeroProfile Profile;
        public double Wr;
        public double Score;
        public List<ReasonEntry> GoodReasons = new List<ReasonEntry>();
        public List<ReasonEntry> BadReasons = new List<ReasonEntry>();
    }

    public class RecommendationSet
    {
        public List<HeroRecommendation> Good = new List<HeroRecommendation>();
        public List<HeroRecommendation> Bad = new List<HeroRecommendation>();
    }

    public class LastPickRoleMeta
    {
        public int Role;
        public string Source; // exact | manual | inferred
        public string Label;
        public List<int> Missing = new List<int>();
    }

    public class LastPickAdvice
    {
        public LastPickRoleMeta RoleMeta;
        public List<HeroRecommendation> Top = new List<HeroRecommendation>();
    }

    public class CounterItemEntry
    {
        public ItemData Item;
        public string Prio; // must | team | sit
        public string Who;
        public string Why;
    }

    public class TeamItemEntry
    {
        public ItemData Item;
        public int Score;
        public List<string> Against = new List<string>();
        public string Prio;
        public string Who;
    }

    public class EnemyItemBlock
    {
        public HeroData Enemy;
        public List<string> Threats = new List<string>();
        public List<CounterItemEntry> Items = new List<CounterItemEntry>();
    }

    public class ItemAdvice
    {
        public List<TeamItemEntry> TeamItems = new List<TeamItemEntry>();
        public List<EnemyItemBlock> PerHero = new List<EnemyItemBlock>();
    }

    public class LaneMatchup
    {
        public string Name;      // Топ / Мид / Бот
        public string Subtitle;  // Сложная Света / Лёгкая Тьмы
        public List<HeroData> RadHeroes = new List<HeroData>();
        public List<HeroData> DireHeroes = new List<HeroData>();
        public double Edge;      // >0 Radiant favored, <0 Dire favored
        public string Verdict;
        public string Note;
    }

    public class MatchupCacheEntry
    {
        public long ts;
        public Dictionary<string, int[]> data;
    }

    public class DraftEngine
    {
        public List<HeroData> Heroes = new List<HeroData>();
        public Dictionary<int, HeroData> HeroById = new Dictionary<int, HeroData>();
        public Dictionary<string, HeroData> HeroByName = new Dictionary<string, HeroData>();
        public Dictionary<string, ItemData> Items = new Dictionary<string, ItemData>();
        public Dictionary<string, HeroProfile> Profiles = new Dictionary<string, HeroProfile>();
        public List<SynergyEntry> Synergies = new List<SynergyEntry>();
        public List<CounterEntry> Counters = new List<CounterEntry>();
        public List<TagItemRule> TagItemRules = new List<TagItemRule>();
        public Dictionary<string, List<ItemRuleSpec>> HeroItemOverrides = new Dictionary<string, List<ItemRuleSpec>>();
        public List<AxisDef> Axes = new List<AxisDef>();
        public Dictionary<int, string> PosLabels = new Dictionary<int, string>();

        private Dictionary<string, List<SynergyEntry>> synergyMap = new Dictionary<string, List<SynergyEntry>>();
        private Dictionary<string, List<CounterEntry>> countersMap = new Dictionary<string, List<CounterEntry>>();
        private Dictionary<string, List<CounterEntry>> counteredByMap = new Dictionary<string, List<CounterEntry>>();

        private readonly object cacheLock = new object();
        private Dictionary<int, MatchupCacheEntry> matchupCache = new Dictionary<int, MatchupCacheEntry>();
        private HashSet<int> inflight = new HashSet<int>();
        private string cacheFilePath;
        private string wrCacheFilePath;
        private const long CacheTtlMs = 1000L * 60 * 60 * 24;
        private const long WrCacheTtlMs = 1000L * 60 * 60 * 24 * 3; // 3 days

        private static readonly HashSet<string> BreakTargets = new HashSet<string> {
            "Bristleback", "Phantom Assassin", "Spectre", "Timbersaw", "Huskar", "Dragon Knight"
        };
        private static readonly HashSet<string> BacklineTargets = new HashSet<string> {
            "Sniper", "Drow Ranger", "Zeus", "Tinker"
        };

        public event Action MatchupCacheUpdated;

        public DraftEngine(string baseDir)
        {
            string appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "kiruyhadraft");
            try { if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir); } catch { }
            cacheFilePath = Path.Combine(appDir, "matchups.json");
            wrCacheFilePath = Path.Combine(appDir, "hero_wr_cache.json");

            LoadData(baseDir);
            LoadMetaWinratesCache();
            LoadMatchupCache();
            SyncMetaWinratesAsync();
        }

        private void LoadData(string baseDir)
        {
            string json = null;
            string diskPath = Path.Combine(baseDir, "data", "native_data.json");
            if (File.Exists(diskPath)) json = File.ReadAllText(diskPath, Encoding.UTF8);
            else json = EmbeddedAssets.GetText("data/native_data.json");
            if (string.IsNullOrEmpty(json)) return;
            json = json.TrimStart('\uFEFF', ' ', '\t', '\r', '\n');

            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 20 * 1024 * 1024;
            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(json);

            // Heroes
            System.Collections.ArrayList hArr = root["heroes"] as System.Collections.ArrayList;
            if (hArr != null)
            {
                foreach (object o in hArr)
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    HeroData h = new HeroData();
                    h.id = Convert.ToInt32(d["id"]);
                    h.slug = Convert.ToString(d["slug"]);
                    h.name = Convert.ToString(d["name"]);
                    h.attr = Convert.ToString(d["attr"]);
                    h.attackType = d.ContainsKey("attackType") ? Convert.ToString(d["attackType"]) : "";
                    h.img = Convert.ToString(d["img"]);
                    h.icon = d.ContainsKey("icon") ? Convert.ToString(d["icon"]) : "";
                    h.pubWr = d.ContainsKey("pubWr") ? Convert.ToDouble(d["pubWr"]) : 50;
                    h.immWr = d.ContainsKey("immWr") ? Convert.ToDouble(d["immWr"]) : h.pubWr;
                    h.proWr = d.ContainsKey("proWr") ? Convert.ToDouble(d["proWr"]) : h.immWr;
                    h.roles = ToStringList(d.ContainsKey("roles") ? d["roles"] : null);
                    Heroes.Add(h);
                    HeroById[h.id] = h;
                    HeroByName[h.name] = h;
                }
            }

            // Items
            Dictionary<string, object> iDict = root["items"] as Dictionary<string, object>;
            if (iDict != null)
            {
                foreach (KeyValuePair<string, object> kv in iDict)
                {
                    Dictionary<string, object> d = kv.Value as Dictionary<string, object>;
                    ItemData it = new ItemData();
                    it.key = Convert.ToString(d["key"]);
                    it.name = Convert.ToString(d["name"]);
                    it.cost = d.ContainsKey("cost") ? Convert.ToInt32(d["cost"]) : 0;
                    it.img = Convert.ToString(d["img"]);
                    Items[kv.Key] = it;
                }
            }

            // Profiles
            Dictionary<string, object> pDict = root["profiles"] as Dictionary<string, object>;
            if (pDict != null)
            {
                foreach (KeyValuePair<string, object> kv in pDict)
                {
                    Dictionary<string, object> d = kv.Value as Dictionary<string, object>;
                    HeroProfile hp = new HeroProfile();
                    hp.pos = ToIntList(d.ContainsKey("pos") ? d["pos"] : null);
                    hp.s = ToDoubleList(d.ContainsKey("s") ? d["s"] : null);
                    hp.t = ToStringList(d.ContainsKey("t") ? d["t"] : null);
                    hp.ru = ToStringList(d.ContainsKey("ru") ? d["ru"] : null);
                    Profiles[kv.Key] = hp;
                }
            }

            // Synergies
            System.Collections.ArrayList sArr = root["synergies"] as System.Collections.ArrayList;
            if (sArr != null)
            {
                foreach (object o in sArr)
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    SynergyEntry se = new SynergyEntry();
                    se.a = Convert.ToString(d["a"]);
                    se.b = Convert.ToString(d["b"]);
                    se.w = Convert.ToDouble(d["w"]);
                    se.reason = Convert.ToString(d["reason"]);
                    Synergies.Add(se);
                    AddToDictList(synergyMap, se.a, se);
                    AddToDictList(synergyMap, se.b, new SynergyEntry { a = se.b, b = se.a, w = se.w, reason = se.reason });
                }
            }

            // Counters
            System.Collections.ArrayList cArr = root["counters"] as System.Collections.ArrayList;
            if (cArr != null)
            {
                foreach (object o in cArr)
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    CounterEntry ce = new CounterEntry();
                    ce.from = Convert.ToString(d["from"]);
                    ce.to = Convert.ToString(d["to"]);
                    ce.w = Convert.ToDouble(d["w"]);
                    ce.reason = Convert.ToString(d["reason"]);
                    Counters.Add(ce);
                    AddToDictList(countersMap, ce.from, ce);
                    AddToDictList(counteredByMap, ce.to, ce);
                }
            }

            // Tag item rules
            System.Collections.ArrayList trArr = root["tagItemRules"] as System.Collections.ArrayList;
            if (trArr != null)
            {
                foreach (object o in trArr)
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    TagItemRule r = new TagItemRule();
                    r.tag = Convert.ToString(d["tag"]);
                    r.items = ToItemRuleList(d.ContainsKey("items") ? d["items"] : null);
                    TagItemRules.Add(r);
                }
            }

            // Hero item overrides
            Dictionary<string, object> ovDict = root["heroItemOverrides"] as Dictionary<string, object>;
            if (ovDict != null)
            {
                foreach (KeyValuePair<string, object> kv in ovDict)
                {
                    HeroItemOverrides[kv.Key] = ToItemRuleList(kv.Value);
                }
            }

            // Axes
            System.Collections.ArrayList axArr = root["axes"] as System.Collections.ArrayList;
            if (axArr != null)
            {
                foreach (object o in axArr)
                {
                    Dictionary<string, object> d = o as Dictionary<string, object>;
                    Axes.Add(new AxisDef { key = Convert.ToString(d["key"]), label = Convert.ToString(d["label"]) });
                }
            }

            // Pos labels
            Dictionary<string, object> plDict = root["posLabels"] as Dictionary<string, object>;
            if (plDict != null)
            {
                foreach (KeyValuePair<string, object> kv in plDict)
                {
                    int k;
                    if (int.TryParse(kv.Key, out k)) PosLabels[k] = Convert.ToString(kv.Value);
                }
            }
            if (!PosLabels.ContainsKey(1)) PosLabels[1] = "Керри";
            if (!PosLabels.ContainsKey(2)) PosLabels[2] = "Мид";
            if (!PosLabels.ContainsKey(3)) PosLabels[3] = "Оффлейн";
            if (!PosLabels.ContainsKey(4)) PosLabels[4] = "Четверка";
            if (!PosLabels.ContainsKey(5)) PosLabels[5] = "Пятерка";
        }

        private static void AddToDictList<T>(Dictionary<string, List<T>> dict, string key, T val)
        {
            List<T> list;
            if (!dict.TryGetValue(key, out list))
            {
                list = new List<T>();
                dict[key] = list;
            }
            list.Add(val);
        }

        private static List<string> ToStringList(object obj)
        {
            List<string> res = new List<string>();
            System.Collections.ArrayList arr = obj as System.Collections.ArrayList;
            if (arr != null) foreach (object x in arr) res.Add(Convert.ToString(x));
            return res;
        }

        private static List<int> ToIntList(object obj)
        {
            List<int> res = new List<int>();
            System.Collections.ArrayList arr = obj as System.Collections.ArrayList;
            if (arr != null) foreach (object x in arr) res.Add(Convert.ToInt32(x));
            return res;
        }

        private static List<double> ToDoubleList(object obj)
        {
            List<double> res = new List<double>();
            System.Collections.ArrayList arr = obj as System.Collections.ArrayList;
            if (arr != null) foreach (object x in arr) res.Add(Convert.ToDouble(x));
            return res;
        }

        private static List<ItemRuleSpec> ToItemRuleList(object obj)
        {
            List<ItemRuleSpec> res = new List<ItemRuleSpec>();
            System.Collections.ArrayList arr = obj as System.Collections.ArrayList;
            if (arr != null)
            {
                foreach (object x in arr)
                {
                    Dictionary<string, object> d = x as Dictionary<string, object>;
                    if (d == null) continue;
                    res.Add(new ItemRuleSpec
                    {
                        key = Convert.ToString(d["key"]),
                        prio = Convert.ToString(d["prio"]),
                        who = Convert.ToString(d["who"]),
                        why = Convert.ToString(d["why"])
                    });
                }
            }
            return res;
        }

        public HeroProfile GetProfile(HeroData hero)
        {
            HeroProfile hp;
            if (hero != null && Profiles.TryGetValue(hero.name, out hp)) return hp;
            HeroProfile fb = new HeroProfile();
            bool isCarry = hero != null && hero.roles.Contains("Carry");
            bool isSup = hero != null && hero.roles.Contains("Support");
            bool isNuke = hero != null && hero.roles.Contains("Nuker");
            bool isDis = hero != null && hero.roles.Contains("Disabler");
            bool isPush = hero != null && hero.roles.Contains("Pusher");
            bool isDur = hero != null && hero.roles.Contains("Durable");
            if (isCarry) { fb.pos.Add(1); fb.pos.Add(2); }
            else if (isSup) { fb.pos.Add(4); fb.pos.Add(5); }
            else { fb.pos.Add(3); fb.pos.Add(2); }
            fb.s.Add(isDis ? 7 : 4);
            fb.s.Add(isNuke || isDis ? 6 : 4);
            fb.s.Add(isPush ? 8 : 4);
            fb.s.Add(6);
            fb.s.Add(isCarry ? 8 : 5);
            fb.s.Add(isCarry ? 8 : 4);
            fb.s.Add(isNuke ? 7 : 4);
            fb.s.Add(isDur ? 8 : 5);
            if (isDis) fb.t.Add("aoe_control");
            if (isNuke) fb.t.Add("burst_magic");
            if (isDur) fb.t.Add("tank");
            if (isPush) fb.t.Add("early_push");
            return fb;
        }

        public string GetPosLabel(int pos)
        {
            string l;
            return PosLabels.TryGetValue(pos, out l) ? l : ("Поз. " + pos);
        }

        public double GetWinrate(HeroData h)
        {
            if (h == null) return 50;
            return h.immWr > 0 ? h.immWr : (h.pubWr > 0 ? h.pubWr : 50);
        }

        // ===== OpenDota Matchups Background Cache =====
        private static long NowMs()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1)).TotalMilliseconds;
        }

        private void LoadMetaWinratesCache()
        {
            try
            {
                if (!File.Exists(wrCacheFilePath)) return;
                string json = File.ReadAllText(wrCacheFilePath, Encoding.UTF8).TrimStart('\uFEFF');
                JavaScriptSerializer js = new JavaScriptSerializer();
                Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(json);
                if (root == null || !root.ContainsKey("heroes")) return;
                Dictionary<string, object> map = root["heroes"] as Dictionary<string, object>;
                if (map == null) return;
                foreach (var kv in map)
                {
                    int id;
                    if (!int.TryParse(kv.Key, out id)) continue;
                    HeroData h;
                    if (!HeroById.TryGetValue(id, out h)) continue;
                    System.Collections.ArrayList arr = kv.Value as System.Collections.ArrayList;
                    if (arr != null && arr.Count >= 2)
                    {
                        double pw = Convert.ToDouble(arr[0]);
                        double iw = Convert.ToDouble(arr[1]);
                        if (pw >= 30 && pw <= 70) h.pubWr = pw;
                        if (iw >= 30 && iw <= 70) h.immWr = iw;
                    }
                }
            }
            catch { }
        }

        private void SyncMetaWinratesAsync()
        {
            try
            {
                if (File.Exists(wrCacheFilePath))
                {
                    long ageMs = (long)(DateTime.UtcNow - File.GetLastWriteTimeUtc(wrCacheFilePath)).TotalMilliseconds;
                    if (ageMs >= 0 && ageMs < WrCacheTtlMs) return;
                }
            }
            catch { }

            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create("https://api.opendota.com/api/heroStats");
                    req.Proxy = null;
                    req.Timeout = 8000;
                    req.ReadWriteTimeout = 8000;
                    req.UserAgent = "kiruyhadraft/1.0";
                    string body;
                    using (WebResponse resp = req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    {
                        body = sr.ReadToEnd();
                    }
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    js.MaxJsonLength = 10 * 1024 * 1024;
                    System.Collections.ArrayList rows = js.Deserialize<System.Collections.ArrayList>(body);
                    if (rows == null) return;

                    Dictionary<string, double[]> saveMap = new Dictionary<string, double[]>();
                    bool changed = false;
                    foreach (object o in rows)
                    {
                        Dictionary<string, object> r = o as Dictionary<string, object>;
                        if (r == null || !r.ContainsKey("id")) continue;
                        int id = Convert.ToInt32(r["id"]);
                        HeroData h;
                        if (!HeroById.TryGetValue(id, out h)) continue;

                        double pubP = r.ContainsKey("pub_pick") ? Convert.ToDouble(r["pub_pick"]) : 0;
                        double pubW = r.ContainsKey("pub_win") ? Convert.ToDouble(r["pub_win"]) : 0;
                        double pubWr = pubP >= 200 ? Math.Round((pubW / pubP) * 10000.0) / 100.0 : h.pubWr;

                        double immP = r.ContainsKey("7_pick") ? Convert.ToDouble(r["7_pick"]) : 0;
                        double immW = r.ContainsKey("7_win") ? Convert.ToDouble(r["7_win"]) : 0;
                        if (r.ContainsKey("8_pick")) { immP += Convert.ToDouble(r["8_pick"]); immW += Convert.ToDouble(r["8_win"]); }
                        double immWr = immP >= 200 ? Math.Round((immW / immP) * 10000.0) / 100.0 : pubWr;

                        if (pubWr >= 30 && pubWr <= 70) { h.pubWr = pubWr; changed = true; }
                        if (immWr >= 30 && immWr <= 70) { h.immWr = immWr; changed = true; }
                        saveMap[id.ToString()] = new double[] { h.pubWr, h.immWr };
                    }
                    if (changed)
                    {
                        Dictionary<string, object> outObj = new Dictionary<string, object>();
                        outObj["ts"] = NowMs();
                        outObj["heroes"] = saveMap;
                        File.WriteAllText(wrCacheFilePath, js.Serialize(outObj), new UTF8Encoding(false));
                        Action cb = MatchupCacheUpdated;
                        if (cb != null) cb();
                    }
                }
                catch { }
            });
        }

        private void LoadMatchupCache()
        {
            try
            {
                if (!File.Exists(cacheFilePath)) return;
                string json = File.ReadAllText(cacheFilePath, Encoding.UTF8);
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 20 * 1024 * 1024;
                Dictionary<string, MatchupCacheEntry> raw = js.Deserialize<Dictionary<string, MatchupCacheEntry>>(json);
                if (raw == null) return;
                lock (cacheLock)
                {
                    foreach (KeyValuePair<string, MatchupCacheEntry> kv in raw)
                    {
                        int id;
                        if (int.TryParse(kv.Key, out id) && kv.Value != null && kv.Value.data != null)
                            matchupCache[id] = kv.Value;
                    }
                }
            }
            catch { }
        }

        private void SaveMatchupCache()
        {
            try
            {
                Dictionary<string, MatchupCacheEntry> dump = new Dictionary<string, MatchupCacheEntry>();
                lock (cacheLock)
                {
                    foreach (KeyValuePair<int, MatchupCacheEntry> kv in matchupCache)
                        dump[kv.Key.ToString()] = kv.Value;
                }
                JavaScriptSerializer js = new JavaScriptSerializer();
                js.MaxJsonLength = 20 * 1024 * 1024;
                File.WriteAllText(cacheFilePath, js.Serialize(dump), Encoding.UTF8);
            }
            catch { }
        }

        public void SyncMatchupsAsync(List<int> heroIds)
        {
            List<int> toFetch = new List<int>();
            long now = NowMs();
            lock (cacheLock)
            {
                foreach (int id in heroIds.Distinct())
                {
                    MatchupCacheEntry existing;
                    bool fresh = matchupCache.TryGetValue(id, out existing) && (now - existing.ts < CacheTtlMs);
                    if (!fresh && !inflight.Contains(id))
                    {
                        inflight.Add(id);
                        toFetch.Add(id);
                    }
                }
            }
            if (toFetch.Count == 0) return;

            ThreadPool.QueueUserWorkItem(delegate
            {
                bool anyOk = false;
                foreach (int id in toFetch)
                {
                    try
                    {
                        using (WebClient wc = new WebClient())
                        {
                            wc.Headers.Add("User-Agent", "kiruyhadraft/1.0");
                            string body = wc.DownloadString("https://api.opendota.com/api/heroes/" + id + "/matchups");
                            JavaScriptSerializer js = new JavaScriptSerializer();
                            js.MaxJsonLength = 10 * 1024 * 1024;
                            System.Collections.ArrayList rows = js.Deserialize<System.Collections.ArrayList>(body);
                            Dictionary<string, int[]> compact = new Dictionary<string, int[]>();
                            if (rows != null)
                            {
                                foreach (object o in rows)
                                {
                                    Dictionary<string, object> r = o as Dictionary<string, object>;
                                    if (r == null) continue;
                                    int g = Convert.ToInt32(r["games_played"]);
                                    if (g >= 20)
                                    {
                                        compact[Convert.ToString(r["hero_id"])] = new int[] { g, Convert.ToInt32(r["wins"]) };
                                    }
                                }
                            }
                            lock (cacheLock)
                            {
                                matchupCache[id] = new MatchupCacheEntry { ts = NowMs(), data = compact };
                            }
                            anyOk = true;
                        }
                    }
                    catch { }
                    finally
                    {
                        lock (cacheLock) { inflight.Remove(id); }
                    }
                }
                if (anyOk)
                {
                    SaveMatchupCache();
                    Action cb = MatchupCacheUpdated;
                    if (cb != null) cb();
                }
            });
        }

        private double? GetOpenDotaAdvantage(HeroData heroA, HeroData heroB)
        {
            Dictionary<string, int[]> dataA = null, dataB = null;
            lock (cacheLock)
            {
                MatchupCacheEntry eA, eB;
                if (matchupCache.TryGetValue(heroA.id, out eA)) dataA = eA.data;
                if (matchupCache.TryGetValue(heroB.id, out eB)) dataB = eB.data;
            }
            string keyB = heroB.id.ToString();
            string keyA = heroA.id.ToString();
            double? raw = null;

            if (dataA != null && dataA.ContainsKey(keyB))
            {
                int[] gw = dataA[keyB];
                if (gw[0] >= 30)
                {
                    double wr = ((gw[1] + 10.0) / (gw[0] + 20.0)) * 100.0;
                    double baseA = GetWinrate(heroA);
                    double baseB = GetWinrate(heroB);
                    raw = wr - (50.0 + (baseA - 50.0) * 0.5 - (baseB - 50.0) * 0.5);
                }
            }
            else if (dataB != null && dataB.ContainsKey(keyA))
            {
                int[] gw = dataB[keyA];
                if (gw[0] >= 30)
                {
                    double wrB = ((gw[1] + 10.0) / (gw[0] + 20.0)) * 100.0;
                    double wrA = 100.0 - wrB;
                    double baseA = GetWinrate(heroA);
                    double baseB = GetWinrate(heroB);
                    raw = wrA - (50.0 + (baseA - 50.0) * 0.5 - (baseB - 50.0) * 0.5);
                }
            }

            if (!raw.HasValue) return null;
            return Math.Max(-7.5, Math.Min(7.5, Math.Round(raw.Value * 10.0) / 10.0));
        }

        // ===== Role Assignment =====
        public PositionInfo AssignPositions(List<HeroData> heroes, Dictionary<int, int> roleOverrides)
        {
            PositionInfo info = new PositionInfo();
            int n = heroes.Count;
            int[] assign = new int[n];
            string[] src = new string[n];
            for (int i = 0; i < n; i++) src[i] = "auto";

            List<HeroProfile> profs = heroes.Select(h => GetProfile(h)).ToList();

            for (int i = 0; i < n; i++)
            {
                int ov;
                if (roleOverrides != null && roleOverrides.TryGetValue(heroes[i].id, out ov) && ov >= 1 && ov <= 5)
                {
                    assign[i] = ov;
                    src[i] = "verified";
                    info.Covered.Add(ov);
                }
            }

            List<int> order = Enumerable.Range(0, n)
                .Where(i => assign[i] == 0)
                .OrderBy(i => profs[i].pos.Count)
                .ToList();

            foreach (int idx in order)
            {
                List<int> prefs = profs[idx].pos;
                int free = prefs.FirstOrDefault(p => !info.Covered.Contains(p));
                if (free >= 1 && free <= 5)
                {
                    info.Covered.Add(free);
                    assign[idx] = free;
                }
                else
                {
                    assign[idx] = prefs.Count > 0 ? prefs[0] : 1;
                }
            }

            info.Assignment = assign.ToList();
            info.Sources = src.ToList();
            for (int p = 1; p <= 5; p++) if (!info.Covered.Contains(p)) info.Missing.Add(p);
            return info;
        }

        private bool HasAnyTag(HeroData h, params string[] tags)
        {
            HeroProfile p = GetProfile(h);
            foreach (string t in tags) if (p.t.Contains(t)) return true;
            return false;
        }

        private int TagCount(TeamAnalysis ta, string tag)
        {
            List<string> l;
            return ta.Tags.TryGetValue(tag, out l) ? l.Count : 0;
        }

        private List<string> TagNames(TeamAnalysis ta, string tag)
        {
            List<string> l;
            return ta.Tags.TryGetValue(tag, out l) ? l : new List<string>();
        }

        public TeamAnalysis AnalyzeTeam(List<HeroData> heroes, List<HeroData> enemies, Dictionary<int, int> roleOverrides)
        {
            TeamAnalysis ta = new TeamAnalysis();
            int n = heroes.Count;
            ta.Count = n;
            foreach (AxisDef ax in Axes)
            {
                ta.Axes[ax.key] = 0;
                ta.AxesRaw[ax.key] = 0;
            }
            if (n == 0)
            {
                for (int p = 1; p <= 5; p++) ta.PosInfo.Missing.Add(p);
                return ta;
            }

            Dictionary<string, double> sums = new Dictionary<string, double>();
            foreach (AxisDef ax in Axes) sums[ax.key] = 0;
            double wrSum = 0;

            foreach (HeroData h in heroes)
            {
                HeroProfile p = GetProfile(h);
                for (int i = 0; i < Axes.Count && i < p.s.Count; i++) sums[Axes[i].key] += p.s[i];
                foreach (string t in p.t) AddToDictList(ta.Tags, t, h.name);
                wrSum += GetWinrate(h);
            }

            foreach (AxisDef ax in Axes)
            {
                double avg = sums[ax.key] / n;
                ta.AxesRaw[ax.key] = Math.Round(avg * 10.0) / 10.0;
                ta.Axes[ax.key] = Math.Round(Math.Min(100.0, (avg / 9.2) * 100.0));
            }

            double earlyVal = ta.AxesRaw["early"];
            double midVal = ta.AxesRaw["early"] * 0.35 + ta.AxesRaw["tf"] * 0.35 + ta.AxesRaw["push"] * 0.15 + ta.AxesRaw["ctrl"] * 0.15;
            double lateVal = ta.AxesRaw["late"] * 0.68 + ta.AxesRaw["phys"] * 0.16 + ta.AxesRaw["surv"] * 0.16;
            ta.EarlyTiming = Math.Round(Math.Min(98, Math.Max(15, (earlyVal / 9.2) * 100)));
            ta.MidTiming = Math.Round(Math.Min(98, Math.Max(15, (midVal / 9.2) * 100)));
            ta.LateTiming = Math.Round(Math.Min(98, Math.Max(15, (lateVal / 9.2) * 100)));

            // Internal synergies
            HashSet<string> seenPair = new HashSet<string>();
            for (int i = 0; i < heroes.Count; i++)
            {
                List<SynergyEntry> list;
                if (!synergyMap.TryGetValue(heroes[i].name, out list)) continue;
                foreach (SynergyEntry s in list)
                {
                    int j = heroes.FindIndex(h => h.name == s.b);
                    if (j > i)
                    {
                        string pk = string.CompareOrdinal(heroes[i].name, heroes[j].name) < 0
                            ? (heroes[i].name + "|" + heroes[j].name)
                            : (heroes[j].name + "|" + heroes[i].name);
                        if (seenPair.Add(pk))
                        {
                            ta.Synergies.Add(new SynergyEntry { a = heroes[i].name, b = heroes[j].name, w = s.w, reason = s.reason });
                        }
                    }
                }
            }
            ta.Synergies = ta.Synergies.OrderByDescending(x => x.w).ToList();

            ta.PosInfo = AssignPositions(heroes, roleOverrides);
            ta.AvgWr = Math.Round((wrSum / n) * 10.0) / 10.0;

            Func<int, string> topNames = axisIdx =>
                string.Join(", ", heroes.OrderByDescending(h => GetProfile(h).s[axisIdx]).Take(2).Select(h => h.name).ToArray());

            // Strengths
            if (n >= 2 && ta.AxesRaw["ctrl"] >= 6.4)
                ta.Strengths.Add(new InsightItem { Title = "Сильный контроль", Detail = "Надежная фиксация целей и цепочка дизейблов (" + topNames(0) + ").", Level = ta.AxesRaw["ctrl"] >= 7.3 ? "high" : "mid" });
            if (n >= 2 && ta.AxesRaw["tf"] >= 6.8)
                ta.Strengths.Add(new InsightItem { Title = "Мощный тимфайт", Detail = "Опасные командные ультимейты и драка 5x5 (" + topNames(1) + ").", Level = ta.AxesRaw["tf"] >= 7.8 ? "high" : "mid" });
            if (n >= 2 && ta.AxesRaw["push"] >= 6.6)
                ta.Strengths.Add(new InsightItem { Title = "Быстрый пуш строений", Detail = "Высокое давление на вышки после выигранных драк (" + topNames(2) + ").", Level = ta.AxesRaw["push"] >= 7.5 ? "high" : "mid" });
            if (n >= 2 && ta.AxesRaw["early"] >= 7.2)
                ta.Strengths.Add(new InsightItem { Title = "Сильная ранняя игра и линии", Detail = "Комфортный темп на первых 15 минутах (" + topNames(3) + ").", Level = "high" });
            if (n >= 2 && ta.AxesRaw["late"] >= 7.3)
                ta.Strengths.Add(new InsightItem { Title = "Высокий потенциал в лейте", Detail = "Драфт уверенно масштабируется к 35+ минуте (" + topNames(4) + ").", Level = "high" });
            if (n >= 2 && ta.AxesRaw["surv"] >= 7.0)
                ta.Strengths.Add(new InsightItem { Title = "Хорошая выживаемость и сейв", Detail = "Сложно быстро сфокусить и забрать ключевых героев (" + topNames(7) + ").", Level = "mid" });
            if (n >= 3 && Math.Abs(ta.AxesRaw["phys"] - ta.AxesRaw["magic"]) <= 1.8 && ta.AxesRaw["phys"] >= 5.2 && ta.AxesRaw["magic"] >= 5.2)
                ta.Strengths.Add(new InsightItem { Title = "Сбалансированный урон", Detail = "Сочетание физ. и маг. урона усложняет врагу сборку защитных предметов.", Level = "mid" });
            if (TagCount(ta, "bkb_pierce") >= 2)
                ta.Strengths.Add(new InsightItem { Title = "Контроль сквозь BKB", Detail = "Способности игнорируют невосприимчивость к магии (" + string.Join(", ", TagNames(ta, "bkb_pierce").Take(3).ToArray()) + ").", Level = "high" });
            if (TagCount(ta, "global") >= 2)
                ta.Strengths.Add(new InsightItem { Title = "Глобальное присутствие", Detail = "Быстрое подключение к любой драке на карте (" + string.Join(", ", TagNames(ta, "global").ToArray()) + ").", Level = "mid" });
            if (TagCount(ta, "roshan") >= 2)
                ta.Strengths.Add(new InsightItem { Title = "Быстрый Рошан", Detail = "Легкий контроль Аэгиса в мидгейме (" + string.Join(", ", TagNames(ta, "roshan").Take(3).ToArray()) + ").", Level = "mid" });
            if (TagCount(ta, "save") >= 2)
                ta.Strengths.Add(new InsightItem { Title = "Сильные сейвы", Detail = "Можно вытаскивать коров из фокуса (" + string.Join(", ", TagNames(ta, "save").Take(3).ToArray()) + ").", Level = "mid" });

            // Weaknesses
            if (n >= 2 && ta.AxesRaw["ctrl"] <= 4.6)
                ta.Weaknesses.Add(new InsightItem { Title = "Недостаток контроля", Detail = "Мало станов и фиксации — мобильные герои соперника будут играть свободно.", Level = "high" });
            if (n >= 3 && ta.AxesRaw["push"] <= 4.5)
                ta.Weaknesses.Add(new InsightItem { Title = "Слабый пуш", Detail = "Сложно быстро ломать вышки и заканчивать игру после выигранного замеса.", Level = "mid" });
            if (n >= 3 && ta.AxesRaw["early"] <= 5.4)
                ta.Weaknesses.Add(new InsightItem { Title = "Уязвимая ранняя игра", Detail = "Риск проиграть линии и потерять карту до выхода коров в предметы.", Level = ta.AxesRaw["early"] <= 4.7 ? "high" : "mid" });
            if (n >= 3 && ta.AxesRaw["late"] <= 5.4)
                ta.Weaknesses.Add(new InsightItem { Title = "Слабый лейтгейм", Detail = "Драфт должен выигрывать до 35 минуты, иначе соперник перескейлит.", Level = ta.AxesRaw["late"] <= 4.7 ? "high" : "mid" });
            if (n >= 3 && TagCount(ta, "tank") == 0 && ta.AxesRaw["surv"] <= 5.2)
                ta.Weaknesses.Add(new InsightItem { Title = "Нет плотного фронтлайна", Detail = "Команда хрупкая — сложно принимать инициацию и стоять впереди.", Level = "high" });
            if (n >= 3 && ta.AxesRaw["phys"] - ta.AxesRaw["magic"] >= 2.8)
                ta.Weaknesses.Add(new InsightItem { Title = "Перекос в физический урон", Detail = "Враги легко закроют урон через броню, Crimson Guard, Halberd и Ghost.", Level = "mid" });
            if (n >= 3 && ta.AxesRaw["magic"] - ta.AxesRaw["phys"] >= 2.8)
                ta.Weaknesses.Add(new InsightItem { Title = "Перекос в магический урон", Detail = "Драфт сильно просядет против BKB, Pipe of Insight и Eternal Shroud.", Level = "high" });
            if (n >= 3 && TagCount(ta, "initiation") == 0 && TagCount(ta, "aoe_control") == 0)
                ta.Weaknesses.Add(new InsightItem { Title = "Нет явной инициации", Detail = "Трудно первым навязывать выгодные драки и открывать карту.", Level = "mid" });
            if (n >= 3 && TagCount(ta, "save") == 0 && TagCount(ta, "heal") == 0 && ta.AxesRaw["surv"] < 6)
                ta.Weaknesses.Add(new InsightItem { Title = "Мало сейвов и лечения", Detail = "При неудачном заходе сложно спасти фокус-цель от берста.", Level = "low" });
            if (n >= 4 && ta.PosInfo.Missing.Count >= 2)
                ta.Weaknesses.Add(new InsightItem { Title = "Конфликт позиций", Detail = "Не закрыты роли: " + string.Join(", ", ta.PosInfo.Missing.Select(p => GetPosLabel(p)).ToArray()) + ".", Level = "mid" });

            if (enemies != null && enemies.Count > 0)
            {
                List<HeroData> eIllus = enemies.Where(e => HasAnyTag(e, "illusions", "summons")).ToList();
                if (eIllus.Count > 0 && TagCount(ta, "anti_illusion") == 0 && TagCount(ta, "waveclear") <= 1)
                    ta.Weaknesses.Add(new InsightItem { Title = "Нечем чистить иллюзии и саммонов", Detail = "Против " + string.Join(", ", eIllus.Select(x => x.name).ToArray()) + " не хватает массового урона (Mjollnir / Shiva's).", Level = "high" });

                List<HeroData> eHeal = enemies.Where(e => HasAnyTag(e, "high_regen")).ToList();
                if (eHeal.Count > 0 && TagCount(ta, "anti_heal") == 0)
                    ta.Weaknesses.Add(new InsightItem { Title = "Нет встроенного анти-хила", Detail = "Против " + string.Join(", ", eHeal.Select(x => x.name).ToArray()) + " потребуются Spirit Vessel / Skadi / Shiva's.", Level = eHeal.Count >= 2 ? "high" : "mid" });

                List<HeroData> eInvis = enemies.Where(e => HasAnyTag(e, "invis")).ToList();
                if (eInvis.Count > 0 && TagCount(ta, "anti_invis") == 0)
                    ta.Weaknesses.Add(new InsightItem { Title = "Нет героев против невидимости", Detail = "Против " + string.Join(", ", eInvis.Select(x => x.name).ToArray()) + " понадобятся Dust и Sentry.", Level = eInvis.Count >= 2 ? "high" : "low" });

                List<HeroData> ePassive = enemies.Where(e => HasAnyTag(e, "passive") && BreakTargets.Contains(e.name)).ToList();
                if (ePassive.Count > 0 && TagCount(ta, "break") == 0 && TagCount(ta, "anti_passive") == 0)
                    ta.Weaknesses.Add(new InsightItem { Title = "Нет встроенного Break", Detail = "Против пассивок (" + string.Join(", ", ePassive.Select(x => x.name).ToArray()) + ") стоит запланировать Silver Edge.", Level = "mid" });

                List<HeroData> eMob = enemies.Where(e => { HeroProfile ep = GetProfile(e); return ep.t.Contains("mobility") && ep.t.Contains("escape"); }).ToList();
                if (eMob.Count >= 2 && ta.AxesRaw["ctrl"] < 6.0 && TagCount(ta, "instant_stun") == 0)
                    ta.Weaknesses.Add(new InsightItem { Title = "Сложно ловить мобильных героев", Detail = "Против " + string.Join(", ", eMob.Select(x => x.name).ToArray()) + " не хватает мгновенного контроля или сайленса.", Level = "high" });
            }

            double bal = 50.0;
            bal += ta.Synergies.Sum(s => s.w * 2.4);
            bal += (ta.AxesRaw["ctrl"] - 5.2) * 2.2;
            bal += (ta.AxesRaw["tf"] - 5.5) * 1.4;
            bal += (ta.AxesRaw["push"] - 5.0) * 1.1;
            bal += (ta.AxesRaw["surv"] - 5.5) * 1.2;
            if (n >= 3 && Math.Abs(ta.AxesRaw["phys"] - ta.AxesRaw["magic"]) <= 2.0) bal += 3.5;
            if (n >= 3 && Math.Abs(ta.AxesRaw["phys"] - ta.AxesRaw["magic"]) >= 3.2) bal -= 4.0;
            if (n >= 3 && TagCount(ta, "tank") == 0 && ta.AxesRaw["surv"] < 5.0) bal -= 4.0;
            if (n >= 4 && ta.PosInfo.Missing.Count >= 2) bal -= ta.PosInfo.Missing.Count * 2.0;
            ta.BalanceScore = Math.Round(Math.Max(15, Math.Min(95, bal)) * 10.0) / 10.0;

            return ta;
        }

        public MatchupAnalysis AnalyzeMatchup(List<HeroData> radiant, List<HeroData> dire, Dictionary<int, int> radRoles, Dictionary<int, int> direRoles)
        {
            MatchupAnalysis res = new MatchupAnalysis();
            res.Radiant = AnalyzeTeam(radiant, dire, radRoles);
            res.Dire = AnalyzeTeam(dire, radiant, direRoles);

            double curatedDelta = 0;
            foreach (HeroData r in radiant)
            {
                List<CounterEntry> list;
                if (!countersMap.TryGetValue(r.name, out list)) continue;
                foreach (CounterEntry c in list)
                {
                    if (dire.Any(d => d.name == c.to))
                    {
                        res.RadCounters.Add(c);
                        curatedDelta += c.w * 1.35;
                    }
                }
            }
            foreach (HeroData d in dire)
            {
                List<CounterEntry> list;
                if (!countersMap.TryGetValue(d.name, out list)) continue;
                foreach (CounterEntry c in list)
                {
                    if (radiant.Any(r => r.name == c.to))
                    {
                        res.DireCounters.Add(c);
                        curatedDelta -= c.w * 1.35;
                    }
                }
            }
            res.RadCounters = res.RadCounters.OrderByDescending(x => x.w).ToList();
            res.DireCounters = res.DireCounters.OrderByDescending(x => x.w).ToList();

            double liveDelta = 0;
            int livePairs = 0;
            foreach (HeroData r in radiant)
            {
                foreach (HeroData d in dire)
                {
                    double? adv = GetOpenDotaAdvantage(r, d);
                    if (adv.HasValue) { liveDelta += adv.Value; livePairs++; }
                }
            }
            double avgLive = livePairs > 0 ? liveDelta / Math.Max(1.0, Math.Sqrt(livePairs)) : 0;

            double balanceDelta = (res.Radiant.BalanceScore - res.Dire.BalanceScore) * 0.25;
            double wrDelta = (radiant.Count > 0 && dire.Count > 0) ? (res.Radiant.AvgWr - res.Dire.AvgWr) * 0.9 : 0;
            double timingDelta = (radiant.Count > 0 && dire.Count > 0)
                ? ((res.Radiant.EarlyTiming - res.Dire.EarlyTiming) * 0.3 +
                   (res.Radiant.MidTiming - res.Dire.MidTiming) * 0.35 +
                   (res.Radiant.LateTiming - res.Dire.LateTiming) * 0.35) * 0.08
                : 0;

            double totalEdge = (curatedDelta * 0.55) + (avgLive * 0.75) + balanceDelta + wrDelta + timingDelta;
            res.RadWinProb = Math.Round(Math.Max(30.0, Math.Min(70.0, 50.0 + totalEdge)) * 10.0) / 10.0;
            res.DireWinProb = Math.Round((100.0 - res.RadWinProb) * 10.0) / 10.0;
            res.Edge = Math.Round((res.RadWinProb - 50.0) * 10.0) / 10.0;

            if (radiant.Count == 0 && dire.Count == 0)
            {
                res.VerdictTitle = "Добавьте героев для анализа";
                res.VerdictNote = "Выберите героев или нажмите горячую клавишу сканирования в Dota 2.";
            }
            else if (radiant.Count == 0 || dire.Count == 0)
            {
                res.VerdictTitle = "Неполный драфт";
                res.VerdictNote = "Добавьте героев в обе команды для сравнения драфтов.";
            }
            else if (res.Edge >= 4.5)
            {
                res.VerdictTitle = "Заметное преимущество у Света";
                res.VerdictNote = "Драфт Света сильнее по контрпикам, синергиям и балансу состава.";
            }
            else if (res.Edge >= 1.6)
            {
                res.VerdictTitle = "Небольшое преимущество у Света";
                res.VerdictNote = "Свет выглядит комфортнее по драфту, но Тьма сохраняет рабочие окна.";
            }
            else if (res.Edge <= -4.5)
            {
                res.VerdictTitle = "Заметное преимущество у Тьмы";
                res.VerdictNote = "Драфт Тьмы лучше отвечает на ключевые угрозы и контролирует игру.";
            }
            else if (res.Edge <= -1.6)
            {
                res.VerdictTitle = "Небольшое преимущество у Тьмы";
                res.VerdictNote = "Тьма немного впереди по драфту — многое решат линии и предметы.";
            }
            else
            {
                res.VerdictTitle = "Равный драфт";
                res.VerdictNote = "У обеих сторон сопоставимые шансы — исход решит исполнение и тайминги.";
            }

            res.RadPlan = BuildPlan(res.Radiant, res.Dire, res.RadCounters, "Тьмы");
            res.DirePlan = BuildPlan(res.Dire, res.Radiant, res.DireCounters, "Света");
            return res;
        }

        private List<string> BuildPlan(TeamAnalysis own, TeamAnalysis opp, List<CounterEntry> ownCounters, string oppName)
        {
            List<string> pts = new List<string>();
            if (own.Count == 0 || opp.Count == 0) return pts;
            if (own.EarlyTiming - opp.EarlyTiming >= 10)
                pts.Add("Реализуйте сильные линии и ранний темп: забирайте вышки и Рошана до 25 минуты.");
            else if (own.LateTiming - opp.LateTiming >= 10)
                pts.Add("Играйте аккуратно в ранней игре — после 35 минуты ваш драфт заметно сильнее.");
            else if (own.MidTiming - opp.MidTiming >= 8)
                pts.Add("Ваш главный пик — мидгейм (20–35 мин). Группируйтесь под ключевые ультимейты.");
            if (ownCounters.Count > 0)
                pts.Add("Используйте ключевую связку: " + ownCounters[0].from + " против " + ownCounters[0].to + ".");
            if (opp.AxesRaw["tf"] >= 7.5 && own.AxesRaw["push"] >= 6.8)
                pts.Add("Избегайте лобовых драк 5x5 против " + oppName + " — растягивайте карту сплит-пушем.");
            else if (own.AxesRaw["tf"] >= 7.5)
                pts.Add("Навязывайте командные драки за объекты (Рошан, вышки) под AoE-ультимейты.");
            if (own.Weaknesses.Count > 0)
                pts.Add("Главный риск: " + own.Weaknesses[0].Title.ToLowerInvariant() + ".");
            return pts.Take(3).ToList();
        }

        public RecommendationSet RecommendHeroes(List<HeroData> allyTeam, List<HeroData> enemyTeam, int roleFilter, Dictionary<int, int> allyRoles, bool isLastPick, int limit)
        {
            return RecommendHeroes(allyTeam, enemyTeam, roleFilter, allyRoles, isLastPick, limit, null);
        }

        public RecommendationSet RecommendHeroes(List<HeroData> allyTeam, List<HeroData> enemyTeam, int roleFilter, Dictionary<int, int> allyRoles, bool isLastPick, int limit, HashSet<int> poolFilter)
        {
            HashSet<int> taken = new HashSet<int>();
            foreach (HeroData h in allyTeam) taken.Add(h.id);
            foreach (HeroData h in enemyTeam) taken.Add(h.id);

            TeamAnalysis aa = AnalyzeTeam(allyTeam, enemyTeam, allyRoles);
            HashSet<int> missingPos = new HashSet<int>(aa.PosInfo.Missing);

            bool needsCtrl = allyTeam.Count >= 1 && aa.AxesRaw["ctrl"] < 5.5;
            bool needsPush = allyTeam.Count >= 2 && aa.AxesRaw["push"] < 5.2;
            bool needsTank = allyTeam.Count >= 2 && TagCount(aa, "tank") == 0 && aa.AxesRaw["surv"] < 5.8;
            bool needsPhys = allyTeam.Count >= 2 && aa.AxesRaw["magic"] - aa.AxesRaw["phys"] >= 2.2;
            bool needsMagic = allyTeam.Count >= 2 && aa.AxesRaw["phys"] - aa.AxesRaw["magic"] >= 2.2;

            bool eIllus = enemyTeam.Any(e => HasAnyTag(e, "illusions", "summons"));
            bool eHeal = enemyTeam.Any(e => HasAnyTag(e, "high_regen"));
            bool eInvis = enemyTeam.Any(e => HasAnyTag(e, "invis"));
            bool eBreak = enemyTeam.Any(e => BreakTargets.Contains(e.name));
            bool eMob = enemyTeam.Count(e => { HeroProfile ep = GetProfile(e); return ep.t.Contains("mobility") && ep.t.Contains("escape"); }) >= 2;
            bool eBackline = enemyTeam.Any(e => BacklineTargets.Contains(e.name));

            List<HeroRecommendation> list = new List<HeroRecommendation>();
            foreach (HeroData hero in Heroes)
            {
                if (taken.Contains(hero.id)) continue;
                if (poolFilter != null && poolFilter.Count > 0 && !poolFilter.Contains(hero.id)) continue;
                HeroProfile prof = GetProfile(hero);
                if (roleFilter >= 1 && roleFilter <= 5 && !prof.pos.Contains(roleFilter)) continue;

                double score = 0;
                List<ReasonEntry> good = new List<ReasonEntry>();
                List<ReasonEntry> bad = new List<ReasonEntry>();

                List<CounterEntry> cList;
                if (countersMap.TryGetValue(hero.name, out cList))
                {
                    foreach (CounterEntry c in cList)
                    {
                        if (enemyTeam.Any(e => e.name == c.to))
                        {
                            score += c.w * 4.2;
                            good.Add(new ReasonEntry { Type = "counter", Text = "Контрит " + c.to + ": " + c.reason });
                        }
                    }
                }

                List<CounterEntry> cbList;
                if (counteredByMap.TryGetValue(hero.name, out cbList))
                {
                    foreach (CounterEntry cb in cbList)
                    {
                        if (enemyTeam.Any(e => e.name == cb.from))
                        {
                            score -= cb.w * 4.6;
                            bad.Add(new ReasonEntry { Type = "countered", Text = "Контрится " + cb.from + ": " + cb.reason });
                        }
                    }
                }

                // OpenDota 1v1 matchup stats (used in score ONLY, no text lines!)
                double odSum = 0;
                int odCount = 0;
                foreach (HeroData e in enemyTeam)
                {
                    double? adv = GetOpenDotaAdvantage(hero, e);
                    if (adv.HasValue) { odSum += adv.Value; odCount++; }
                }
                if (odCount > 0) score += odSum * 1.1;

                List<SynergyEntry> sList;
                if (synergyMap.TryGetValue(hero.name, out sList))
                {
                    foreach (SynergyEntry s in sList)
                    {
                        if (allyTeam.Any(a => a.name == s.b))
                        {
                            score += s.w * 2.8;
                            good.Add(new ReasonEntry { Type = "synergy", Text = "Связка с " + s.b + ": " + s.reason });
                        }
                    }
                }

                if (allyTeam.Count > 0 && allyTeam.Count < 5)
                {
                    bool fills = prof.pos.Any(p => missingPos.Contains(p));
                    if (fills) score += 2.2;
                    else if (roleFilter == 0)
                    {
                        score -= 2.8;
                        bad.Add(new ReasonEntry { Type = "role", Text = "Дублирует уже занятые позиции в команде" });
                    }
                }

                if (roleFilter >= 1 && roleFilter <= 5)
                {
                    int posIdx = prof.pos.IndexOf(roleFilter);
                    if (posIdx == 0) score += isLastPick ? 2.0 : 0.8;
                    else if (posIdx == 1) score += isLastPick ? 0.6 : 0.2;
                    else if (posIdx >= 2) score -= isLastPick ? 1.4 : 0.4;
                }

                if (needsCtrl && prof.s[0] >= 7) { score += 2.6; good.Add(new ReasonEntry { Type = "gap", Text = "Закрывает нехватку контроля в драфте" }); }
                if (needsPush && prof.s[2] >= 7) { score += 2.0; good.Add(new ReasonEntry { Type = "gap", Text = "Добавляет необходимый урон по строениям" }); }
                if (needsTank && prof.t.Contains("tank")) { score += 2.4; good.Add(new ReasonEntry { Type = "gap", Text = "Дает команде плотный фронтлайн" }); }
                if (needsPhys && prof.s[5] >= 8) { score += 1.9; good.Add(new ReasonEntry { Type = "gap", Text = "Балансирует драфт физическим уроном" }); }
                if (needsMagic && prof.s[6] >= 8) { score += 1.9; good.Add(new ReasonEntry { Type = "gap", Text = "Добавляет недостающий магический урон" }); }

                if (eIllus && prof.t.Contains("anti_illusion"))
                {
                    score += 2.8;
                    if (!good.Any(r => r.Text.Contains("иллюз")))
                        good.Add(new ReasonEntry { Type = "gap", Text = "Отлично зачищает иллюзии и саммонов врага" });
                }
                if (eHeal && prof.t.Contains("anti_heal")) score += 2.5;
                if (eInvis && prof.t.Contains("anti_invis")) score += 2.2;
                if (eBreak && prof.t.Contains("break")) score += 2.2;
                if (eMob && (prof.t.Contains("instant_stun") || prof.t.Contains("anti_mobility"))) score += 1.8;
                if (eBackline && prof.t.Contains("anti_backline")) score += 2.0;

                if (needsCtrl && prof.s[0] <= 2 && eMob)
                {
                    score -= 2.2;
                    bad.Add(new ReasonEntry { Type = "gap", Text = "Не решает нехватку контроля против мобильных врагов" });
                }
                if (needsTank && prof.t.Contains("glass_cannon"))
                {
                    score -= 2.0;
                    bad.Add(new ReasonEntry { Type = "gap", Text = "Делает команду еще более хрупкой без фронтлайна" });
                }

                double wr = GetWinrate(hero);
                score += (wr - 50.0) * 0.45;

                list.Add(new HeroRecommendation
                {
                    Hero = hero,
                    Profile = prof,
                    Wr = wr,
                    Score = Math.Round(score * 10.0) / 10.0,
                    GoodReasons = good.Take(3).ToList(),
                    BadReasons = bad.Take(3).ToList()
                });
            }

            RecommendationSet set = new RecommendationSet();
            set.Good = list.OrderByDescending(x => x.Score).Take(limit).ToList();
            set.Bad = list.OrderBy(x => x.Score).Take(limit).ToList();
            return set;
        }

        public LastPickRoleMeta PickLastPickRole(PositionInfo posInfo, int overrideRole)
        {
            return PickLastPickRole(posInfo, overrideRole, 0);
        }

        public LastPickRoleMeta PickLastPickRole(PositionInfo posInfo, int overrideRole, int emptySlotRole)
        {
            List<int> missing = posInfo != null ? posInfo.Missing : new List<int>();
            LastPickRoleMeta m = new LastPickRoleMeta { Missing = missing };
            if (overrideRole >= 1 && overrideRole <= 5)
            {
                m.Role = overrideRole;
                m.Source = "manual";
            }
            else if (emptySlotRole >= 1 && emptySlotRole <= 5)
            {
                m.Role = emptySlotRole;
                m.Source = "exact";
            }
            else if (missing.Count == 1)
            {
                m.Role = missing[0];
                m.Source = "exact";
            }
            else if (missing.Count > 1)
            {
                int[] prio = new int[] { 2, 1, 3, 4, 5 };
                int chosen = prio.FirstOrDefault(p => missing.Contains(p));
                m.Role = chosen >= 1 ? chosen : missing[0];
                m.Source = "inferred";
            }
            else
            {
                m.Role = 2;
                m.Source = "inferred";
            }
            m.Label = GetPosLabel(m.Role);
            return m;
        }

        public LastPickAdvice GetLastPickAdvice(List<HeroData> ally, List<HeroData> enemy, Dictionary<int, int> allyRoles, int overrideRole)
        {
            return GetLastPickAdvice(ally, enemy, allyRoles, overrideRole, null, 0);
        }

        public LastPickAdvice GetLastPickAdvice(List<HeroData> ally, List<HeroData> enemy, Dictionary<int, int> allyRoles, int overrideRole, HashSet<int> poolFilter)
        {
            return GetLastPickAdvice(ally, enemy, allyRoles, overrideRole, poolFilter, 0);
        }

        public LastPickAdvice GetLastPickAdvice(List<HeroData> ally, List<HeroData> enemy, Dictionary<int, int> allyRoles, int overrideRole, HashSet<int> poolFilter, int emptySlotRole)
        {
            PositionInfo posInfo = AssignPositions(ally, allyRoles);
            LastPickRoleMeta meta = PickLastPickRole(posInfo, overrideRole, emptySlotRole);
            RecommendationSet recs = RecommendHeroes(ally, enemy, meta.Role, allyRoles, true, 3, poolFilter);
            return new LastPickAdvice { RoleMeta = meta, Top = recs.Good };
        }

        // ===== Lane Breakdown (Top 2v2 / Mid 1v1 / Bot 2v2) =====
        public List<LaneMatchup> AnalyzeLanes(List<HeroData> radiant, List<HeroData> dire, PositionInfo radPos, PositionInfo direPos)
        {
            List<LaneMatchup> lanes = new List<LaneMatchup>();
            if (radiant.Count == 0 || dire.Count == 0) return lanes;

            Func<List<HeroData>, PositionInfo, int[], List<HeroData>> pickRoles = (team, pInfo, roles) =>
            {
                List<HeroData> res = new List<HeroData>();
                for (int i = 0; i < team.Count && i < pInfo.Assignment.Count; i++)
                {
                    if (Array.IndexOf(roles, pInfo.Assignment[i]) >= 0) res.Add(team[i]);
                }
                return res;
            };

            lanes.Add(BuildLane("Топ", "Оффлейн Света • Керри Тьмы", pickRoles(radiant, radPos, new int[] { 3, 4 }), pickRoles(dire, direPos, new int[] { 1, 5 })));
            lanes.Add(BuildLane("Мид", "Линия 1×1", pickRoles(radiant, radPos, new int[] { 2 }), pickRoles(dire, direPos, new int[] { 2 })));
            lanes.Add(BuildLane("Бот", "Керри Света • Оффлейн Тьмы", pickRoles(radiant, radPos, new int[] { 1, 5 }), pickRoles(dire, direPos, new int[] { 3, 4 })));
            return lanes;
        }

        private LaneMatchup BuildLane(string name, string subtitle, List<HeroData> radH, List<HeroData> direH)
        {
            LaneMatchup lm = new LaneMatchup { Name = name, Subtitle = subtitle, RadHeroes = radH, DireHeroes = direH };
            if (radH.Count == 0 || direH.Count == 0)
            {
                lm.Edge = 0;
                lm.Verdict = "Не хватает героев";
                lm.Note = "Укажите роли, чтобы сравнить эту линию.";
                return lm;
            }

            double rEarly = radH.Average(h => GetProfile(h).s[3]);
            double dEarly = direH.Average(h => GetProfile(h).s[3]);
            double edge = (rEarly - dEarly) * 1.6;

            // Bonus for ranged vs melee harassment in lane
            int rRanged = radH.Count(h => h.attackType == "Ranged");
            int dRanged = direH.Count(h => h.attackType == "Ranged");
            edge += (rRanged - dRanged) * 0.65;

            // Curated counters & OpenDota 1v1 between laners
            string bestRadNote = null, bestDireNote = null;
            double bestRadW = 0, bestDireW = 0;
            foreach (HeroData r in radH)
            {
                List<CounterEntry> cl;
                if (countersMap.TryGetValue(r.name, out cl))
                {
                    foreach (CounterEntry c in cl)
                    {
                        if (direH.Any(d => d.name == c.to))
                        {
                            edge += c.w * 1.4;
                            if (c.w > bestRadW) { bestRadW = c.w; bestRadNote = r.name + " давит " + c.to; }
                        }
                    }
                }
                foreach (HeroData d in direH)
                {
                    double? adv = GetOpenDotaAdvantage(r, d);
                    if (adv.HasValue) edge += adv.Value * 0.45;
                }
            }
            foreach (HeroData d in direH)
            {
                List<CounterEntry> cl;
                if (countersMap.TryGetValue(d.name, out cl))
                {
                    foreach (CounterEntry c in cl)
                    {
                        if (radH.Any(r => r.name == c.to))
                        {
                            edge -= c.w * 1.4;
                            if (c.w > bestDireW) { bestDireW = c.w; bestDireNote = d.name + " давит " + c.to; }
                        }
                    }
                }
            }

            lm.Edge = Math.Round(edge * 10.0) / 10.0;
            if (lm.Edge >= 1.6)
            {
                lm.Verdict = "Сильнее Свет";
                lm.Note = bestRadNote ?? "Более сильный старт и размены на линии.";
            }
            else if (lm.Edge <= -1.6)
            {
                lm.Verdict = "Сильнее Тьма";
                lm.Note = bestDireNote ?? "Тьма комфортнее стоит и выигрывает размены.";
            }
            else
            {
                lm.Verdict = "Ровная линия";
                lm.Note = (bestRadNote != null && bestDireNote != null)
                    ? (bestRadNote + ", но " + bestDireNote.ToLowerInvariant())
                    : "Исход решат расходники, добивания и помощь с рунами.";
            }
            return lm;
        }

        public ItemAdvice GetItemAdvice(List<HeroData> enemyTeam)
        {
            ItemAdvice res = new ItemAdvice();
            Dictionary<string, TeamItemEntry> agg = new Dictionary<string, TeamItemEntry>();
            Func<string, int> pw = p => p == "must" ? 3 : (p == "team" ? 2 : 1);

            foreach (HeroData enemy in enemyTeam)
            {
                HeroProfile prof = GetProfile(enemy);
                Dictionary<string, CounterItemEntry> recs = new Dictionary<string, CounterItemEntry>();

                List<ItemRuleSpec> ov;
                if (HeroItemOverrides.TryGetValue(enemy.name, out ov))
                {
                    foreach (ItemRuleSpec r in ov)
                    {
                        ItemData it;
                        if (Items.TryGetValue(r.key, out it))
                            recs[r.key] = new CounterItemEntry { Item = it, Prio = r.prio, Who = r.who, Why = r.why };
                    }
                }
                foreach (TagItemRule rule in TagItemRules)
                {
                    if (!prof.t.Contains(rule.tag)) continue;
                    foreach (ItemRuleSpec r in rule.items)
                    {
                        ItemData it;
                        if (!recs.ContainsKey(r.key) && Items.TryGetValue(r.key, out it))
                            recs[r.key] = new CounterItemEntry { Item = it, Prio = r.prio, Who = r.who, Why = r.why };
                    }
                }

                List<CounterItemEntry> itemsList = recs.Values
                    .OrderByDescending(x => pw(x.Prio))
                    .ThenBy(x => x.Item.cost)
                    .Take(5)
                    .ToList();

                foreach (CounterItemEntry ci in itemsList)
                {
                    TeamItemEntry te;
                    if (!agg.TryGetValue(ci.Item.key, out te))
                    {
                        te = new TeamItemEntry { Item = ci.Item, Prio = ci.Prio, Who = ci.Who };
                        agg[ci.Item.key] = te;
                    }
                    te.Score += pw(ci.Prio);
                    te.Against.Add(enemy.name);
                    if (pw(ci.Prio) > pw(te.Prio)) te.Prio = ci.Prio;
                }

                List<string> threats = new List<string>();
                if (prof.t.Contains("invis")) threats.Add("Невидимость");
                if (prof.t.Contains("illusions")) threats.Add("Иллюзии");
                if (prof.t.Contains("summons")) threats.Add("Саммоны");
                if (prof.t.Contains("high_regen")) threats.Add("Сильный реген");
                if (prof.t.Contains("evasion")) threats.Add("Уклонение");
                if (prof.t.Contains("bkb_pierce")) threats.Add("Контроль сквозь BKB");
                if (prof.t.Contains("burst_magic")) threats.Add("Маг. прокаст");
                if (prof.t.Contains("burst_phys")) threats.Add("Физ. бурст");
                if (prof.t.Contains("silence")) threats.Add("Сайленс");
                if (prof.t.Contains("mobility") && prof.t.Contains("escape")) threats.Add("Мобильность");
                if (prof.t.Contains("passive")) threats.Add("Сильная пассивка");
                if (prof.t.Contains("dispellable_buff")) threats.Add("Баффы (снимаются)");
                if (prof.t.Contains("armor_red")) threats.Add("Минус-броня");
                if (prof.t.Contains("save")) threats.Add("Сейвы");

                res.PerHero.Add(new EnemyItemBlock { Enemy = enemy, Threats = threats.Take(4).ToList(), Items = itemsList });
            }

            res.TeamItems = agg.Values
                .Where(x => x.Against.Count >= 2 || x.Score >= 4)
                .OrderByDescending(x => x.Against.Count)
                .ThenByDescending(x => x.Score)
                .Take(10)
                .ToList();

            return res;
        }
    }
}
