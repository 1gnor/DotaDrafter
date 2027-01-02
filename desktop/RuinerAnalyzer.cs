using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Net;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace KiruyhaDraft
{
    // ===== Data Models for Match / Ruiner / Smurf Analysis =====
    public class AnalyzedPlayer
    {
        public int PlayerSlot;
        public bool IsRadiant;
        public long AccountId;
        public string Name = "";
        public int HeroId;
        public HeroData Hero;
        public int Role = 3; // 1..5 inferred
        public int Kills, Deaths, Assists;
        public int Gpm, Xpm, NetWorth, LastHits, Denies;
        public int HeroDamage, TowerDamage, HeroHealing;
        public int ObsPlaced, SenPlaced;
        public int LaneRole;
        public int LaneEff10 = -1;
        public double Stuns;
        public double TeamfightPart = -1;
        public int Apm;
        public int Pings;
        public int LeaverStatus;
        public int BuybackCount;
        public int BadBuybacks;
        public double Score;   // 0..10 (higher = better)
        public int RuinPct;    // 0..100 (higher = more ruin signals)
        public List<string> PosTags = new List<string>();
        public List<string> NegTags = new List<string>();
        public int RankTier;
        public Dictionary<string, int> RawDamageInflictor = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);
    }

    public class MapPoint
    {
        public double U; // 0..1 left -> right
        public double V; // 0..1 top -> bottom
        public string Kind = ""; // death | objective | roshan_alt | obs | sen | actor
        public int HeroId;
        public bool IsRadiant;
        public bool IsDead;
        public string Label = "";
        public string Detail = "";
        public int TimeSec;
    }

    public class KilledHeroInfo
    {
        public HeroData Hero;
        public string Name = "";
        public bool IsRadiant;
        public int Count = 1;
    }

    public class EpisodeActor
    {
        public int HeroId;
        public HeroData Hero;
        public string Name = "";
        public bool IsRadiant;
        public string RoleTag = "";
        public bool IsBad;
        public int KillsCount;
        public int DeathsCount;
        public int BuybacksCount;
        public List<KilledHeroInfo> KilledHeroes = new List<KilledHeroInfo>();
        public List<KeyValuePair<string, int>> AbilityUses = new List<KeyValuePair<string, int>>();
        public List<KeyValuePair<string, int>> ItemUses = new List<KeyValuePair<string, int>>();
    }

    // Interface-ready for Phase 2 (.dem replay hero trajectories)
    public class TrajectorySample
    {
        public int TimeSec;
        public int HeroId;
        public bool IsRadiant;
        public double U;
        public double V;
        public bool Alive = true;
    }

    public class DemTeleportEvent
    {
        public int TimeSec;
        public int HeroId;
        public HeroData Hero;
        public bool IsRadiant;
        public string Key = "tp";
        public double FromU;
        public double FromV;
        public double ToU;
        public double ToV;
    }

    public class MatchTrajectoryData
    {
        public bool Loaded;
        public string Source = "";
        public int MinTimeSec;
        public int MaxTimeSec;
        public Dictionary<int, List<TrajectorySample>> ByHeroId = new Dictionary<int, List<TrajectorySample>>();
        public Dictionary<int, HeroData> HeroLookup = new Dictionary<int, HeroData>();
        public List<TrajectorySample> Samples = new List<TrajectorySample>();
    }

    public class KillDamageEntry
    {
        public string AbilityKey = "";
        public string Label = "";
        public string DamageType = ""; // Physical | Magical | Pure | Other
        public int Amount;
        public int Hits;
        public string AttackerName = "";
        public HeroData AttackerHero;
    }

    public class FightKillEvent
    {
        public int TimeSec;
        public int KillerHeroId;
        public HeroData KillerHero;
        public string KillerName = "";
        public bool KillerIsRadiant;
        public HeroData VictimHero;
        public string VictimName = "";
        public bool VictimIsRadiant;
        public bool Smoke;
        public AnalyzedPlayer KillerPlayer;
        public List<KeyValuePair<string, int>> KillerAbilityUses = new List<KeyValuePair<string, int>>();
        public List<KeyValuePair<string, int>> KillerItemUses = new List<KeyValuePair<string, int>>();
        // Populated from Stage 2 (.dem combat log exact per-target damage)
        public bool HasExactKillDamage;
        public List<KillDamageEntry> ExactDamageBreakdown = new List<KillDamageEntry>();
        public List<KillDamageEntry> AssistDamageBreakdown = new List<KillDamageEntry>();
        public List<KeyValuePair<string, int>> TargetedAbilities = new List<KeyValuePair<string, int>>();
        public List<KeyValuePair<string, int>> TargetedItems = new List<KeyValuePair<string, int>>();
    }

    public class MatchEpisode
    {
        public int TimeSec;
        public int EndTimeSec;
        public string Kind = ""; // fb | tower | roshan | aegis | fight | buyback | courier
        public string Title = "";
        public string Detail = "";
        public string Team = ""; // radiant | dire | neutral
        public bool IsBad;
        public bool HasPosition;
        public double MapU;
        public double MapV;
        public string MapHint = "";
        public List<MapPoint> MapPoints = new List<MapPoint>();
        public List<EpisodeActor> Actors = new List<EpisodeActor>();
        public List<EpisodeActor> RawActors = new List<EpisodeActor>();
        public List<FightKillEvent> KillTimeline = new List<FightKillEvent>();
    }

    public class MatchChatLine
    {
        public int TimeSec;
        public int PlayerSlot;
        public bool IsRadiant;
        public string Author = "";
        public int HeroId;
        public bool IsWheel;
        public string Text = "";
    }

    public class AnalyzedMatch
    {
        public long MatchId;
        public int DurationSec;
        public bool RadiantWin;
        public int RadiantScore;
        public int DireScore;
        public long StartTimeUnix;
        public bool IsParsed;
        public string ReplayUrl = "";
        public bool DemLoaded;
        public int DemKillsMatched;
        public List<DemTeleportEvent> Teleports = new List<DemTeleportEvent>();
        public List<int> GoldAdv = new List<int>();
        public List<AnalyzedPlayer> Radiant = new List<AnalyzedPlayer>();
        public List<AnalyzedPlayer> Dire = new List<AnalyzedPlayer>();
        public AnalyzedPlayer TopRuiner;
        public AnalyzedPlayer Mvp;
        public List<MatchEpisode> Episodes = new List<MatchEpisode>();
        public List<MatchChatLine> Chat = new List<MatchChatLine>();
        public List<MapPoint> AllWards = new List<MapPoint>();
        public MatchTrajectoryData Trajectories;
    }

    public class SmurfHeroStat
    {
        public int HeroId;
        public int Games;
        public int Wins;
    }

    public class SmurfReport
    {
        public long AccountId;
        public long SteamId64;
        public string PersonaName = "";
        public string AvatarUrl = "";
        public string ProfileUrl = "";
        public int RankTier;
        public int TotalWins;
        public int TotalLosses;
        public int RecentGames;
        public int RecentWins;
        public int MaxWinStreak;
        public double AvgGpm;
        public double AvgKills, AvgDeaths, AvgAssists;
        public int SmurfPct;
        public string Verdict = "";
        public List<string> Reasons = new List<string>();
        public List<SmurfHeroStat> TopHeroes = new List<SmurfHeroStat>();
        public bool IsPrivateOrEmpty;
    }

    // ===== Engine: OpenDota Fetch + Parsing + Role-Adjusted Scoring =====
    public static class MatchAnalyzerEngine
    {
        private static readonly object DmgTypeLock = new object();
        private static Dictionary<string, string> AbilityDmgTypes;
        private static bool AbilityDmgTypesLoading;

        private static readonly Dictionary<string, string> FallbackDmgTypes = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "null", "Physical" },
            { "sven_great_cleave", "Physical" },
            { "diffusal_blade", "Physical" },
            { "disperser", "Physical" },
            { "desolator", "Physical" },
            { "primal_beast_uproar", "Magical" },
            { "stormcrafter", "Magical" },
            { "mjollnir", "Magical" },
            { "maelstrom", "Magical" },
            { "gungir", "Magical" },
            { "radiance", "Magical" },
            { "shivas_guard", "Magical" },
            { "dagon", "Magical" },
            { "dagon_2", "Magical" },
            { "dagon_3", "Magical" },
            { "dagon_4", "Magical" },
            { "dagon_5", "Magical" },
            { "ethereal_blade", "Magical" },
            { "witch_blade", "Magical" },
            { "devastator", "Magical" },
            { "urn_of_shadows", "Magical" },
            { "spirit_vessel", "Magical" },
            { "orchid", "Magical" },
            { "bloodthorn", "Magical" },
            { "veil_of_discord", "Magical" },
            { "clumsy_net", "Magical" },
            { "meteor_hammer", "Magical" },
            { "rod_of_atos", "Magical" }
        };

        private static void TryLoadDmgTypesFromDiskLocked()
        {
            if (AbilityDmgTypes != null) return;
            try
            {
                string cachePath = System.IO.Path.Combine(CloudSyncService.GetAppDir(), "abilities_dmg_cache.json");
                if (File.Exists(cachePath))
                {
                    JavaScriptSerializer jsLocal = MakeSerializer();
                    Dictionary<string, string> map = jsLocal.Deserialize<Dictionary<string, string>>(File.ReadAllText(cachePath, Encoding.UTF8));
                    if (map != null && map.Count > 50)
                        AbilityDmgTypes = new Dictionary<string, string>(map, StringComparer.OrdinalIgnoreCase);
                }
            }
            catch { }
        }

        public static string GetAbilityDmgType(string abilityKey)
        {
            if (string.IsNullOrEmpty(abilityKey)) return "";
            string fb;
            if (FallbackDmgTypes.TryGetValue(abilityKey, out fb)) return fb;
            lock (DmgTypeLock)
            {
                TryLoadDmgTypesFromDiskLocked();
                if (AbilityDmgTypes != null)
                {
                    string t;
                    if (AbilityDmgTypes.TryGetValue(abilityKey, out t)) return t;
                }
            }
            return "";
        }

        public static void ComputeDamageByType(Dictionary<string, int> raw, out int phys, out int mag, out int pure, out int other)
        {
            phys = 0; mag = 0; pure = 0; other = 0;
            if (raw == null || raw.Count == 0) return;
            foreach (var kv in raw)
            {
                if (kv.Value <= 0) continue;
                string dt = GetAbilityDmgType(kv.Key);
                if (string.Equals(dt, "Physical", StringComparison.OrdinalIgnoreCase)) phys += kv.Value;
                else if (string.Equals(dt, "Magical", StringComparison.OrdinalIgnoreCase)) mag += kv.Value;
                else if (string.Equals(dt, "Pure", StringComparison.OrdinalIgnoreCase)) pure += kv.Value;
                else other += kv.Value;
            }
        }

        public static void EnsureAbilityDmgTypesLoadedAsync(Action onLoaded)
        {
            lock (DmgTypeLock)
            {
                TryLoadDmgTypesFromDiskLocked();
                if (AbilityDmgTypes != null)
                {
                    if (onLoaded != null) onLoaded();
                    return;
                }
                if (AbilityDmgTypesLoading) return;
                AbilityDmgTypesLoading = true;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                Dictionary<string, string> map = null;
                string cachePath = System.IO.Path.Combine(CloudSyncService.GetAppDir(), "abilities_dmg_cache.json");
                try
                {
                    JavaScriptSerializer js = MakeSerializer();
                    map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    string jsonAb = HttpGet("https://api.opendota.com/api/constants/abilities", 15000);
                    Dictionary<string, object> rootAb = js.Deserialize<Dictionary<string, object>>(jsonAb);
                    if (rootAb != null)
                    {
                        foreach (var kv in rootAb)
                        {
                            Dictionary<string, object> ab = kv.Value as Dictionary<string, object>;
                            if (ab == null) continue;
                            string dt = GetStr(ab, "dmg_type");
                            if (!string.IsNullOrEmpty(dt)) map[kv.Key] = dt;
                        }
                    }

                    try
                    {
                        string jsonIt = HttpGet("https://api.opendota.com/api/constants/items", 12000);
                        Dictionary<string, object> rootIt = js.Deserialize<Dictionary<string, object>>(jsonIt);
                        if (rootIt != null)
                        {
                            foreach (var kv in rootIt)
                            {
                                Dictionary<string, object> it = kv.Value as Dictionary<string, object>;
                                if (it == null) continue;
                                string dt = GetStr(it, "dmg_type");
                                if (!string.IsNullOrEmpty(dt) && !map.ContainsKey(kv.Key)) map[kv.Key] = dt;
                            }
                        }
                    }
                    catch { }

                    if (map.Count > 100)
                    {
                        try { File.WriteAllText(cachePath, js.Serialize(map), new UTF8Encoding(false)); } catch { }
                    }
                }
                catch { }

                lock (DmgTypeLock)
                {
                    AbilityDmgTypesLoading = false;
                    if (map != null && map.Count > 0) AbilityDmgTypes = map;
                }
                if (map != null && map.Count > 0 && onLoaded != null) onLoaded();
            });
        }

        public static string GetDmgTypeRu(string dmgType)
        {
            if (string.Equals(dmgType, "Physical", StringComparison.OrdinalIgnoreCase)) return "Физ.";
            if (string.Equals(dmgType, "Magical", StringComparison.OrdinalIgnoreCase)) return "Маг.";
            if (string.Equals(dmgType, "Pure", StringComparison.OrdinalIgnoreCase)) return "Чистый";
            return "";
        }

        public const long SteamId64Offset = 76561197960265728L;
        public const string Minimap740Url = "https://raw.githubusercontent.com/odota/web/master/public/assets/images/dota2/map/detailed_740.jpg";

        private static readonly double RoshanSeU = 0.662;
        private static readonly double RoshanSeV = 0.662;
        private static readonly double RoshanNwU = 0.304;
        private static readonly double RoshanNwV = 0.350;

        // OpenDota standard world-grid transform: u = (x - 64) / 127, v = (127 - (y - 64)) / 127
        public static void GameCoordToUV(double gx, double gy, out double u, out double v)
        {
            u = (gx - 64.0) / 127.0;
            v = (127.0 - (gy - 64.0)) / 127.0;
            if (u < 0.02) u = 0.02;
            if (u > 0.98) u = 0.98;
            if (v < 0.02) v = 0.02;
            if (v > 0.98) v = 0.98;
        }

        // Building centers visually aligned to detailed_740.jpg (patch 7.38+/7.40)
        public static bool TryGetBuildingUV(string key, out double u, out double v)
        {
            u = 0.5;
            v = 0.5;
            if (string.IsNullOrEmpty(key)) return false;
            string k = key.ToLowerInvariant();
            bool rad = k.Contains("goodguys");
            bool dire = k.Contains("badguys");
            if (!rad && !dire) return false;

            if (k.Contains("fort"))
            {
                if (rad) { u = 0.132; v = 0.862; return true; }
                u = 0.860; v = 0.150; return true;
            }
            if (k.Contains("tower4"))
            {
                if (rad) { u = k.Contains("top") ? 0.145 : 0.180; v = k.Contains("top") ? 0.822 : 0.858; return true; }
                u = k.Contains("top") ? 0.822 : 0.855; v = k.Contains("top") ? 0.172 : 0.205; return true;
            }
            if (k.Contains("tower3"))
            {
                if (rad)
                {
                    if (k.Contains("top")) { u = 0.100; v = 0.675; return true; }
                    if (k.Contains("mid")) { u = 0.232; v = 0.720; return true; }
                    if (k.Contains("bot")) { u = 0.278; v = 0.860; return true; }
                }
                else
                {
                    if (k.Contains("top")) { u = 0.695; v = 0.148; return true; }
                    if (k.Contains("mid")) { u = 0.742; v = 0.252; return true; }
                    if (k.Contains("bot")) { u = 0.878; v = 0.340; return true; }
                }
            }
            if (k.Contains("tower2"))
            {
                if (rad)
                {
                    if (k.Contains("top")) { u = 0.115; v = 0.540; return true; }
                    if (k.Contains("mid")) { u = 0.295; v = 0.640; return true; }
                    if (k.Contains("bot")) { u = 0.490; v = 0.872; return true; }
                }
                else
                {
                    if (k.Contains("top")) { u = 0.502; v = 0.142; return true; }
                    if (k.Contains("mid")) { u = 0.648; v = 0.358; return true; }
                    if (k.Contains("bot")) { u = 0.870; v = 0.480; return true; }
                }
            }
            if (k.Contains("tower1"))
            {
                if (rad)
                {
                    if (k.Contains("top")) { u = 0.118; v = 0.370; return true; }
                    if (k.Contains("mid")) { u = 0.410; v = 0.562; return true; }
                    if (k.Contains("bot")) { u = 0.758; v = 0.850; return true; }
                }
                else
                {
                    if (k.Contains("top")) { u = 0.198; v = 0.142; return true; }
                    if (k.Contains("mid")) { u = 0.550; v = 0.448; return true; }
                    if (k.Contains("bot")) { u = 0.868; v = 0.625; return true; }
                }
            }
            if (k.Contains("melee_rax"))
            {
                if (rad)
                {
                    if (k.Contains("top")) { u = 0.120; v = 0.712; return true; }
                    if (k.Contains("mid")) { u = 0.218; v = 0.752; return true; }
                    if (k.Contains("bot")) { u = 0.242; v = 0.880; return true; }
                }
                else
                {
                    if (k.Contains("top")) { u = 0.735; v = 0.172; return true; }
                    if (k.Contains("mid")) { u = 0.778; v = 0.244; return true; }
                    if (k.Contains("bot")) { u = 0.896; v = 0.296; return true; }
                }
            }
            if (k.Contains("range_rax"))
            {
                if (rad)
                {
                    if (k.Contains("top")) { u = 0.080; v = 0.712; return true; }
                    if (k.Contains("mid")) { u = 0.188; v = 0.722; return true; }
                    if (k.Contains("bot")) { u = 0.242; v = 0.832; return true; }
                }
                else
                {
                    if (k.Contains("top")) { u = 0.735; v = 0.125; return true; }
                    if (k.Contains("mid")) { u = 0.748; v = 0.212; return true; }
                    if (k.Contains("bot")) { u = 0.852; v = 0.296; return true; }
                }
            }
            return false;
        }

        private static void GetRoshanPitUV(int timeSec, out double pitU, out double pitV, out double altU, out double altV, out string label)
        {
            // Patch 7.38+/7.40: daytime (0-5, 10-15, ...) = SE river pit; nighttime (5-10, 15-20, ...) = NW river pit
            int cycle = timeSec >= 0 ? (timeSec / 300) : 0;
            bool isNight = (cycle % 2) == 1;
            if (isNight)
            {
                pitU = RoshanNwU; pitV = RoshanNwV;
                altU = RoshanSeU; altV = RoshanSeV;
                label = "Рошан (ночь, верх)";
            }
            else
            {
                pitU = RoshanSeU; pitV = RoshanSeV;
                altU = RoshanNwU; altV = RoshanNwV;
                label = "Рошан (день, низ)";
            }
        }

        private static readonly Dictionary<string, string> WheelPhrases = new Dictionary<string, string>
        {
            { "1", "Осторожно!" },
            { "2", "Помогите!" },
            { "3", "Пропал враг!" },
            { "4", "Вардите, пожалуйста" },
            { "5", "Атакуйте!" },
            { "6", "Отступаем!" },
            { "7", "Хорошо сыграно!" },
            { "8", "Нужно фармить" },
            { "9", "Отходим к вышке" },
            { "10", "Не сдавайтесь!" },
            { "12", "Всё плохо..." },
            { "14", "Забирайте Рошана!" },
            { "15", "Не идите туда" },
            { "16", "Отменяем" },
            { "19", "На помощь!" },
            { "24", "Стан готов" },
            { "30", "Скоро вернусь" },
            { "40", "Пушим!" },
            { "57", "Не волнуйся" },
            { "61", "Хорошая игра, хорошо сыграно!" },
            { "62", "Моя ошибка" },
            { "63", "Простите" },
            { "68", "Ой!" },
            { "71", "Берегитесь!" },
            { "72", "Стоп!" },
            { "73", "Ульт готов" },
            { "74", "Не хватает маны" },
            { "75", "На перезарядке" },
            { "76", "Смоки!" },
            { "79", "Байбек есть" }
        };

        private static JavaScriptSerializer MakeSerializer()
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 32 * 1024 * 1024;
            return js;
        }

        private static string HttpGet(string url, int timeoutMs)
        {
            CloudSyncService.EnsureTls12();
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.UserAgent = "DotaDrafter-MatchAnalyzer/1.0";
            req.Accept = "application/json";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        private static string HttpPostEmpty(string url, int timeoutMs)
        {
            CloudSyncService.EnsureTls12();
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "POST";
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.ContentLength = 0;
            req.UserAgent = "DotaDrafter-MatchAnalyzer/1.0";
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
            {
                return sr.ReadToEnd();
            }
        }

        public static bool TryExtractVanity(string raw, out string vanity)
        {
            vanity = "";
            if (string.IsNullOrEmpty(raw)) return false;
            Match m = Regex.Match(raw.Trim(), @"steamcommunity\.com/id/([A-Za-z0-9_\-]+)", RegexOptions.IgnoreCase);
            if (m.Success)
            {
                vanity = m.Groups[1].Value;
                return true;
            }
            return false;
        }

        public static void ResolveSteamVanityAsync(string vanity, Action<long, string> cb)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string url = "https://steamcommunity.com/id/" + Uri.EscapeDataString(vanity) + "/?xml=1";
                    string xml = HttpGet(url, 10000);
                    Match m = Regex.Match(xml, @"<steamID64>(\d{15,20})</steamID64>");
                    if (m.Success)
                    {
                        long sid64;
                        if (long.TryParse(m.Groups[1].Value, out sid64) && sid64 > SteamId64Offset)
                        {
                            if (cb != null) cb(sid64 - SteamId64Offset, "");
                            return;
                        }
                    }
                    if (cb != null) cb(0, "Не удалось найти профиль Steam «" + vanity + "».");
                }
                catch (Exception ex)
                {
                    if (cb != null) cb(0, "Ошибка Steam: " + ex.Message);
                }
            });
        }

        public static bool TryParseInput(string raw, out long matchId, out long accountId, out string error)
        {
            matchId = 0;
            accountId = 0;
            error = "";
            if (string.IsNullOrEmpty(raw))
            {
                error = "Вставьте ID матча, ссылку Dotabuff/OpenDota/Stratz или SteamID.";
                return false;
            }
            string s = raw.Trim();

            // Steam profile numeric URL
            Match mProf = Regex.Match(s, @"steamcommunity\.com/profiles/(\d{15,20})", RegexOptions.IgnoreCase);
            if (mProf.Success)
            {
                long sid64;
                if (long.TryParse(mProf.Groups[1].Value, out sid64) && sid64 > SteamId64Offset)
                {
                    accountId = sid64 - SteamId64Offset;
                    return true;
                }
            }

            // Player URL on Dotabuff / OpenDota / Stratz
            Match mPl = Regex.Match(s, @"(?:dotabuff\.com|opendota\.com|stratz\.com)/players/(\d{5,12})", RegexOptions.IgnoreCase);
            if (mPl.Success)
            {
                long aid;
                if (long.TryParse(mPl.Groups[1].Value, out aid)) { accountId = aid; return true; }
            }

            // Match URL on Dotabuff / OpenDota / Stratz / BattlePass
            Match mMatch = Regex.Match(s, @"(?:matches/|match=|match_id=)(\d{8,12})", RegexOptions.IgnoreCase);
            if (mMatch.Success)
            {
                long mid;
                if (long.TryParse(mMatch.Groups[1].Value, out mid)) { matchId = mid; return true; }
            }

            // Bare numeric input
            string digits = Regex.Replace(s, @"\s+", "");
            long num;
            if (Regex.IsMatch(digits, @"^\d+$") && long.TryParse(digits, out num))
            {
                if (num >= SteamId64Offset && digits.Length >= 17)
                {
                    accountId = num - SteamId64Offset;
                    return true;
                }
                if (num >= 5000000000L && digits.Length >= 10 && digits.Length <= 11)
                {
                    // Modern Dota 2 match IDs (5B–99B)
                    matchId = num;
                    return true;
                }
                if (num > 0 && digits.Length <= 10)
                {
                    // SteamID32 / Friend Code (typically 100K–2.5B)
                    accountId = num;
                    return true;
                }
            }

            error = "Не удалось распознать ID. Введите ID матча (например, 9178889034), ссылку Dotabuff/OpenDota или SteamID.";
            return false;
        }

        public static string FormatTime(int sec)
        {
            bool neg = sec < 0;
            int a = Math.Abs(sec);
            return (neg ? "-" : "") + string.Format("{0}:{1:D2}", a / 60, a % 60);
        }

        public static string GetRankLabel(int rankTier)
        {
            if (rankTier <= 0) return "Без ранга";
            int medal = rankTier / 10;
            int star = rankTier % 10;
            string[] names = new string[] { "", "Рекрут", "Страж", "Рыцарь", "Герой", "Легенда", "Властелин", "Божество", "Титан" };
            if (medal < 1 || medal >= names.Length) return "Ранг " + rankTier;
            if (medal == 8) return names[8];
            return names[medal] + (star > 0 ? (" " + star) : "");
        }

        public static string GetPosName(int role)
        {
            switch (role)
            {
                case 1: return "Керри";
                case 2: return "Мид";
                case 3: return "Оффлейн";
                case 4: return "Четверка";
                case 5: return "Пятерка";
                default: return "Поз. ?";
            }
        }

        private static string FormatKillsRu(int n)
        {
            int mod10 = n % 10;
            int mod100 = n % 100;
            if (mod10 == 1 && mod100 != 11) return n + " фраг";
            if (mod10 >= 2 && mod10 <= 4 && (mod100 < 12 || mod100 > 14)) return n + " фрага";
            return n + " фрагов";
        }

        private static HeroData HeroFromNpc(string npcKey, DraftEngine engine)
        {
            if (string.IsNullOrEmpty(npcKey) || engine == null || engine.Heroes == null) return null;
            string slug = npcKey;
            if (slug.StartsWith("npc_dota_hero_", StringComparison.OrdinalIgnoreCase))
                slug = slug.Substring("npc_dota_hero_".Length);
            foreach (HeroData h in engine.Heroes)
            {
                if (string.Equals(h.slug, slug, StringComparison.OrdinalIgnoreCase))
                    return h;
            }
            return null;
        }

        private static string HeroNameFromNpc(string npcKey, DraftEngine engine)
        {
            if (string.IsNullOrEmpty(npcKey)) return "?";
            HeroData h = HeroFromNpc(npcKey, engine);
            if (h != null) return h.name;
            string slug = npcKey;
            if (slug.StartsWith("npc_dota_hero_", StringComparison.OrdinalIgnoreCase))
                slug = slug.Substring("npc_dota_hero_".Length);
            return PrettifyWords(slug);
        }

        private static readonly HashSet<string> LowPriorityItems = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "tpscroll", "power_treads", "phase_boots", "clarity", "flask", "tango", "ward_dispenser", "ward_observer", "ward_sentry", "pogo_stick", "madstone_bundle"
        };

        private static List<KeyValuePair<string, int>> ParseUseCounts(Dictionary<string, object> pd, string field, bool sortItems)
        {
            List<KeyValuePair<string, int>> list = new List<KeyValuePair<string, int>>();
            if (pd == null || !pd.ContainsKey(field) || !(pd[field] is Dictionary<string, object>))
                return list;
            Dictionary<string, object> map = (Dictionary<string, object>)pd[field];
            foreach (var kv in map)
            {
                if (string.IsNullOrEmpty(kv.Key)) continue;
                int cnt = 0;
                try { cnt = Convert.ToInt32(kv.Value, CultureInfo.InvariantCulture); } catch { cnt = 0; }
                if (cnt <= 0) continue;
                list.Add(new KeyValuePair<string, int>(kv.Key, cnt));
            }
            if (sortItems)
            {
                list = list
                    .OrderBy(x => LowPriorityItems.Contains(x.Key) ? 1 : 0)
                    .ThenByDescending(x => x.Value)
                    .ThenBy(x => x.Key)
                    .ToList();
            }
            else
            {
                list = list
                    .OrderByDescending(x => x.Value)
                    .ThenBy(x => x.Key)
                    .ToList();
            }
            return list;
        }

        private static string PrettifyWords(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return "";
            string[] parts = raw.Split(new char[] { '_' }, StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < parts.Length; i++)
            {
                if (parts[i].Length > 0)
                    parts[i] = char.ToUpperInvariant(parts[i][0]) + parts[i].Substring(1);
            }
            return string.Join(" ", parts);
        }

        public static string PrettifyAbilityKey(string key, string heroSlug)
        {
            if (string.IsNullOrEmpty(key)) return "";
            string s = key;
            if (!string.IsNullOrEmpty(heroSlug))
            {
                if (s.StartsWith(heroSlug + "_", StringComparison.OrdinalIgnoreCase))
                    s = s.Substring(heroSlug.Length + 1);
                else
                {
                    string compact = heroSlug.Replace("_", "");
                    if (s.StartsWith(compact + "_", StringComparison.OrdinalIgnoreCase))
                        s = s.Substring(compact.Length + 1);
                }
            }
            return PrettifyWords(s);
        }

        public static string PrettifyItemKey(string key, DraftEngine engine)
        {
            if (string.IsNullOrEmpty(key)) return "";
            if (engine != null && engine.Items != null)
            {
                ItemData it;
                if (engine.Items.TryGetValue(key, out it) && it != null && !string.IsNullOrEmpty(it.name))
                    return it.name;
            }
            if (key == "tpscroll") return "TP Scroll";
            if (key == "black_king_bar") return "Black King Bar";
            if (key == "ward_dispenser") return "Observer / Sentry Ward";
            return PrettifyWords(key);
        }

        private static int GetInt(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static long GetLong(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt64(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static double GetDouble(Dictionary<string, object> d, string k, double fallback)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return fallback;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return fallback; }
        }

        private static string GetStr(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return "";
            return Convert.ToString(v);
        }

        private static bool GetBool(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
            try { return Convert.ToBoolean(v); } catch { return false; }
        }

        private static string PrettyBuildingKey(string key)
        {
            if (string.IsNullOrEmpty(key)) return "строение";
            string k = key.ToLowerInvariant();
            string tier = "";
            if (k.Contains("tower1")) tier = "Т1 вышка";
            else if (k.Contains("tower2")) tier = "Т2 вышка";
            else if (k.Contains("tower3")) tier = "Т3 вышка";
            else if (k.Contains("tower4")) tier = "Т4 вышка";
            else if (k.Contains("melee_rax")) tier = "бараки (ближ.)";
            else if (k.Contains("range_rax")) tier = "бараки (дальн.)";
            else if (k.Contains("fort")) tier = "Трон";
            else return key;

            string lane = "";
            if (k.Contains("_top")) lane = " топ";
            else if (k.Contains("_mid")) lane = " мид";
            else if (k.Contains("_bot")) lane = " бот";

            string owner = k.Contains("goodguys") ? "Света" : (k.Contains("badguys") ? "Тьмы" : "");
            return tier + lane + (owner.Length > 0 ? (" " + owner) : "");
        }

        public static void FetchLatestProMatchIdAsync(Action<long, string> cb)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string json = HttpGet("https://api.opendota.com/api/proMatches", 10000);
                    JavaScriptSerializer js = MakeSerializer();
                    System.Collections.ArrayList arr = js.Deserialize<System.Collections.ArrayList>(json);
                    if (arr != null && arr.Count > 0)
                    {
                        Dictionary<string, object> first = arr[0] as Dictionary<string, object>;
                        long id = GetLong(first, "match_id");
                        if (id > 0) { if (cb != null) cb(id, ""); return; }
                    }
                    if (cb != null) cb(0, "Список матчей пуст.");
                }
                catch (Exception ex)
                {
                    if (cb != null) cb(0, ex.Message);
                }
            });
        }

        public static void RequestParseAsync(long matchId, Action<bool, string> cb)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    HttpPostEmpty("https://api.opendota.com/api/request/" + matchId, 12000);
                    if (cb != null) cb(true, "");
                }
                catch (Exception ex)
                {
                    if (cb != null) cb(false, ex.Message);
                }
            });
        }

        public static void FetchAndAnalyzeMatchAsync(long matchId, DraftEngine engine, Action<AnalyzedMatch, string> cb)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    string json = HttpGet("https://api.opendota.com/api/matches/" + matchId, 18000);
                    JavaScriptSerializer js = MakeSerializer();
                    Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(json);
                    if (root == null || root.ContainsKey("error") || GetLong(root, "match_id") <= 0)
                    {
                        string msg = (root != null && root.ContainsKey("error")) ? GetStr(root, "error") : "Матч не найден на OpenDota.";
                        if (cb != null) cb(null, msg);
                        return;
                    }
                    AnalyzedMatch am = BuildAnalyzedMatch(root, engine);
                    if (cb != null) cb(am, "");
                }
                catch (WebException wex)
                {
                    HttpWebResponse hr = wex.Response as HttpWebResponse;
                    if (hr != null && (int)hr.StatusCode == 404)
                        { if (cb != null) cb(null, "Матч #" + matchId + " не найден на OpenDota."); return; }
                    if (hr != null && (int)hr.StatusCode == 429)
                        { if (cb != null) cb(null, "Превышен лимит запросов OpenDota — подождите минуту."); return; }
                    if (cb != null) cb(null, wex.Message);
                }
                catch (Exception ex)
                {
                    if (cb != null) cb(null, ex.Message);
                }
            });
        }

        private static AnalyzedMatch BuildAnalyzedMatch(Dictionary<string, object> root, DraftEngine engine)
        {
            AnalyzedMatch am = new AnalyzedMatch();
            am.MatchId = GetLong(root, "match_id");
            am.DurationSec = Math.Max(1, GetInt(root, "duration"));
            am.RadiantWin = GetBool(root, "radiant_win");
            am.RadiantScore = GetInt(root, "radiant_score");
            am.DireScore = GetInt(root, "dire_score");
            am.StartTimeUnix = GetLong(root, "start_time");
            string repUrl = GetStr(root, "replay_url");
            if (string.IsNullOrEmpty(repUrl))
            {
                int cl = GetInt(root, "cluster");
                long salt = GetLong(root, "replay_salt");
                if (cl > 0 && salt > 0 && am.MatchId > 0)
                    repUrl = string.Format("http://replay{0}.valve.net/570/{1}_{2}.dem.bz2", cl, am.MatchId, salt);
            }
            am.ReplayUrl = repUrl;

            System.Collections.ArrayList gAdv = root.ContainsKey("radiant_gold_adv") ? root["radiant_gold_adv"] as System.Collections.ArrayList : null;
            if (gAdv != null)
            {
                foreach (object o in gAdv)
                {
                    try { am.GoldAdv.Add(Convert.ToInt32(o, CultureInfo.InvariantCulture)); } catch { }
                }
            }

            System.Collections.ArrayList playersRaw = root.ContainsKey("players") ? root["players"] as System.Collections.ArrayList : null;
            Dictionary<int, AnalyzedPlayer> bySlot = new Dictionary<int, AnalyzedPlayer>();
            Dictionary<int, List<int>> buybacksBySlot = new Dictionary<int, List<int>>();
            Dictionary<int, List<int>> deathsApprox = new Dictionary<int, List<int>>();
            List<FightKillEvent> allMatchKills = new List<FightKillEvent>();

            if (playersRaw != null)
            {
                foreach (object o in playersRaw)
                {
                    Dictionary<string, object> pd = o as Dictionary<string, object>;
                    if (pd == null) continue;
                    AnalyzedPlayer ap = new AnalyzedPlayer();
                    ap.PlayerSlot = GetInt(pd, "player_slot");
                    ap.IsRadiant = ap.PlayerSlot < 128;
                    ap.AccountId = GetLong(pd, "account_id");
                    ap.HeroId = GetInt(pd, "hero_id");
                    HeroData hd;
                    if (engine != null && engine.HeroById.TryGetValue(ap.HeroId, out hd)) ap.Hero = hd;
                    string pName = GetStr(pd, "personaname").Trim();
                    ap.Name = !string.IsNullOrEmpty(pName) ? pName : (ap.Hero != null ? ("Аноним (" + ap.Hero.name + ")") : "Аноним");
                    ap.Kills = GetInt(pd, "kills");
                    ap.Deaths = GetInt(pd, "deaths");
                    ap.Assists = GetInt(pd, "assists");
                    ap.Gpm = GetInt(pd, "gold_per_min");
                    ap.Xpm = GetInt(pd, "xp_per_min");
                    ap.NetWorth = GetInt(pd, "net_worth");
                    ap.LastHits = GetInt(pd, "last_hits");
                    ap.Denies = GetInt(pd, "denies");
                    ap.HeroDamage = GetInt(pd, "hero_damage");
                    ap.TowerDamage = GetInt(pd, "tower_damage");
                    ap.HeroHealing = GetInt(pd, "hero_healing");
                    ap.ObsPlaced = GetInt(pd, "obs_placed");
                    ap.SenPlaced = GetInt(pd, "sen_placed");
                    ap.LaneRole = GetInt(pd, "lane_role");
                    ap.LaneEff10 = pd.ContainsKey("lane_efficiency_pct") && pd["lane_efficiency_pct"] != null ? GetInt(pd, "lane_efficiency_pct") : -1;
                    ap.Stuns = GetDouble(pd, "stuns", 0);
                    ap.TeamfightPart = pd.ContainsKey("teamfight_participation") && pd["teamfight_participation"] != null ? GetDouble(pd, "teamfight_participation", -1) : -1;
                    ap.Apm = GetInt(pd, "actions_per_min");
                    ap.Pings = GetInt(pd, "pings");
                    ap.LeaverStatus = GetInt(pd, "leaver_status");
                    ap.RankTier = GetInt(pd, "rank_tier");

                    // Collect match-wide damage by inflictor (ability/item/autoattack "null")
                    if (pd.ContainsKey("damage_inflictor") && pd["damage_inflictor"] is Dictionary<string, object>)
                    {
                        Dictionary<string, object> di = (Dictionary<string, object>)pd["damage_inflictor"];
                        foreach (var dkv in di)
                        {
                            int dv = 0;
                            try { dv = Convert.ToInt32(dkv.Value, CultureInfo.InvariantCulture); } catch { dv = 0; }
                            if (dv > 0) ap.RawDamageInflictor[dkv.Key] = dv;
                        }
                    }

                    if (pd.ContainsKey("buyback_log") && pd["buyback_log"] is System.Collections.ArrayList)
                    {
                        am.IsParsed = true;
                        List<int> bbs = new List<int>();
                        foreach (object bo in (System.Collections.ArrayList)pd["buyback_log"])
                        {
                            Dictionary<string, object> bd = bo as Dictionary<string, object>;
                            if (bd != null) bbs.Add(GetInt(bd, "time"));
                        }
                        ap.BuybackCount = bbs.Count;
                        buybacksBySlot[ap.PlayerSlot] = bbs;
                    }

                    // Collect exact kill timestamps for chronological fight kill timelines
                    if (pd.ContainsKey("kills_log") && pd["kills_log"] is System.Collections.ArrayList)
                    {
                        foreach (object ko in (System.Collections.ArrayList)pd["kills_log"])
                        {
                            Dictionary<string, object> kd = ko as Dictionary<string, object>;
                            if (kd == null) continue;
                            string vk = GetStr(kd, "key");
                            if (!vk.StartsWith("npc_dota_hero_", StringComparison.OrdinalIgnoreCase)) continue;
                            HeroData vh = HeroFromNpc(vk, engine);
                            string vn = vh != null ? vh.name : HeroNameFromNpc(vk, engine);
                            allMatchKills.Add(new FightKillEvent
                            {
                                TimeSec = GetInt(kd, "time"),
                                KillerHeroId = ap.HeroId,
                                KillerHero = ap.Hero,
                                KillerName = ap.Hero != null ? ap.Hero.name : ap.Name,
                                KillerIsRadiant = ap.IsRadiant,
                                VictimHero = vh,
                                VictimName = vn,
                                VictimIsRadiant = !ap.IsRadiant,
                                Smoke = GetBool(kd, "smoke")
                            });
                        }
                    }

                    // Collect observer / sentry wards placed on the map
                    string[] wardKeys = new string[] { "obs_log", "sen_log" };
                    foreach (string wk in wardKeys)
                    {
                        if (!pd.ContainsKey(wk) || !(pd[wk] is System.Collections.ArrayList)) continue;
                        bool isObs = wk == "obs_log";
                        foreach (object wo in (System.Collections.ArrayList)pd[wk])
                        {
                            Dictionary<string, object> wd = wo as Dictionary<string, object>;
                            if (wd == null || GetBool(wd, "entityleft")) continue;
                            double wx = GetDouble(wd, "x", -1);
                            double wy = GetDouble(wd, "y", -1);
                            if (wx < 0 || wy < 0) continue;
                            double wu, wv;
                            GameCoordToUV(wx, wy, out wu, out wv);
                            int wt = GetInt(wd, "time");
                            am.AllWards.Add(new MapPoint
                            {
                                U = wu,
                                V = wv,
                                Kind = isObs ? "obs" : "sen",
                                HeroId = ap.HeroId,
                                IsRadiant = ap.IsRadiant,
                                TimeSec = wt,
                                Label = (isObs ? "Observer" : "Sentry") + " • " + FormatTime(wt),
                                Detail = (ap.Hero != null ? ap.Hero.name : ap.Name)
                            });
                        }
                    }

                    if (ap.IsRadiant) am.Radiant.Add(ap);
                    else am.Dire.Add(ap);
                    bySlot[ap.PlayerSlot] = ap;
                }
            }

            // Collect objectives
            System.Collections.ArrayList objs = root.ContainsKey("objectives") ? root["objectives"] as System.Collections.ArrayList : null;
            if (objs != null)
            {
                am.IsParsed = true;
                foreach (object oo in objs)
                {
                    Dictionary<string, object> od = oo as Dictionary<string, object>;
                    if (od == null) continue;
                    string type = GetStr(od, "type");
                    int t = GetInt(od, "time");
                    if (type == "CHAT_MESSAGE_FIRSTBLOOD")
                    {
                        int pSlot = GetInt(od, "player_slot");
                        AnalyzedPlayer killer = bySlot.ContainsKey(pSlot) ? bySlot[pSlot] : null;
                        int vSlot = GetInt(od, "victim_player_slot");
                        AnalyzedPlayer victim = bySlot.ContainsKey(vSlot) ? bySlot[vSlot] : null;

                        // Find exact timestamp / smoke flag from kills_log when available
                        FightKillEvent matchedKill = null;
                        if (killer != null && victim != null)
                        {
                            matchedKill = allMatchKills
                                .Where(ke => ke.KillerHeroId == killer.HeroId && ke.VictimHero != null && ke.VictimHero.id == victim.HeroId)
                                .OrderBy(ke => ke.TimeSec)
                                .FirstOrDefault();
                        }
                        if (matchedKill == null && t <= 0 && allMatchKills.Count > 0)
                        {
                            matchedKill = allMatchKills.OrderBy(ke => ke.TimeSec).FirstOrDefault();
                        }
                        int fbTime = (matchedKill != null && t <= 0) ? matchedKill.TimeSec : t;
                        bool fbSmoke = matchedKill != null && matchedKill.Smoke;

                        string fbOutcome = killer != null
                            ? (killer.IsRadiant ? "Победили Силы Света • Свет −0 / Тьма −1" : "Победили Силы Тьмы • Свет −1 / Тьма −0")
                            : "Первая кровь";

                        MatchEpisode fbEp = new MatchEpisode
                        {
                            TimeSec = fbTime,
                            Kind = "fb",
                            Team = killer != null ? (killer.IsRadiant ? "radiant" : "dire") : "neutral",
                            Title = "Первая кровь",
                            Detail = fbOutcome,
                            MapHint = "OpenDota не отдаёт x/y для первой крови — точные координаты появятся с .dem"
                        };
                        if (killer != null)
                        {
                            EpisodeActor kAct = new EpisodeActor
                            {
                                HeroId = killer.HeroId,
                                Hero = killer.Hero,
                                Name = killer.Hero != null ? killer.Hero.name : killer.Name,
                                IsRadiant = killer.IsRadiant,
                                RoleTag = "Выжил • " + FormatKillsRu(1),
                                KillsCount = 1
                            };
                            if (victim != null)
                            {
                                kAct.KilledHeroes.Add(new KilledHeroInfo
                                {
                                    Hero = victim.Hero,
                                    Name = victim.Hero != null ? victim.Hero.name : victim.Name,
                                    IsRadiant = victim.IsRadiant,
                                    Count = 1
                                });
                            }
                            fbEp.Actors.Add(kAct);
                        }
                        if (victim != null)
                        {
                            fbEp.Actors.Add(new EpisodeActor
                            {
                                HeroId = victim.HeroId,
                                Hero = victim.Hero,
                                Name = victim.Hero != null ? victim.Hero.name : victim.Name,
                                IsRadiant = victim.IsRadiant,
                                RoleTag = "Погиб",
                                DeathsCount = 1,
                                IsBad = true
                            });
                        }
                        if (killer != null && victim != null)
                        {
                            fbEp.KillTimeline.Add(new FightKillEvent
                            {
                                TimeSec = fbTime,
                                KillerHeroId = killer.HeroId,
                                KillerHero = killer.Hero,
                                KillerName = killer.Hero != null ? killer.Hero.name : killer.Name,
                                KillerIsRadiant = killer.IsRadiant,
                                VictimHero = victim.Hero,
                                VictimName = victim.Hero != null ? victim.Hero.name : victim.Name,
                                VictimIsRadiant = victim.IsRadiant,
                                Smoke = fbSmoke,
                                KillerPlayer = killer
                            });
                        }
                        am.Episodes.Add(fbEp);
                    }
                    else if (type == "CHAT_MESSAGE_ROSHAN_KILL")
                    {
                        int team = GetInt(od, "team");
                        double pitU, pitV, altU, altV; string pitLbl;
                        GetRoshanPitUV(t, out pitU, out pitV, out altU, out altV, out pitLbl);
                        MatchEpisode rEp = new MatchEpisode
                        {
                            TimeSec = t,
                            Kind = "roshan",
                            Team = team == 2 ? "radiant" : (team == 3 ? "dire" : "neutral"),
                            Title = "Рошан повержен",
                            Detail = team == 2 ? "Команда Света забрала Рошана" : (team == 3 ? "Команда Тьмы забрала Рошана" : ""),
                            HasPosition = true,
                            MapU = pitU,
                            MapV = pitV,
                            MapHint = "Позиция по циклу день/ночь (точное логово подтвердит .dem)"
                        };
                        rEp.MapPoints.Add(new MapPoint { U = pitU, V = pitV, Kind = "objective", IsRadiant = team == 2, Label = pitLbl, Detail = rEp.Detail });
                        rEp.MapPoints.Add(new MapPoint { U = altU, V = altV, Kind = "roshan_alt", Label = "Второе логово Рошана", Detail = "Пунктиром показано альтернативное логово" });
                        am.Episodes.Add(rEp);
                    }
                    else if (type == "CHAT_MESSAGE_AEGIS")
                    {
                        int pSlot = GetInt(od, "player_slot");
                        AnalyzedPlayer p = bySlot.ContainsKey(pSlot) ? bySlot[pSlot] : null;
                        double pitU, pitV, altU, altV; string pitLbl;
                        GetRoshanPitUV(t, out pitU, out pitV, out altU, out altV, out pitLbl);
                        MatchEpisode aEp = new MatchEpisode
                        {
                            TimeSec = t,
                            Kind = "aegis",
                            Team = p != null ? (p.IsRadiant ? "radiant" : "dire") : "neutral",
                            Title = "Эгида бессмертия",
                            Detail = p != null ? ((p.Hero != null ? p.Hero.name : p.Name) + " подобрал Aegis") : "",
                            HasPosition = true,
                            MapU = pitU,
                            MapV = pitV,
                            MapHint = "Позиция по циклу день/ночь (точное логово подтвердит .dem)"
                        };
                        if (p != null)
                        {
                            aEp.Actors.Add(new EpisodeActor { HeroId = p.HeroId, Hero = p.Hero, Name = p.Hero != null ? p.Hero.name : p.Name, IsRadiant = p.IsRadiant, RoleTag = "Aegis" });
                            aEp.MapPoints.Add(new MapPoint { U = pitU, V = pitV, Kind = "actor", HeroId = p.HeroId, IsRadiant = p.IsRadiant, Label = (p.Hero != null ? p.Hero.name : p.Name), Detail = "Подобрал Aegis" });
                        }
                        aEp.MapPoints.Add(new MapPoint { U = altU, V = altV, Kind = "roshan_alt", Label = "Второе логово Рошана" });
                        am.Episodes.Add(aEp);
                    }
                    else if (type == "building_kill")
                    {
                        string key = GetStr(od, "key");
                        int pSlot = GetInt(od, "player_slot");
                        AnalyzedPlayer p = bySlot.ContainsKey(pSlot) ? bySlot[pSlot] : null;
                        string lbl = PrettyBuildingKey(key);
                        bool isRadAtt = key.ToLowerInvariant().Contains("badguys");
                        double bu, bv;
                        bool hasPos = TryGetBuildingUV(key, out bu, out bv);
                        MatchEpisode bEp = new MatchEpisode
                        {
                            TimeSec = t,
                            Kind = "tower",
                            Team = isRadAtt ? "radiant" : "dire",
                            Title = "Пала " + lbl,
                            Detail = p != null ? ("Добил: " + (p.Hero != null ? p.Hero.name : p.Name)) : "",
                            HasPosition = hasPos,
                            MapU = bu,
                            MapV = bv,
                            MapHint = hasPos ? "Точная позиция строения" : "Координаты строения не определены"
                        };
                        if (hasPos)
                        {
                            bEp.MapPoints.Add(new MapPoint { U = bu, V = bv, Kind = "objective", IsRadiant = !isRadAtt, Label = lbl, Detail = bEp.Detail });
                            if (p != null)
                            {
                                bEp.MapPoints.Add(new MapPoint { U = bu, V = bv, Kind = "actor", HeroId = p.HeroId, IsRadiant = p.IsRadiant, Label = p.Hero != null ? p.Hero.name : p.Name, Detail = "Добил строение" });
                            }
                        }
                        if (p != null) bEp.Actors.Add(new EpisodeActor { HeroId = p.HeroId, Hero = p.Hero, Name = p.Hero != null ? p.Hero.name : p.Name, IsRadiant = p.IsRadiant, RoleTag = "Добил" });
                        am.Episodes.Add(bEp);
                    }
                    else if (type == "CHAT_MESSAGE_COURIER_LOST")
                    {
                        int lostTeam = GetInt(od, "team");
                        am.Episodes.Add(new MatchEpisode
                        {
                            TimeSec = t,
                            Kind = "courier",
                            Team = lostTeam == 2 ? "dire" : "radiant",
                            Title = "Убит курьер",
                            Detail = lostTeam == 2 ? "Свет потерял курьера" : "Тьма потеряла курьера",
                            IsBad = true,
                            MapHint = "OpenDota не отдаёт x/y гибели курьера — точная точка появится с .dem"
                        });
                    }
                }
            }

            // Collect teamfights & approximate deaths to flag bad buybacks
            System.Collections.ArrayList tfs = root.ContainsKey("teamfights") ? root["teamfights"] as System.Collections.ArrayList : null;
            List<MatchEpisode> fightEpisodes = new List<MatchEpisode>();
            if (tfs != null)
            {
                am.IsParsed = true;
                List<AnalyzedPlayer> allSlotOrder = am.Radiant.Concat(am.Dire).OrderBy(p => p.PlayerSlot < 128 ? p.PlayerSlot : (5 + (p.PlayerSlot - 128))).ToList();
                foreach (object tfo in tfs)
                {
                    Dictionary<string, object> td = tfo as Dictionary<string, object>;
                    if (td == null) continue;
                    int start = GetInt(td, "start");
                    int end = GetInt(td, "end");
                    int deaths = GetInt(td, "deaths");
                    int radDeaths = 0, direDeaths = 0;
                    double sumU = 0, sumV = 0; int posCnt = 0;
                    List<MapPoint> tfPoints = new List<MapPoint>();
                    List<EpisodeActor> tfActors = new List<EpisodeActor>();
                    List<EpisodeActor> rawTfActors = new List<EpisodeActor>();

                    System.Collections.ArrayList tfp = td.ContainsKey("players") ? td["players"] as System.Collections.ArrayList : null;
                    if (tfp != null)
                    {
                        for (int idx = 0; idx < tfp.Count && idx < allSlotOrder.Count; idx++)
                        {
                            Dictionary<string, object> pd = tfp[idx] as Dictionary<string, object>;
                            if (pd == null) continue;
                            AnalyzedPlayer ap = allSlotOrder[idx];
                            int d = GetInt(pd, "deaths");
                            int bb = GetInt(pd, "buybacks");
                            int dmg = GetInt(pd, "damage");
                            int heal = GetInt(pd, "healing");
                            if (ap.IsRadiant) radDeaths += d; else direDeaths += d;
                            if (d > 0)
                            {
                                List<int> dl;
                                if (!deathsApprox.TryGetValue(ap.PlayerSlot, out dl)) { dl = new List<int>(); deathsApprox[ap.PlayerSlot] = dl; }
                                dl.Add(end);
                            }

                            // Parse exact death coordinates from deaths_pos: { xStr: { yStr: count } }
                            if (pd.ContainsKey("deaths_pos") && pd["deaths_pos"] is Dictionary<string, object>)
                            {
                                Dictionary<string, object> xMap = (Dictionary<string, object>)pd["deaths_pos"];
                                foreach (var xkv in xMap)
                                {
                                    double gx;
                                    if (!double.TryParse(xkv.Key, NumberStyles.Any, CultureInfo.InvariantCulture, out gx)) continue;
                                    Dictionary<string, object> yMap = xkv.Value as Dictionary<string, object>;
                                    if (yMap == null) continue;
                                    foreach (var ykv in yMap)
                                    {
                                        double gy;
                                        if (!double.TryParse(ykv.Key, NumberStyles.Any, CultureInfo.InvariantCulture, out gy)) continue;
                                        double du, dv;
                                        GameCoordToUV(gx, gy, out du, out dv);
                                        sumU += du; sumV += dv; posCnt++;
                                        tfPoints.Add(new MapPoint
                                        {
                                            U = du,
                                            V = dv,
                                            Kind = "death",
                                            HeroId = ap.HeroId,
                                            IsRadiant = ap.IsRadiant,
                                            IsDead = true,
                                            Label = (ap.Hero != null ? ap.Hero.name : ap.Name) + " погиб",
                                            Detail = "Смерть в драке (" + FormatTime(start) + "–" + FormatTime(end) + ")",
                                            TimeSec = start
                                        });
                                    }
                                }
                            }

                            // Parse kills, ability_uses, and item_uses for this player during the fight
                            List<KilledHeroInfo> killedList = new List<KilledHeroInfo>();
                            int killsCount = 0;
                            if (pd.ContainsKey("killed") && pd["killed"] is Dictionary<string, object>)
                            {
                                Dictionary<string, object> kMap = (Dictionary<string, object>)pd["killed"];
                                foreach (var kkv in kMap)
                                {
                                    if (!kkv.Key.StartsWith("npc_dota_hero_", StringComparison.OrdinalIgnoreCase)) continue;
                                    int cnt = 0;
                                    try { cnt = Convert.ToInt32(kkv.Value, CultureInfo.InvariantCulture); } catch { cnt = 0; }
                                    if (cnt <= 0) continue;
                                    killsCount += cnt;
                                    HeroData vh = HeroFromNpc(kkv.Key, engine);
                                    string vn = vh != null ? vh.name : HeroNameFromNpc(kkv.Key, engine);
                                    killedList.Add(new KilledHeroInfo
                                    {
                                        Hero = vh,
                                        Name = vn,
                                        IsRadiant = !ap.IsRadiant,
                                        Count = cnt
                                    });
                                }
                            }

                            List<KeyValuePair<string, int>> abUses = ParseUseCounts(pd, "ability_uses", false);
                            List<KeyValuePair<string, int>> itUses = ParseUseCounts(pd, "item_uses", true);

                            // Store all candidates with any fight-window activity in RawActors so .dem can filter precisely by proximity/assists.
                            // Before .dem loads, use a stricter OpenDota threshold so mid/bot laning harass doesn't show up as fight participation.
                            bool rawCandidate = (d > 0 || bb > 0 || killsCount > 0 || dmg > 0 || heal >= 400);
                            int odMinDmg = start < 600 ? 450 : 250;
                            bool odIncluded = (d > 0 || bb > 0 || killsCount > 0 || dmg >= odMinDmg || heal >= 500);
                            if (rawCandidate)
                            {
                                string tag;
                                if (d > 0 && bb > 0)
                                    tag = d > 1 ? ("Байбек • погиб ×" + d) : "Байбек • погиб";
                                else if (d > 0)
                                    tag = d > 1 ? ("Погиб ×" + d) : "Погиб";
                                else if (bb > 0)
                                    tag = killsCount > 0 ? ("Выжил (байбек) • " + FormatKillsRu(killsCount)) : "Выжил (байбек)";
                                else if (killsCount > 0)
                                    tag = "Выжил • " + FormatKillsRu(killsCount);
                                else
                                    tag = "Выжил";

                                EpisodeActor actorObj = new EpisodeActor
                                {
                                    HeroId = ap.HeroId,
                                    Hero = ap.Hero,
                                    Name = ap.Hero != null ? ap.Hero.name : ap.Name,
                                    IsRadiant = ap.IsRadiant,
                                    RoleTag = tag,
                                    IsBad = d > 0,
                                    KillsCount = killsCount,
                                    DeathsCount = d,
                                    BuybacksCount = bb,
                                    KilledHeroes = killedList,
                                    AbilityUses = abUses,
                                    ItemUses = itUses
                                };
                                rawTfActors.Add(actorObj);
                                if (odIncluded) tfActors.Add(actorObj);
                            }
                        }
                    }

                    string winTeam = radDeaths < direDeaths ? "radiant" : (direDeaths < radDeaths ? "dire" : "neutral");
                    string outcomeText;
                    if (radDeaths < direDeaths)
                        outcomeText = string.Format("Победили Силы Света • Свет −{0} / Тьма −{1}", radDeaths, direDeaths);
                    else if (direDeaths < radDeaths)
                        outcomeText = string.Format("Победили Силы Тьмы • Свет −{0} / Тьма −{1}", radDeaths, direDeaths);
                    else
                        outcomeText = string.Format("Ничья • равный размен ({0} на {1})", radDeaths, direDeaths);

                    List<FightKillEvent> tfKills = allMatchKills
                        .Where(ke => ke.TimeSec >= start - 5 && ke.TimeSec <= end + 5)
                        .OrderBy(ke => ke.TimeSec)
                        .Select(ke =>
                        {
                            EpisodeActor kAct = tfActors.FirstOrDefault(a => a.HeroId == ke.KillerHeroId && a.IsRadiant == ke.KillerIsRadiant);
                            AnalyzedPlayer kPl = allSlotOrder.FirstOrDefault(pl => pl.HeroId == ke.KillerHeroId && pl.IsRadiant == ke.KillerIsRadiant);
                            return new FightKillEvent
                            {
                                TimeSec = ke.TimeSec,
                                KillerHeroId = ke.KillerHeroId,
                                KillerHero = ke.KillerHero,
                                KillerName = ke.KillerName,
                                KillerIsRadiant = ke.KillerIsRadiant,
                                VictimHero = ke.VictimHero,
                                VictimName = ke.VictimName,
                                VictimIsRadiant = ke.VictimIsRadiant,
                                Smoke = ke.Smoke,
                                KillerPlayer = kPl,
                                KillerAbilityUses = kAct != null ? kAct.AbilityUses : new List<KeyValuePair<string, int>>(),
                                KillerItemUses = kAct != null ? kAct.ItemUses : new List<KeyValuePair<string, int>>()
                            };
                        })
                        .ToList();

                    MatchEpisode fEp = new MatchEpisode
                    {
                        TimeSec = start,
                        EndTimeSec = end,
                        Kind = "fight",
                        Team = winTeam,
                        Title = string.Format("Драка ({0}–{1})", FormatTime(start), FormatTime(end)),
                        Detail = outcomeText,
                        HasPosition = posCnt > 0,
                        MapU = posCnt > 0 ? (sumU / posCnt) : 0.5,
                        MapV = posCnt > 0 ? (sumV / posCnt) : 0.5,
                        MapHint = posCnt > 0
                            ? "Точные точки смертей из OpenDota (ходы героев появятся с .dem)"
                            : "Нет координат смертей для этой драки",
                        MapPoints = tfPoints,
                        Actors = tfActors.OrderBy(a => a.IsRadiant ? 0 : 1).ThenByDescending(a => a.IsBad ? 1 : 0).ThenByDescending(a => a.KillsCount).ToList(),
                        RawActors = rawTfActors.OrderBy(a => a.IsRadiant ? 0 : 1).ThenByDescending(a => a.IsBad ? 1 : 0).ThenByDescending(a => a.KillsCount).ToList(),
                        KillTimeline = tfKills
                    };
                    fightEpisodes.Add(fEp);
                    am.Episodes.Add(fEp);
                }
            }

            // Buyback episodes + bad buyback detection
            foreach (var kv in buybacksBySlot)
            {
                AnalyzedPlayer p;
                if (!bySlot.TryGetValue(kv.Key, out p)) continue;
                List<int> dl = deathsApprox.ContainsKey(kv.Key) ? deathsApprox[kv.Key] : null;
                foreach (int bt in kv.Value)
                {
                    bool diedSoon = dl != null && dl.Any(dt => dt >= bt && dt - bt <= 55);
                    if (diedSoon) p.BadBuybacks++;
                    MatchEpisode bbEp = new MatchEpisode
                    {
                        TimeSec = bt,
                        Kind = "buyback",
                        Team = p.IsRadiant ? "radiant" : "dire",
                        Title = (diedSoon ? "Байбек в смерть: " : "Байбек: ") + (p.Hero != null ? p.Hero.name : p.Name),
                        Detail = diedSoon ? "Повторная смерть вскоре после выкупа" : "Игрок вернулся в драку",
                        IsBad = diedSoon,
                        MapHint = "OpenDota не отдаёт точку телепорта после байбека (появится с .dem)"
                    };
                    bbEp.Actors.Add(new EpisodeActor
                    {
                        HeroId = p.HeroId,
                        Hero = p.Hero,
                        Name = p.Hero != null ? p.Hero.name : p.Name,
                        IsRadiant = p.IsRadiant,
                        RoleTag = diedSoon ? "Байбек в смерть" : "Байбек",
                        IsBad = diedSoon
                    });

                    // Anchor buyback to nearest teamfight within ±65s if it has exact death points
                    MatchEpisode nearFight = fightEpisodes
                        .Where(fe => fe.HasPosition && Math.Abs(fe.TimeSec - bt) <= 65)
                        .OrderBy(fe => Math.Abs(fe.TimeSec - bt))
                        .FirstOrDefault();
                    if (nearFight != null)
                    {
                        bbEp.HasPosition = true;
                        bbEp.MapU = nearFight.MapU;
                        bbEp.MapV = nearFight.MapV;
                        bbEp.MapHint = "Ориентир по ближайшей драке (" + FormatTime(nearFight.TimeSec) + ")";
                        bbEp.MapPoints.Add(new MapPoint
                        {
                            U = nearFight.MapU,
                            V = nearFight.MapV,
                            Kind = "actor",
                            HeroId = p.HeroId,
                            IsRadiant = p.IsRadiant,
                            IsDead = diedSoon,
                            Label = (p.Hero != null ? p.Hero.name : p.Name),
                            Detail = bbEp.Title
                        });
                    }
                    am.Episodes.Add(bbEp);
                }
            }

            // If First Blood overlaps a parsed teamfight window (±35s), reuse killer/victim abilities & items
            foreach (MatchEpisode fbEp in am.Episodes.Where(e => e.Kind == "fb").ToList())
            {
                MatchEpisode nearTf = fightEpisodes
                    .Where(fe => fbEp.TimeSec >= fe.TimeSec - 35 && fbEp.TimeSec <= fe.TimeSec + 65)
                    .OrderBy(fe => Math.Abs(fe.TimeSec - fbEp.TimeSec))
                    .FirstOrDefault();
                if (nearTf == null) continue;
                foreach (EpisodeActor fbAct in fbEp.Actors)
                {
                    EpisodeActor matchAct = nearTf.Actors.FirstOrDefault(a => a.HeroId == fbAct.HeroId && a.IsRadiant == fbAct.IsRadiant);
                    if (matchAct == null) continue;
                    fbAct.AbilityUses = matchAct.AbilityUses;
                    fbAct.ItemUses = matchAct.ItemUses;
                }
                foreach (FightKillEvent ke in fbEp.KillTimeline)
                {
                    EpisodeActor kMatch = nearTf.Actors.FirstOrDefault(a => a.HeroId == ke.KillerHeroId && a.IsRadiant == ke.KillerIsRadiant);
                    if (kMatch == null) continue;
                    ke.KillerAbilityUses = kMatch.AbilityUses;
                    ke.KillerItemUses = kMatch.ItemUses;
                }
            }

            am.Episodes = am.Episodes.OrderBy(e => e.TimeSec).ToList();

            // Chat
            System.Collections.ArrayList chatRaw = root.ContainsKey("chat") ? root["chat"] as System.Collections.ArrayList : null;
            if (chatRaw != null)
            {
                am.IsParsed = true;
                foreach (object co in chatRaw)
                {
                    Dictionary<string, object> cd = co as Dictionary<string, object>;
                    if (cd == null) continue;
                    string type = GetStr(cd, "type");
                    int pSlot = GetInt(cd, "player_slot");
                    AnalyzedPlayer p = bySlot.ContainsKey(pSlot) ? bySlot[pSlot] : null;
                    string key = GetStr(cd, "key");
                    bool isWheel = type == "chatwheel";
                    string txt = key;
                    if (isWheel)
                    {
                        string mapped;
                        if (WheelPhrases.TryGetValue(key, out mapped)) txt = mapped;
                        else txt = "Колесо чата #" + key;
                    }
                    am.Chat.Add(new MatchChatLine
                    {
                        TimeSec = GetInt(cd, "time"),
                        PlayerSlot = pSlot,
                        IsRadiant = p != null ? p.IsRadiant : (pSlot < 128),
                        Author = p != null ? (p.Hero != null ? p.Hero.name : p.Name) : ("Слот " + pSlot),
                        HeroId = p != null ? p.HeroId : 0,
                        IsWheel = isWheel,
                        Text = txt
                    });
                }
            }

            // Infer roles + compute role-adjusted Ruiner scores
            InferTeamRoles(am.Radiant);
            InferTeamRoles(am.Dire);
            ScoreTeam(am.Radiant, am.DurationSec, am.RadiantWin);
            ScoreTeam(am.Dire, am.DurationSec, !am.RadiantWin);

            List<AnalyzedPlayer> all = am.Radiant.Concat(am.Dire).ToList();
            am.TopRuiner = all.OrderByDescending(p => p.RuinPct).ThenBy(p => p.Score).FirstOrDefault();
            am.Mvp = all.OrderByDescending(p => p.Score).ThenBy(p => p.RuinPct).FirstOrDefault();

            // Sort each team cleanly 1..5
            am.Radiant = am.Radiant.OrderBy(p => p.Role).ToList();
            am.Dire = am.Dire.OrderBy(p => p.Role).ToList();

            // Automatically apply cached .dem parse if already saved on disk
            DemParserService.TryLoadCachedDem(am, engine);

            return am;
        }

        private static void InferTeamRoles(List<AnalyzedPlayer> team)
        {
            if (team == null || team.Count == 0) return;
            // Core score = farm + net worth (prevents supports from being forced into Pos 1-3)
            List<AnalyzedPlayer> byFarm = team.OrderByDescending(p => p.NetWorth * 1.0 + p.LastHits * 25.0 + p.Gpm * 10.0).ToList();
            List<AnalyzedPlayer> cores = byFarm.Take(3).ToList();
            List<AnalyzedPlayer> supps = byFarm.Skip(3).ToList();

            // Assign roles 1,2,3 among top 3 by lane_role hints
            HashSet<int> usedRoles = new HashSet<int>();
            foreach (AnalyzedPlayer p in cores)
            {
                int pref = (p.LaneRole == 2) ? 2 : (p.LaneRole == 1 ? 1 : (p.LaneRole == 3 ? 3 : 0));
                if (pref >= 1 && pref <= 3 && !usedRoles.Contains(pref))
                {
                    p.Role = pref;
                    usedRoles.Add(pref);
                }
                else p.Role = 0;
            }
            int[] coreOrder = new int[] { 1, 2, 3 };
            foreach (AnalyzedPlayer p in cores)
            {
                if (p.Role != 0) continue;
                foreach (int r in coreOrder)
                {
                    if (!usedRoles.Contains(r)) { p.Role = r; usedRoles.Add(r); break; }
                }
            }

            // Assign 4 and 5 among supports (more wards / lower net worth => 5)
            List<AnalyzedPlayer> suppsSorted = supps.OrderByDescending(p => p.ObsPlaced * 2 + p.SenPlaced - p.NetWorth * 0.0005).ToList();
            if (suppsSorted.Count == 1) suppsSorted[0].Role = 4;
            else if (suppsSorted.Count >= 2)
            {
                suppsSorted[0].Role = 5;
                for (int i = 1; i < suppsSorted.Count; i++) suppsSorted[i].Role = 4;
            }
        }

        private static void ScoreTeam(List<AnalyzedPlayer> team, int durationSec, bool teamWon)
        {
            if (team == null || team.Count == 0) return;
            double mins = Math.Max(10.0, durationSec / 60.0);
            int totalHd = Math.Max(1, team.Sum(p => p.HeroDamage));
            int totalKills = Math.Max(1, team.Sum(p => p.Kills));
            int totalTd = Math.Max(1, team.Sum(p => p.TowerDamage));
            double avgGpm = Math.Max(1, team.Average(p => p.Gpm));

            foreach (AnalyzedPlayer p in team)
            {
                bool isCore = p.Role >= 1 && p.Role <= 3;
                double dpm = p.Deaths / mins;
                double kda = (p.Kills + p.Assists * 0.75) / Math.Max(1.0, p.Deaths);
                double hdShare = p.HeroDamage / (double)totalHd;
                double kp = (p.Kills + p.Assists) / (double)totalKills;
                double tdShare = p.TowerDamage / (double)totalTd;
                double score = 5.6;
                int ruinBonus = 0;

                // Abandon penalty
                if (p.LeaverStatus >= 2)
                {
                    score -= 4.2;
                    ruinBonus += 42;
                    p.NegTags.Add("Покинул игру");
                }

                // Deaths impact (adjusted: supports tolerate slightly more deaths)
                double dThreshold = isCore ? 0.19 : 0.25;
                if (dpm > dThreshold)
                {
                    double pen = Math.Min(3.4, (dpm - dThreshold) * (isCore ? 14.0 : 10.5));
                    score -= pen;
                    if (p.Deaths >= 10) { ruinBonus += 18; p.NegTags.Add("Фид (" + p.Deaths + " смертей)"); }
                    else if (p.Deaths >= 7 && dpm > (isCore ? 0.22 : 0.28)) { ruinBonus += 10; p.NegTags.Add("Много смертей (" + p.Deaths + ")"); }
                }
                else if (p.Deaths <= 2 && mins >= 20)
                {
                    score += 0.9;
                    p.PosTags.Add("Бережная игра");
                }

                // KDA & Kill Participation
                score += Math.Max(-1.4, Math.Min(1.9, (kda - 2.3) * 0.42));
                if (p.TeamfightPart >= 0)
                {
                    if (p.TeamfightPart >= 0.68) { score += 0.8; p.PosTags.Add("Участие в драках " + Math.Round(p.TeamfightPart * 100) + "%"); }
                    else if (p.TeamfightPart < 0.28 && mins >= 20) { score -= 1.0; ruinBonus += 10; p.NegTags.Add("Вне драк (" + Math.Round(p.TeamfightPart * 100) + "%)"); }
                }
                else if (kp >= 0.70)
                {
                    score += 0.6;
                    p.PosTags.Add("Активность " + Math.Round(kp * 100) + "%");
                }

                if (isCore)
                {
                    // Core GPM vs team avg & hero damage share
                    double gpmRel = p.Gpm / avgGpm;
                    score += Math.Max(-1.5, Math.Min(1.3, (gpmRel - 1.05) * 3.0));
                    if (p.Gpm < 360 && mins >= 20) { score -= 1.1; ruinBonus += 12; p.NegTags.Add("Низкий GPM (" + p.Gpm + ")"); }
                    if (hdShare >= 0.28) { score += 0.9; p.PosTags.Add("Топ урон (" + Math.Round(hdShare * 100) + "%)"); }
                    else if (hdShare < 0.13 && mins >= 18) { score -= 1.2; ruinBonus += 14; p.NegTags.Add("Мало урона (" + Math.Round(hdShare * 100) + "%)"); }
                    if (tdShare >= 0.35 && p.TowerDamage >= 3500) { score += 0.7; p.PosTags.Add("Пуш вышек"); }
                    if (p.LaneEff10 >= 0 && p.LaneEff10 < 45) { score -= 0.7; ruinBonus += 8; p.NegTags.Add("Провал линии (" + p.LaneEff10 + "%)"); }
                    else if (p.LaneEff10 >= 85) { score += 0.4; p.PosTags.Add("Сильная линия"); }
                }
                else
                {
                    // Support scoring: NO penalty for low farm/GPM! Reward wards, saves/heals, stuns
                    double wardsPer10 = (p.ObsPlaced + p.SenPlaced) / (mins / 10.0);
                    if (p.ObsPlaced == 0 && mins >= 18)
                    {
                        score -= 1.4;
                        ruinBonus += 16;
                        p.NegTags.Add("0 обсерверов");
                    }
                    else if (wardsPer10 >= 4.0)
                    {
                        score += 1.0;
                        p.PosTags.Add("Вижн (" + p.ObsPlaced + "/" + p.SenPlaced + ")");
                    }
                    else if (p.ObsPlaced < 3 && mins >= 25)
                    {
                        score -= 0.5;
                        p.NegTags.Add("Мало вардов");
                    }
                    if (p.HeroHealing >= 3000) { score += 0.7; p.PosTags.Add("Хил / сейв"); }
                    if (p.Stuns >= 35) { score += 0.5; p.PosTags.Add("Контроль (" + Math.Round(p.Stuns) + "с)"); }
                    if (hdShare < 0.08 && p.HeroHealing < 2000 && mins >= 20)
                    {
                        score -= 0.5;
                        p.NegTags.Add("Мало импакта");
                    }
                }

                // Bad buybacks
                if (p.BadBuybacks > 0)
                {
                    score -= Math.Min(1.6, p.BadBuybacks * 0.8);
                    ruinBonus += p.BadBuybacks * 10;
                    p.NegTags.Add(p.BadBuybacks > 1 ? ("Байбек в смерть ×" + p.BadBuybacks) : "Байбек в смерть");
                }

                // Win/loss gentle context
                score += teamWon ? 0.45 : -0.35;

                // Clamp score 0..10
                p.Score = Math.Max(0.2, Math.Min(10.0, Math.Round(score, 1)));
                int ruin = (int)Math.Round(Math.Max(0, Math.Min(100, (6.4 - p.Score) * 16.5 + ruinBonus * 0.65)));
                p.RuinPct = ruin;

                if (p.PosTags.Count == 0 && p.Score >= 7.0) p.PosTags.Add("Стабильная игра");
                if (p.NegTags.Count == 0 && p.Score < 4.5) p.NegTags.Add("Слабый импакт");
            }
        }

        public static void FetchSmurfReportAsync(long accountId, Action<SmurfReport, string> cb)
        {
            FetchSmurfReportAsync(accountId, true, cb);
        }

        public static void FetchSmurfReportAsync(long accountId, bool includeTopHeroes, Action<SmurfReport, string> cb)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    SmurfReport rep = new SmurfReport();
                    rep.AccountId = accountId;
                    rep.SteamId64 = accountId + SteamId64Offset;
                    rep.ProfileUrl = "https://steamcommunity.com/profiles/" + rep.SteamId64;

                    JavaScriptSerializer js = MakeSerializer();
                    Dictionary<string, object> pl = js.Deserialize<Dictionary<string, object>>(HttpGet("https://api.opendota.com/api/players/" + accountId, 12000));
                    if (pl != null && pl.ContainsKey("profile") && pl["profile"] is Dictionary<string, object>)
                    {
                        Dictionary<string, object> pr = (Dictionary<string, object>)pl["profile"];
                        rep.PersonaName = GetStr(pr, "personaname");
                        rep.AvatarUrl = GetStr(pr, "avatarfull");
                        string purl = GetStr(pr, "profileurl");
                        if (!string.IsNullOrEmpty(purl)) rep.ProfileUrl = purl;
                    }
                    if (pl != null) rep.RankTier = GetInt(pl, "rank_tier");

                    Dictionary<string, object> wl = js.Deserialize<Dictionary<string, object>>(HttpGet("https://api.opendota.com/api/players/" + accountId + "/wl", 10000));
                    if (wl != null)
                    {
                        rep.TotalWins = GetInt(wl, "win");
                        rep.TotalLosses = GetInt(wl, "lose");
                    }

                    System.Collections.ArrayList rec = js.Deserialize<System.Collections.ArrayList>(HttpGet("https://api.opendota.com/api/players/" + accountId + "/recentMatches", 12000));
                    if (rec != null && rec.Count > 0)
                    {
                        rep.RecentGames = rec.Count;
                        int curStreak = 0, maxStreak = 0;
                        double sumGpm = 0, sumK = 0, sumD = 0, sumA = 0;
                        foreach (object o in rec)
                        {
                            Dictionary<string, object> rd = o as Dictionary<string, object>;
                            if (rd == null) continue;
                            bool isRad = GetInt(rd, "player_slot") < 128;
                            bool won = isRad == GetBool(rd, "radiant_win");
                            if (won) { rep.RecentWins++; curStreak++; if (curStreak > maxStreak) maxStreak = curStreak; }
                            else curStreak = 0;
                            sumGpm += GetInt(rd, "gold_per_min");
                            sumK += GetInt(rd, "kills");
                            sumD += GetInt(rd, "deaths");
                            sumA += GetInt(rd, "assists");
                        }
                        rep.MaxWinStreak = maxStreak;
                        rep.AvgGpm = Math.Round(sumGpm / rec.Count);
                        rep.AvgKills = Math.Round(sumK / rec.Count, 1);
                        rep.AvgDeaths = Math.Round(sumD / rec.Count, 1);
                        rep.AvgAssists = Math.Round(sumA / rec.Count, 1);
                    }

                    if (includeTopHeroes)
                    {
                        System.Collections.ArrayList heroes = js.Deserialize<System.Collections.ArrayList>(HttpGet("https://api.opendota.com/api/players/" + accountId + "/heroes", 10000));
                        if (heroes != null)
                        {
                            foreach (object ho in heroes)
                            {
                                Dictionary<string, object> hd = ho as Dictionary<string, object>;
                                if (hd == null) continue;
                                int g = GetInt(hd, "games");
                                if (g <= 0) continue;
                                rep.TopHeroes.Add(new SmurfHeroStat { HeroId = GetInt(hd, "hero_id"), Games = g, Wins = GetInt(hd, "win") });
                                if (rep.TopHeroes.Count >= 5) break;
                            }
                        }
                    }

                    int totalGames = rep.TotalWins + rep.TotalLosses;
                    if (totalGames == 0 && rep.RecentGames == 0)
                    {
                        rep.IsPrivateOrEmpty = true;
                        rep.Verdict = "Профиль скрыт или нет матчей в OpenDota";
                        rep.Reasons.Add("Закрытая история матчей");
                        if (cb != null) cb(rep, "");
                        return;
                    }

                    // Honest heuristic Smurf Risk (0..100%)
                    int risk = 0;
                    double overallWr = totalGames > 0 ? (rep.TotalWins * 100.0 / totalGames) : 50.0;
                    double recWr = rep.RecentGames > 0 ? (rep.RecentWins * 100.0 / rep.RecentGames) : 50.0;
                    int medal = rep.RankTier / 10;

                    if (totalGames > 0 && totalGames < 250 && medal >= 5) { risk += 32; rep.Reasons.Add("Мало матчей (" + totalGames + ") для ранга " + GetRankLabel(rep.RankTier)); }
                    else if (totalGames > 0 && totalGames < 500 && medal >= 6) { risk += 22; rep.Reasons.Add("Молодой аккаунт (" + totalGames + " игр) на высоком ранге"); }
                    if (overallWr >= 60 && totalGames >= 40) { risk += 24; rep.Reasons.Add("Высокий общий винрейт (" + Math.Round(overallWr, 1) + "%)"); }
                    else if (overallWr >= 56 && totalGames >= 40) { risk += 10; rep.Reasons.Add("Повышенный винрейт (" + Math.Round(overallWr, 1) + "%)"); }
                    if (rep.RecentGames >= 12 && recWr >= 72) { risk += 22; rep.Reasons.Add("Серия побед: " + rep.RecentWins + "/" + rep.RecentGames + " (" + Math.Round(recWr) + "%)"); }
                    if (rep.MaxWinStreak >= 7) { risk += 14; rep.Reasons.Add("Винстрик " + rep.MaxWinStreak + " игр подряд"); }
                    if (rep.AvgGpm >= 650 && medal <= 6) { risk += 16; rep.Reasons.Add("Высокий средний GPM (" + rep.AvgGpm + ")"); }
                    if (rep.AvgDeaths <= 3.5 && rep.AvgKills >= 10 && rep.RecentGames >= 10) { risk += 16; rep.Reasons.Add("Сильный средний KDA (" + rep.AvgKills + "/" + rep.AvgDeaths + "/" + rep.AvgAssists + ")"); }

                    rep.SmurfPct = Math.Max(0, Math.Min(100, risk));
                    if (rep.SmurfPct >= 60) rep.Verdict = "Высокий риск смурфа";
                    else if (rep.SmurfPct >= 32) rep.Verdict = "Подозрительная активность";
                    else rep.Verdict = "Обычный аккаунт";

                    if (rep.Reasons.Count == 0) rep.Reasons.Add("Явных признаков смурфа не найдено");
                    if (cb != null) cb(rep, "");
                }
                catch (WebException wex)
                {
                    HttpWebResponse hr = wex.Response as HttpWebResponse;
                    if (hr != null && (int)hr.StatusCode == 429)
                    {
                        if (cb != null) cb(null, "429: лимит запросов OpenDota (60/мин)");
                        return;
                    }
                    if (cb != null) cb(null, wex.Message);
                }
                catch (Exception ex)
                {
                    if (cb != null) cb(null, ex.Message);
                }
            });
        }
    }

    // ===== Stage 2: Native Go .dem Replay Parser Integration (dotabuff/manta) =====
    public static class DemParserService
    {
        public const string DemParserDownloadUrl = "https://github.com/1gnor/DotaDrafter/releases/latest/download/demparser.exe";

        public static string GetToolsDir()
        {
            string d = System.IO.Path.Combine(CloudSyncService.GetAppDir(), "tools");
            try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
            return d;
        }

        public static string GetReplaysDir()
        {
            string d = System.IO.Path.Combine(CloudSyncService.GetAppDir(), "replays");
            try { if (!Directory.Exists(d)) Directory.CreateDirectory(d); } catch { }
            return d;
        }

        public static string FindDemParserExe()
        {
            try
            {
                string beside = System.IO.Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "demparser.exe");
                if (File.Exists(beside)) return beside;
            }
            catch { }
            string inTools = System.IO.Path.Combine(GetToolsDir(), "demparser.exe");
            if (File.Exists(inTools)) return inTools;
            return "";
        }

        public static string GetReplayCachePath(long matchId)
        {
            return System.IO.Path.Combine(GetReplaysDir(), "match_" + matchId + ".json");
        }

        public static bool TryLoadCachedDem(AnalyzedMatch am, DraftEngine engine)
        {
            if (am == null || am.MatchId <= 0) return false;
            try
            {
                string cache = GetReplayCachePath(am.MatchId);
                if (!File.Exists(cache)) return false;
                string json = File.ReadAllText(cache, Encoding.UTF8);
                return ApplyDemJson(am, json, engine);
            }
            catch { return false; }
        }

        public static void DownloadAndParseAsync(AnalyzedMatch am, DraftEngine engine, Action<string> onProgress, Action<bool, string> onDone)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                string tmpDem = "";
                try
                {
                    if (am == null || am.MatchId <= 0)
                    {
                        if (onDone != null) onDone(false, "Матч не загружен.");
                        return;
                    }

                    string cacheJson = GetReplayCachePath(am.MatchId);
                    if (File.Exists(cacheJson))
                    {
                        if (onProgress != null) onProgress("Чтение кэша .dem...");
                        if (ApplyDemJson(am, File.ReadAllText(cacheJson, Encoding.UTF8), engine))
                        {
                            if (onDone != null) onDone(true, "");
                            return;
                        }
                    }

                    CloudSyncService.EnsureTls12();
                    string parserExe = FindDemParserExe();
                    if (string.IsNullOrEmpty(parserExe))
                    {
                        if (onProgress != null) onProgress("Скачивание парсера demparser.exe...");
                        string dstParser = System.IO.Path.Combine(GetToolsDir(), "demparser.exe");
                        try
                        {
                            DownloadFileWithProgress(DemParserDownloadUrl, dstParser, "Скачивание demparser.exe", onProgress);
                            parserExe = dstParser;
                        }
                        catch (Exception dex)
                        {
                            if (onDone != null) onDone(false, "Парсер demparser.exe не найден локально и пока не опубликован в релизе (" + dex.Message + ").");
                            return;
                        }
                    }

                    if (string.IsNullOrEmpty(am.ReplayUrl))
                    {
                        if (onDone != null) onDone(false, "OpenDota не вернул ссылку на реплей для этого матча.");
                        return;
                    }

                    tmpDem = System.IO.Path.Combine(GetReplaysDir(), "tmp_" + am.MatchId + ".dem.bz2");
                    DownloadFileWithProgress(am.ReplayUrl, tmpDem, "Скачивание реплея", onProgress);

                    if (onProgress != null) onProgress("Разбор combat log и координат героев...");
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = parserExe,
                        Arguments = "-in \"" + tmpDem + "\" -out \"" + cacheJson + "\"",
                        UseShellExecute = false,
                        CreateNoWindow = true,
                        RedirectStandardError = true,
                        RedirectStandardOutput = true
                    };
                    using (Process proc = Process.Start(psi))
                    {
                        proc.WaitForExit(120000);
                        if (!proc.HasExited)
                        {
                            try { proc.Kill(); } catch { }
                            if (onDone != null) onDone(false, "Превышено время разбора реплея.");
                            return;
                        }
                        if (proc.ExitCode != 0 && !File.Exists(cacheJson))
                        {
                            string errTxt = "";
                            try { errTxt = proc.StandardError.ReadToEnd(); } catch { }
                            if (onDone != null) onDone(false, "Ошибка demparser: " + (string.IsNullOrEmpty(errTxt) ? ("код " + proc.ExitCode) : errTxt));
                            return;
                        }
                    }

                    if (!File.Exists(cacheJson))
                    {
                        if (onDone != null) onDone(false, "demparser не создал файл результата.");
                        return;
                    }
                    string parsed = File.ReadAllText(cacheJson, Encoding.UTF8);
                    bool ok = ApplyDemJson(am, parsed, engine);
                    if (!ok)
                    {
                        try { File.Delete(cacheJson); } catch { }
                        if (onDone != null) onDone(false, "Не удалось прочитать разобранный файл реплея.");
                        return;
                    }
                    if (onDone != null) onDone(true, "");
                }
                catch (Exception ex)
                {
                    if (onDone != null) onDone(false, ex.Message);
                }
                finally
                {
                    if (!string.IsNullOrEmpty(tmpDem))
                    {
                        try { if (File.Exists(tmpDem)) File.Delete(tmpDem); } catch { }
                    }
                }
            });
        }

        private static void DownloadFileWithProgress(string url, string dstPath, string label, Action<string> onProgress)
        {
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = "GET";
            req.Timeout = 20000;
            req.ReadWriteTimeout = 30000;
            req.UserAgent = "DotaDrafter/1.4";
            req.AllowAutoRedirect = true;
            using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
            using (Stream rs = resp.GetResponseStream())
            using (FileStream fs = File.Create(dstPath))
            {
                long total = resp.ContentLength;
                byte[] buf = new byte[64 * 1024];
                long got = 0;
                int lastPct = -1;
                int n;
                while ((n = rs.Read(buf, 0, buf.Length)) > 0)
                {
                    fs.Write(buf, 0, n);
                    got += n;
                    if (onProgress != null && total > 0)
                    {
                        int pct = (int)(got * 100 / total);
                        if (pct != lastPct && (pct % 5 == 0 || pct == 100))
                        {
                            lastPct = pct;
                            onProgress(string.Format("{0}: {1}% ({2:0.0} / {3:0.0} МБ)", label, pct, got / 1048576.0, total / 1048576.0));
                        }
                    }
                }
            }
        }

        private static int GetIntObj(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToInt32(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static double GetDblObj(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return 0;
            try { return Convert.ToDouble(v, CultureInfo.InvariantCulture); } catch { return 0; }
        }

        private static string GetStrObj(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return "";
            return Convert.ToString(v);
        }

        private static bool GetBoolObj(Dictionary<string, object> d, string k)
        {
            object v;
            if (d == null || !d.TryGetValue(k, out v) || v == null) return false;
            try { return Convert.ToBoolean(v); } catch { return false; }
        }

        private static HeroData MatchHeroNpc(string npc, DraftEngine engine)
        {
            if (string.IsNullOrEmpty(npc) || engine == null || engine.Heroes == null) return null;
            string s = npc;
            if (s.StartsWith("npc_dota_hero_", StringComparison.OrdinalIgnoreCase))
                s = s.Substring("npc_dota_hero_".Length);
            foreach (HeroData h in engine.Heroes)
            {
                if (string.Equals(h.slug, s, StringComparison.OrdinalIgnoreCase)) return h;
            }
            string compact = s.Replace("_", "");
            foreach (HeroData h in engine.Heroes)
            {
                if (string.Equals(h.slug.Replace("_", ""), compact, StringComparison.OrdinalIgnoreCase)) return h;
            }
            return null;
        }

        private static string CleanInflictorLabel(string key, string heroSlug, DraftEngine engine)
        {
            if (string.IsNullOrEmpty(key) || key == "attack") return "Атака";
            if (key == "illusion") return "Иллюзия (атака)";
            if (key.StartsWith("item_", StringComparison.OrdinalIgnoreCase))
                return MatchAnalyzerEngine.PrettifyItemKey(key.Substring(5), engine);
            if (key.StartsWith("npc_dota_", StringComparison.OrdinalIgnoreCase))
            {
                string low = key.ToLowerInvariant();
                if (low.Contains("brewmaster_earth")) return "Brewling (Earth)";
                if (low.Contains("brewmaster_fire")) return "Brewling (Fire)";
                if (low.Contains("brewmaster_storm")) return "Brewling (Storm)";
                if (low.Contains("brewmaster_void")) return "Brewling (Void)";
                if (low.Contains("lone_druid_bear")) return "Spirit Bear";
                if (low.Contains("visage_familiar")) return "Familiar";
                if (low.Contains("warlock_golem")) return "Warlock Golem";
                if (low.Contains("warlock_minor_imp")) return "Imp (Warlock)";
                if (low.Contains("shadow_shaman_ward") || low.Contains("shadow_shaman_mass_serpent_ward")) return "Serpent Ward";
                if (low.Contains("witch_doctor_death_ward")) return "Death Ward";
                if (low.Contains("venomancer_plague_ward")) return "Plague Ward";
                if (low.Contains("lycan_wolf")) return "Lycan Wolf";
                if (low.Contains("beastmaster_boar")) return "Boar";
                if (low.Contains("beastmaster_hawk")) return "Hawk";
                if (low.Contains("broodmother_spiderling")) return "Spiderling";
                if (low.Contains("broodmother_spiderite")) return "Spiderite";
                if (low.Contains("broodmother_spider")) return "Spiderling";
                if (low.Contains("invoker_forged_spirit")) return "Forged Spirit";
                if (low.Contains("eidolon")) return "Eidolon";
                if (low.Contains("furion_treant_large") || low.Contains("furion_greater_treant")) return "Greater Treant";
                if (low.Contains("furion_treant")) return "Treant";
                if (low.Contains("undying_zombie")) return "Zombie";
                if (low.Contains("clinkz_skeleton")) return "Skeleton Archer";
                if (low.Contains("wraith_king_skeleton")) return "Skeleton";
                if (low.Contains("pugna_nether_ward")) return "Nether Ward";
                if (low.Contains("weaver_swarm")) return "The Swarm";
                if (low.Contains("techies_land_mine")) return "Proximity Mine";
                if (low.Contains("techies_remote_mine")) return "Remote Mine";
                if (low.Contains("necronomicon_warrior")) return "Necronomicon Warrior";
                if (low.Contains("necronomicon_archer")) return "Necronomicon Archer";
                if (low.Contains("gyrocopter_homing_missile")) return "Homing Missile";
                if (low.Contains("grimstroke_ink_creature")) return "Phantom";
                if (low.Contains("rattletrap_cog")) return "Power Cog";
                if (low.Contains("elder_titan_ancestral_spirit")) return "Astral Spirit";
                if (low.Contains("phoenix_sun")) return "Supernova";
                if (low.Contains("zeus_cloud")) return "Nimbus";
                if (low.Contains("templar_assassin_psionic_trap")) return "Psionic Trap";
                if (low.Contains("bex_cosmic_horror")) return "Cosmic Horror";
                string stripped = Regex.Replace(low.Replace("npc_dota_neutral_", "").Replace("npc_dota_unit_", "").Replace("npc_dota_", ""), @"_?\d+$", "").Replace("_", " ").Trim();
                if (!string.IsNullOrEmpty(stripped))
                    return "Саммон: " + CultureInfo.InvariantCulture.TextInfo.ToTitleCase(stripped);
                return "Саммон";
            }
            return MatchAnalyzerEngine.PrettifyAbilityKey(key, heroSlug);
        }

        public static bool ApplyDemJson(AnalyzedMatch am, string json, DraftEngine engine)
        {
            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 64 * 1024 * 1024;
            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(json);
            if (root == null || !GetBoolObj(root, "ok")) return false;

            // 1. Parse hero movement tracks (1s samples)
            MatchTrajectoryData td = new MatchTrajectoryData { Loaded = true, Source = "dem", MinTimeSec = int.MaxValue, MaxTimeSec = int.MinValue };
            System.Collections.ArrayList tracks = root.ContainsKey("tracks") ? root["tracks"] as System.Collections.ArrayList : null;
            if (tracks != null)
            {
                foreach (object to in tracks)
                {
                    Dictionary<string, object> tr = to as Dictionary<string, object>;
                    if (tr == null) continue;
                    string npc = GetStrObj(tr, "npc");
                    int team = GetIntObj(tr, "team");
                    HeroData hd = MatchHeroNpc(npc, engine);
                    if (hd == null) continue;
                    td.HeroLookup[hd.id] = hd;
                    System.Collections.ArrayList pts = tr.ContainsKey("pts") ? tr["pts"] as System.Collections.ArrayList : null;
                    if (pts == null) continue;
                    List<TrajectorySample> list = new List<TrajectorySample>(pts.Count);
                    foreach (object po in pts)
                    {
                        System.Collections.ArrayList arr = po as System.Collections.ArrayList;
                        if (arr == null || arr.Count < 4) continue;
                        int sec = Convert.ToInt32(arr[0], CultureInfo.InvariantCulture);
                        double u = Convert.ToInt32(arr[1], CultureInfo.InvariantCulture) / 1000.0;
                        double v = Convert.ToInt32(arr[2], CultureInfo.InvariantCulture) / 1000.0;
                        bool alive = Convert.ToInt32(arr[3], CultureInfo.InvariantCulture) != 0;
                        if (sec < td.MinTimeSec) td.MinTimeSec = sec;
                        if (sec > td.MaxTimeSec) td.MaxTimeSec = sec;
                        list.Add(new TrajectorySample { TimeSec = sec, HeroId = hd.id, IsRadiant = (team == 2), U = u, V = v, Alive = alive });
                    }
                    if (list.Count > 0) td.ByHeroId[hd.id] = list;
                }
            }
            if (td.ByHeroId.Count > 0) am.Trajectories = td;

            // 1b. Parse teleport events (item_tpscroll, travel_boots, twin_gate, abilities)
            am.Teleports.Clear();
            System.Collections.ArrayList tpArr = root.ContainsKey("teleports") ? root["teleports"] as System.Collections.ArrayList : null;
            if (tpArr != null)
            {
                foreach (object tpo in tpArr)
                {
                    Dictionary<string, object> tpd = tpo as Dictionary<string, object>;
                    if (tpd == null) continue;
                    string npc = GetStrObj(tpd, "hero");
                    HeroData hd = MatchHeroNpc(npc, engine);
                    am.Teleports.Add(new DemTeleportEvent
                    {
                        TimeSec = GetIntObj(tpd, "t"),
                        HeroId = hd != null ? hd.id : 0,
                        Hero = hd,
                        IsRadiant = GetIntObj(tpd, "team") == 2,
                        Key = GetStrObj(tpd, "key"),
                        FromU = GetDblObj(tpd, "from_u"),
                        FromV = GetDblObj(tpd, "from_v"),
                        ToU = GetDblObj(tpd, "to_u"),
                        ToV = GetDblObj(tpd, "to_v")
                    });
                }
            }

            // 2. Parse exact per-kill combat log entries
            List<Dictionary<string, object>> demKills = new List<Dictionary<string, object>>();
            System.Collections.ArrayList killsArr = root.ContainsKey("kills") ? root["kills"] as System.Collections.ArrayList : null;
            if (killsArr != null)
            {
                foreach (object ko in killsArr)
                {
                    Dictionary<string, object> kd = ko as Dictionary<string, object>;
                    if (kd != null) demKills.Add(kd);
                }
            }

            int matched = 0;
            foreach (MatchEpisode ep in am.Episodes)
            {
                if (ep.Kind != "fight" && ep.Kind != "fb") continue;
                foreach (FightKillEvent ke in ep.KillTimeline)
                {
                    Dictionary<string, object> best = null;
                    int bestDiff = int.MaxValue;
                    foreach (Dictionary<string, object> dk in demKills)
                    {
                        HeroData dv = MatchHeroNpc(GetStrObj(dk, "victim"), engine);
                        if (dv == null || ke.VictimHero == null || dv.id != ke.VictimHero.id) continue;
                        int dt = GetIntObj(dk, "t");
                        int diff = Math.Abs(dt - ke.TimeSec);
                        if (diff > 10) continue;
                        HeroData dkHero = MatchHeroNpc(GetStrObj(dk, "killer"), engine);
                        if (dkHero != null && ke.KillerHero != null && dkHero.id == ke.KillerHero.id) diff -= 3;
                        if (diff < bestDiff) { bestDiff = diff; best = dk; }
                    }
                    if (best == null) continue;

                    matched++;
                    ke.HasExactKillDamage = true;
                    ke.ExactDamageBreakdown.Clear();
                    ke.AssistDamageBreakdown.Clear();
                    ke.TargetedAbilities.Clear();
                    ke.TargetedItems.Clear();

                    string kSlug = ke.KillerHero != null ? ke.KillerHero.slug : "";
                    System.Collections.ArrayList dmgList = best.ContainsKey("damage") ? best["damage"] as System.Collections.ArrayList : null;
                    if (dmgList != null)
                    {
                        foreach (object dmo in dmgList)
                        {
                            Dictionary<string, object> dm = dmo as Dictionary<string, object>;
                            if (dm == null) continue;
                            string inf = GetStrObj(dm, "inflictor");
                            ke.ExactDamageBreakdown.Add(new KillDamageEntry
                            {
                                AbilityKey = inf,
                                Label = CleanInflictorLabel(inf, kSlug, engine),
                                DamageType = GetStrObj(dm, "type"),
                                Amount = GetIntObj(dm, "amount"),
                                Hits = GetIntObj(dm, "hits")
                            });
                        }
                    }

                    System.Collections.ArrayList aList = best.ContainsKey("assist_damage") ? best["assist_damage"] as System.Collections.ArrayList : null;
                    if (aList != null)
                    {
                        foreach (object ao in aList)
                        {
                            Dictionary<string, object> ad = ao as Dictionary<string, object>;
                            if (ad == null) continue;
                            string attNpc = GetStrObj(ad, "attacker");
                            HeroData ah = MatchHeroNpc(attNpc, engine);
                            string inf = GetStrObj(ad, "inflictor");
                            ke.AssistDamageBreakdown.Add(new KillDamageEntry
                            {
                                AbilityKey = inf,
                                Label = CleanInflictorLabel(inf, ah != null ? ah.slug : "", engine),
                                DamageType = GetStrObj(ad, "type"),
                                Amount = GetIntObj(ad, "amount"),
                                Hits = GetIntObj(ad, "hits"),
                                AttackerName = ah != null ? ah.name : attNpc,
                                AttackerHero = ah
                            });
                        }
                    }

                    System.Collections.ArrayList tAb = best.ContainsKey("targeted") ? best["targeted"] as System.Collections.ArrayList : null;
                    if (tAb != null)
                    {
                        foreach (object to in tAb)
                        {
                            Dictionary<string, object> tdItem = to as Dictionary<string, object>;
                            if (tdItem != null) ke.TargetedAbilities.Add(new KeyValuePair<string, int>(GetStrObj(tdItem, "key"), GetIntObj(tdItem, "count")));
                        }
                    }
                    System.Collections.ArrayList tIt = best.ContainsKey("items") ? best["items"] as System.Collections.ArrayList : null;
                    if (tIt != null)
                    {
                        foreach (object io in tIt)
                        {
                            Dictionary<string, object> idItem = io as Dictionary<string, object>;
                            if (idItem != null) ke.TargetedItems.Add(new KeyValuePair<string, int>(GetStrObj(idItem, "key"), GetIntObj(idItem, "count")));
                        }
                    }

                    // Update exact First Blood coordinates from .dem!
                    if (ep.Kind == "fb" && GetBoolObj(best, "has_pos"))
                    {
                        double fu = GetDblObj(best, "u");
                        double fv = GetDblObj(best, "v");
                        ep.HasPosition = true;
                        ep.MapU = fu;
                        ep.MapV = fv;
                        ep.MapHint = "Точные координаты первой крови (из .dem)";
                        ep.MapPoints.Clear();
                        if (ke.VictimHero != null)
                            ep.MapPoints.Add(new MapPoint { U = fu, V = fv, Kind = "death", HeroId = ke.VictimHero.id, IsRadiant = ke.VictimIsRadiant, IsDead = true, Label = ke.VictimName + " погиб" });
                        if (ke.KillerHero != null)
                            ep.MapPoints.Add(new MapPoint { U = fu, V = fv, Kind = "actor", HeroId = ke.KillerHero.id, IsRadiant = ke.KillerIsRadiant, Label = ke.KillerName });
                    }
                }
            }

            // 3. Exact Roshan & Aegis pit positions from .dem
            System.Collections.ArrayList roshArr = root.ContainsKey("roshan") ? root["roshan"] as System.Collections.ArrayList : null;
            if (roshArr != null)
            {
                foreach (MatchEpisode ep in am.Episodes)
                {
                    if (ep.Kind != "roshan" && ep.Kind != "aegis") continue;
                    Dictionary<string, object> bestR = null;
                    int bestD = int.MaxValue;
                    foreach (object ro in roshArr)
                    {
                        Dictionary<string, object> rd = ro as Dictionary<string, object>;
                        if (rd == null || !GetBoolObj(rd, "has_pos")) continue;
                        int diff = Math.Abs(GetIntObj(rd, "t") - ep.TimeSec);
                        if (diff <= 15 && diff < bestD) { bestD = diff; bestR = rd; }
                    }
                    if (bestR == null) continue;
                    double ru = GetDblObj(bestR, "u");
                    double rv = GetDblObj(bestR, "v");
                    ep.HasPosition = true;
                    ep.MapU = ru;
                    ep.MapV = rv;
                    ep.MapHint = "Точное логово Рошана (из .dem)";
                    ep.MapPoints.RemoveAll(m => m.Kind == "roshan_alt");
                    foreach (MapPoint mp in ep.MapPoints)
                    {
                        if (mp.Kind == "objective" || mp.Kind == "actor") { mp.U = ru; mp.V = rv; }
                    }
                }
            }

            // 4. Exact Courier kill positions from .dem
            System.Collections.ArrayList courArr = root.ContainsKey("couriers") ? root["couriers"] as System.Collections.ArrayList : null;
            if (courArr != null)
            {
                foreach (MatchEpisode ep in am.Episodes)
                {
                    if (ep.Kind != "courier") continue;
                    Dictionary<string, object> bestC = null;
                    int bestD = int.MaxValue;
                    foreach (object co in courArr)
                    {
                        Dictionary<string, object> cd = co as Dictionary<string, object>;
                        if (cd == null || !GetBoolObj(cd, "has_pos")) continue;
                        int diff = Math.Abs(GetIntObj(cd, "t") - ep.TimeSec);
                        if (diff <= 15 && diff < bestD) { bestD = diff; bestC = cd; }
                    }
                    if (bestC == null) continue;
                    double cu = GetDblObj(bestC, "u");
                    double cv = GetDblObj(bestC, "v");
                    ep.HasPosition = true;
                    ep.MapU = cu;
                    ep.MapV = cv;
                    ep.MapHint = "Точные координаты гибели курьера (из .dem)";
                    ep.MapPoints.Clear();
                    ep.MapPoints.Add(new MapPoint { U = cu, V = cv, Kind = "objective", IsRadiant = (ep.Team == "dire"), Label = ep.Title, Detail = ep.Detail });
                }
            }

            // Refresh fight/buyback map hints and filter real fight participants via .dem proximity + combat log
            if (am.Trajectories != null && am.Trajectories.Loaded)
            {
                const double FightProximityRadius = 0.24;
                foreach (MatchEpisode ep in am.Episodes)
                {
                    if (ep.Kind == "fight")
                    {
                        ep.MapHint = "Движение героев и точный урон по киллам (из .dem)";

                        List<double[]> deathPts = new List<double[]>();
                        foreach (MapPoint mp in ep.MapPoints)
                        {
                            if (mp.Kind == "death") deathPts.Add(new double[] { mp.U, mp.V });
                        }
                        foreach (Dictionary<string, object> dk in demKills)
                        {
                            if (!GetBoolObj(dk, "has_pos")) continue;
                            int dt = GetIntObj(dk, "t");
                            if (dt < ep.TimeSec - 5 || dt > ep.EndTimeSec + 5) continue;
                            deathPts.Add(new double[] { GetDblObj(dk, "u"), GetDblObj(dk, "v") });
                        }

                        if (deathPts.Count > 0)
                        {
                            HashSet<int> assisterIds = new HashSet<int>();
                            foreach (FightKillEvent ke in ep.KillTimeline)
                            {
                                if (ke.KillerHero != null) assisterIds.Add(ke.KillerHero.id);
                                if (ke.VictimHero != null) assisterIds.Add(ke.VictimHero.id);
                                foreach (KillDamageEntry ade in ke.AssistDamageBreakdown)
                                {
                                    if (ade.AttackerHero != null) assisterIds.Add(ade.AttackerHero.id);
                                }
                            }

                            List<EpisodeActor> sourceActors = (ep.RawActors != null && ep.RawActors.Count > 0) ? ep.RawActors : ep.Actors;
                            List<EpisodeActor> filtered = new List<EpisodeActor>();
                            foreach (EpisodeActor act in sourceActors)
                            {
                                if (act.DeathsCount > 0 || act.KillsCount > 0 || act.BuybacksCount > 0 || assisterIds.Contains(act.HeroId))
                                {
                                    filtered.Add(act);
                                    continue;
                                }
                                List<TrajectorySample> track;
                                if (!am.Trajectories.ByHeroId.TryGetValue(act.HeroId, out track) || track == null) continue;
                                bool wasNear = false;
                                int winStart = ep.TimeSec - 6;
                                int winEnd = ep.EndTimeSec + 6;
                                for (int ti = 0; ti < track.Count && !wasNear; ti++)
                                {
                                    TrajectorySample s = track[ti];
                                    if (s.TimeSec < winStart) continue;
                                    if (s.TimeSec > winEnd) break;
                                    if (!s.Alive) continue;
                                    for (int di = 0; di < deathPts.Count; di++)
                                    {
                                        double du = s.U - deathPts[di][0];
                                        double dv = s.V - deathPts[di][1];
                                        if (du * du + dv * dv <= FightProximityRadius * FightProximityRadius)
                                        {
                                            wasNear = true;
                                            break;
                                        }
                                    }
                                }
                                if (wasNear) filtered.Add(act);
                            }

                            if (filtered.Count >= 2)
                                ep.Actors = filtered;
                        }
                    }
                    else if (ep.Kind == "buyback")
                        ep.MapHint = "Перемещение героев показано на миникарте (из .dem)";
                }
            }

            am.DemLoaded = true;
            am.DemKillsMatched = matched;
            return true;
        }
    }

    // ===== Native WPF View: Match Analyzer ("Разбор матча" / RUINER?) =====
    public class MatchAnalyzerView : Grid
    {
        private readonly DraftEngine engine;
        private readonly ImageCache imgCache;
        private readonly Action onGoAllPick;
        private readonly Action onGoCm;
        private readonly Action<string> onToast;

        private readonly Dictionary<string, List<System.Windows.Controls.Image>> imgBindings = new Dictionary<string, List<System.Windows.Controls.Image>>();
        private readonly Dictionary<string, List<ImageBrush>> brushBindings = new Dictionary<string, List<ImageBrush>>();
        private readonly string historyPath;
        private List<long> recentIds = new List<long>();

        private string activeTab = "ruiner"; // ruiner | episodes | chat | smurf
        private string lastSmurfQuery = "";
        private int expandedEpisodeIdx = -1;
        private AnalyzedMatch curMatch;
        private SmurfReport curSmurf;
        private bool loadingMatch;
        private bool loadingSmurf;
        private bool loadingDem;
        private string demProgress = "";
        private string demError = "";
        private DispatcherTimer activeReplayTimer;

        private readonly Dictionary<long, SmurfReport> smurfCache = new Dictionary<long, SmurfReport>();
        private readonly HashSet<long> batchFailedIds = new HashSet<long>();
        private long batchMatchId;
        private bool batchRunning;
        private int batchDone;
        private int batchTotal;
        private long batchActiveAccountId;
        private string batchError = "";
        private int batchToken;

        private System.Windows.Controls.TextBox inputBox;
        private TextBlock statusTb;
        private WrapPanel historyRow;
        private StackPanel bodyHost;
        private Dictionary<string, System.Windows.Controls.Button> tabBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private Dictionary<string, Border> tabUnderlines = new Dictionary<string, Border>();

        public MatchAnalyzerView(DraftEngine engine, ImageCache imgCache, Action onGoAllPick, Action onGoCm, Action<string> onToast)
        {
            this.engine = engine;
            this.imgCache = imgCache;
            this.onGoAllPick = onGoAllPick;
            this.onGoCm = onGoCm;
            this.onToast = onToast;

            historyPath = System.IO.Path.Combine(CloudSyncService.GetAppDir(), "ruiner_history.json");
            LoadHistory();

            try { Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Theme.CreateDarkScrollBarStyle()); } catch { }
            imgCache.ImageLoaded += OnImageLoaded;

            BuildUI();
        }

        private void OnImageLoaded(string key, BitmapSource bmp)
        {
            List<System.Windows.Controls.Image> list;
            if (imgBindings.TryGetValue(key, out list))
            {
                foreach (var im in list) im.Source = bmp;
            }
            List<ImageBrush> bList;
            if (brushBindings.TryGetValue(key, out bList))
            {
                foreach (var br in bList) br.ImageSource = bmp;
            }
        }

        private void BindHeroImage(System.Windows.Controls.Image im, HeroData h)
        {
            if (h == null) return;
            string hdKey;
            BitmapSource src = imgCache.GetHeroImage(h, out hdKey);
            if (src != null) im.Source = src;
            if (!string.IsNullOrEmpty(hdKey))
            {
                List<System.Windows.Controls.Image> list;
                if (!imgBindings.TryGetValue(hdKey, out list)) { list = new List<System.Windows.Controls.Image>(); imgBindings[hdKey] = list; }
                list.Add(im);
            }
        }

        private void BindHeroBrush(ImageBrush br, HeroData h)
        {
            if (h == null || br == null) return;
            string hdKey;
            BitmapSource src = imgCache.GetHeroImage(h, out hdKey);
            if (src != null) br.ImageSource = src;
            if (!string.IsNullOrEmpty(hdKey))
            {
                List<ImageBrush> list;
                if (!brushBindings.TryGetValue(hdKey, out list)) { list = new List<ImageBrush>(); brushBindings[hdKey] = list; }
                list.Add(br);
            }
        }

        private void BindUrlImage(System.Windows.Controls.Image im, string key, string url)
        {
            if (im == null || string.IsNullOrEmpty(key) || string.IsNullOrEmpty(url)) return;
            CloudSyncService.EnsureTls12();
            BitmapSource src = imgCache.GetUrlImage(key, url);
            if (src != null) im.Source = src;
            List<System.Windows.Controls.Image> list;
            if (!imgBindings.TryGetValue(key, out list)) { list = new List<System.Windows.Controls.Image>(); imgBindings[key] = list; }
            list.Add(im);
        }

        public void SetVisible(bool visible)
        {
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        }

        private void LoadHistory()
        {
            try
            {
                if (!File.Exists(historyPath)) return;
                JavaScriptSerializer js = new JavaScriptSerializer();
                List<long> list = js.Deserialize<List<long>>(File.ReadAllText(historyPath, Encoding.UTF8));
                if (list != null) recentIds = list.Where(x => x > 0).Distinct().Take(8).ToList();
            }
            catch { }
        }

        private void SaveHistory(long matchId)
        {
            recentIds.Remove(matchId);
            recentIds.Insert(0, matchId);
            if (recentIds.Count > 8) recentIds = recentIds.Take(8).ToList();
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                File.WriteAllText(historyPath, js.Serialize(recentIds), new UTF8Encoding(false));
            }
            catch { }
            RenderHistoryChips();
        }

        private System.Windows.Controls.Button MakeFlatButton(object content, SolidColorBrush bg, SolidColorBrush fg, SolidColorBrush borderBrush, Thickness pad, CornerRadius radius, Action onClick)
        {
            System.Windows.Controls.Button btn = new System.Windows.Controls.Button
            {
                Content = content,
                Background = bg,
                Foreground = fg,
                BorderBrush = borderBrush,
                BorderThickness = new Thickness(1),
                Padding = pad,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.BorderBrushProperty, new System.Windows.Data.Binding("BorderBrush") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.BorderThicknessProperty, new System.Windows.Data.Binding("BorderThickness") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetBinding(Border.PaddingProperty, new System.Windows.Data.Binding("Padding") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
            bd.SetValue(Border.CornerRadiusProperty, radius);
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            ControlTemplate tpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            tpl.VisualTree = bd;
            btn.Template = tpl;
            if (onClick != null) btn.Click += delegate { onClick(); };
            return btn;
        }

        private void BuildUI()
        {
            Background = Theme.Bg;
            ScrollViewer scroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Background = Theme.Bg
            };
            StackPanel shell = new StackPanel { Margin = new Thickness(20, 14, 20, 28), MaxWidth = 1520 };
            shell.Children.Add(BuildTopBar());
            shell.Children.Add(BuildInputCard());
            shell.Children.Add(BuildSubTabsBar());

            bodyHost = new StackPanel();
            shell.Children.Add(bodyHost);

            scroll.Content = shell;
            Children.Add(scroll);

            RenderHistoryChips();
            RenderBody();
        }

        private Border BuildTopBar()
        {
            Border bar = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 11, 16, 11),
                Margin = new Thickness(0, 0, 0, 14)
            };
            DockPanel dp = new DockPanel();

            StackPanel left = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            BitmapSource logoSrc = ImageCache.BuildDotaLogoBitmap(48);
            if (logoSrc != null)
            {
                System.Windows.Controls.Image img = new System.Windows.Controls.Image { Source = logoSrc, Width = 26, Height = 26, Margin = new Thickness(0, 0, 10, 0), VerticalAlignment = VerticalAlignment.Center };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                left.Children.Add(img);
            }
            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            brandText.Children.Add(new TextBlock { Text = "DotaDrafter", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, LineHeight = 18 });
            brandText.Children.Add(new TextBlock { Text = "version " + MainWindow.AppVersion, FontSize = 9.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, Margin = new Thickness(0, 1, 0, 0) });
            left.Children.Add(brandText);

            left.Children.Add(BuildModeSwitcher("ruiner", onGoAllPick, onGoCm, null));
            DockPanel.SetDock(left, Dock.Left);
            dp.Children.Add(left);

            bar.Child = dp;
            return bar;
        }

        // Shared 3-way switcher so All Pick, CaptainsMode(Demo), and Разбор матча look pixel-identical!
        public static Border BuildModeSwitcher(string activeMode, Action onAllPick, Action onCm, Action onRuiner)
        {
            Border seg = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(2),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel sp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };

            string[][] modes = new string[][]
            {
                new string[] { "allpick", "All Pick" },
                new string[] { "cm", "CaptainsMode(Demo)" },
                new string[] { "ruiner", "Разбор матча" }
            };
            Action[] actions = new Action[] { onAllPick, onCm, onRuiner };

            for (int i = 0; i < modes.Length; i++)
            {
                string key = modes[i][0];
                string lbl = modes[i][1];
                Action act = actions[i];
                if (key == activeMode)
                {
                    Border actBd = new Border { Background = Theme.Surface3, CornerRadius = new CornerRadius(6), Padding = new Thickness(11, 5, 11, 5) };
                    actBd.Child = new TextBlock { Text = lbl, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Accent };
                    sp.Children.Add(actBd);
                }
                else
                {
                    System.Windows.Controls.Button btn = new System.Windows.Controls.Button
                    {
                        Content = lbl,
                        Background = Theme.Transparent,
                        Foreground = Theme.Text2,
                        BorderBrush = Theme.Transparent,
                        BorderThickness = new Thickness(1),
                        Padding = new Thickness(11, 5, 11, 5),
                        FontSize = 12,
                        FontWeight = FontWeights.Medium,
                        Cursor = System.Windows.Input.Cursors.Hand
                    };
                    FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
                    bd.SetBinding(Border.BackgroundProperty, new System.Windows.Data.Binding("Background") { RelativeSource = System.Windows.Data.RelativeSource.TemplatedParent });
                    bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(6));
                    bd.SetValue(Border.PaddingProperty, new Thickness(11, 5, 11, 5));
                    FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
                    cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
                    cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
                    bd.AppendChild(cp);
                    ControlTemplate tpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
                    tpl.VisualTree = bd;
                    btn.Template = tpl;
                    btn.MouseEnter += delegate { btn.Background = Theme.Surface2; btn.Foreground = Theme.Text1; };
                    btn.MouseLeave += delegate { btn.Background = Theme.Transparent; btn.Foreground = Theme.Text2; };
                    if (act != null) btn.Click += delegate { act(); };
                    sp.Children.Add(btn);
                }
            }
            seg.Child = sp;
            return seg;
        }

        private Border BuildInputCard()
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();

            DockPanel row = new DockPanel();
            System.Windows.Controls.Button goBtn = MakeFlatButton("Разобрать", Theme.AccentDim, Theme.Accent, Theme.AccentBorder, new Thickness(16, 8, 16, 8), new CornerRadius(8), SubmitInput);
            goBtn.FontSize = 12.5;
            goBtn.FontWeight = FontWeights.SemiBold;
            goBtn.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(goBtn, Dock.Right);
            row.Children.Add(goBtn);

            Grid inputWrap = new Grid();
            inputBox = new System.Windows.Controls.TextBox
            {
                Background = Theme.Bg,
                Foreground = Theme.Text1,
                CaretBrush = Theme.Text1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
                FontSize = 13,
                FontFamily = Theme.Mono
            };
            TextBlock ph = new TextBlock
            {
                Text = "ID матча, ссылка Dotabuff / OpenDota / Stratz или SteamID...",
                Foreground = Theme.Text3,
                FontSize = 12.5,
                Margin = new Thickness(13, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false
            };
            inputBox.TextChanged += delegate { ph.Visibility = string.IsNullOrEmpty(inputBox.Text) ? Visibility.Visible : Visibility.Collapsed; };
            inputBox.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; SubmitInput(); }
            };
            inputWrap.Children.Add(inputBox);
            inputWrap.Children.Add(ph);
            row.Children.Add(inputWrap);
            sp.Children.Add(row);

            statusTb = new TextBlock
            {
                FontSize = 11.5,
                Foreground = Theme.Text3,
                Margin = new Thickness(2, 8, 0, 0),
                Text = "Введите ID матча для руинометра, эпизодов и чата — или SteamID32/64 для проверки на смурфа."
            };
            sp.Children.Add(statusTb);

            historyRow = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            sp.Children.Add(historyRow);

            card.Child = sp;
            return card;
        }

        private void RenderHistoryChips()
        {
            if (historyRow == null) return;
            historyRow.Children.Clear();
            if (recentIds.Count == 0) return;
            historyRow.Children.Add(new TextBlock
            {
                Text = "Недавние:",
                FontSize = 11,
                Foreground = Theme.Text3,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, 0, 6, 4)
            });
            foreach (long id in recentIds)
            {
                long captured = id;
                System.Windows.Controls.Button b = MakeFlatButton(id.ToString(), Theme.Bg, Theme.Text2, Theme.Border, new Thickness(8, 3, 8, 3), new CornerRadius(6), delegate
                {
                    inputBox.Text = captured.ToString();
                    StartMatchAnalysis(captured);
                });
                b.FontSize = 11;
                b.FontFamily = Theme.Mono;
                b.Margin = new Thickness(0, 0, 5, 4);
                b.MouseEnter += delegate { b.Foreground = Theme.Accent; b.BorderBrush = Theme.AccentBorder; };
                b.MouseLeave += delegate { b.Foreground = Theme.Text2; b.BorderBrush = Theme.Border; };
                historyRow.Children.Add(b);
            }
        }

        private Border BuildSubTabsBar()
        {
            Border bar = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            string[][] tabs = new string[][]
            {
                new string[] { "ruiner", "Руинометр" },
                new string[] { "episodes", "Эпизоды" },
                new string[] { "chat", "Чат матча" },
                new string[] { "smurf", "Смурф-чек" }
            };
            foreach (string[] t in tabs)
            {
                string key = t[0];
                string lbl = t[1];
                StackPanel wrap = new StackPanel { Margin = new Thickness(0, 0, 16, 0) };
                System.Windows.Controls.Button b = MakeFlatButton(lbl, Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(2, 8, 2, 8), new CornerRadius(0), delegate
                {
                    activeTab = key;
                    UpdateTabUI();
                    if (key == "smurf" && curMatch != null && batchMatchId != curMatch.MatchId)
                    {
                        StartBatchSmurfScan(curMatch, false);
                        return;
                    }
                    RenderBody();
                });
                b.FontSize = 13;
                b.FontWeight = FontWeights.Medium;
                Border ul = new Border { Height = 2, Background = Theme.Transparent };
                wrap.Children.Add(b);
                wrap.Children.Add(ul);
                tabBtns[key] = b;
                tabUnderlines[key] = ul;
                sp.Children.Add(wrap);
            }
            bar.Child = sp;
            UpdateTabUI();
            return bar;
        }

        private void UpdateTabUI()
        {
            foreach (var kv in tabBtns)
            {
                bool active = kv.Key == activeTab;
                kv.Value.Foreground = active ? Theme.Text1 : Theme.Text3;
                tabUnderlines[kv.Key].Background = active ? Theme.Accent : Theme.Transparent;
            }
        }

        private void ResolveAndCheckVanity(string vanity)
        {
            loadingSmurf = true;
            activeTab = "smurf";
            UpdateTabUI();
            SetStatus("Поиск SteamID для профиля «" + vanity + "»...", Theme.Accent);
            RenderBody();

            MatchAnalyzerEngine.ResolveSteamVanityAsync(vanity, delegate(long aid, string err)
            {
                Dispatcher.BeginInvoke((Action)delegate
                {
                    if (aid > 0)
                    {
                        StartSmurfCheck(aid);
                    }
                    else
                    {
                        loadingSmurf = false;
                        SetStatus(err, Theme.Dire);
                        RenderBody();
                    }
                });
            });
        }

        private void SubmitInput()
        {
            string vanity;
            if (MatchAnalyzerEngine.TryExtractVanity(inputBox.Text, out vanity))
            {
                lastSmurfQuery = inputBox.Text.Trim();
                ResolveAndCheckVanity(vanity);
                return;
            }
            long matchId, accountId;
            string err;
            if (!MatchAnalyzerEngine.TryParseInput(inputBox.Text, out matchId, out accountId, out err))
            {
                SetStatus(err, Theme.Dire);
                return;
            }
            if (accountId > 0)
            {
                lastSmurfQuery = accountId.ToString();
                StartSmurfCheck(accountId);
            }
            else StartMatchAnalysis(matchId);
        }

        private void StartMatchAnalysis(long matchId)
        {
            loadingMatch = true;
            activeTab = "ruiner";
            UpdateTabUI();
            SetStatus("Загрузка матча #" + matchId + " с OpenDota...", Theme.Accent);
            RenderBody();

            MatchAnalyzerEngine.FetchAndAnalyzeMatchAsync(matchId, engine, delegate(AnalyzedMatch am, string err)
            {
                Dispatcher.BeginInvoke((Action)delegate
                {
                    loadingMatch = false;
                    if (am != null)
                    {
                        curMatch = am;
                        expandedEpisodeIdx = -1;
                        batchToken++;
                        batchRunning = false;
                        batchMatchId = 0;
                        batchDone = 0;
                        batchTotal = 0;
                        batchActiveAccountId = 0;
                        batchError = "";
                        batchFailedIds.Clear();
                        SaveHistory(matchId);
                        SetStatus(
                            "Матч #" + am.MatchId + " загружен • " +
                            MatchAnalyzerEngine.FormatTime(am.DurationSec) + " • " +
                            (am.IsParsed ? "полный реплей разобран" : "базовая статистика (реплей ещё не разобран)"),
                            am.IsParsed ? Theme.Radiant : Theme.Accent);
                        if (activeTab == "smurf")
                        {
                            StartBatchSmurfScan(am, false);
                            return;
                        }
                    }
                    else
                    {
                        SetStatus("Ошибка: " + err, Theme.Dire);
                    }
                    RenderBody();
                });
            });
        }

        private void StartSmurfCheck(long accountId)
        {
            loadingSmurf = true;
            activeTab = "smurf";
            UpdateTabUI();
            SetStatus("Проверка игрока " + accountId + " на смурфа...", Theme.Accent);
            RenderBody();

            MatchAnalyzerEngine.FetchSmurfReportAsync(accountId, true, delegate(SmurfReport rep, string err)
            {
                Dispatcher.BeginInvoke((Action)delegate
                {
                    loadingSmurf = false;
                    if (rep != null)
                    {
                        smurfCache[accountId] = rep;
                        curSmurf = rep;
                        SetStatus("Профиль " + (string.IsNullOrEmpty(rep.PersonaName) ? accountId.ToString() : rep.PersonaName) + " проверен", Theme.Radiant);
                    }
                    else
                    {
                        SetStatus("Ошибка проверки игрока: " + err, Theme.Dire);
                    }
                    RenderBody();
                });
            });
        }

        private void StartBatchSmurfScan(AnalyzedMatch am, bool forceRefresh)
        {
            if (am == null) return;
            batchToken++;
            int myToken = batchToken;
            batchMatchId = am.MatchId;
            batchError = "";
            batchActiveAccountId = 0;

            List<AnalyzedPlayer> allPlayers = am.Radiant.Concat(am.Dire).ToList();
            List<long> queue = new List<long>();
            foreach (AnalyzedPlayer p in allPlayers)
            {
                if (p.AccountId <= 0) continue;
                if (queue.Contains(p.AccountId)) continue;
                if (!forceRefresh && smurfCache.ContainsKey(p.AccountId)) continue;
                if (forceRefresh)
                {
                    smurfCache.Remove(p.AccountId);
                    batchFailedIds.Remove(p.AccountId);
                }
                else
                {
                    batchFailedIds.Remove(p.AccountId);
                }
                queue.Add(p.AccountId);
            }

            int totalPublic = allPlayers.Where(p => p.AccountId > 0).Select(p => p.AccountId).Distinct().Count();
            batchTotal = totalPublic;
            batchDone = allPlayers.Where(p => p.AccountId > 0 && smurfCache.ContainsKey(p.AccountId)).Select(p => p.AccountId).Distinct().Count();

            if (queue.Count == 0)
            {
                batchRunning = false;
                if (activeTab == "smurf") RenderBody();
                return;
            }

            batchRunning = true;
            if (activeTab == "smurf") RenderBody();
            RunNextBatchItem(myToken, queue, 0);
        }

        private void RunNextBatchItem(int myToken, List<long> queue, int index)
        {
            if (myToken != batchToken) return;
            if (index >= queue.Count)
            {
                batchRunning = false;
                batchActiveAccountId = 0;
                if (activeTab == "smurf") RenderBody();
                return;
            }

            long aid = queue[index];
            batchActiveAccountId = aid;
            if (activeTab == "smurf") RenderBody();

            MatchAnalyzerEngine.FetchSmurfReportAsync(aid, false, delegate(SmurfReport rep, string err)
            {
                Dispatcher.BeginInvoke((Action)delegate
                {
                    if (myToken != batchToken) return;
                    if (rep != null)
                    {
                        smurfCache[aid] = rep;
                        batchDone++;
                    }
                    else
                    {
                        batchFailedIds.Add(aid);
                        if (!string.IsNullOrEmpty(err) && err.StartsWith("429:"))
                        {
                            batchError = "OpenDota ограничил частоту запросов (60/мин). Подождите минуту и нажмите «Проверить заново».";
                            batchRunning = false;
                            batchActiveAccountId = 0;
                            if (activeTab == "smurf") RenderBody();
                            return;
                        }
                    }

                    // Gentle pacing to avoid hitting OpenDota 60 req/min limit
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        Thread.Sleep(350);
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            RunNextBatchItem(myToken, queue, index + 1);
                        });
                    });
                });
            });
        }

        private void SetStatus(string msg, Brush col)
        {
            if (statusTb == null) return;
            statusTb.Text = msg;
            statusTb.Foreground = col;
        }

        private void StopReplayTimer()
        {
            if (activeReplayTimer != null)
            {
                try { activeReplayTimer.Stop(); } catch { }
                activeReplayTimer = null;
            }
        }

        private void RenderBody()
        {
            StopReplayTimer();
            if (bodyHost == null) return;
            imgBindings.Clear();
            brushBindings.Clear();
            bodyHost.Children.Clear();

            if (activeTab == "smurf")
            {
                RenderSmurfTab();
                return;
            }
            if (loadingMatch)
            {
                bodyHost.Children.Add(MakeInfoCard("Загрузка и анализ матча...", "Получаем данные с OpenDota и считаем оценки с поправкой на роли."));
                return;
            }
            if (curMatch == null)
            {
                bodyHost.Children.Add(MakeInfoCard("Нет загруженного матча", "Вставьте ID матча сверху и нажмите «Разобрать»."));
                return;
            }

            if (!curMatch.IsParsed)
            {
                bodyHost.Children.Add(BuildUnparsedBanner(curMatch.MatchId));
            }

            if (activeTab == "ruiner") RenderRuinerTab(curMatch);
            else if (activeTab == "episodes") RenderEpisodesTab(curMatch);
            else if (activeTab == "chat") RenderChatTab(curMatch);
        }

        private Border MakeInfoCard(string title, string sub)
        {
            Border b = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(24)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 15, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 6) });
            sp.Children.Add(new TextBlock { Text = sub, FontSize = 12.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap });
            b.Child = sp;
            return b;
        }

        private Border BuildUnparsedBanner(long matchId)
        {
            Border b = new Border
            {
                Background = Theme.AccentDim,
                BorderBrush = Theme.AccentBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel dp = new DockPanel();
            System.Windows.Controls.Button reqBtn = MakeFlatButton("Запросить парсинг", Theme.Surface2, Theme.Accent, Theme.AccentBorder, new Thickness(12, 5, 12, 5), new CornerRadius(7), delegate
            {
                SetStatus("Отправляю запрос на парсинг реплея #" + matchId + "...", Theme.Accent);
                MatchAnalyzerEngine.RequestParseAsync(matchId, delegate(bool ok, string err)
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        if (ok)
                        {
                            SetStatus("Парсинг запрошен! Подождите 20–40 сек и нажмите «Разобрать» снова.", Theme.Radiant);
                            if (onToast != null) onToast("Парсинг реплея запрошен на OpenDota");
                        }
                        else
                        {
                            SetStatus("Не удалось запросить парсинг: " + err, Theme.Dire);
                        }
                    });
                });
            });
            reqBtn.FontSize = 11.5;
            DockPanel.SetDock(reqBtn, Dock.Right);
            dp.Children.Add(reqBtn);

            dp.Children.Add(new TextBlock
            {
                Text = "Реплей ещё не разобран OpenDota — доступны KDA, GPM, урон и варды, но без эпизодов, байбеков и чата.",
                Foreground = Theme.Text1,
                FontSize = 12,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 0, 12, 0)
            });
            b.Child = dp;
            return b;
        }

        private void RenderRuinerTab(AnalyzedMatch am)
        {
            // Summary Header Card
            Border hdr = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 12)
            };
            Grid hg = new Grid();
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            hg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Score & winner
            StackPanel sLeft = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sLeft.Children.Add(new TextBlock
            {
                Text = am.RadiantWin ? "Победа Света" : "Победа Тьмы",
                FontSize = 19,
                FontWeight = FontWeights.SemiBold,
                Foreground = am.RadiantWin ? Theme.Radiant : Theme.Dire
            });
            sLeft.Children.Add(new TextBlock
            {
                Text = string.Format("Счёт {0} : {1}  •  {2}", am.RadiantScore, am.DireScore, MatchAnalyzerEngine.FormatTime(am.DurationSec)),
                FontSize = 12.5,
                FontFamily = Theme.Mono,
                Foreground = Theme.Text2,
                Margin = new Thickness(0, 4, 0, 0)
            });
            WrapPanel links = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            links.Children.Add(MakeLinkChip("OpenDota", "https://www.opendota.com/matches/" + am.MatchId));
            links.Children.Add(MakeLinkChip("Dotabuff", "https://www.dotabuff.com/matches/" + am.MatchId));
            links.Children.Add(MakeLinkChip("RUINER?", "https://battlepass.ru/ruiner"));
            sLeft.Children.Add(links);
            Grid.SetColumn(sLeft, 0);
            hg.Children.Add(sLeft);

            // Center: Main Ruiner verdict
            Border ruinerCard = BuildSpotlightCard("RUINER?", am.TopRuiner, true);
            ruinerCard.Margin = new Thickness(8, 0, 8, 0);
            Grid.SetColumn(ruinerCard, 1);
            hg.Children.Add(ruinerCard);

            // Right: MVP verdict
            Border mvpCard = BuildSpotlightCard("MVP МАТЧА", am.Mvp, false);
            Grid.SetColumn(mvpCard, 2);
            hg.Children.Add(mvpCard);

            hdr.Child = hg;
            bodyHost.Children.Add(hdr);

            // Gold advantage chart
            if (am.GoldAdv.Count >= 3)
            {
                bodyHost.Children.Add(BuildGoldChart(am.GoldAdv));
            }

            // Radiant & Dire team tables
            bodyHost.Children.Add(BuildTeamTable("Силы Света", am.Radiant, true));
            bodyHost.Children.Add(BuildTeamTable("Силы Тьмы", am.Dire, false));
        }

        private System.Windows.Controls.Button MakeLinkChip(string text, string url)
        {
            System.Windows.Controls.Button b = MakeFlatButton(text + " ↗", Theme.Bg, Theme.Text3, Theme.Border, new Thickness(8, 3, 8, 3), new CornerRadius(6), delegate
            {
                try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); } catch { }
            });
            b.FontSize = 11;
            b.Margin = new Thickness(0, 0, 6, 0);
            b.MouseEnter += delegate { b.Foreground = Theme.Text1; b.BorderBrush = Theme.BorderStrong; };
            b.MouseLeave += delegate { b.Foreground = Theme.Text3; b.BorderBrush = Theme.Border; };
            return b;
        }

        private Border BuildSpotlightCard(string title, AnalyzedPlayer p, bool isRuiner)
        {
            Border b = new Border
            {
                Background = isRuiner ? Theme.DireDim : Theme.RadiantDim,
                BorderBrush = isRuiner ? Theme.DireBorder : Theme.RadiantBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10)
            };
            if (p == null) { b.Child = new TextBlock { Text = title, Foreground = Theme.Text3 }; return b; }

            DockPanel dp = new DockPanel();
            System.Windows.Controls.Image im = new System.Windows.Controls.Image { Width = 62, Height = 35, Margin = new Thickness(0, 0, 10, 0), Stretch = Stretch.UniformToFill };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            BindHeroImage(im, p.Hero);
            Border imgFrame = new Border { CornerRadius = new CornerRadius(6), ClipToBounds = true, Width = 62, Height = 35, Margin = new Thickness(0, 0, 10, 0), Child = im, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(imgFrame, Dock.Left);
            dp.Children.Add(imgFrame);

            StackPanel sp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            sp.Children.Add(new TextBlock
            {
                Text = title + "  •  " + (isRuiner ? ("Руин " + p.RuinPct + "%") : (p.Score.ToString("0.0") + " / 10")),
                FontSize = 10.5,
                FontFamily = Theme.Mono,
                FontWeight = FontWeights.SemiBold,
                Foreground = isRuiner ? Theme.Dire : Theme.Radiant
            });
            sp.Children.Add(new TextBlock
            {
                Text = (p.Hero != null ? p.Hero.name : "?") + " (" + MatchAnalyzerEngine.GetPosName(p.Role) + ")",
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Text1,
                Margin = new Thickness(0, 1, 0, 1)
            });
            string reason = isRuiner
                ? (p.NegTags.Count > 0 ? string.Join(" · ", p.NegTags.Take(2).ToArray()) : ("KDA " + p.Kills + "/" + p.Deaths + "/" + p.Assists))
                : (p.PosTags.Count > 0 ? string.Join(" · ", p.PosTags.Take(2).ToArray()) : ("KDA " + p.Kills + "/" + p.Deaths + "/" + p.Assists));
            sp.Children.Add(new TextBlock { Text = reason, FontSize = 11, Foreground = Theme.Text2, TextTrimming = TextTrimming.CharacterEllipsis });
            dp.Children.Add(sp);
            b.Child = dp;
            return b;
        }

        private Border BuildGoldChart(List<int> goldAdv)
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 10, 14, 10),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();
            int peakRad = goldAdv.Max();
            int peakDire = goldAdv.Min();
            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
            hd.Children.Add(new TextBlock { Text = "Перевес по золоту", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text2 });
            TextBlock peakTb = new TextBlock
            {
                Text = string.Format("Пик Свет: +{0}  •  Пик Тьма: +{1}", Math.Max(0, peakRad), Math.Max(0, -peakDire)),
                FontSize = 11,
                FontFamily = Theme.Mono,
                Foreground = Theme.Text3,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            };
            DockPanel.SetDock(peakTb, Dock.Right);
            hd.Children.Add(peakTb);
            sp.Children.Add(hd);

            double cw = 1300, ch = 84;
            Canvas c = new Canvas { Height = ch, HorizontalAlignment = System.Windows.HorizontalAlignment.Stretch, Background = Theme.Bg };
            c.SizeChanged += delegate
            {
                DrawGoldLines(c, goldAdv, c.ActualWidth > 40 ? c.ActualWidth : cw, ch);
            };
            DrawGoldLines(c, goldAdv, cw, ch);
            sp.Children.Add(c);
            card.Child = sp;
            return card;
        }

        private static void DrawGoldLines(Canvas c, List<int> goldAdv, double w, double h)
        {
            c.Children.Clear();
            double maxAbs = Math.Max(2000, goldAdv.Max(v => Math.Abs(v)));
            double midY = h / 2.0;

            Line zero = new Line { X1 = 0, X2 = w, Y1 = midY, Y2 = midY, Stroke = Theme.BorderStrong, StrokeThickness = 1 };
            c.Children.Add(zero);

            Polyline pl = new Polyline { Stroke = Theme.Accent, StrokeThickness = 1.8 };
            for (int i = 0; i < goldAdv.Count; i++)
            {
                double x = (i / (double)Math.Max(1, goldAdv.Count - 1)) * w;
                double y = midY - (goldAdv[i] / maxAbs) * (midY - 6);
                pl.Points.Add(new Point(x, y));
            }
            c.Children.Add(pl);

            int last = goldAdv[goldAdv.Count - 1];
            double ly = midY - (last / maxAbs) * (midY - 6);
            Ellipse dot = new Ellipse { Width = 6, Height = 6, Fill = last >= 0 ? Theme.Radiant : Theme.Dire };
            Canvas.SetLeft(dot, w - 5);
            Canvas.SetTop(dot, ly - 3);
            c.Children.Add(dot);
        }

        private Border BuildTeamTable(string title, List<AnalyzedPlayer> team, bool isRad)
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = title,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = isRad ? Theme.Radiant : Theme.Dire,
                Margin = new Thickness(4, 0, 0, 8)
            });

            // Header row
            Grid hdr = MakePlayerRowGrid();
            AddHeaderCell(hdr, 0, "ГЕРОЙ / ИГРОК");
            AddHeaderCell(hdr, 1, "ПОЗ.");
            AddHeaderCell(hdr, 2, "K / D / A");
            AddHeaderCell(hdr, 3, "GPM / XPM");
            AddHeaderCell(hdr, 4, "УРОН / ВЫШКИ");
            AddHeaderCell(hdr, 5, "LH / DN");
            AddHeaderCell(hdr, 6, "ВАРДЫ");
            AddHeaderCell(hdr, 7, "ОЦЕНКА");
            AddHeaderCell(hdr, 8, "РУИН");
            AddHeaderCell(hdr, 9, "ВЕРДИКТ / ФАКТЫ");
            sp.Children.Add(new Border { Child = hdr, Padding = new Thickness(6, 4, 6, 6), BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });

            foreach (AnalyzedPlayer p in team)
            {
                Grid g = MakePlayerRowGrid();

                // Col 0: Portrait + Hero + clickable player name
                StackPanel pInfo = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Border imBd = new Border { Width = 46, Height = 26, CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0, 0, 8, 0) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Width = 46, Height = 26, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, p.Hero);
                imBd.Child = im;
                pInfo.Children.Add(imBd);

                StackPanel pTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                pTxt.Children.Add(new TextBlock { Text = p.Hero != null ? p.Hero.name : ("Hero " + p.HeroId), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                TextBlock nm = new TextBlock { Text = p.Name, FontSize = 10.5, Foreground = p.AccountId > 0 ? Theme.Int : Theme.Text3, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 140 };
                if (p.AccountId > 0)
                {
                    long aid = p.AccountId;
                    nm.Cursor = System.Windows.Input.Cursors.Hand;
                    nm.ToolTip = "Нажмите для проверки на смурфа (ID " + aid + ")";
                    nm.MouseLeftButtonUp += delegate { inputBox.Text = aid.ToString(); StartSmurfCheck(aid); };
                }
                pTxt.Children.Add(nm);
                pInfo.Children.Add(pTxt);
                Grid.SetColumn(pInfo, 0);
                g.Children.Add(pInfo);

                AddValCell(g, 1, MatchAnalyzerEngine.GetPosName(p.Role), Theme.Text2, false);
                AddValCell(g, 2, p.Kills + " / " + p.Deaths + " / " + p.Assists, Theme.Text1, true);
                AddValCell(g, 3, p.Gpm + " / " + p.Xpm, Theme.Text2, true);
                AddValCell(g, 4, FormatShortNum(p.HeroDamage) + " / " + FormatShortNum(p.TowerDamage), Theme.Text2, true);
                if (p.RawDamageInflictor != null && p.RawDamageInflictor.Count > 0)
                {
                    int dp, dm, dpu, dot;
                    MatchAnalyzerEngine.ComputeDamageByType(p.RawDamageInflictor, out dp, out dm, out dpu, out dot);
                    string dtTip = string.Format("Урон по типам (за матч):\nФиз.: {0}\nМаг.: {1}\nЧистый: {2}{3}",
                        FormatNumSpaced(dp), FormatNumSpaced(dm), FormatNumSpaced(dpu),
                        dot > 0 ? ("\nПрочее: " + FormatNumSpaced(dot)) : "");
                    ((FrameworkElement)g.Children[g.Children.Count - 1]).ToolTip = dtTip;
                }
                AddValCell(g, 5, p.LastHits + " / " + p.Denies, Theme.Text3, true);
                AddValCell(g, 6, p.ObsPlaced + " / " + p.SenPlaced, Theme.Text2, true);

                Brush scCol = p.Score >= 7.0 ? Theme.Radiant : (p.Score < 4.5 ? Theme.Dire : Theme.Accent);
                AddValCell(g, 7, p.Score.ToString("0.0"), scCol, true);

                Brush rCol = p.RuinPct >= 55 ? Theme.Dire : (p.RuinPct >= 30 ? Theme.Accent : Theme.Text3);
                AddValCell(g, 8, p.RuinPct + "%", rCol, true);

                WrapPanel tags = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
                foreach (string nt in p.NegTags.Take(2)) tags.Children.Add(MakeTagPill(nt, true));
                foreach (string pt in p.PosTags.Take(p.NegTags.Count > 0 ? 1 : 2)) tags.Children.Add(MakeTagPill(pt, false));
                Grid.SetColumn(tags, 9);
                g.Children.Add(tags);

                Border rowBd = new Border
                {
                    Child = g,
                    Padding = new Thickness(6, 7, 6, 7),
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Background = p.RuinPct >= 60 ? Theme.B("#18C95C4E") : Theme.Transparent
                };
                sp.Children.Add(rowBd);
            }

            card.Child = sp;
            return card;
        }

        private static string FormatShortNum(int v)
        {
            if (v >= 1000) return (v / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k";
            return v.ToString();
        }

        private static Border MakeTagPill(string text, bool isNeg)
        {
            return new Border
            {
                Background = isNeg ? Theme.DireDim : Theme.RadiantDim,
                BorderBrush = isNeg ? Theme.DireBorder : Theme.RadiantBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 1, 4, 1),
                Child = new TextBlock { Text = text, FontSize = 10.5, Foreground = isNeg ? Theme.Dire : Theme.Radiant }
            };
        }

        private static Grid MakePlayerRowGrid()
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(200) }); // Hero/Name
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });  // Role
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(92) });  // KDA
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(88) });  // GPM/XPM
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(104) }); // DMG/TD
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(72) });  // LH/DN
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(60) });  // Wards
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });  // Score
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(56) });  // Ruin%
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Tags
            return g;
        }

        private static void AddHeaderCell(Grid g, int col, string text)
        {
            TextBlock tb = new TextBlock { Text = text, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text3 };
            Grid.SetColumn(tb, col);
            g.Children.Add(tb);
        }

        private static void AddValCell(Grid g, int col, string text, Brush fg, bool mono)
        {
            TextBlock tb = new TextBlock
            {
                Text = text,
                FontSize = 12,
                Foreground = fg,
                FontFamily = mono ? Theme.Mono : Theme.Sans,
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(tb, col);
            g.Children.Add(tb);
        }

        private void RenderEpisodesTab(AnalyzedMatch am)
        {
            if (am.Episodes.Count == 0)
            {
                bodyHost.Children.Add(MakeInfoCard("Нет разобранных эпизодов", "Нажмите «Запросить парсинг» выше, чтобы OpenDota разобрал реплей (вышки, Рошан, драки, байбеки)."));
                return;
            }

            // Pre-warm minimap texture in cache when entering Episodes tab
            CloudSyncService.EnsureTls12();
            imgCache.GetUrlImage("dota_minimap_740", MatchAnalyzerEngine.Minimap740Url);

            // Stage 2 .dem replay download & status banner
            if (am.DemLoaded)
            {
                Border okBar = new Border
                {
                    Background = Theme.RadiantDim,
                    BorderBrush = Theme.RadiantBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 9, 14, 9),
                    Margin = new Thickness(0, 0, 0, 10),
                    Child = new TextBlock
                    {
                        Text = string.Format("Точный разбор .dem активен • {0} киллов с точным уроном • мини-плеер движения героев включён", am.DemKillsMatched),
                        FontSize = 12,
                        Foreground = Theme.Radiant
                    }
                };
                bodyHost.Children.Add(okBar);
            }
            else if (!string.IsNullOrEmpty(am.ReplayUrl))
            {
                Border demBar = new Border
                {
                    Background = Theme.Surface1,
                    BorderBrush = loadingDem ? Theme.AccentBorder : Theme.BorderStrong,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 10, 14, 10),
                    Margin = new Thickness(0, 0, 0, 10)
                };
                DockPanel ddp = new DockPanel();
                System.Windows.Controls.Button demBtn = MakeFlatButton(
                    loadingDem ? "Загрузка..." : "Загрузить реплей (.dem)",
                    loadingDem ? Theme.Surface2 : Theme.AccentDim,
                    loadingDem ? Theme.Text3 : Theme.Accent,
                    loadingDem ? Theme.Border : Theme.AccentBorder,
                    new Thickness(14, 6, 14, 6),
                    new CornerRadius(7),
                    delegate
                    {
                        if (loadingDem) return;
                        loadingDem = true;
                        demError = "";
                        demProgress = "Подготовка к загрузке .dem...";
                        RenderBody();
                        DemParserService.DownloadAndParseAsync(am, engine,
                            delegate(string prog)
                            {
                                Dispatcher.BeginInvoke((Action)delegate
                                {
                                    demProgress = prog;
                                    if (activeTab == "episodes" && loadingDem) RenderBody();
                                });
                            },
                            delegate(bool ok, string err)
                            {
                                Dispatcher.BeginInvoke((Action)delegate
                                {
                                    loadingDem = false;
                                    demProgress = "";
                                    if (ok)
                                    {
                                        demError = "";
                                        SetStatus("Реплей #" + am.MatchId + " разобран (.dem) — доступен точный урон и движение героев!", Theme.Radiant);
                                    }
                                    else
                                    {
                                        demError = err;
                                        SetStatus("Ошибка .dem: " + err, Theme.Dire);
                                    }
                                    if (activeTab == "episodes") RenderBody();
                                });
                            });
                    });
                demBtn.FontSize = 11.5;
                demBtn.FontWeight = FontWeights.SemiBold;
                demBtn.IsEnabled = !loadingDem;
                DockPanel.SetDock(demBtn, Dock.Right);
                ddp.Children.Add(demBtn);

                StackPanel dTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 12, 0) };
                dTxt.Children.Add(new TextBlock
                {
                    Text = loadingDem ? demProgress : "Точный разбор (.dem): урон по каждому киллу, координаты и движение героев",
                    FontSize = 12,
                    Foreground = loadingDem ? Theme.Accent : Theme.Text1,
                    TextWrapping = TextWrapping.Wrap
                });
                if (!loadingDem && !string.IsNullOrEmpty(demError))
                {
                    dTxt.Children.Add(new TextBlock { Text = demError, FontSize = 11, Foreground = Theme.Dire, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 2, 0, 0) });
                }
                else if (!loadingDem)
                {
                    dTxt.Children.Add(new TextBlock { Text = "Временный файл .dem удаляется сразу после разбора, в кэше остаётся ~0.8 МБ.", FontSize = 10.5, Foreground = Theme.Text3 });
                }
                ddp.Children.Add(dTxt);
                demBar.Child = ddp;
                bodyHost.Children.Add(demBar);
            }

            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14)
            };
            StackPanel sp = new StackPanel();

            sp.Children.Add(new TextBlock
            {
                Text = "Нажмите на любой эпизод, чтобы раскрыть миникарту с позициями героев и объектов",
                FontSize = 11.5,
                Foreground = Theme.Text3,
                Margin = new Thickness(6, 0, 6, 8)
            });

            List<Border> expandHosts = new List<Border>();
            List<TextBlock> chevrons = new List<TextBlock>();
            List<Border> rowBorders = new List<Border>();

            for (int i = 0; i < am.Episodes.Count; i++)
            {
                int idx = i;
                MatchEpisode ep = am.Episodes[i];
                bool isOpen = (idx == expandedEpisodeIdx);
                Brush col = ep.IsBad ? Theme.Dire : (ep.Team == "radiant" ? Theme.Radiant : (ep.Team == "dire" ? Theme.Dire : Theme.Accent));

                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(62) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(16) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                TextBlock tTb = new TextBlock { Text = MatchAnalyzerEngine.FormatTime(ep.TimeSec), FontSize = 12, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(tTb, 0);
                row.Children.Add(tTb);

                Ellipse dot = new Ellipse { Width = 7, Height = 7, Fill = col, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Left };
                Grid.SetColumn(dot, 1);
                row.Children.Add(dot);

                StackPanel info = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock { Text = ep.Title, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = ep.IsBad ? Theme.Dire : Theme.Text1 });
                if (!string.IsNullOrEmpty(ep.Detail))
                    info.Children.Add(new TextBlock { Text = ep.Detail, FontSize = 11.5, Foreground = Theme.Text2 });
                Grid.SetColumn(info, 2);
                row.Children.Add(info);

                StackPanel right = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(10, 0, 2, 0) };
                if (ep.HasPosition)
                {
                    Border mapChip = new Border
                    {
                        Background = Theme.Bg,
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(6, 2, 6, 2),
                        Margin = new Thickness(0, 0, 8, 0),
                        Child = new TextBlock { Text = "карта", FontSize = 10, FontFamily = Theme.Mono, Foreground = Theme.Text3 }
                    };
                    right.Children.Add(mapChip);
                }
                TextBlock chev = new TextBlock
                {
                    Text = isOpen ? "▾" : "▸",
                    FontSize = 13,
                    Foreground = isOpen ? Theme.Accent : Theme.Text3,
                    VerticalAlignment = VerticalAlignment.Center,
                    Width = 14,
                    TextAlignment = TextAlignment.Center
                };
                right.Children.Add(chev);
                Grid.SetColumn(right, 3);
                row.Children.Add(right);

                Border rowBd = new Border
                {
                    Child = row,
                    Padding = new Thickness(8, 8, 8, 8),
                    CornerRadius = new CornerRadius(8),
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Background = isOpen ? Theme.Surface2 : Theme.Transparent,
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                Border expHost = new Border { Visibility = isOpen ? Visibility.Visible : Visibility.Collapsed };
                if (isOpen) expHost.Child = BuildEpisodeMinimapPanel(am, ep);

                rowBd.MouseEnter += delegate
                {
                    if (expandedEpisodeIdx != idx) rowBd.Background = Theme.Surface2;
                };
                rowBd.MouseLeave += delegate
                {
                    if (expandedEpisodeIdx != idx) rowBd.Background = Theme.Transparent;
                };
                rowBd.MouseLeftButtonUp += delegate
                {
                    int prev = expandedEpisodeIdx;
                    StopReplayTimer();
                    if (prev == idx)
                    {
                        expandedEpisodeIdx = -1;
                        expHost.Child = null;
                        expHost.Visibility = Visibility.Collapsed;
                        chev.Text = "▸";
                        chev.Foreground = Theme.Text3;
                        rowBd.Background = Theme.Transparent;
                        return;
                    }
                    if (prev >= 0 && prev < expandHosts.Count)
                    {
                        expandHosts[prev].Child = null;
                        expandHosts[prev].Visibility = Visibility.Collapsed;
                        chevrons[prev].Text = "▸";
                        chevrons[prev].Foreground = Theme.Text3;
                        rowBorders[prev].Background = Theme.Transparent;
                    }
                    expandedEpisodeIdx = idx;
                    expHost.Child = BuildEpisodeMinimapPanel(am, ep);
                    expHost.Visibility = Visibility.Visible;
                    chev.Text = "▾";
                    chev.Foreground = Theme.Accent;
                    rowBd.Background = Theme.Surface2;
                };

                expandHosts.Add(expHost);
                chevrons.Add(chev);
                rowBorders.Add(rowBd);

                sp.Children.Add(rowBd);
                sp.Children.Add(expHost);
            }

            card.Child = sp;
            bodyHost.Children.Add(card);
        }

        private Border BuildEpisodeMinimapPanel(AnalyzedMatch am, MatchEpisode ep)
        {
            const double mapSize = 380.0;

            Border wrap = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.BorderStrong,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 6, 0, 10)
            };

            Grid grid = new Grid();
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(mapSize) });
            grid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Left: Square Minimap
            Border mapFrame = new Border
            {
                Width = mapSize,
                Height = mapSize,
                CornerRadius = new CornerRadius(10),
                ClipToBounds = true,
                BorderBrush = Theme.BorderStrong,
                BorderThickness = new Thickness(1),
                Background = Theme.B("#10141A"),
                VerticalAlignment = VerticalAlignment.Top
            };
            Grid mapLayers = new Grid { Width = mapSize, Height = mapSize };

            // Fallback stylized river line shown only while minimap image downloads
            Canvas fallbackCanvas = new Canvas { Width = mapSize, Height = mapSize };
            fallbackCanvas.Children.Add(new Line { X1 = 0, Y1 = 0, X2 = mapSize, Y2 = mapSize, Stroke = Theme.B("#184A7A8C"), StrokeThickness = 18 });
            fallbackCanvas.Children.Add(new Line { X1 = 22, Y1 = mapSize - 22, X2 = mapSize - 22, Y2 = 22, Stroke = Theme.B("#186B7280"), StrokeThickness = 2 });
            mapLayers.Children.Add(fallbackCanvas);

            System.Windows.Controls.Image mapImg = new System.Windows.Controls.Image
            {
                Width = mapSize,
                Height = mapSize,
                Stretch = Stretch.UniformToFill
            };
            RenderOptions.SetBitmapScalingMode(mapImg, BitmapScalingMode.HighQuality);
            BindUrlImage(mapImg, "dota_minimap_740", MatchAnalyzerEngine.Minimap740Url);
            mapLayers.Children.Add(mapImg);

            // Subtle darkening overlay so circular hero icons pop
            mapLayers.Children.Add(new Border { Background = Theme.B("#24080A0E"), IsHitTestVisible = false });

            Canvas overlay = new Canvas { Width = mapSize, Height = mapSize };

            // 1. Active / recent wards around episode time [t - 180, t + 30]
            int obsCount = 0, senCount = 0;
            if (am.AllWards != null && am.AllWards.Count > 0)
            {
                foreach (MapPoint wp in am.AllWards)
                {
                    if (wp.TimeSec < ep.TimeSec - 180 || wp.TimeSec > ep.TimeSec + 30) continue;
                    bool isObs = wp.Kind == "obs";
                    if (isObs) obsCount++; else senCount++;
                    double wx = wp.U * mapSize;
                    double wy = wp.V * mapSize;

                    if (isObs)
                    {
                        Ellipse glow = new Ellipse { Width = 22, Height = 22, Fill = Theme.B("#22E8C547"), IsHitTestVisible = false };
                        Canvas.SetLeft(glow, wx - 11);
                        Canvas.SetTop(glow, wy - 11);
                        overlay.Children.Add(glow);
                    }
                    Ellipse dot = new Ellipse
                    {
                        Width = isObs ? 10 : 8.5,
                        Height = isObs ? 10 : 8.5,
                        Fill = isObs ? Theme.B("#E8C547") : Theme.B("#4EA8DE"),
                        Stroke = wp.IsRadiant ? Theme.Radiant : Theme.Dire,
                        StrokeThickness = 1.6,
                        ToolTip = wp.Label + (string.IsNullOrEmpty(wp.Detail) ? "" : (" (" + wp.Detail + ")"))
                    };
                    Canvas.SetLeft(dot, wx - dot.Width / 2.0);
                    Canvas.SetTop(dot, wy - dot.Height / 2.0);
                    overlay.Children.Add(dot);
                }
            }

            // 2. Alternate Roshan pit (dashed ring)
            foreach (MapPoint mp in ep.MapPoints)
            {
                if (mp.Kind != "roshan_alt") continue;
                double ax = mp.U * mapSize;
                double ay = mp.V * mapSize;
                Ellipse altRing = new Ellipse
                {
                    Width = 28,
                    Height = 28,
                    Stroke = Theme.B("#AA9CA3AF"),
                    StrokeThickness = 1.5,
                    StrokeDashArray = new DoubleCollection { 3, 2 },
                    Fill = Theme.B("#22000000"),
                    ToolTip = mp.Label + (string.IsNullOrEmpty(mp.Detail) ? "" : (" — " + mp.Detail))
                };
                Canvas.SetLeft(altRing, ax - 14);
                Canvas.SetTop(altRing, ay - 14);
                overlay.Children.Add(altRing);
            }

            // 3. Static concentric halo around primary episode coordinate
            if (ep.HasPosition)
            {
                double cx = ep.MapU * mapSize;
                double cy = ep.MapV * mapSize;
                Brush ringFill = ep.Kind == "fight"
                    ? (ep.Team == "radiant" ? Theme.B("#2249B37A") : (ep.Team == "dire" ? Theme.B("#26C95C4E") : Theme.B("#22E0A44B")))
                    : Theme.B("#1EE0A44B");
                Brush ringStroke = ep.Kind == "fight"
                    ? (ep.Team == "radiant" ? Theme.Radiant : (ep.Team == "dire" ? Theme.Dire : Theme.Accent))
                    : Theme.Accent;
                double outerSize = ep.Kind == "fight" ? 68 : 44;
                Ellipse outerHalo = new Ellipse { Width = outerSize, Height = outerSize, Fill = ringFill, Stroke = ringStroke, StrokeThickness = 1.2, Opacity = 0.72, IsHitTestVisible = false };
                Canvas.SetLeft(outerHalo, cx - outerSize / 2.0);
                Canvas.SetTop(outerHalo, cy - outerSize / 2.0);
                overlay.Children.Add(outerHalo);
            }

            // 4. Objective diamond markers (tower / rax / fort / Roshan)
            foreach (MapPoint mp in ep.MapPoints)
            {
                if (mp.Kind != "objective") continue;
                double ox = mp.U * mapSize;
                double oy = mp.V * mapSize;
                Brush objFill = ep.Kind == "roshan" ? Theme.Accent : (mp.IsRadiant ? Theme.Radiant : Theme.Dire);
                Rectangle diam = new Rectangle
                {
                    Width = 18,
                    Height = 18,
                    Fill = objFill,
                    Stroke = Brushes.White,
                    StrokeThickness = 1.6,
                    RadiusX = 3,
                    RadiusY = 3,
                    RenderTransformOrigin = new Point(0.5, 0.5),
                    RenderTransform = new RotateTransform(45),
                    ToolTip = mp.Label + (string.IsNullOrEmpty(mp.Detail) ? "" : ("\n" + mp.Detail))
                };
                Canvas.SetLeft(diam, ox - 9);
                Canvas.SetTop(diam, oy - 9);
                overlay.Children.Add(diam);
            }

            // 5. Circular Hero Markers (hidden when live Stage 2 .dem trajectory player is active)
            if (!(am.Trajectories != null && am.Trajectories.Loaded && am.Trajectories.ByHeroId.Count > 0))
            {
                List<MapPoint> heroMarkers = ep.MapPoints.Where(m => m.Kind == "death" || m.Kind == "actor").ToList();
                List<Point> placedPx = new List<Point>();
                for (int mIdx = 0; mIdx < heroMarkers.Count; mIdx++)
                {
                    MapPoint mp = heroMarkers[mIdx];
                    double px = mp.U * mapSize;
                    double py = mp.V * mapSize;

                    // Slight offset if actor shares exact coordinate with objective marker
                    bool sharesObjective = ep.MapPoints.Any(o => o.Kind == "objective" && Math.Abs(o.U - mp.U) < 0.015 && Math.Abs(o.V - mp.V) < 0.015);
                    if (sharesObjective) { px += 22; py -= 18; }

                    // Separate overlapping hero markers in a clean small ring
                    int tries = 0;
                    while (tries < 12 && placedPx.Any(pt => Math.Sqrt((pt.X - px) * (pt.X - px) + (pt.Y - py) * (pt.Y - py)) < 26))
                    {
                        double ang = (tries * 55.0) * Math.PI / 180.0;
                        px = mp.U * mapSize + Math.Cos(ang) * (26 + tries * 1.5);
                        py = mp.V * mapSize + Math.Sin(ang) * (26 + tries * 1.5);
                        tries++;
                    }
                    if (px < 18) px = 18; if (px > mapSize - 18) px = mapSize - 18;
                    if (py < 18) py = 18; if (py > mapSize - 18) py = mapSize - 18;
                    placedPx.Add(new Point(px, py));

                    HeroData hd = null;
                    if (engine != null && mp.HeroId > 0) engine.HeroById.TryGetValue(mp.HeroId, out hd);

                    FrameworkElement marker = BuildMapHeroMarker(hd, mp.IsRadiant, mp.IsDead, mp.Label + (string.IsNullOrEmpty(mp.Detail) ? "" : ("\n" + mp.Detail)));
                    Canvas.SetLeft(marker, px - 15);
                    Canvas.SetTop(marker, py - 15);
                    overlay.Children.Add(marker);
                }
            }

            mapLayers.Children.Add(overlay);

            // Bottom-left compact map legend pill
            Border mapLegend = new Border
            {
                Background = Theme.B("#D40E1117"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                Padding = new Thickness(7, 3, 7, 3),
                Margin = new Thickness(8),
                HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Bottom,
                IsHitTestVisible = false
            };
            mapLegend.Child = new TextBlock
            {
                Text = am.DemLoaded ? "× смерть   ● вард   ◆ объект   ┄ TP" : "× смерть   ● вард   ◆ объект",
                FontSize = 10,
                Foreground = Theme.Text2
            };
            mapLayers.Children.Add(mapLegend);

            // Honest notice when OpenDota doesn't provide x/y for this event
            if (!ep.HasPosition)
            {
                Border noPosBadge = new Border
                {
                    Background = Theme.B("#E60E1117"),
                    BorderBrush = Theme.AccentBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(12, 0, 12, 34),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    IsHitTestVisible = false
                };
                noPosBadge.Child = new TextBlock
                {
                    Text = "OpenDota не отдаёт x/y этого события",
                    FontSize = 11,
                    Foreground = Theme.Accent
                };
                mapLayers.Children.Add(noPosBadge);
            }

            mapFrame.Child = mapLayers;
            StackPanel mapCol = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            mapCol.Children.Add(mapFrame);

            // Dynamic trajectory player when Stage 2 .dem tracks are loaded!
            if (am.Trajectories != null && am.Trajectories.Loaded && am.Trajectories.ByHeroId.Count > 0)
            {
                Canvas trajLayer = new Canvas { Width = mapSize, Height = mapSize, Background = null };
                mapLayers.Children.Add(trajLayer);

                int winStart = Math.Max(am.Trajectories.MinTimeSec, ep.TimeSec - 15);
                int winEnd = Math.Min(am.Trajectories.MaxTimeSec, (ep.EndTimeSec > ep.TimeSec ? ep.EndTimeSec : ep.TimeSec) + 10);
                if (winEnd <= winStart) winEnd = winStart + 30;
                double initT = Math.Max(winStart, Math.Min(winEnd, ep.TimeSec));

                Border ctrlBar = new Border
                {
                    Background = Theme.Surface1,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(8, 5, 10, 5),
                    Margin = new Thickness(0, 8, 0, 0)
                };
                DockPanel cdp = new DockPanel();
                bool isPlaying = false;
                double curPlayT = initT;

                TextBlock tLbl = new TextBlock
                {
                    Text = MatchAnalyzerEngine.FormatTime((int)Math.Round(curPlayT)),
                    FontSize = 11.5,
                    FontFamily = Theme.Mono,
                    Foreground = Theme.Accent,
                    Width = 44,
                    TextAlignment = TextAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(tLbl, Dock.Right);
                cdp.Children.Add(tLbl);

                System.Windows.Controls.Button playBtn = MakeFlatButton("▶", Theme.AccentDim, Theme.Accent, Theme.AccentBorder, new Thickness(8, 2, 8, 2), new CornerRadius(5), null);
                playBtn.FontSize = 11;
                playBtn.Margin = new Thickness(0, 0, 8, 0);
                DockPanel.SetDock(playBtn, Dock.Left);
                cdp.Children.Add(playBtn);

                Slider slider = new Slider
                {
                    Minimum = winStart,
                    Maximum = winEnd,
                    Value = initT,
                    VerticalAlignment = VerticalAlignment.Center,
                    IsMoveToPointEnabled = true
                };
                cdp.Children.Add(slider);

                Action<double> drawFrame = delegate(double tVal)
                {
                    trajLayer.Children.Clear();
                    tLbl.Text = MatchAnalyzerEngine.FormatTime((int)Math.Round(tVal));

                    // Draw real teleports active near tVal (bright cyan dashed line + origin/destination TP ring)
                    if (am.Teleports != null && am.Teleports.Count > 0)
                    {
                        foreach (DemTeleportEvent tp in am.Teleports)
                        {
                            if (tp.TimeSec < tVal - 7.0 || tp.TimeSec > tVal + 2.5) continue;
                            double x1 = tp.FromU * mapSize;
                            double y1 = tp.FromV * mapSize;
                            double x2 = tp.ToU * mapSize;
                            double y2 = tp.ToV * mapSize;
                            string hName = tp.Hero != null ? tp.Hero.name : "Герой";
                            string tpLabel = tp.Key == "twin_gate" ? "Twin Gate" : "TP";
                            string tip = string.Format("{0} • {1} ({2})", hName, tpLabel, MatchAnalyzerEngine.FormatTime(tp.TimeSec));

                            SolidColorBrush tpColor = tp.IsRadiant ? Theme.B("#4FC3F7") : Theme.B("#F59E0B");
                            double op = tp.TimeSec <= tVal ? Math.Max(0.42, 1.0 - (tVal - tp.TimeSec) / 8.5) : 0.85;

                            Line tpLine = new Line
                            {
                                X1 = x1, Y1 = y1, X2 = x2, Y2 = y2,
                                Stroke = tpColor,
                                StrokeThickness = 1.8,
                                StrokeDashArray = new DoubleCollection { 4, 3 },
                                Opacity = op,
                                IsHitTestVisible = false
                            };
                            trajLayer.Children.Add(tpLine);

                            Ellipse originDot = new Ellipse
                            {
                                Width = 8, Height = 8,
                                Stroke = tpColor, StrokeThickness = 1.5,
                                Fill = Theme.B("#CC0E1117"),
                                Opacity = op,
                                ToolTip = tip + " (старт)"
                            };
                            Canvas.SetLeft(originDot, x1 - 4);
                            Canvas.SetTop(originDot, y1 - 4);
                            trajLayer.Children.Add(originDot);

                            Ellipse destRing = new Ellipse
                            {
                                Width = 28, Height = 28,
                                Stroke = tpColor, StrokeThickness = 2.0,
                                Fill = tp.IsRadiant ? Theme.B("#244FC3F7") : Theme.B("#24F59E0B"),
                                Opacity = op,
                                ToolTip = tip + " (прилёт)"
                            };
                            Canvas.SetLeft(destRing, x2 - 14);
                            Canvas.SetTop(destRing, y2 - 14);
                            trajLayer.Children.Add(destRing);

                            Border tpBadge = new Border
                            {
                                Background = Theme.B("#EE0E1117"),
                                BorderBrush = tpColor,
                                BorderThickness = new Thickness(1),
                                CornerRadius = new CornerRadius(4),
                                Padding = new Thickness(3, 0, 3, 0),
                                Opacity = op,
                                IsHitTestVisible = false,
                                Child = new TextBlock { Text = tp.Key == "twin_gate" ? "GATE" : "TP", FontSize = 8, FontWeight = FontWeights.Bold, FontFamily = Theme.Mono, Foreground = tpColor }
                            };
                            Canvas.SetLeft(tpBadge, x2 - 10);
                            Canvas.SetTop(tpBadge, y2 - 26);
                            trajLayer.Children.Add(tpBadge);
                        }
                    }

                    foreach (var kv in am.Trajectories.ByHeroId)
                    {
                        List<TrajectorySample> pts = kv.Value;
                        if (pts == null || pts.Count == 0) continue;
                        HeroData hd;
                        am.Trajectories.HeroLookup.TryGetValue(kv.Key, out hd);
                        TrajectorySample cur = InterpolateSample(pts, tVal);
                        if (cur == null) continue;

                        // Trail over last 8 seconds — split into segments on TP jumps (>= 0.14 UV) so no fake cross-map lines appear!
                        double trailStart = tVal - 8.0;
                        Brush trailBrush = cur.IsRadiant ? Theme.B("#AA49B37A") : Theme.B("#AAC95C4E");
                        Polyline seg = new Polyline { Stroke = trailBrush, StrokeThickness = 2.0, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false };
                        TrajectorySample prevPt = null;
                        foreach (TrajectorySample sp in pts)
                        {
                            if (sp.TimeSec < trailStart) continue;
                            if (sp.TimeSec > tVal) break;
                            if (!sp.Alive) { prevPt = null; continue; }
                            if (prevPt != null)
                            {
                                double jump = Math.Sqrt((sp.U - prevPt.U) * (sp.U - prevPt.U) + (sp.V - prevPt.V) * (sp.V - prevPt.V));
                                if (jump >= 0.14)
                                {
                                    if (seg.Points.Count >= 2) trajLayer.Children.Add(seg);
                                    seg = new Polyline { Stroke = trailBrush, StrokeThickness = 2.0, StrokeLineJoin = PenLineJoin.Round, IsHitTestVisible = false };
                                }
                            }
                            seg.Points.Add(new Point(sp.U * mapSize, sp.V * mapSize));
                            prevPt = sp;
                        }
                        if (cur.Alive && prevPt != null)
                        {
                            double jump = Math.Sqrt((cur.U - prevPt.U) * (cur.U - prevPt.U) + (cur.V - prevPt.V) * (cur.V - prevPt.V));
                            if (jump < 0.14) seg.Points.Add(new Point(cur.U * mapSize, cur.V * mapSize));
                        }
                        if (seg.Points.Count >= 2) trajLayer.Children.Add(seg);

                        // Moving circular hero portrait
                        double px = cur.U * mapSize;
                        double py = cur.V * mapSize;
                        if (px < 12) px = 12; if (px > mapSize - 12) px = mapSize - 12;
                        if (py < 12) py = 12; if (py > mapSize - 12) py = mapSize - 12;

                        FrameworkElement mk = BuildCompactMovingHero(hd, cur.IsRadiant, !cur.Alive);
                        Canvas.SetLeft(mk, px - 12);
                        Canvas.SetTop(mk, py - 12);
                        trajLayer.Children.Add(mk);
                    }
                };

                slider.ValueChanged += delegate
                {
                    curPlayT = slider.Value;
                    drawFrame(curPlayT);
                };

                playBtn.Click += delegate
                {
                    if (isPlaying)
                    {
                        isPlaying = false;
                        playBtn.Content = "▶";
                        StopReplayTimer();
                        return;
                    }
                    if (curPlayT >= winEnd - 0.1) curPlayT = winStart;
                    isPlaying = true;
                    playBtn.Content = "❚❚";
                    StopReplayTimer();
                    DispatcherTimer dt = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(120) };
                    dt.Tick += delegate
                    {
                        curPlayT += 0.35; // smooth ~2.9x playback speed
                        if (curPlayT >= winEnd)
                        {
                            curPlayT = winEnd;
                            slider.Value = curPlayT;
                            isPlaying = false;
                            playBtn.Content = "▶";
                            StopReplayTimer();
                            return;
                        }
                        slider.Value = curPlayT;
                    };
                    activeReplayTimer = dt;
                    dt.Start();
                };

                // Hide static hero overlap markers while dynamic trajectories play cleanly
                drawFrame(initT);
                ctrlBar.Child = cdp;
                mapCol.Children.Add(ctrlBar);
            }

            Grid.SetColumn(mapCol, 0);
            grid.Children.Add(mapCol);

            // Right: Compact Event Legend & Participants
            StackPanel legend = new StackPanel { Margin = new Thickness(16, 2, 2, 2), VerticalAlignment = VerticalAlignment.Top };

            StackPanel titleRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 4) };
            titleRow.Children.Add(new Border
            {
                Background = Theme.Surface2,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 8, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock { Text = MatchAnalyzerEngine.FormatTime(ep.TimeSec), FontSize = 11.5, FontFamily = Theme.Mono, Foreground = Theme.Accent }
            });
            titleRow.Children.Add(new TextBlock
            {
                Text = ep.Title,
                FontSize = 14.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = ep.IsBad ? Theme.Dire : Theme.Text1,
                VerticalAlignment = VerticalAlignment.Center,
                TextWrapping = TextWrapping.Wrap
            });
            legend.Children.Add(titleRow);

            if (!string.IsNullOrEmpty(ep.Detail))
            {
                if (ep.Kind == "fight" || ep.Kind == "fb")
                {
                    bool radWin = ep.Team == "radiant";
                    bool direWin = ep.Team == "dire";
                    legend.Children.Add(new Border
                    {
                        Background = radWin ? Theme.RadiantDim : (direWin ? Theme.DireDim : Theme.Surface2),
                        BorderBrush = radWin ? Theme.RadiantBorder : (direWin ? Theme.DireBorder : Theme.BorderStrong),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(10, 6, 10, 6),
                        Margin = new Thickness(0, 4, 0, 8),
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                        Child = new TextBlock
                        {
                            Text = ep.Detail,
                            FontSize = 12.5,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = radWin ? Theme.Radiant : (direWin ? Theme.Dire : Theme.Accent),
                            TextWrapping = TextWrapping.Wrap
                        }
                    });
                }
                else
                {
                    legend.Children.Add(new TextBlock
                    {
                        Text = ep.Detail,
                        FontSize = 12.5,
                        Foreground = Theme.Text2,
                        TextWrapping = TextWrapping.Wrap,
                        Margin = new Thickness(0, 2, 0, 8)
                    });
                }
            }

            if (!string.IsNullOrEmpty(ep.MapHint))
            {
                legend.Children.Add(new Border
                {
                    Background = Theme.Surface1,
                    BorderBrush = ep.HasPosition ? Theme.Border : Theme.AccentBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(8, 5, 8, 5),
                    Margin = new Thickness(0, 0, 0, 12),
                    Child = new TextBlock
                    {
                        Text = ep.MapHint,
                        FontSize = 11,
                        Foreground = ep.HasPosition ? Theme.Text3 : Theme.Accent,
                        TextWrapping = TextWrapping.Wrap
                    }
                });
            }

            if (ep.Actors.Count > 0)
            {
                if (ep.KillTimeline != null && ep.KillTimeline.Count > 0)
                {
                    // Ensure official ability damage types (Physical/Magical/Pure) are cached
                    MatchAnalyzerEngine.EnsureAbilityDmgTypesLoadedAsync(null);

                    legend.Children.Add(new TextBlock
                    {
                        Text = "Хронология убийств (нажмите для разбора)",
                        FontSize = 11.5,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = Theme.Text2,
                        Margin = new Thickness(0, 0, 0, 5)
                    });
                    StackPanel killCol = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
                    int openKillIdx = -1;
                    List<Border> killExpHosts = new List<Border>();
                    List<TextBlock> killChevs = new List<TextBlock>();
                    List<Border> killCards = new List<Border>();
                    List<Brush> killBaseBgs = new List<Brush>();

                    for (int ki = 0; ki < ep.KillTimeline.Count; ki++)
                    {
                        int curKi = ki;
                        FightKillEvent ke = ep.KillTimeline[ki];

                        Grid kRow = new Grid();
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(44) });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                        kRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                        // 0: Exact kill timestamp
                        TextBlock tTb = new TextBlock
                        {
                            Text = MatchAnalyzerEngine.FormatTime(ke.TimeSec),
                            FontSize = 11,
                            FontFamily = Theme.Mono,
                            Foreground = Theme.Text3,
                            VerticalAlignment = VerticalAlignment.Center
                        };
                        Grid.SetColumn(tTb, 0);
                        kRow.Children.Add(tTb);

                        // 1: Killer name (left of portrait, right-aligned so avatars/arrows form a straight rail)
                        TextBlock kNameTb = new TextBlock
                        {
                            Text = ke.KillerName,
                            Width = 116,
                            TextAlignment = TextAlignment.Right,
                            TextTrimming = TextTrimming.CharacterEllipsis,
                            FontSize = 11.5,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Theme.Text1,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(0, 0, 7, 0)
                        };
                        Grid.SetColumn(kNameTb, 1);
                        kRow.Children.Add(kNameTb);

                        // 2: Killer avatar
                        Ellipse kIcon = new Ellipse
                        {
                            Width = 24,
                            Height = 24,
                            Stroke = ke.KillerIsRadiant ? Theme.Radiant : Theme.Dire,
                            StrokeThickness = 1.7,
                            Fill = Theme.Surface2,
                            ToolTip = ke.KillerName
                        };
                        ImageBrush kib = new ImageBrush { Stretch = Stretch.UniformToFill };
                        kIcon.Fill = kib;
                        BindHeroBrush(kib, ke.KillerHero);
                        Grid.SetColumn(kIcon, 2);
                        kRow.Children.Add(kIcon);

                        // 3: Arrow
                        TextBlock arrTb = new TextBlock
                        {
                            Text = "→",
                            FontSize = 13,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Theme.Text3,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(7, -1, 7, 0)
                        };
                        Grid.SetColumn(arrTb, 3);
                        kRow.Children.Add(arrTb);

                        // 4: Victim avatar
                        Grid vHost = new Grid
                        {
                            Width = 24,
                            Height = 24,
                            ToolTip = ke.VictimName
                        };
                        Ellipse vIcon = new Ellipse
                        {
                            Width = 24,
                            Height = 24,
                            Stroke = ke.VictimIsRadiant ? Theme.Radiant : Theme.Dire,
                            StrokeThickness = 1.6,
                            Fill = Theme.Surface2
                        };
                        ImageBrush vib = new ImageBrush { Stretch = Stretch.UniformToFill };
                        vIcon.Fill = vib;
                        BindHeroBrush(vib, ke.VictimHero);
                        vHost.Children.Add(vIcon);
                        vHost.Children.Add(new Ellipse { Width = 20, Height = 20, Fill = Theme.B("#44000000"), IsHitTestVisible = false });
                        vHost.Children.Add(new Border
                        {
                            Width = 11,
                            Height = 11,
                            CornerRadius = new CornerRadius(5.5),
                            Background = Theme.Dire,
                            BorderBrush = Brushes.Black,
                            BorderThickness = new Thickness(0.8),
                            HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                            VerticalAlignment = VerticalAlignment.Bottom,
                            Margin = new Thickness(0, 0, -2, -2),
                            Child = new TextBlock
                            {
                                Text = "×",
                                FontSize = 8.5,
                                FontWeight = FontWeights.Bold,
                                Foreground = Brushes.White,
                                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                                VerticalAlignment = VerticalAlignment.Center,
                                Margin = new Thickness(0, -1, 0, 0)
                            }
                        });
                        Grid.SetColumn(vHost, 4);
                        kRow.Children.Add(vHost);

                        // 5: Victim name (right of portrait)
                        TextBlock vNameTb = new TextBlock
                        {
                            Text = ke.VictimName,
                            FontSize = 11.5,
                            Foreground = Theme.Text2,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(7, 0, 8, 0),
                            TextTrimming = TextTrimming.CharacterEllipsis
                        };
                        Grid.SetColumn(vNameTb, 5);
                        kRow.Children.Add(vNameTb);

                        // 6: Expand chevron
                        TextBlock kChev = new TextBlock
                        {
                            Text = "▸",
                            FontSize = 12,
                            Foreground = Theme.Text3,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(4, 0, 0, 0)
                        };
                        Grid.SetColumn(kChev, 6);
                        kRow.Children.Add(kChev);

                        Brush baseBg = ke.KillerIsRadiant ? Theme.RadiantDim : Theme.DireDim;
                        Brush hoverBg = ke.KillerIsRadiant ? Theme.B("#3349B37A") : Theme.B("#33C95C4E");
                        Border kCard = new Border
                        {
                            Background = baseBg,
                            BorderBrush = ke.KillerIsRadiant ? Theme.RadiantBorder : Theme.DireBorder,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(7),
                            Padding = new Thickness(8, 5, 9, 5),
                            Margin = new Thickness(0, 0, 0, 4),
                            Cursor = System.Windows.Input.Cursors.Hand,
                            Child = kRow
                        };
                        Border kExp = new Border { Visibility = Visibility.Collapsed };

                        kCard.MouseEnter += delegate { kCard.Background = hoverBg; };
                        kCard.MouseLeave += delegate { if (openKillIdx != curKi) kCard.Background = baseBg; };
                        kCard.MouseLeftButtonUp += delegate
                        {
                            if (openKillIdx == curKi)
                            {
                                openKillIdx = -1;
                                kExp.Child = null;
                                kExp.Visibility = Visibility.Collapsed;
                                kChev.Text = "▸";
                                kChev.Foreground = Theme.Text3;
                                kCard.Background = baseBg;
                                return;
                            }
                            if (openKillIdx >= 0 && openKillIdx < killExpHosts.Count)
                            {
                                killExpHosts[openKillIdx].Child = null;
                                killExpHosts[openKillIdx].Visibility = Visibility.Collapsed;
                                killChevs[openKillIdx].Text = "▸";
                                killChevs[openKillIdx].Foreground = Theme.Text3;
                                killCards[openKillIdx].Background = killBaseBgs[openKillIdx];
                            }
                            openKillIdx = curKi;
                            kExp.Child = BuildKillBreakdownCard(ke);
                            kExp.Visibility = Visibility.Visible;
                            kChev.Text = "▾";
                            kChev.Foreground = Theme.Accent;
                            kCard.Background = hoverBg;
                        };

                        killExpHosts.Add(kExp);
                        killChevs.Add(kChev);
                        killCards.Add(kCard);
                        killBaseBgs.Add(baseBg);
                        killCol.Children.Add(kCard);
                        killCol.Children.Add(kExp);
                    }
                    legend.Children.Add(killCol);
                }
                else
                {
                    List<EpisodeActor> killers = ep.Actors.Where(a => a.KilledHeroes != null && a.KilledHeroes.Count > 0).ToList();
                    if (killers.Count > 0)
                    {
                        legend.Children.Add(new TextBlock
                        {
                            Text = "Убийства в драке",
                            FontSize = 11.5,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Theme.Text2,
                            Margin = new Thickness(0, 0, 0, 5)
                        });
                        StackPanel killCol = new StackPanel { Margin = new Thickness(0, 0, 0, 10) };
                        foreach (EpisodeActor k in killers)
                        {
                            foreach (KilledHeroInfo v in k.KilledHeroes)
                            {
                                StackPanel kRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                                Ellipse kIcon = new Ellipse { Width = 24, Height = 24, Stroke = k.IsRadiant ? Theme.Radiant : Theme.Dire, StrokeThickness = 1.7, Fill = Theme.Surface2, ToolTip = k.Name };
                                ImageBrush kib = new ImageBrush { Stretch = Stretch.UniformToFill };
                                kIcon.Fill = kib;
                                BindHeroBrush(kib, k.Hero);
                                kRow.Children.Add(kIcon);
                                kRow.Children.Add(new TextBlock { Text = "→", FontSize = 13, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(7, -1, 7, 0) });
                                Ellipse vIcon = new Ellipse { Width = 24, Height = 24, Stroke = v.IsRadiant ? Theme.Radiant : Theme.Dire, StrokeThickness = 1.6, Fill = Theme.Surface2, ToolTip = v.Name };
                                ImageBrush vib = new ImageBrush { Stretch = Stretch.UniformToFill };
                                vIcon.Fill = vib;
                                BindHeroBrush(vib, v.Hero);
                                kRow.Children.Add(vIcon);
                                killCol.Children.Add(new Border
                                {
                                    Background = k.IsRadiant ? Theme.RadiantDim : Theme.DireDim,
                                    BorderBrush = k.IsRadiant ? Theme.RadiantBorder : Theme.DireBorder,
                                    BorderThickness = new Thickness(1),
                                    CornerRadius = new CornerRadius(7),
                                    Padding = new Thickness(8, 4, 10, 4),
                                    Margin = new Thickness(0, 0, 0, 4),
                                    HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                                    Child = kRow
                                });
                            }
                        }
                        legend.Children.Add(killCol);
                    }
                }

                legend.Children.Add(new TextBlock
                {
                    Text = (ep.Kind == "fight" || ep.Kind == "fb") ? "Итог по участникам" : "Участники",
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Theme.Text2,
                    Margin = new Thickness(0, 0, 0, 6)
                });

                WrapPanel actorWrap = new WrapPanel { Margin = new Thickness(0, 0, 0, 10) };
                foreach (EpisodeActor act in ep.Actors)
                {
                    Border chip = new Border
                    {
                        Background = Theme.Surface1,
                        BorderBrush = act.IsBad ? Theme.DireBorder : Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(6, 5, 9, 5),
                        Margin = new Thickness(0, 0, 6, 6)
                    };
                    StackPanel asp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };

                    Ellipse icon = new Ellipse
                    {
                        Width = 24,
                        Height = 24,
                        Stroke = act.IsRadiant ? Theme.Radiant : Theme.Dire,
                        StrokeThickness = 1.6,
                        Fill = Theme.Surface2,
                        Margin = new Thickness(0, 0, 7, 0)
                    };
                    ImageBrush ib = new ImageBrush { Stretch = Stretch.UniformToFill };
                    icon.Fill = ib;
                    BindHeroBrush(ib, act.Hero);
                    asp.Children.Add(icon);

                    StackPanel at = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    at.Children.Add(new TextBlock { Text = act.Name, FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
                    if (!string.IsNullOrEmpty(act.RoleTag))
                    {
                        Brush roleFg = act.IsBad
                            ? Theme.Dire
                            : (act.BuybacksCount > 0 ? Theme.Accent : (act.KillsCount > 0 ? (act.IsRadiant ? Theme.Radiant : Theme.Accent) : Theme.Text3));
                        at.Children.Add(new TextBlock
                        {
                            Text = act.RoleTag,
                            FontSize = 10,
                            FontFamily = Theme.Mono,
                            Foreground = roleFg
                        });
                    }
                    asp.Children.Add(at);
                    chip.Child = asp;
                    actorWrap.Children.Add(chip);
                }
                legend.Children.Add(actorWrap);
            }

            // Nearby wards summary
            string wardInfo = am.AllWards.Count > 0
                ? string.Format("Варды рядом (−3 мин / +30 с): {0} обс., {1} сен.", obsCount, senCount)
                : "Данных о вардах в этом матче нет.";
            legend.Children.Add(new TextBlock
            {
                Text = wardInfo,
                FontSize = 11.5,
                Foreground = Theme.Text3,
                Margin = new Thickness(0, 2, 0, 12)
            });

            // Phase 2 .dem note (only shown before .dem is loaded)
            if (!am.DemLoaded)
            {
                legend.Children.Add(new Border
                {
                    Background = Theme.Surface1,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(8),
                    Padding = new Thickness(10, 8, 10, 8),
                    Child = new TextBlock
                    {
                        Text = "Нажмите «Загрузить реплей (.dem)» сверху вкладки для точного урона по каждому киллу, координат и мини-плеера движения героев.",
                        FontSize = 11,
                        Foreground = Theme.Text3,
                        TextWrapping = TextWrapping.Wrap
                    }
                });
            }

            Grid.SetColumn(legend, 1);
            grid.Children.Add(legend);

            StackPanel outerStack = new StackPanel();
            outerStack.Children.Add(grid);

            // Extended fight actions breakdown: exact abilities & items pressed during this teamfight
            if ((ep.Kind == "fight" || ep.Kind == "fb") && ep.Actors.Any(a => a.AbilityUses.Count > 0 || a.ItemUses.Count > 0))
            {
                outerStack.Children.Add(BuildFightActionsPanel(ep, am.DemLoaded));
            }

            wrap.Child = outerStack;
            return wrap;
        }

        private Border BuildKillBreakdownCard(FightKillEvent ke)
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.BorderStrong,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 8, 10, 8),
                Margin = new Thickness(16, 0, 0, 6)
            };
            StackPanel sp = new StackPanel();

            // Header
            StackPanel hdr = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 6) };
            hdr.Children.Add(new TextBlock
            {
                Text = "Разбор убийства • " + MatchAnalyzerEngine.FormatTime(ke.TimeSec),
                FontSize = 11,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Text1,
                VerticalAlignment = VerticalAlignment.Center
            });
            if (ke.Smoke)
            {
                hdr.Children.Add(new Border
                {
                    Background = Theme.AccentDim,
                    BorderBrush = Theme.AccentBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(4),
                    Padding = new Thickness(5, 1, 5, 1),
                    Margin = new Thickness(7, 0, 0, 0),
                    Child = new TextBlock { Text = "из смока", FontSize = 9.5, Foreground = Theme.Accent }
                });
            }
            sp.Children.Add(hdr);

            // Stage 2 exact per-target damage breakdown (when .dem combat log is loaded)
            if (ke.HasExactKillDamage)
            {
                string kSlug = ke.KillerHero != null ? ke.KillerHero.slug : "";
                if (ke.ExactDamageBreakdown != null && ke.ExactDamageBreakdown.Count > 0)
                {
                    int totDmg = ke.ExactDamageBreakdown.Sum(x => x.Amount);
                    sp.Children.Add(new TextBlock
                    {
                        Text = string.Format("Урон {0} по {1} (всего {2}):", ke.KillerName, ke.VictimName, FormatNumSpaced(totDmg)),
                        FontSize = 10.5,
                        Foreground = Theme.Text2,
                        Margin = new Thickness(0, 0, 0, 4)
                    });

                    // Mini stacked bar by type for THIS SPECIFIC KILL!
                    int kp = ke.ExactDamageBreakdown.Where(x => string.Equals(x.DamageType, "Physical", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
                    int km = ke.ExactDamageBreakdown.Where(x => string.Equals(x.DamageType, "Magical", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
                    int kpu = ke.ExactDamageBreakdown.Where(x => string.Equals(x.DamageType, "Pure", StringComparison.OrdinalIgnoreCase)).Sum(x => x.Amount);
                    int ko = Math.Max(0, totDmg - kp - km - kpu);
                    sp.Children.Add(BuildMiniDmgBar(kp, km, kpu, ko));

                    foreach (KillDamageEntry de in ke.ExactDamageBreakdown)
                    {
                        DockPanel dr = new DockPanel { Margin = new Thickness(0, 2, 0, 2) };
                        StackPanel right = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        Border dtBadge = MakeDmgTypeBadge(de.DamageType);
                        if (dtBadge != null) { dtBadge.Margin = new Thickness(0, 0, 6, 0); right.Children.Add(dtBadge); }
                        right.Children.Add(new TextBlock
                        {
                            Text = FormatNumSpaced(de.Amount),
                            Width = 44,
                            TextAlignment = TextAlignment.Right,
                            FontSize = 11,
                            FontFamily = Theme.Mono,
                            FontWeight = FontWeights.SemiBold,
                            Foreground = Theme.Text1,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                        DockPanel.SetDock(right, Dock.Right);
                        dr.Children.Add(right);

                        StackPanel left = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        if (!string.IsNullOrEmpty(de.AbilityKey) && de.AbilityKey != "attack" && de.AbilityKey != "illusion" && !de.AbilityKey.StartsWith("npc_dota_", StringComparison.OrdinalIgnoreCase))
                        {
                            bool isItem = de.AbilityKey.StartsWith("item_", StringComparison.OrdinalIgnoreCase);
                            string cleanKey = isItem ? de.AbilityKey.Substring(5) : de.AbilityKey;
                            string iconUrl = isItem
                                ? ("https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/items/" + cleanKey + ".png")
                                : ("https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/abilities/" + cleanKey + ".png");
                            left.Children.Add(BuildActionIconTile((isItem ? "it_" : "ab_") + cleanKey, iconUrl, de.Label, de.Hits, isItem ? 26 : 20, 20));
                        }
                        else if (de.AbilityKey == "illusion" || (!string.IsNullOrEmpty(de.AbilityKey) && de.AbilityKey.StartsWith("npc_dota_", StringComparison.OrdinalIgnoreCase)))
                        {
                            bool isIll = de.AbilityKey == "illusion";
                            left.Children.Add(new Border
                            {
                                Width = 20, Height = 20, CornerRadius = new CornerRadius(4),
                                Background = isIll ? Theme.B("#244FC3F7") : Theme.B("#24F2C94C"),
                                BorderBrush = isIll ? Theme.B("#554FC3F7") : Theme.B("#55F2C94C"),
                                BorderThickness = new Thickness(1),
                                Margin = new Thickness(0, 1, 5, 1),
                                Child = new TextBlock { Text = isIll ? "И" : "С", FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = isIll ? Theme.B("#4FC3F7") : Theme.B("#F2C94C"), HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                            });
                        }
                        else
                        {
                            left.Children.Add(new Border
                            {
                                Width = 20, Height = 20, CornerRadius = new CornerRadius(4),
                                Background = Theme.B("#24E05A4F"), BorderBrush = Theme.B("#55E05A4F"), BorderThickness = new Thickness(1),
                                Margin = new Thickness(0, 1, 5, 1),
                                Child = new TextBlock { Text = "⚔", FontSize = 10, Foreground = Theme.B("#E05A4F"), HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center }
                            });
                        }
                        left.Children.Add(new TextBlock
                        {
                            Text = de.Hits > 1 ? (de.Label + " ×" + de.Hits) : de.Label,
                            FontSize = 11,
                            Foreground = Theme.Text1,
                            VerticalAlignment = VerticalAlignment.Center,
                            Margin = new Thickness(3, 0, 6, 0)
                        });
                        dr.Children.Add(left);
                        sp.Children.Add(dr);
                    }
                }
                else
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = "Прямой урон от " + ke.KillerName + " не зафиксирован (добивание / тики).",
                        FontSize = 10.5,
                        Foreground = Theme.Text3
                    });
                }

                // Targeted 0-damage spells/items pressed specifically on this victim
                if ((ke.TargetedAbilities != null && ke.TargetedAbilities.Count > 0) || (ke.TargetedItems != null && ke.TargetedItems.Count > 0))
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = "Нажато по цели (" + ke.VictimName + "):",
                        FontSize = 10.5,
                        Foreground = Theme.Text3,
                        Margin = new Thickness(0, 6, 0, 3)
                    });
                    WrapPanel tw = new WrapPanel();
                    if (ke.TargetedAbilities != null)
                    {
                        foreach (var kv in ke.TargetedAbilities)
                        {
                            string lbl = MatchAnalyzerEngine.PrettifyAbilityKey(kv.Key, kSlug);
                            tw.Children.Add(BuildActionIconTile("ab_" + kv.Key, "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/abilities/" + kv.Key + ".png", lbl, kv.Value, 22, 22));
                        }
                    }
                    if (ke.TargetedItems != null)
                    {
                        foreach (var kv in ke.TargetedItems)
                        {
                            string clean = kv.Key.StartsWith("item_", StringComparison.OrdinalIgnoreCase) ? kv.Key.Substring(5) : kv.Key;
                            string lbl = MatchAnalyzerEngine.PrettifyItemKey(clean, engine);
                            tw.Children.Add(BuildActionIconTile("it_" + clean, "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/items/" + clean + ".png", lbl, kv.Value, 28, 20));
                        }
                    }
                    sp.Children.Add(tw);
                }

                // Assist damage from allies in last 15s
                if (ke.AssistDamageBreakdown != null && ke.AssistDamageBreakdown.Count > 0)
                {
                    sp.Children.Add(new TextBlock
                    {
                        Text = "Помощь союзников (15 с до смерти):",
                        FontSize = 10.5,
                        Foreground = Theme.Text3,
                        Margin = new Thickness(0, 6, 0, 3)
                    });
                    foreach (KillDamageEntry ad in ke.AssistDamageBreakdown.Take(6))
                    {
                        DockPanel ar = new DockPanel { Margin = new Thickness(0, 1, 0, 1) };
                        StackPanel arRight = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                        Border adt = MakeDmgTypeBadge(ad.DamageType);
                        if (adt != null) { adt.Margin = new Thickness(0, 0, 6, 0); arRight.Children.Add(adt); }
                        arRight.Children.Add(new TextBlock { Text = FormatNumSpaced(ad.Amount), Width = 40, TextAlignment = TextAlignment.Right, FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text2 });
                        DockPanel.SetDock(arRight, Dock.Right);
                        ar.Children.Add(arRight);

                        ar.Children.Add(new TextBlock
                        {
                            Text = ad.AttackerName + " • " + ad.Label,
                            FontSize = 10.5,
                            Foreground = Theme.Text2,
                            VerticalAlignment = VerticalAlignment.Center,
                            TextTrimming = TextTrimming.CharacterEllipsis
                        });
                        sp.Children.Add(ar);
                    }
                }
            }
            else
            {
                sp.Children.Add(new Border
                {
                    Background = Theme.Bg,
                    BorderBrush = Theme.AccentBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(9, 7, 9, 7),
                    Margin = new Thickness(0, 0, 0, 4),
                    Child = new TextBlock
                    {
                        Text = "Точные кнопки, предметы и урон именно по " + ke.VictimName +
                               " недоступны в OpenDota JSON (там только общие касты за всю драку — см. таблицу ниже). " +
                               "Чтобы получить разбор конкретного килла, нужен парсер .dem-реплея (Этап 2).",
                        FontSize = 10.5,
                        Foreground = Theme.Accent,
                        TextWrapping = TextWrapping.Wrap
                    }
                });

                if (ke.KillerPlayer != null && ke.KillerPlayer.RawDamageInflictor != null && ke.KillerPlayer.RawDamageInflictor.Count > 0)
                {
                    sp.Children.Add(BuildDamageTypeSummaryBlock(ke.KillerPlayer, ke.KillerName));
                }
            }

            card.Child = sp;
            return card;
        }

        private static TrajectorySample InterpolateSample(List<TrajectorySample> pts, double tVal)
        {
            if (pts == null || pts.Count == 0) return null;
            if (tVal <= pts[0].TimeSec) return pts[0];
            if (tVal >= pts[pts.Count - 1].TimeSec) return pts[pts.Count - 1];
            int lo = 0, hi = pts.Count - 1;
            while (hi - lo > 1)
            {
                int mid = (lo + hi) / 2;
                if (pts[mid].TimeSec <= tVal) lo = mid; else hi = mid;
            }
            TrajectorySample a = pts[lo];
            TrajectorySample b = pts[hi];
            double span = b.TimeSec - a.TimeSec;
            if (span <= 0.001 || !a.Alive) return a;
            double f = (tVal - a.TimeSec) / span;
            if (f < 0) f = 0; if (f > 1) f = 1;
            return new TrajectorySample
            {
                TimeSec = (int)Math.Round(tVal),
                HeroId = a.HeroId,
                IsRadiant = a.IsRadiant,
                U = a.U + (b.U - a.U) * f,
                V = a.V + (b.V - a.V) * f,
                Alive = a.Alive
            };
        }

        private FrameworkElement BuildCompactMovingHero(HeroData hero, bool isRadiant, bool isDead)
        {
            Grid host = new Grid { Width = 24, Height = 24, Opacity = isDead ? 0.45 : 1.0, ToolTip = hero != null ? hero.name : "" };
            Ellipse circ = new Ellipse
            {
                Width = 22, Height = 22,
                Stroke = isRadiant ? Theme.Radiant : Theme.Dire,
                StrokeThickness = 1.8,
                Fill = Theme.Surface2
            };
            ImageBrush ib = new ImageBrush { Stretch = Stretch.UniformToFill };
            circ.Fill = ib;
            BindHeroBrush(ib, hero);
            host.Children.Add(circ);
            if (isDead)
            {
                host.Children.Add(new Border
                {
                    Width = 10, Height = 10, CornerRadius = new CornerRadius(5),
                    Background = Theme.Dire, BorderBrush = Brushes.Black, BorderThickness = new Thickness(0.8),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Child = new TextBlock { Text = "×", FontSize = 8, FontWeight = FontWeights.Bold, Foreground = Brushes.White, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, -1, 0, 0) }
                });
            }
            return host;
        }

        private static Grid BuildMiniDmgBar(int phys, int mag, int pure, int other)
        {
            Grid bar = new Grid { Height = 5, Margin = new Thickness(0, 0, 0, 6) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, phys), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, mag), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, pure), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, other), GridUnitType.Star) });
            Border bPhys = new Border { Background = Theme.B("#E05A4F"), CornerRadius = new CornerRadius(2, 0, 0, 2) };
            Grid.SetColumn(bPhys, 0); bar.Children.Add(bPhys);
            Border bMag = new Border { Background = Theme.B("#4FC3F7") };
            Grid.SetColumn(bMag, 1); bar.Children.Add(bMag);
            Border bPure = new Border { Background = Theme.B("#F2C94C") };
            Grid.SetColumn(bPure, 2); bar.Children.Add(bPure);
            Border bOther = new Border { Background = Theme.B("#6B7280"), CornerRadius = new CornerRadius(0, 2, 2, 0) };
            Grid.SetColumn(bOther, 3); bar.Children.Add(bOther);
            return bar;
        }

        private static string FormatNumSpaced(int n)
        {
            return n.ToString("N0", CultureInfo.InvariantCulture).Replace(",", " ");
        }

        private Border BuildDamageTypeSummaryBlock(AnalyzedPlayer p, string heroName)
        {
            int phys, mag, pure, other;
            MatchAnalyzerEngine.ComputeDamageByType(p.RawDamageInflictor, out phys, out mag, out pure, out other);
            int total = Math.Max(1, phys + mag + pure + other);

            Border box = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(8, 6, 8, 6),
                Margin = new Thickness(0, 6, 0, 2)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock
            {
                Text = "Урон " + heroName + " по типам (за весь матч):",
                FontSize = 10.5,
                Foreground = Theme.Text3,
                Margin = new Thickness(0, 0, 0, 5)
            });

            // Proportional stacked bar
            Grid bar = new Grid { Height = 6, Margin = new Thickness(0, 0, 0, 6) };
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, phys), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, mag), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, pure), GridUnitType.Star) });
            bar.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, other), GridUnitType.Star) });

            Border bPhys = new Border { Background = Theme.B("#E05A4F"), CornerRadius = new CornerRadius(2, 0, 0, 2) };
            Grid.SetColumn(bPhys, 0); bar.Children.Add(bPhys);
            Border bMag = new Border { Background = Theme.B("#4FC3F7") };
            Grid.SetColumn(bMag, 1); bar.Children.Add(bMag);
            Border bPure = new Border { Background = Theme.B("#F2C94C") };
            Grid.SetColumn(bPure, 2); bar.Children.Add(bPure);
            Border bOther = new Border { Background = Theme.B("#6B7280"), CornerRadius = new CornerRadius(0, 2, 2, 0) };
            Grid.SetColumn(bOther, 3); bar.Children.Add(bOther);
            sp.Children.Add(bar);

            WrapPanel pills = new WrapPanel();
            pills.Children.Add(MakeDmgStatChip("Физ.", phys, total, "#E05A4F", "#24E05A4F", "#55E05A4F"));
            pills.Children.Add(MakeDmgStatChip("Маг.", mag, total, "#4FC3F7", "#244FC3F7", "#554FC3F7"));
            pills.Children.Add(MakeDmgStatChip("Чистый", pure, total, "#F2C94C", "#24F2C94C", "#55F2C94C"));
            if (other > 0)
                pills.Children.Add(MakeDmgStatChip("Прочее", other, total, "#9CA3AF", "#246B7280", "#556B7280"));
            sp.Children.Add(pills);

            box.Child = sp;
            return box;
        }

        private static Border MakeDmgStatChip(string label, int val, int total, string fgHex, string bgHex, string brHex)
        {
            int pct = (int)Math.Round(val * 100.0 / total);
            return new Border
            {
                Background = Theme.B(bgHex),
                BorderBrush = Theme.B(brHex),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(6, 2, 6, 2),
                Margin = new Thickness(0, 0, 5, 3),
                Child = new TextBlock
                {
                    Text = label + " " + FormatNumSpaced(val) + " (" + pct + "%)",
                    FontSize = 10,
                    FontFamily = Theme.Mono,
                    Foreground = Theme.B(fgHex)
                }
            };
        }

        private static Border MakeDmgTypeBadge(string dmgType)
        {
            string ru = MatchAnalyzerEngine.GetDmgTypeRu(dmgType);
            if (string.IsNullOrEmpty(ru)) return null;
            SolidColorBrush fg;
            SolidColorBrush bg;
            SolidColorBrush br;
            if (string.Equals(dmgType, "Physical", StringComparison.OrdinalIgnoreCase))
            {
                fg = Theme.B("#E05A4F"); bg = Theme.B("#24E05A4F"); br = Theme.B("#55E05A4F");
            }
            else if (string.Equals(dmgType, "Magical", StringComparison.OrdinalIgnoreCase))
            {
                fg = Theme.B("#4FC3F7"); bg = Theme.B("#244FC3F7"); br = Theme.B("#554FC3F7");
            }
            else
            {
                fg = Theme.B("#F2C94C"); bg = Theme.B("#24F2C94C"); br = Theme.B("#55F2C94C");
            }
            return new Border
            {
                Background = bg,
                BorderBrush = br,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(6, 1, 6, 1),
                Child = new TextBlock { Text = ru, FontSize = 9.5, FontWeight = FontWeights.SemiBold, Foreground = fg }
            };
        }

        private Border BuildFightActionsPanel(MatchEpisode ep, bool demLoaded)
        {
            Border panel = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(0, 12, 0, 0)
            };
            StackPanel sp = new StackPanel();

            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            TextBlock note = new TextBlock
            {
                Text = demLoaded ? "Общие касты за драку • разбор по киллам выше" : "Цели нажатий («кто в кого») появятся с .dem",
                FontSize = 10.5,
                Foreground = Theme.Text3,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(12, 0, 0, 0)
            };
            DockPanel.SetDock(note, Dock.Right);
            hd.Children.Add(note);
            hd.Children.Add(new TextBlock
            {
                Text = "Использованные способности и предметы",
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Text1,
                VerticalAlignment = VerticalAlignment.Center
            });
            sp.Children.Add(hd);

            Grid th = new Grid { Margin = new Thickness(4, 0, 4, 4) };
            th.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(192) });
            th.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            th.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            AddHeaderCell(th, 0, "ГЕРОЙ / ИТОГ");
            AddHeaderCell(th, 1, "СПОСОБНОСТИ");
            AddHeaderCell(th, 2, "ПРЕДМЕТЫ");
            sp.Children.Add(new Border { Child = th, Padding = new Thickness(2, 0, 2, 5), BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });

            foreach (EpisodeActor act in ep.Actors)
            {
                if (act.AbilityUses.Count == 0 && act.ItemUses.Count == 0) continue;
                Grid row = new Grid();
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(192) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                StackPanel hInfo = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                Ellipse icon = new Ellipse
                {
                    Width = 24,
                    Height = 24,
                    Stroke = act.IsRadiant ? Theme.Radiant : Theme.Dire,
                    StrokeThickness = 1.6,
                    Fill = Theme.Surface2,
                    Margin = new Thickness(0, 0, 8, 0)
                };
                ImageBrush ib = new ImageBrush { Stretch = Stretch.UniformToFill };
                icon.Fill = ib;
                BindHeroBrush(ib, act.Hero);
                hInfo.Children.Add(icon);

                StackPanel hTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                hTxt.Children.Add(new TextBlock { Text = act.Name, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                Brush rFg = act.IsBad ? Theme.Dire : (act.BuybacksCount > 0 ? Theme.Accent : Theme.Text3);
                hTxt.Children.Add(new TextBlock { Text = act.RoleTag, FontSize = 10, FontFamily = Theme.Mono, Foreground = rFg });
                hInfo.Children.Add(hTxt);
                Grid.SetColumn(hInfo, 0);
                row.Children.Add(hInfo);

                // Abilities wrap
                WrapPanel abWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                string heroSlug = act.Hero != null ? act.Hero.slug : "";
                if (act.AbilityUses.Count == 0)
                    abWrap.Children.Add(new TextBlock { Text = "—", FontSize = 11, Foreground = Theme.Text3 });
                else
                {
                    foreach (var kv in act.AbilityUses)
                    {
                        string abName = MatchAnalyzerEngine.PrettifyAbilityKey(kv.Key, heroSlug);
                        abWrap.Children.Add(BuildActionIconTile(
                            "ab_" + kv.Key,
                            "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/abilities/" + kv.Key + ".png",
                            abName,
                            kv.Value,
                            24, 24));
                    }
                }
                Grid.SetColumn(abWrap, 1);
                row.Children.Add(abWrap);

                // Items wrap
                WrapPanel itWrap = new WrapPanel { VerticalAlignment = VerticalAlignment.Center };
                if (act.ItemUses.Count == 0)
                    itWrap.Children.Add(new TextBlock { Text = "—", FontSize = 11, Foreground = Theme.Text3 });
                else
                {
                    foreach (var kv in act.ItemUses)
                    {
                        string itName = MatchAnalyzerEngine.PrettifyItemKey(kv.Key, engine);
                        itWrap.Children.Add(BuildActionIconTile(
                            "it_" + kv.Key,
                            "https://cdn.cloudflare.steamstatic.com/apps/dota2/images/dota_react/items/" + kv.Key + ".png",
                            itName,
                            kv.Value,
                            30, 22));
                    }
                }
                Grid.SetColumn(itWrap, 2);
                row.Children.Add(itWrap);

                sp.Children.Add(new Border
                {
                    Child = row,
                    Padding = new Thickness(4, 6, 4, 6),
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(0, 0, 0, 1)
                });
            }

            panel.Child = sp;
            return panel;
        }

        private FrameworkElement BuildActionIconTile(string cacheKey, string url, string label, int count, double w, double h)
        {
            Grid tile = new Grid
            {
                Width = w,
                Height = h,
                Margin = new Thickness(0, 1, 5, 1),
                ToolTip = count > 1 ? (label + " ×" + count) : label
            };

            string initials = label.Length >= 2 ? label.Substring(0, 2).ToUpperInvariant() : label.ToUpperInvariant();
            Border bg = new Border
            {
                Background = Theme.Surface2,
                BorderBrush = Theme.BorderStrong,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                ClipToBounds = true,
                Child = new TextBlock
                {
                    Text = initials,
                    FontSize = 8,
                    Foreground = Theme.Text3,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            tile.Children.Add(bg);

            Border imgClip = new Border { CornerRadius = new CornerRadius(4), ClipToBounds = true };
            System.Windows.Controls.Image im = new System.Windows.Controls.Image
            {
                Width = w,
                Height = h,
                Stretch = Stretch.UniformToFill
            };
            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
            BindUrlImage(im, cacheKey, url);
            imgClip.Child = im;
            tile.Children.Add(imgClip);

            if (count > 1)
            {
                Border badge = new Border
                {
                    Background = Theme.B("#E00E1117"),
                    BorderBrush = Theme.BorderStrong,
                    BorderThickness = new Thickness(0.8),
                    CornerRadius = new CornerRadius(3),
                    Padding = new Thickness(2.5, 0, 2.5, 0),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, -2, -2),
                    Child = new TextBlock
                    {
                        Text = "×" + count,
                        FontSize = 8.5,
                        FontFamily = Theme.Mono,
                        FontWeight = FontWeights.SemiBold,
                        Foreground = Theme.Accent
                    }
                };
                tile.Children.Add(badge);
            }

            return tile;
        }

        private FrameworkElement BuildMapHeroMarker(HeroData hero, bool isRadiant, bool isDead, string tooltip)
        {
            Grid host = new Grid { Width = 30, Height = 30, ToolTip = tooltip };

            Ellipse shadow = new Ellipse { Width = 30, Height = 30, Fill = Theme.B("#CC000000"), Margin = new Thickness(0, 1, 0, -1) };
            host.Children.Add(shadow);

            Ellipse circ = new Ellipse
            {
                Width = 28,
                Height = 28,
                Stroke = isRadiant ? Theme.Radiant : Theme.Dire,
                StrokeThickness = 2.0,
                Fill = Theme.Surface2
            };
            ImageBrush ib = new ImageBrush { Stretch = Stretch.UniformToFill };
            circ.Fill = ib;
            BindHeroBrush(ib, hero);
            host.Children.Add(circ);

            if (isDead)
            {
                Ellipse dim = new Ellipse { Width = 24, Height = 24, Fill = Theme.B("#55000000"), IsHitTestVisible = false };
                host.Children.Add(dim);

                Border xBadge = new Border
                {
                    Width = 13,
                    Height = 13,
                    CornerRadius = new CornerRadius(6.5),
                    Background = Theme.Dire,
                    BorderBrush = Brushes.Black,
                    BorderThickness = new Thickness(1),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Margin = new Thickness(0, 0, -1, -1),
                    Child = new TextBlock
                    {
                        Text = "×",
                        FontSize = 10,
                        FontWeight = FontWeights.Bold,
                        Foreground = Brushes.White,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, -1.5, 0, 0)
                    }
                };
                host.Children.Add(xBadge);
            }

            return host;
        }

        private void RenderChatTab(AnalyzedMatch am)
        {
            List<MatchChatLine> lines = am.Chat.Where(c => !c.IsWheel).ToList();

            if (lines.Count == 0)
            {
                bodyHost.Children.Add(MakeInfoCard("Сообщений нет", am.IsParsed ? "В этом матче никто не писал в общий чат." : "Чат доступен только для разобранных реплеев."));
                return;
            }

            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14)
            };
            StackPanel sp = new StackPanel();
            foreach (MatchChatLine cl in lines)
            {
                DockPanel dp = new DockPanel();
                TextBlock tTb = new TextBlock { Text = MatchAnalyzerEngine.FormatTime(cl.TimeSec), Width = 54, FontSize = 11.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center };
                DockPanel.SetDock(tTb, Dock.Left);
                dp.Children.Add(tTb);

                TextBlock auth = new TextBlock
                {
                    Text = cl.Author + ":",
                    FontSize = 12,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = cl.IsRadiant ? Theme.Radiant : Theme.Dire,
                    Margin = new Thickness(0, 0, 8, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                DockPanel.SetDock(auth, Dock.Left);
                dp.Children.Add(auth);

                dp.Children.Add(new TextBlock
                {
                    Text = cl.Text,
                    FontSize = 12.5,
                    Foreground = Theme.Text1,
                    TextWrapping = TextWrapping.Wrap,
                    VerticalAlignment = VerticalAlignment.Center
                });
                sp.Children.Add(new Border { Child = dp, Padding = new Thickness(4, 6, 4, 6), BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });
            }
            card.Child = sp;
            bodyHost.Children.Add(card);
        }

        private void RenderSmurfTab()
        {
            // Dedicated Smurf / SteamID input bar right inside the tab
            Border sInputCard = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14),
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel sRow = new DockPanel();
            System.Windows.Controls.TextBox smurfBox = new System.Windows.Controls.TextBox
            {
                Background = Theme.Bg,
                Foreground = Theme.Text1,
                CaretBrush = Theme.Text1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(12, 8, 12, 8),
                FontSize = 13,
                FontFamily = Theme.Mono,
                Text = !string.IsNullOrEmpty(lastSmurfQuery) ? lastSmurfQuery : (curSmurf != null ? curSmurf.AccountId.ToString() : "")
            };
            TextBlock sPh = new TextBlock
            {
                Text = "Friend Code (SteamID32), SteamID64 или ссылка на профиль Steam...",
                Foreground = Theme.Text3,
                FontSize = 12.5,
                Margin = new Thickness(13, 0, 0, 0),
                VerticalAlignment = VerticalAlignment.Center,
                IsHitTestVisible = false,
                Visibility = string.IsNullOrEmpty(smurfBox.Text) ? Visibility.Visible : Visibility.Collapsed
            };
            smurfBox.TextChanged += delegate { sPh.Visibility = string.IsNullOrEmpty(smurfBox.Text) ? Visibility.Visible : Visibility.Collapsed; };

            Action submitSmurf = delegate
            {
                string raw = (smurfBox.Text ?? "").Trim();
                lastSmurfQuery = raw;
                string vanity;
                if (MatchAnalyzerEngine.TryExtractVanity(raw, out vanity))
                {
                    ResolveAndCheckVanity(vanity);
                    return;
                }
                long mid, aid;
                string err;
                if (!MatchAnalyzerEngine.TryParseInput(raw, out mid, out aid, out err))
                {
                    SetStatus(err, Theme.Dire);
                    return;
                }
                if (aid <= 0 && mid > 0)
                {
                    SetStatus("Похоже, это ID матча, а не игрока. Вставьте Friend Code (SteamID32), SteamID64 или ссылку Steam.", Theme.Dire);
                    return;
                }
                StartSmurfCheck(aid);
            };
            smurfBox.KeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.Enter) { e.Handled = true; submitSmurf(); }
            };

            System.Windows.Controls.Button sGo = MakeFlatButton("Проверить", Theme.AccentDim, Theme.Accent, Theme.AccentBorder, new Thickness(16, 8, 16, 8), new CornerRadius(8), submitSmurf);
            sGo.FontSize = 12.5;
            sGo.FontWeight = FontWeights.SemiBold;
            sGo.Margin = new Thickness(8, 0, 0, 0);
            DockPanel.SetDock(sGo, Dock.Right);
            sRow.Children.Add(sGo);

            Grid sWrap = new Grid();
            sWrap.Children.Add(smurfBox);
            sWrap.Children.Add(sPh);
            sRow.Children.Add(sWrap);
            sInputCard.Child = sRow;
            bodyHost.Children.Add(sInputCard);

            if (loadingSmurf)
            {
                bodyHost.Children.Add(MakeInfoCard("Проверка игрока...", "Загружаем профиль, историю последних 20 матчей и топ-героев с OpenDota."));
            }
            else if (curSmurf != null)
            {
                bodyHost.Children.Add(BuildSmurfDetailCard(curSmurf));
            }

            if (curMatch != null)
            {
                bodyHost.Children.Add(BuildMatchSmurfTable(curMatch));
            }
            else if (!loadingSmurf && curSmurf == null)
            {
                bodyHost.Children.Add(MakeInfoCard("Детектор смурфов и конвертер SteamID", "Вставьте ID матча сверху — вкладка проверит всех игроков из катки автоматически. Либо вставьте Friend Code (SteamID32), SteamID64 или ссылку на профиль Steam в поле выше."));
            }
        }

        private Border BuildSmurfDetailCard(SmurfReport r)
        {
            Brush riskCol = r.SmurfPct >= 60 ? Theme.Dire : (r.SmurfPct >= 32 ? Theme.Accent : Theme.Radiant);
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(20),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();

            DockPanel top = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            StackPanel rightControls = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border badge = new Border
            {
                Background = r.SmurfPct >= 60 ? Theme.DireDim : (r.SmurfPct >= 32 ? Theme.AccentDim : Theme.RadiantDim),
                BorderBrush = r.SmurfPct >= 60 ? Theme.DireBorder : (r.SmurfPct >= 32 ? Theme.AccentBorder : Theme.RadiantBorder),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 10, 14, 10),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel bsp = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Center };
            bsp.Children.Add(new TextBlock { Text = r.SmurfPct + "%", FontSize = 22, FontWeight = FontWeights.Bold, FontFamily = Theme.Mono, Foreground = riskCol, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            bsp.Children.Add(new TextBlock { Text = r.Verdict, FontSize = 11, Foreground = riskCol, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            badge.Child = bsp;
            rightControls.Children.Add(badge);

            if (curMatch != null)
            {
                System.Windows.Controls.Button closeBtn = MakeFlatButton("×", Theme.Bg, Theme.Text3, Theme.Border, new Thickness(8, 4, 8, 4), new CornerRadius(6), delegate
                {
                    curSmurf = null;
                    RenderBody();
                });
                closeBtn.FontSize = 14;
                closeBtn.Margin = new Thickness(8, 0, 0, 0);
                closeBtn.VerticalAlignment = VerticalAlignment.Top;
                closeBtn.ToolTip = "Скрыть карточку игрока";
                rightControls.Children.Add(closeBtn);
            }

            DockPanel.SetDock(rightControls, Dock.Right);
            top.Children.Add(rightControls);

            StackPanel psp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            psp.Children.Add(new TextBlock { Text = string.IsNullOrEmpty(r.PersonaName) ? ("Игрок " + r.AccountId) : r.PersonaName, FontSize = 19, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
            psp.Children.Add(new TextBlock
            {
                Text = MatchAnalyzerEngine.GetRankLabel(r.RankTier) + "  •  SteamID32: " + r.AccountId + "  •  SteamID64: " + r.SteamId64,
                FontSize = 11.5,
                FontFamily = Theme.Mono,
                Foreground = Theme.Text2,
                Margin = new Thickness(0, 3, 0, 6)
            });
            WrapPanel links = new WrapPanel();
            links.Children.Add(MakeLinkChip("OpenDota", "https://www.opendota.com/players/" + r.AccountId));
            links.Children.Add(MakeLinkChip("Dotabuff", "https://www.dotabuff.com/players/" + r.AccountId));
            links.Children.Add(MakeLinkChip("Steam", r.ProfileUrl));
            psp.Children.Add(links);
            top.Children.Add(psp);
            sp.Children.Add(top);

            if (!r.IsPrivateOrEmpty)
            {
                int total = r.TotalWins + r.TotalLosses;
                double wr = total > 0 ? (r.TotalWins * 100.0 / total) : 0;
                double recWr = r.RecentGames > 0 ? (r.RecentWins * 100.0 / r.RecentGames) : 0;

                Grid stats = new Grid { Margin = new Thickness(0, 0, 0, 14) };
                for (int i = 0; i < 4; i++) stats.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                stats.Children.Add(MakeMiniStat(0, "Всего матчей", total + " (" + Math.Round(wr, 1) + "% WR)"));
                stats.Children.Add(MakeMiniStat(1, "Последние " + r.RecentGames, r.RecentWins + " побед (" + Math.Round(recWr) + "%)"));
                stats.Children.Add(MakeMiniStat(2, "Макс. винстрик", r.MaxWinStreak + " подряд"));
                stats.Children.Add(MakeMiniStat(3, "Средний GPM / KDA", r.AvgGpm + "  •  " + r.AvgKills + "/" + r.AvgDeaths + "/" + r.AvgAssists));
                sp.Children.Add(stats);
            }

            sp.Children.Add(new TextBlock { Text = "Факторы оценки:", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text2, Margin = new Thickness(0, 0, 0, 6) });
            foreach (string re in r.Reasons)
            {
                sp.Children.Add(new TextBlock { Text = "• " + re, FontSize = 12.5, Foreground = Theme.Text1, Margin = new Thickness(4, 0, 0, 3) });
            }

            if (r.TopHeroes.Count > 0)
            {
                sp.Children.Add(new TextBlock { Text = "Топ герои:", FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text2, Margin = new Thickness(0, 14, 0, 8) });
                WrapPanel hp = new WrapPanel();
                foreach (SmurfHeroStat sh in r.TopHeroes)
                {
                    HeroData hd;
                    engine.HeroById.TryGetValue(sh.HeroId, out hd);
                    double hwr = sh.Games > 0 ? (sh.Wins * 100.0 / sh.Games) : 0;
                    Border hc = new Border
                    {
                        Background = Theme.Surface2,
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(8, 6, 10, 6),
                        Margin = new Thickness(0, 0, 8, 8)
                    };
                    StackPanel hsp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                    Border ib = new Border { Width = 44, Height = 25, CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0, 0, 8, 0) };
                    System.Windows.Controls.Image im = new System.Windows.Controls.Image { Width = 44, Height = 25, Stretch = Stretch.UniformToFill };
                    RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                    BindHeroImage(im, hd);
                    ib.Child = im;
                    hsp.Children.Add(ib);
                    StackPanel ht = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    ht.Children.Add(new TextBlock { Text = hd != null ? hd.name : ("#" + sh.HeroId), FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                    ht.Children.Add(new TextBlock { Text = sh.Games + " игр • " + Math.Round(hwr) + "% WR", FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3 });
                    hsp.Children.Add(ht);
                    hc.Child = hsp;
                    hp.Children.Add(hc);
                }
                sp.Children.Add(hp);
            }

            card.Child = sp;
            return card;
        }

        private Border BuildMatchSmurfTable(AnalyzedMatch am)
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14)
            };
            StackPanel sp = new StackPanel();

            DockPanel hdrRow = new DockPanel { Margin = new Thickness(4, 0, 4, 10) };
            System.Windows.Controls.Button rescanBtn = MakeFlatButton(
                batchRunning ? "Сканирую..." : "Проверить заново",
                Theme.Bg,
                batchRunning ? Theme.Text3 : Theme.Text2,
                Theme.Border,
                new Thickness(10, 4, 10, 4),
                new CornerRadius(7),
                delegate
                {
                    if (!batchRunning) StartBatchSmurfScan(am, true);
                });
            rescanBtn.FontSize = 11;
            rescanBtn.IsEnabled = !batchRunning;
            DockPanel.SetDock(rescanBtn, Dock.Right);
            hdrRow.Children.Add(rescanBtn);

            StackPanel hLeft = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hLeft.Children.Add(new TextBlock
            {
                Text = "Игроки матча #" + am.MatchId,
                FontSize = 13.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Text1,
                Margin = new Thickness(0, 0, 10, 0)
            });
            string progText;
            Brush progCol = Theme.Text3;
            if (batchTotal == 0)
            {
                progText = "Все профили скрыты";
            }
            else if (batchRunning)
            {
                progText = "Проверено " + batchDone + " / " + batchTotal + "...";
                progCol = Theme.Accent;
            }
            else
            {
                progText = "Проверено " + batchDone + " / " + batchTotal + " открытых профилей";
                progCol = batchDone == batchTotal ? Theme.Radiant : Theme.Text3;
            }
            hLeft.Children.Add(new TextBlock { Text = progText, FontSize = 11.5, FontFamily = Theme.Mono, Foreground = progCol, VerticalAlignment = VerticalAlignment.Center });
            hdrRow.Children.Add(hLeft);
            sp.Children.Add(hdrRow);

            if (!string.IsNullOrEmpty(batchError))
            {
                sp.Children.Add(new TextBlock
                {
                    Text = batchError,
                    FontSize = 11.5,
                    Foreground = Theme.Dire,
                    Margin = new Thickness(4, 0, 4, 8),
                    TextWrapping = TextWrapping.Wrap
                });
            }

            // Table header
            Grid th = MakeSmurfRowGrid();
            AddHeaderCell(th, 0, "ГЕРОЙ / ИГРОК");
            AddHeaderCell(th, 1, "КОМАНДА");
            AddHeaderCell(th, 2, "РАНГ");
            AddHeaderCell(th, 3, "ИГРЫ / WR");
            AddHeaderCell(th, 4, "ПОСЛ. 20");
            AddHeaderCell(th, 5, "СТРИК");
            AddHeaderCell(th, 6, "РИСК");
            AddHeaderCell(th, 7, "СТАТУС / ПРИЧИНА");
            sp.Children.Add(new Border { Child = th, Padding = new Thickness(6, 4, 6, 6), BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 0, 0, 1) });

            // Sort players: checked public (highest risk first) -> checking/pending -> failed -> private/anonymous
            List<AnalyzedPlayer> sorted = am.Radiant.Concat(am.Dire)
                .OrderBy(p =>
                {
                    if (p.AccountId <= 0) return 4;
                    SmurfReport sr;
                    if (smurfCache.TryGetValue(p.AccountId, out sr)) return sr.IsPrivateOrEmpty ? 3 : 0;
                    if (batchFailedIds.Contains(p.AccountId)) return 2;
                    return 1;
                })
                .ThenByDescending(p =>
                {
                    SmurfReport sr;
                    if (p.AccountId > 0 && smurfCache.TryGetValue(p.AccountId, out sr) && !sr.IsPrivateOrEmpty) return sr.SmurfPct;
                    return -1;
                })
                .ThenBy(p => p.IsRadiant ? 0 : 1)
                .ThenBy(p => p.Role)
                .ToList();

            foreach (AnalyzedPlayer p in sorted)
            {
                SmurfReport sr = null;
                bool hasReport = p.AccountId > 0 && smurfCache.TryGetValue(p.AccountId, out sr);
                bool isAnon = p.AccountId <= 0;
                bool isChecking = p.AccountId > 0 && batchRunning && batchActiveAccountId == p.AccountId;
                bool isFailed = p.AccountId > 0 && !hasReport && batchFailedIds.Contains(p.AccountId);

                Grid g = MakeSmurfRowGrid();

                StackPanel pInfo = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Border imBd = new Border { Width = 44, Height = 25, CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0, 0, 8, 0) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Width = 44, Height = 25, Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, p.Hero);
                imBd.Child = im;
                pInfo.Children.Add(imBd);

                StackPanel pTxt = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                pTxt.Children.Add(new TextBlock { Text = p.Hero != null ? p.Hero.name : ("Hero " + p.HeroId), FontSize = 12, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                string dispName = (hasReport && !string.IsNullOrEmpty(sr.PersonaName)) ? sr.PersonaName : p.Name;
                pTxt.Children.Add(new TextBlock { Text = dispName, FontSize = 10.5, Foreground = isAnon ? Theme.Text3 : Theme.Int, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 148 });
                pInfo.Children.Add(pTxt);
                Grid.SetColumn(pInfo, 0);
                g.Children.Add(pInfo);

                AddValCell(g, 1, p.IsRadiant ? "Свет" : "Тьма", p.IsRadiant ? Theme.Radiant : Theme.Dire, false);

                if (isAnon)
                {
                    AddValCell(g, 2, MatchAnalyzerEngine.GetRankLabel(p.RankTier), Theme.Text3, false);
                    AddValCell(g, 3, "—", Theme.Text3, true);
                    AddValCell(g, 4, "—", Theme.Text3, true);
                    AddValCell(g, 5, "—", Theme.Text3, true);
                    AddValCell(g, 6, "Скрыт", Theme.Text3, false);
                    AddValCell(g, 7, "Анонимный профиль", Theme.Text3, false);
                }
                else if (hasReport && sr.IsPrivateOrEmpty)
                {
                    AddValCell(g, 2, MatchAnalyzerEngine.GetRankLabel(sr.RankTier > 0 ? sr.RankTier : p.RankTier), Theme.Text3, false);
                    AddValCell(g, 3, "—", Theme.Text3, true);
                    AddValCell(g, 4, "—", Theme.Text3, true);
                    AddValCell(g, 5, "—", Theme.Text3, true);
                    AddValCell(g, 6, "Скрыт", Theme.Text3, false);
                    AddValCell(g, 7, "Закрытая история матчей", Theme.Text3, false);
                }
                else if (hasReport)
                {
                    int tot = sr.TotalWins + sr.TotalLosses;
                    double wr = tot > 0 ? (sr.TotalWins * 100.0 / tot) : 0;
                    double rwr = sr.RecentGames > 0 ? (sr.RecentWins * 100.0 / sr.RecentGames) : 0;
                    Brush rCol = sr.SmurfPct >= 60 ? Theme.Dire : (sr.SmurfPct >= 32 ? Theme.Accent : Theme.Radiant);

                    AddValCell(g, 2, MatchAnalyzerEngine.GetRankLabel(sr.RankTier > 0 ? sr.RankTier : p.RankTier), Theme.Text2, false);
                    AddValCell(g, 3, tot + " / " + Math.Round(wr) + "%", Theme.Text1, true);
                    AddValCell(g, 4, sr.RecentGames > 0 ? (sr.RecentWins + "/" + sr.RecentGames + " (" + Math.Round(rwr) + "%)") : "—", Theme.Text2, true);
                    AddValCell(g, 5, sr.MaxWinStreak > 0 ? sr.MaxWinStreak.ToString() : "—", sr.MaxWinStreak >= 7 ? Theme.Dire : Theme.Text2, true);
                    AddValCell(g, 6, sr.SmurfPct + "%", rCol, true);
                    string shortReason = (sr.SmurfPct >= 32 && sr.Reasons.Count > 0) ? sr.Reasons[0] : sr.Verdict;
                    TextBlock rTb = new TextBlock
                    {
                        Text = shortReason,
                        FontSize = 11.5,
                        Foreground = sr.SmurfPct >= 60 ? Theme.Dire : (sr.SmurfPct >= 32 ? Theme.Accent : Theme.Text2),
                        TextTrimming = TextTrimming.CharacterEllipsis,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    Grid.SetColumn(rTb, 7);
                    g.Children.Add(rTb);
                }
                else if (isFailed)
                {
                    AddValCell(g, 2, MatchAnalyzerEngine.GetRankLabel(p.RankTier), Theme.Text3, false);
                    AddValCell(g, 3, "—", Theme.Text3, true);
                    AddValCell(g, 4, "—", Theme.Text3, true);
                    AddValCell(g, 5, "—", Theme.Text3, true);
                    AddValCell(g, 6, "—", Theme.Dire, true);
                    AddValCell(g, 7, "Ошибка загрузки (клик — повторить)", Theme.Text3, false);
                }
                else
                {
                    AddValCell(g, 2, MatchAnalyzerEngine.GetRankLabel(p.RankTier), Theme.Text3, false);
                    AddValCell(g, 3, "—", Theme.Text3, true);
                    AddValCell(g, 4, "—", Theme.Text3, true);
                    AddValCell(g, 5, "—", Theme.Text3, true);
                    AddValCell(g, 6, isChecking ? "..." : "—", isChecking ? Theme.Accent : Theme.Text3, true);
                    AddValCell(g, 7, isChecking ? "Проверяется..." : "В очереди...", isChecking ? Theme.Accent : Theme.Text3, false);
                }

                bool selected = curSmurf != null && p.AccountId > 0 && curSmurf.AccountId == p.AccountId;
                Brush baseBg = selected
                    ? Theme.Surface2
                    : ((hasReport && sr.SmurfPct >= 60) ? Theme.B("#18C95C4E") : Theme.Transparent);

                Border rowBd = new Border
                {
                    Child = g,
                    Padding = new Thickness(6, 7, 6, 7),
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(0, 0, 0, 1),
                    Background = baseBg
                };

                if (!isAnon)
                {
                    long aid = p.AccountId;
                    rowBd.Cursor = System.Windows.Input.Cursors.Hand;
                    rowBd.ToolTip = "Нажмите для подробного отчёта (ID " + aid + ")";
                    rowBd.MouseEnter += delegate { rowBd.Background = Theme.Surface2; };
                    rowBd.MouseLeave += delegate { rowBd.Background = baseBg; };
                    rowBd.MouseLeftButtonUp += delegate
                    {
                        lastSmurfQuery = aid.ToString();
                        SmurfReport cached;
                        if (smurfCache.TryGetValue(aid, out cached))
                        {
                            curSmurf = cached;
                            if (cached.TopHeroes.Count == 0 && !cached.IsPrivateOrEmpty)
                            {
                                StartSmurfCheck(aid);
                                return;
                            }
                            RenderBody();
                        }
                        else
                        {
                            StartSmurfCheck(aid);
                        }
                    };
                }

                sp.Children.Add(rowBd);
            }

            card.Child = sp;
            return card;
        }

        private static Grid MakeSmurfRowGrid()
        {
            Grid g = new Grid();
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(206) }); // Hero / Player
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(68) });  // Team
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(108) }); // Rank
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(98) });  // Games / WR
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(104) }); // Recent 20
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(58) });  // Streak
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(64) });  // Risk %
            g.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) }); // Status / Reason
            return g;
        }

        private static Border MakeMiniStat(int col, string label, string val)
        {
            Border b = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(9),
                Padding = new Thickness(12, 10, 12, 10),
                Margin = new Thickness(col == 0 ? 0 : 6, 0, 0, 0)
            };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 10.5, Foreground = Theme.Text3 });
            sp.Children.Add(new TextBlock { Text = val, FontSize = 13.5, FontWeight = FontWeights.SemiBold, FontFamily = Theme.Mono, Foreground = Theme.Text1, Margin = new Thickness(0, 3, 0, 0) });
            b.Child = sp;
            Grid.SetColumn(b, col);
            return b;
        }
    }
}
