using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;

namespace KiruyhaDraft
{
    public class CmStepSpec
    {
        public int Phase;
        public bool IsBan;
        public bool IsFirstPickTeam;
        public int BaseSeconds;

        public CmStepSpec(int phase, bool isBan, bool isFirstPickTeam, int baseSeconds)
        {
            Phase = phase;
            IsBan = isBan;
            IsFirstPickTeam = isFirstPickTeam;
            BaseSeconds = baseSeconds;
        }
    }

    public class CaptainsModeView : Grid
    {
        // Official Dota 2 Patch 7.34+ 24-action Captains Mode sequence:
        // First Pick:  bans 3-2-2 (7), picks 1-3-1 (5)
        // Second Pick: bans 4-1-2 (7), picks 1-3-1 (5)
        private static readonly CmStepSpec[] Sequence = new CmStepSpec[]
        {
            // Phase 1 Bans (7, 15s each)
            new CmStepSpec(1, true,  true,  15),
            new CmStepSpec(1, true,  true,  15),
            new CmStepSpec(1, true,  false, 15),
            new CmStepSpec(1, true,  false, 15),
            new CmStepSpec(1, true,  true,  15),
            new CmStepSpec(1, true,  false, 15),
            new CmStepSpec(1, true,  false, 15),
            // Phase 1 Picks (2)
            new CmStepSpec(1, false, true,  30),
            new CmStepSpec(1, false, false, 30),
            // Phase 2 Bans (3)
            new CmStepSpec(2, true,  true,  30),
            new CmStepSpec(2, true,  true,  30),
            new CmStepSpec(2, true,  false, 30),
            // Phase 2 Picks (6)
            new CmStepSpec(2, false, false, 30),
            new CmStepSpec(2, false, true,  30),
            new CmStepSpec(2, false, true,  30),
            new CmStepSpec(2, false, false, 30),
            new CmStepSpec(2, false, false, 30),
            new CmStepSpec(2, false, true,  30),
            // Phase 3 Bans (4)
            new CmStepSpec(3, true,  true,  30),
            new CmStepSpec(3, true,  false, 30),
            new CmStepSpec(3, true,  false, 30),
            new CmStepSpec(3, true,  true,  30),
            // Phase 3 Picks (2 - Last Pick belongs to Second Pick)
            new CmStepSpec(3, false, true,  30),
            new CmStepSpec(3, false, false, 30)
        };

        private static readonly string[] SampleDraftNames = new string[]
        {
            "Batrider", "Doom", "Beastmaster", "Abaddon", "Oracle", "Pangolier", "Enchantress",
            "Shadow Demon", "Mars",
            "Tiny", "Tusk", "Morphling",
            "Rubick", "Puck", "Terrorblade", "Ember Spirit", "Juggernaut", "Axe",
            "Storm Spirit", "Invoker", "Tidehunter", "Void Spirit",
            "Lion", "Phantom Assassin"
        };

        private readonly DraftEngine engine;
        private readonly ImageCache imgCache;
        private readonly HashSet<int> myPool;
        private readonly Action onExit;
        private readonly Action onPoolChanged;
        private readonly Action<string> onToast;
        private readonly Action onScanClick;
        private readonly Action onResetScan;

        private string firstPick = "radiant";
        private string mySide = "radiant";
        private string viewSide = "radiant";
        private string activeTab = "overview";
        private string attrFilter = "all";
        private string searchQuery = "";
        private int roleFilter = 0;
        private bool poolOnly = false;
        private string activePreset = "mid";

        private List<int> entries = new List<int>();
        private bool hasLiveScan = false;
        private List<int> liveRadPicks = new List<int>();
        private List<int> liveDirePicks = new List<int>();
        private List<int> liveRadBans = new List<int>();
        private List<int> liveDireBans = new List<int>();
        private List<Tuple<string, int>> manualLiveHistory = new List<Tuple<string, int>>();
        private Dictionary<int, int> radRoles = new Dictionary<int, int>();
        private Dictionary<int, int> direRoles = new Dictionary<int, int>();

        private Border cmScanBtn;
        private Ellipse cmScanDot;
        private TextBlock cmScanText;

        private int turnSecsLeft = 30;
        private int radReserveSecs = 108;
        private int direReserveSecs = 114;
        private bool timerRunning = false;
        private DispatcherTimer draftTimer;
        private long lastActionClickTicks = 0;
        private const long ActionCooldownTicks = 250L * TimeSpan.TicksPerMillisecond;

        private Dictionary<string, List<System.Windows.Controls.Image>> activeImgBindings = new Dictionary<string, List<System.Windows.Controls.Image>>();
        private Dictionary<string, List<System.Windows.Controls.Image>> heroGridImgBindings = new Dictionary<string, List<System.Windows.Controls.Image>>();

        private ScrollViewer pageScroll;
        private ScrollViewer gridScroll;
        private UniformGrid heroGrid;
        private TextBlock heroGridEmptyText;
        private string lastGridSig = "";
        private bool gridRenderedOnce = false;
        private string lastRenderedTab = "";

        private System.Windows.Controls.Button fpRadBtn;
        private System.Windows.Controls.Button fpDireBtn;
        private System.Windows.Controls.Button myRadBtn;
        private System.Windows.Controls.Button myDireBtn;
        private System.Windows.Controls.Button sideRadBtn;
        private System.Windows.Controls.Button sideDireBtn;
        private System.Windows.Controls.Button timerToggleBtn;
        private StackPanel sideSwitchWrap;
        private StackPanel turnSummaryWrap;
        private TextBlock radReserveText;
        private TextBlock direReserveText;
        private TextBlock turnPhaseLbl;
        private TextBlock turnClockText;
        private Border turnClockBox;
        private Grid timelineGrid;
        private Grid radiantSlotsGrid;
        private Grid direSlotsGrid;
        private Grid radBansGrid;
        private Grid direBansGrid;
        private TextBlock radFpTagText;
        private TextBlock direFpTagText;
        private TextBlock radBanSplitText;
        private TextBlock direBanSplitText;
        private TextBlock radMetaText;
        private TextBlock direMetaText;
        private TextBlock radProbText;
        private TextBlock direProbText;
        private Border tugFill;
        private TextBlock verdictTitle;
        private TextBlock verdictSub;
        private Border actionBannerHost;
        private Border pickerActionPill;
        private TextBlock pickerActionText;
        private System.Windows.Controls.TextBox searchBox;
        private TextBlock searchPlaceholder;
        private StackPanel tabContent;
        private Dictionary<string, System.Windows.Controls.Button> attrBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private Dictionary<string, System.Windows.Controls.Button> presetBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private Dictionary<string, System.Windows.Controls.Button> tabBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private Dictionary<string, Border> tabUnderlines = new Dictionary<string, Border>();

        public CaptainsModeView(
            DraftEngine engine,
            ImageCache imgCache,
            HashSet<int> myPool,
            string initialMySide,
            Action onExit,
            Action onPoolChanged,
            Action<string> onToast,
            Action onScanClick,
            Action onResetScan)
        {
            this.engine = engine;
            this.imgCache = imgCache;
            this.myPool = myPool;
            this.mySide = (initialMySide == "dire") ? "dire" : "radiant";
            this.viewSide = this.mySide;
            this.onExit = onExit;
            this.onPoolChanged = onPoolChanged;
            this.onToast = onToast;
            this.onScanClick = onScanClick;
            this.onResetScan = onResetScan;

            try
            {
                Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Theme.CreateDarkScrollBarStyle());
            }
            catch { }

            this.imgCache.ImageLoaded += ApplyLoadedImage;

            draftTimer = new DispatcherTimer();
            draftTimer.Interval = TimeSpan.FromSeconds(1);
            draftTimer.Tick += OnDraftTimerTick;

            Background = Theme.Bg;
            BuildLayout();
            ApplyPreset("mid", false);
        }

        public void SetVisible(bool visible)
        {
            Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
            if (!visible) PauseTimer();
            else RenderAll();
        }

        public void SyncMySide(string side)
        {
            if (side != "radiant" && side != "dire") return;
            if (mySide == side) return;
            mySide = side;
            viewSide = side;
            if (Visibility == Visibility.Visible) RenderAll();
        }

        public void DisposeTimers()
        {
            timerRunning = false;
            try { if (draftTimer != null) draftTimer.Stop(); } catch { }
            try { if (imgCache != null) imgCache.ImageLoaded -= ApplyLoadedImage; } catch { }
        }

        private void PauseTimer()
        {
            timerRunning = false;
            if (draftTimer != null) draftTimer.Stop();
            UpdateTimerUI();
        }

        private List<int> GetAllTakenIds()
        {
            if (!hasLiveScan) return new List<int>(entries);
            List<int> all = new List<int>();
            all.AddRange(liveRadPicks);
            all.AddRange(liveDirePicks);
            all.AddRange(liveRadBans);
            all.AddRange(liveDireBans);
            return all;
        }

        private int[] BuildStepHeroIds()
        {
            int[] map = new int[Sequence.Length];
            if (!hasLiveScan)
            {
                for (int i = 0; i < entries.Count && i < Sequence.Length; i++) map[i] = entries[i];
                return map;
            }
            int rp = 0, dp = 0, rb = 0, db = 0;
            for (int i = 0; i < Sequence.Length; i++)
            {
                string side = GetSideForStep(i);
                if (Sequence[i].IsBan)
                {
                    if (side == "radiant" && rb < liveRadBans.Count) map[i] = liveRadBans[rb++];
                    else if (side == "dire" && db < liveDireBans.Count) map[i] = liveDireBans[db++];
                }
                else
                {
                    if (side == "radiant" && rp < liveRadPicks.Count) map[i] = liveRadPicks[rp++];
                    else if (side == "dire" && dp < liveDirePicks.Count) map[i] = liveDirePicks[dp++];
                }
            }
            return map;
        }

        private int GetCurrentStepIndex()
        {
            if (!hasLiveScan) return entries.Count;
            int[] map = BuildStepHeroIds();
            for (int i = 0; i < map.Length; i++)
            {
                if (map[i] == 0) return i;
            }
            return Sequence.Length;
        }

        public void UpdateScanUI(string label, bool isScanning, string tooltip)
        {
            if (cmScanText == null || cmScanDot == null) return;
            cmScanDot.Fill = isScanning ? Theme.Radiant : Theme.Text3;
            cmScanText.Text = label;
            if (cmScanBtn != null && !string.IsNullOrEmpty(tooltip)) cmScanBtn.ToolTip = tooltip;
        }

        private List<int> FilterScanIds(List<int> src, HashSet<int> seen, int cap)
        {
            List<int> res = new List<int>();
            if (src == null) return res;
            for (int i = 0; i < src.Count && res.Count < cap; i++)
            {
                int id = src[i];
                if (id <= 0) continue;
                if (!engine.HeroById.ContainsKey(id)) continue;
                if (seen.Add(id)) res.Add(id);
            }
            return res;
        }

        private static bool ListsEqual(List<int> a, List<int> b)
        {
            if (a.Count != b.Count) return false;
            for (int i = 0; i < a.Count; i++)
            {
                if (a[i] != b[i]) return false;
            }
            return true;
        }

        public void ApplyScanResult(CmScanResult sr, bool manualSideLock)
        {
            if (sr == null) return;

            HashSet<int> seen = new HashSet<int>();
            List<int> newRp = FilterScanIds(sr.RadPicks, seen, 5);
            List<int> newDp = FilterScanIds(sr.DirePicks, seen, 5);
            List<int> newRb = FilterScanIds(sr.RadBans, seen, 7);
            List<int> newDb = FilterScanIds(sr.DireBans, seen, 7);

            bool validSide = (sr.DetectedSide == "radiant" || sr.DetectedSide == "dire");
            int totalScanned = newRp.Count + newDp.Count + newRb.Count + newDb.Count;
            if (totalScanned == 0)
            {
                if (!manualSideLock && validSide && mySide != sr.DetectedSide)
                {
                    mySide = sr.DetectedSide;
                    viewSide = sr.DetectedSide;
                    RenderAll();
                }
                return;
            }

            bool hadLiveScan = hasLiveScan;
            int prevStepCount = GetAllTakenIds().Count;
            bool scanChanged = !hadLiveScan
                || !ListsEqual(liveRadPicks, newRp)
                || !ListsEqual(liveDirePicks, newDp)
                || !ListsEqual(liveRadBans, newRb)
                || !ListsEqual(liveDireBans, newDb);

            hasLiveScan = true;
            activePreset = "";
            UpdatePresetButtons();
            entries.Clear();
            liveRadPicks = newRp;
            liveDirePicks = newDp;
            liveRadBans = newRb;
            liveDireBans = newDb;
            if (scanChanged) manualLiveHistory.Clear();

            Dictionary<int, int> newRadRoles = new Dictionary<int, int>();
            HashSet<int> rpSet = new HashSet<int>(newRp);
            foreach (var kv in radRoles)
            {
                if (rpSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) newRadRoles[kv.Key] = kv.Value;
            }
            if (sr.RadRoles != null)
            {
                foreach (var kv in sr.RadRoles)
                {
                    if (rpSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) newRadRoles[kv.Key] = kv.Value;
                }
            }
            radRoles = newRadRoles;

            Dictionary<int, int> newDireRoles = new Dictionary<int, int>();
            HashSet<int> dpSet = new HashSet<int>(newDp);
            foreach (var kv in direRoles)
            {
                if (dpSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) newDireRoles[kv.Key] = kv.Value;
            }
            if (sr.DireRoles != null)
            {
                foreach (var kv in sr.DireRoles)
                {
                    if (dpSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) newDireRoles[kv.Key] = kv.Value;
                }
            }
            direRoles = newDireRoles;

            if (!manualSideLock && validSide && mySide != sr.DetectedSide)
            {
                mySide = sr.DetectedSide;
                viewSide = sr.DetectedSide;
            }

            if (!hadLiveScan || totalScanned > prevStepCount)
            {
                ResetStepClock();
            }
            if (totalScanned >= 24 || GetCurrentStepIndex() >= 24)
            {
                PauseTimer();
            }
            RenderAll();
        }

        private void ToggleTimer()
        {
            if (draftTimer == null) return;
            int curIdx = GetCurrentStepIndex();
            if (curIdx >= 24)
            {
                PauseTimer();
                return;
            }
            if (!timerRunning)
            {
                string side = GetSideForStep(curIdx);
                int reserve = side == "radiant" ? radReserveSecs : direReserveSecs;
                if (turnSecsLeft <= 0 && reserve <= 0)
                {
                    PauseTimer();
                    return;
                }
            }
            timerRunning = !timerRunning;
            if (timerRunning) draftTimer.Start();
            else draftTimer.Stop();
            UpdateTimerUI();
        }

        private void OnDraftTimerTick(object sender, EventArgs e)
        {
            int curIdx = GetCurrentStepIndex();
            if (!timerRunning || curIdx >= 24)
            {
                PauseTimer();
                return;
            }
            if (turnSecsLeft > 0)
            {
                turnSecsLeft--;
            }
            else
            {
                string side = GetSideForStep(curIdx);
                if (side == "radiant" && radReserveSecs > 0) radReserveSecs--;
                else if (side == "dire" && direReserveSecs > 0) direReserveSecs--;
                else PauseTimer();
            }
            UpdateTimerUI();
        }

        private void ResetStepClock()
        {
            int curIdx = GetCurrentStepIndex();
            if (curIdx < 24) turnSecsLeft = Sequence[curIdx].BaseSeconds;
            else turnSecsLeft = 0;
        }

        private string GetSideForStep(int idx)
        {
            if (idx < 0 || idx >= Sequence.Length) return "radiant";
            CmStepSpec st = Sequence[idx];
            if (st.IsFirstPickTeam) return firstPick;
            return firstPick == "radiant" ? "dire" : "radiant";
        }

        private void DeriveDraft(out List<HeroData> radPicks, out List<HeroData> direPicks, out List<HeroData> radBans, out List<HeroData> direBans)
        {
            radPicks = new List<HeroData>();
            direPicks = new List<HeroData>();
            radBans = new List<HeroData>();
            direBans = new List<HeroData>();
            if (hasLiveScan)
            {
                HeroData h;
                foreach (int id in liveRadPicks) if (engine.HeroById.TryGetValue(id, out h)) radPicks.Add(h);
                foreach (int id in liveDirePicks) if (engine.HeroById.TryGetValue(id, out h)) direPicks.Add(h);
                foreach (int id in liveRadBans) if (engine.HeroById.TryGetValue(id, out h)) radBans.Add(h);
                foreach (int id in liveDireBans) if (engine.HeroById.TryGetValue(id, out h)) direBans.Add(h);
                return;
            }
            for (int i = 0; i < entries.Count && i < Sequence.Length; i++)
            {
                HeroData h;
                if (!engine.HeroById.TryGetValue(entries[i], out h)) continue;
                string side = GetSideForStep(i);
                if (Sequence[i].IsBan)
                {
                    if (side == "radiant") radBans.Add(h);
                    else direBans.Add(h);
                }
                else
                {
                    if (side == "radiant") radPicks.Add(h);
                    else direPicks.Add(h);
                }
            }
        }

        private void ApplyPreset(string preset)
        {
            ApplyPreset(preset, true);
        }

        private void ApplyPreset(string preset, bool resetScan)
        {
            activePreset = preset;
            hasLiveScan = false;
            liveRadPicks.Clear();
            liveDirePicks.Clear();
            liveRadBans.Clear();
            liveDireBans.Clear();
            manualLiveHistory.Clear();
            PauseTimer();
            entries.Clear();
            radRoles.Clear();
            direRoles.Clear();
            if (resetScan && onResetScan != null) onResetScan();

            int count = 15;
            if (preset == "start") count = 0;
            else if (preset == "mid") count = 15;
            else if (preset == "ban3") count = 18;
            else if (preset == "lastpick") count = 23;
            else if (preset == "done") count = 24;

            for (int i = 0; i < count && i < SampleDraftNames.Length; i++)
            {
                HeroData h;
                if (engine.HeroByName.TryGetValue(SampleDraftNames[i], out h))
                {
                    if (!entries.Contains(h.id)) entries.Add(h.id);
                }
            }

            radReserveSecs = preset == "start" ? 130 : (preset == "mid" ? 108 : (preset == "ban3" ? 96 : 74));
            direReserveSecs = preset == "start" ? 130 : (preset == "mid" ? 114 : (preset == "ban3" ? 102 : 68));
            ResetStepClock();
            roleFilter = 0;
            UpdatePresetButtons();
            RenderAll();
        }

        private void UpdatePresetButtons()
        {
            foreach (var kv in presetBtns)
            {
                bool act = kv.Key == activePreset;
                kv.Value.Background = act ? Theme.AccentDim : Theme.Transparent;
                kv.Value.BorderBrush = act ? Theme.AccentBorder : Theme.Transparent;
                kv.Value.Foreground = act ? Theme.Accent : Theme.Text2;
            }
        }

        private void AssignHeroWithCooldown(int heroId)
        {
            long now = DateTime.UtcNow.Ticks;
            if (lastActionClickTicks != 0 && (now - lastActionClickTicks) >= 0 && (now - lastActionClickTicks) < ActionCooldownTicks)
                return;
            lastActionClickTicks = now;
            AssignHeroToCurrentStep(heroId);
        }

        private void AssignHeroToCurrentStep(int heroId)
        {
            int curIdx = GetCurrentStepIndex();
            if (curIdx >= 24)
            {
                if (onToast != null) onToast("Драфт уже завершён (24/24)");
                return;
            }
            if (GetAllTakenIds().Contains(heroId))
            {
                if (onToast != null) onToast("Этот герой уже выбран или забанен");
                return;
            }
            if (hasLiveScan)
            {
                CmStepSpec st = Sequence[curIdx];
                string side = GetSideForStep(curIdx);
                if (st.IsBan)
                {
                    if (side == "radiant" && liveRadBans.Count < 7)
                    {
                        liveRadBans.Add(heroId);
                        manualLiveHistory.Add(Tuple.Create("rb", heroId));
                    }
                    else if (side == "dire" && liveDireBans.Count < 7)
                    {
                        liveDireBans.Add(heroId);
                        manualLiveHistory.Add(Tuple.Create("db", heroId));
                    }
                }
                else
                {
                    if (side == "radiant" && liveRadPicks.Count < 5)
                    {
                        liveRadPicks.Add(heroId);
                        manualLiveHistory.Add(Tuple.Create("rp", heroId));
                    }
                    else if (side == "dire" && liveDirePicks.Count < 5)
                    {
                        liveDirePicks.Add(heroId);
                        manualLiveHistory.Add(Tuple.Create("dp", heroId));
                    }
                }
            }
            else
            {
                entries.Add(heroId);
            }
            activePreset = "";
            UpdatePresetButtons();
            ResetStepClock();
            if (GetCurrentStepIndex() >= 24) PauseTimer();
            engine.SyncMatchupsAsync(new List<int> { heroId });
            RenderAll();
        }

        private void UndoStep()
        {
            if (hasLiveScan)
            {
                int removedId = 0;
                while (manualLiveHistory.Count > 0)
                {
                    int last = manualLiveHistory.Count - 1;
                    Tuple<string, int> item = manualLiveHistory[last];
                    manualLiveHistory.RemoveAt(last);
                    string bucket = item.Item1;
                    int hid = item.Item2;
                    bool removed = false;
                    if (bucket == "rp") removed = liveRadPicks.Remove(hid);
                    else if (bucket == "dp") removed = liveDirePicks.Remove(hid);
                    else if (bucket == "rb") removed = liveRadBans.Remove(hid);
                    else if (bucket == "db") removed = liveDireBans.Remove(hid);
                    if (removed)
                    {
                        removedId = hid;
                        break;
                    }
                }
                if (removedId == 0)
                {
                    int[] map = BuildStepHeroIds();
                    int lastIdx = -1;
                    for (int i = map.Length - 1; i >= 0; i--)
                    {
                        if (map[i] > 0) { lastIdx = i; break; }
                    }
                    if (lastIdx < 0) return;
                    removedId = map[lastIdx];
                    liveRadPicks.Remove(removedId);
                    liveDirePicks.Remove(removedId);
                    liveRadBans.Remove(removedId);
                    liveDireBans.Remove(removedId);
                }
                radRoles.Remove(removedId);
                direRoles.Remove(removedId);
            }
            else
            {
                if (entries.Count == 0) return;
                int removedId = entries[entries.Count - 1];
                entries.RemoveAt(entries.Count - 1);
                radRoles.Remove(removedId);
                direRoles.Remove(removedId);
            }
            activePreset = "";
            UpdatePresetButtons();
            ResetStepClock();
            RenderAll();
        }

        private void ClearDraft()
        {
            PauseTimer();
            hasLiveScan = false;
            liveRadPicks.Clear();
            liveDirePicks.Clear();
            liveRadBans.Clear();
            liveDireBans.Clear();
            manualLiveHistory.Clear();
            entries.Clear();
            radRoles.Clear();
            direRoles.Clear();
            radReserveSecs = 130;
            direReserveSecs = 130;
            activePreset = "start";
            UpdatePresetButtons();
            ResetStepClock();
            if (onResetScan != null) onResetScan();
            RenderAll();
            if (onToast != null) onToast("CM драфт очищен");
        }

        private void CycleHeroRole(string side, int heroId)
        {
            Dictionary<int, int> map = side == "radiant" ? radRoles : direRoles;
            int cur = map.ContainsKey(heroId) ? map[heroId] : 0;
            int next = cur >= 5 ? 0 : cur + 1;
            if (next == 0) map.Remove(heroId);
            else map[heroId] = next;
            if (onToast != null)
            {
                onToast(next == 0 ? "Позиция: авто-подбор" : ("Позиция: " + next + " (" + engine.GetPosLabel(next) + ")"));
            }
            RefreshMainContent();
        }

        private void TogglePoolHero(HeroData h)
        {
            if (myPool.Contains(h.id))
            {
                myPool.Remove(h.id);
                if (myPool.Count == 0) poolOnly = false;
                if (onToast != null) onToast(h.name + " убран из вашего пула");
            }
            else
            {
                myPool.Add(h.id);
                if (onToast != null) onToast(h.name + " добавлен в ваш пул (" + myPool.Count + ")");
            }
            if (onPoolChanged != null) onPoolChanged();
            RenderHeroGrid();
            RefreshMainContent();
        }

        private static string FormatClock(int secs)
        {
            if (secs < 0) secs = 0;
            return string.Format("{0}:{1:D2}", secs / 60, secs % 60);
        }

        private void BindHeroImage(System.Windows.Controls.Image img, HeroData h, bool isGrid)
        {
            string key;
            BitmapSource bs = imgCache.GetHeroImage(h, out key);
            if (bs != null) img.Source = bs;
            if (!string.IsNullOrEmpty(key))
            {
                var map = isGrid ? heroGridImgBindings : activeImgBindings;
                List<System.Windows.Controls.Image> list;
                if (!map.TryGetValue(key, out list))
                {
                    list = new List<System.Windows.Controls.Image>();
                    map[key] = list;
                }
                list.Add(img);
            }
        }

        private void BindItemImage(System.Windows.Controls.Image img, ItemData item)
        {
            string key;
            BitmapSource bs = imgCache.GetItemImage(item, out key);
            if (bs != null) img.Source = bs;
            if (!string.IsNullOrEmpty(key))
            {
                List<System.Windows.Controls.Image> list;
                if (!activeImgBindings.TryGetValue(key, out list))
                {
                    list = new List<System.Windows.Controls.Image>();
                    activeImgBindings[key] = list;
                }
                list.Add(img);
            }
        }

        private void ApplyLoadedImage(string key, BitmapSource bmp)
        {
            List<System.Windows.Controls.Image> list;
            if (heroGridImgBindings.TryGetValue(key, out list))
            {
                foreach (var im in list) im.Source = bmp;
            }
            if (activeImgBindings.TryGetValue(key, out list))
            {
                foreach (var im in list) im.Source = bmp;
            }
        }

        private System.Windows.Controls.Button MakeFlatButton(object content, SolidColorBrush bg, SolidColorBrush fg, SolidColorBrush borderBrush, Thickness pad, CornerRadius radius, Action onClick)
        {
            System.Windows.Controls.Button btn = new System.Windows.Controls.Button();
            btn.Content = content;
            btn.Background = bg;
            btn.Foreground = fg;
            btn.BorderBrush = borderBrush;
            btn.BorderThickness = new Thickness(borderBrush == Theme.Transparent ? 0 : 1);
            btn.Padding = pad;
            btn.Cursor = Cursors.Hand;
            btn.Focusable = false;
            btn.SnapsToDevicePixels = true;

            ControlTemplate tpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BackgroundProperty));
            bd.SetValue(Border.BorderBrushProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderBrushProperty));
            bd.SetValue(Border.BorderThicknessProperty, new TemplateBindingExtension(System.Windows.Controls.Control.BorderThicknessProperty));
            bd.SetValue(Border.CornerRadiusProperty, radius);
            bd.SetValue(Border.PaddingProperty, new TemplateBindingExtension(System.Windows.Controls.Control.PaddingProperty));
            FrameworkElementFactory cp = new FrameworkElementFactory(typeof(ContentPresenter));
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            if (onClick != null) btn.Click += delegate { onClick(); };
            return btn;
        }

        private void BuildLayout()
        {
            pageScroll = new ScrollViewer
            {
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false,
                Background = Theme.Bg
            };

            StackPanel shell = new StackPanel
            {
                Margin = new Thickness(20, 14, 20, 28),
                MaxWidth = 1520
            };

            shell.Children.Add(BuildTopBar());
            shell.Children.Add(BuildTimelineCard());
            shell.Children.Add(BuildArena());
            shell.Children.Add(BuildWorkspace());

            pageScroll.Content = shell;
            Children.Add(pageScroll);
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
                Margin = new Thickness(0, 0, 0, 12)
            };
            DockPanel dp = new DockPanel();

            // Left: Logo + DotaDrafter + version + Demo mode switcher
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            BitmapSource logoSrc = ImageCache.BuildDotaLogoBitmap(48);
            if (logoSrc != null)
            {
                System.Windows.Controls.Image img = new System.Windows.Controls.Image
                {
                    Source = logoSrc,
                    Width = 26,
                    Height = 26,
                    Margin = new Thickness(0, 0, 10, 0),
                    VerticalAlignment = VerticalAlignment.Center
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                left.Children.Add(img);
            }
            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0) };
            brandText.Children.Add(new TextBlock { Text = "DotaDrafter", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, LineHeight = 18 });
            brandText.Children.Add(new TextBlock { Text = "version " + MainWindow.AppVersion, FontSize = 9.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, Margin = new Thickness(0, 1, 0, 0) });
            left.Children.Add(brandText);

            Border seg = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(2), VerticalAlignment = VerticalAlignment.Center };
            StackPanel segSp = new StackPanel { Orientation = Orientation.Horizontal };
            System.Windows.Controls.Button backBtn = MakeFlatButton("All Pick", Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(11, 5, 11, 5), new CornerRadius(6), delegate { if (onExit != null) onExit(); });
            backBtn.FontSize = 12;
            backBtn.FontWeight = FontWeights.Medium;
            backBtn.MouseEnter += delegate { backBtn.Background = Theme.Surface2; backBtn.Foreground = Theme.Text1; };
            backBtn.MouseLeave += delegate { backBtn.Background = Theme.Transparent; backBtn.Foreground = Theme.Text2; };
            segSp.Children.Add(backBtn);

            Border cmActive = new Border { Background = Theme.Surface3, CornerRadius = new CornerRadius(6), Padding = new Thickness(11, 5, 11, 5) };
            cmActive.Child = new TextBlock { Text = "CaptainsMode(Demo)", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Accent };
            segSp.Children.Add(cmActive);
            seg.Child = segSp;
            left.Children.Add(seg);

            DockPanel.SetDock(left, Dock.Left);
            dp.Children.Add(left);

            // Right: Preset stages + Undo + Clear
            StackPanel right = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            string[][] presets = new string[][]
            {
                new string[] { "start", "Старт" },
                new string[] { "mid", "Мид" },
                new string[] { "ban3", "Баны 3" },
                new string[] { "lastpick", "Ластпик" },
                new string[] { "done", "Итог" }
            };
            Border pWrap = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(2), Margin = new Thickness(0, 0, 10, 0) };
            StackPanel pSp = new StackPanel { Orientation = Orientation.Horizontal };
            foreach (string[] p in presets)
            {
                string pKey = p[0];
                System.Windows.Controls.Button pb = MakeFlatButton(p[1], Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(8, 4, 8, 4), new CornerRadius(6), delegate { ApplyPreset(pKey); });
                pb.FontSize = 11.5;
                pb.FontWeight = FontWeights.Medium;
                presetBtns[pKey] = pb;
                pSp.Children.Add(pb);
            }
            pWrap.Child = pSp;
            right.Children.Add(pWrap);

            cmScanBtn = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 108,
                Cursor = Cursors.Hand,
                ToolTip = "Скан CM: 6 мин каждые 2 сек (пики + баны)"
            };
            StackPanel scInner = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            cmScanDot = new Ellipse { Width = 6, Height = 6, Fill = Theme.Text3, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            cmScanText = new TextBlock { Text = "Скан: Ctrl+L", FontSize = 11.5, Foreground = Theme.Text2, FontFamily = Theme.Mono, VerticalAlignment = VerticalAlignment.Center };
            scInner.Children.Add(cmScanDot);
            scInner.Children.Add(cmScanText);
            cmScanBtn.Child = scInner;
            cmScanBtn.MouseLeftButtonUp += delegate { if (onScanClick != null) onScanClick(); };
            cmScanBtn.MouseEnter += delegate { cmScanBtn.BorderBrush = Theme.BorderStrong; cmScanText.Foreground = Theme.Text1; };
            cmScanBtn.MouseLeave += delegate { cmScanBtn.BorderBrush = Theme.Border; cmScanText.Foreground = Theme.Text2; };
            right.Children.Add(cmScanBtn);

            System.Windows.Controls.Button undoBtn = MakeFlatButton("Отменить шаг", Theme.Transparent, Theme.Text2, Theme.Border, new Thickness(11, 6, 11, 6), new CornerRadius(8), UndoStep);
            undoBtn.FontSize = 12;
            undoBtn.Margin = new Thickness(0, 0, 8, 0);
            undoBtn.MouseEnter += delegate { undoBtn.Background = Theme.Surface2; undoBtn.Foreground = Theme.Text1; };
            undoBtn.MouseLeave += delegate { undoBtn.Background = Theme.Transparent; undoBtn.Foreground = Theme.Text2; };
            right.Children.Add(undoBtn);

            System.Windows.Controls.Button clearBtn = MakeFlatButton("Очистить", Theme.Transparent, Theme.Text2, Theme.Border, new Thickness(11, 6, 11, 6), new CornerRadius(8), ClearDraft);
            clearBtn.FontSize = 12;
            clearBtn.MouseEnter += delegate { clearBtn.Background = Theme.Surface2; clearBtn.Foreground = Theme.Text1; };
            clearBtn.MouseLeave += delegate { clearBtn.Background = Theme.Transparent; clearBtn.Foreground = Theme.Text2; };
            right.Children.Add(clearBtn);

            DockPanel.SetDock(right, Dock.Right);
            dp.Children.Add(right);

            bar.Child = dp;
            return bar;
        }

        private void SetFirstPick(string side)
        {
            if (side != "radiant" && side != "dire") return;
            if (firstPick == side) return;
            firstPick = side;
            if (!hasLiveScan)
            {
                Dictionary<int, int> tmp = radRoles;
                radRoles = direRoles;
                direRoles = tmp;
            }
            PauseTimer();
            ResetStepClock();
            RenderAll();
        }

        private Border BuildTimelineCard()
        {
            Border card = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16, 12, 16, 12),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();

            DockPanel topRow = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };

            // Left: First pick switcher + Turn summary
            StackPanel left = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(new TextBlock { Text = "Очередь пика:", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });

            Border fpWrap = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(2), Margin = new Thickness(0, 0, 12, 0) };
            StackPanel fpSp = new StackPanel { Orientation = Orientation.Horizontal };
            fpRadBtn = MakeFlatButton("1-й пик Свет", Theme.RadiantDim, Theme.Radiant, Theme.Transparent, new Thickness(9, 3, 9, 3), new CornerRadius(4), delegate { SetFirstPick("radiant"); });
            fpRadBtn.FontSize = 11.5;
            fpRadBtn.FontWeight = FontWeights.Medium;
            fpDireBtn = MakeFlatButton("1-й пик Тьма", Theme.Transparent, Theme.Text3, Theme.Transparent, new Thickness(9, 3, 9, 3), new CornerRadius(4), delegate { SetFirstPick("dire"); });
            fpDireBtn.FontSize = 11.5;
            fpDireBtn.FontWeight = FontWeights.Medium;
            fpSp.Children.Add(fpRadBtn);
            fpSp.Children.Add(fpDireBtn);
            fpWrap.Child = fpSp;
            left.Children.Add(fpWrap);

            turnSummaryWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(turnSummaryWrap);
            topRow.Children.Add(left);

            // Right: Timers + Start/Pause button
            StackPanel timers = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

            Border rRes = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(0, 0, 8, 0) };
            StackPanel rResSp = new StackPanel { Orientation = Orientation.Horizontal };
            rResSp.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(2), Background = Theme.Radiant, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            rResSp.Children.Add(new TextBlock { Text = "Резерв ", FontSize = 11, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
            radReserveText = new TextBlock { Text = "1:48", FontSize = 11.5, FontFamily = Theme.Mono, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center };
            rResSp.Children.Add(radReserveText);
            rRes.Child = rResSp;
            timers.Children.Add(rRes);

            turnClockBox = new Border { Background = Theme.Surface3, BorderBrush = Theme.AccentBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(10, 4, 10, 4), Margin = new Thickness(0, 0, 8, 0) };
            StackPanel clkSp = new StackPanel { Orientation = Orientation.Horizontal };
            turnPhaseLbl = new TextBlock { Text = "Пик ", FontSize = 11.5, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center };
            turnClockText = new TextBlock { Text = "0:30", FontSize = 12, FontFamily = Theme.Mono, FontWeight = FontWeights.SemiBold, Foreground = Theme.Accent, VerticalAlignment = VerticalAlignment.Center };
            clkSp.Children.Add(turnPhaseLbl);
            clkSp.Children.Add(turnClockText);
            turnClockBox.Child = clkSp;
            timers.Children.Add(turnClockBox);

            Border dRes = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 4, 9, 4), Margin = new Thickness(0, 0, 8, 0) };
            StackPanel dResSp = new StackPanel { Orientation = Orientation.Horizontal };
            dResSp.Children.Add(new TextBlock { Text = "Резерв ", FontSize = 11, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
            direReserveText = new TextBlock { Text = "1:54", FontSize = 11.5, FontFamily = Theme.Mono, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center };
            dResSp.Children.Add(direReserveText);
            dResSp.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(2), Background = Theme.Dire, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            dRes.Child = dResSp;
            timers.Children.Add(dRes);

            timerToggleBtn = MakeFlatButton("Таймер", Theme.Surface2, Theme.Text2, Theme.Border, new Thickness(9, 4, 9, 4), new CornerRadius(6), ToggleTimer);
            timerToggleBtn.FontSize = 11.5;
            timers.Children.Add(timerToggleBtn);

            DockPanel.SetDock(timers, Dock.Right);
            topRow.Children.Add(timers);
            sp.Children.Add(topRow);

            // Proportional 3-phase grid (9 : 9 : 6) stretching 100% edge-to-edge
            timelineGrid = new Grid();
            timelineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(9, GridUnitType.Star) });
            timelineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            timelineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(9, GridUnitType.Star) });
            timelineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            timelineGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6, GridUnitType.Star) });
            sp.Children.Add(timelineGrid);

            card.Child = sp;
            return card;
        }

        private Border BuildArena()
        {
            Border arena = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(16),
                Margin = new Thickness(0, 0, 0, 12)
            };
            StackPanel sp = new StackPanel();

            Grid main = new Grid();
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(272) });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Radiant Column
            StackPanel radBlock = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            DockPanel radHead = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            StackPanel radTitle = new StackPanel { Orientation = Orientation.Horizontal };
            radTitle.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = Theme.Radiant, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center });
            radTitle.Children.Add(new TextBlock { Text = "Свет (Radiant)", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
            myRadBtn = MakeFlatButton("Моя", Theme.RadiantDim, Theme.Radiant, Theme.RadiantBorder, new Thickness(6, 1, 6, 1), new CornerRadius(4), delegate { mySide = "radiant"; viewSide = "radiant"; RenderAll(); });
            myRadBtn.FontSize = 10;
            myRadBtn.Margin = new Thickness(8, 0, 6, 0);
            radTitle.Children.Add(myRadBtn);
            Border rFpBadge = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1), VerticalAlignment = VerticalAlignment.Center };
            radFpTagText = new TextBlock { Text = "1-й пик", FontSize = 10, FontFamily = Theme.Mono, Foreground = Theme.Text2 };
            rFpBadge.Child = radFpTagText;
            radTitle.Children.Add(rFpBadge);
            radHead.Children.Add(radTitle);
            radMetaText = new TextBlock { Text = "0/5 • 0/7 банов", FontSize = 11, Foreground = Theme.Text3, FontFamily = Theme.Mono, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(radMetaText, Dock.Right);
            radHead.Children.Add(radMetaText);
            radBlock.Children.Add(radHead);

            radiantSlotsGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < 5; i++) radiantSlotsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            radBlock.Children.Add(radiantSlotsGrid);

            DockPanel rBanHd = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            rBanHd.Children.Add(new TextBlock { Text = "Баны Света", FontSize = 10.5, Foreground = Theme.Text3 });
            radBanSplitText = new TextBlock { Text = "3-2-2", FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(radBanSplitText, Dock.Right);
            rBanHd.Children.Add(radBanSplitText);
            radBlock.Children.Add(rBanHd);

            radBansGrid = new Grid();
            for (int i = 0; i < 7; i++) radBansGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            radBlock.Children.Add(radBansGrid);

            Grid.SetColumn(radBlock, 0);
            main.Children.Add(radBlock);

            // Center Verdict Card
            Border vc = new Border
            {
                Background = Theme.Surface2,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(14, 11, 14, 11),
                VerticalAlignment = VerticalAlignment.Center
            };
            StackPanel vcSp = new StackPanel();
            Grid vTop = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            vTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            vTop.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            vTop.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            radProbText = new TextBlock { Text = "50.0%", FontSize = 17, FontWeight = FontWeights.SemiBold, FontFamily = Theme.Mono, Foreground = Theme.Radiant };
            TextBlock vLbl = new TextBlock { Text = "Оценка драфта", FontSize = 11, Foreground = Theme.Text3, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            direProbText = new TextBlock { Text = "50.0%", FontSize = 17, FontWeight = FontWeights.SemiBold, FontFamily = Theme.Mono, Foreground = Theme.Dire };
            Grid.SetColumn(vLbl, 1);
            Grid.SetColumn(direProbText, 2);
            vTop.Children.Add(radProbText);
            vTop.Children.Add(vLbl);
            vTop.Children.Add(direProbText);
            vcSp.Children.Add(vTop);

            Grid barGrid = new Grid { Height = 8, Margin = new Thickness(0, 0, 0, 8) };
            barGrid.Children.Add(new Border { Background = Theme.Dire, CornerRadius = new CornerRadius(4) });
            tugFill = new Border { Background = Theme.Radiant, CornerRadius = new CornerRadius(4, 0, 0, 4), HorizontalAlignment = HorizontalAlignment.Left, Width = 122 };
            barGrid.Children.Add(tugFill);
            barGrid.Children.Add(new Border { Width = 2, Background = Theme.Bg, HorizontalAlignment = HorizontalAlignment.Center });
            vcSp.Children.Add(barGrid);

            verdictTitle = new TextBlock { Text = "Равный драфт", FontSize = 12.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 2) };
            verdictSub = new TextBlock { Text = "", FontSize = 10.5, Foreground = Theme.Text2, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
            vcSp.Children.Add(verdictTitle);
            vcSp.Children.Add(verdictSub);
            vc.Child = vcSp;
            Grid.SetColumn(vc, 1);
            main.Children.Add(vc);

            // Dire Column
            StackPanel direBlock = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            DockPanel direHead = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            direMetaText = new TextBlock { Text = "0/5 • 0/7 банов", FontSize = 11, Foreground = Theme.Text3, FontFamily = Theme.Mono, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(direMetaText, Dock.Left);
            direHead.Children.Add(direMetaText);

            StackPanel direTitle = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
            Border dFpBadge = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(4), Padding = new Thickness(5, 1, 5, 1), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            direFpTagText = new TextBlock { Text = "2-й пик", FontSize = 10, FontFamily = Theme.Mono, Foreground = Theme.Text2 };
            dFpBadge.Child = direFpTagText;
            direTitle.Children.Add(dFpBadge);
            myDireBtn = MakeFlatButton("Моя", Theme.Transparent, Theme.Text3, Theme.Border, new Thickness(6, 1, 6, 1), new CornerRadius(4), delegate { mySide = "dire"; viewSide = "dire"; RenderAll(); });
            myDireBtn.FontSize = 10;
            myDireBtn.Margin = new Thickness(0, 0, 8, 0);
            direTitle.Children.Add(myDireBtn);
            direTitle.Children.Add(new TextBlock { Text = "Тьма (Dire)", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 7, 0) });
            direTitle.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = Theme.Dire, VerticalAlignment = VerticalAlignment.Center });
            direHead.Children.Add(direTitle);
            direBlock.Children.Add(direHead);

            direSlotsGrid = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            for (int i = 0; i < 5; i++) direSlotsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            direBlock.Children.Add(direSlotsGrid);

            DockPanel dBanHd = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            direBanSplitText = new TextBlock { Text = "4-1-2", FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3 };
            dBanHd.Children.Add(direBanSplitText);
            TextBlock dbLbl = new TextBlock { Text = "Баны Тьмы", FontSize = 10.5, Foreground = Theme.Text3, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(dbLbl, Dock.Right);
            dBanHd.Children.Add(dbLbl);
            direBlock.Children.Add(dBanHd);

            direBansGrid = new Grid();
            for (int i = 0; i < 7; i++) direBansGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            direBlock.Children.Add(direBansGrid);

            Grid.SetColumn(direBlock, 2);
            main.Children.Add(direBlock);

            sp.Children.Add(main);

            // Contextual Ban / Pick / Last-Pick banner
            actionBannerHost = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 12, 0, 0),
                Padding = new Thickness(0, 12, 0, 0)
            };
            sp.Children.Add(actionBannerHost);

            arena.Child = sp;
            return arena;
        }

        private Grid BuildWorkspace()
        {
            Grid ws = new Grid();
            ws.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(364) });
            ws.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            ws.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border pickerPanel = BuildPickerPanel();
            Grid.SetColumn(pickerPanel, 0);
            ws.Children.Add(pickerPanel);

            Border analysisPanel = BuildAnalysisPanel();
            Grid.SetColumn(analysisPanel, 2);
            ws.Children.Add(analysisPanel);

            return ws;
        }

        private Border BuildPickerPanel()
        {
            Border panel = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                Padding = new Thickness(14),
                VerticalAlignment = VerticalAlignment.Top
            };
            StackPanel sp = new StackPanel();

            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            head.Children.Add(new TextBlock { Text = "Выбор героя", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
            pickerActionPill = new Border { CornerRadius = new CornerRadius(6), BorderThickness = new Thickness(1), Padding = new Thickness(8, 3, 8, 3), HorizontalAlignment = HorizontalAlignment.Right };
            pickerActionText = new TextBlock { FontSize = 11, FontFamily = Theme.Mono };
            pickerActionPill.Child = pickerActionText;
            DockPanel.SetDock(pickerActionPill, Dock.Right);
            head.Children.Add(pickerActionPill);
            sp.Children.Add(head);

            Border sWrap = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 0, 10, 0),
                Height = 36,
                Margin = new Thickness(0, 0, 0, 10)
            };
            Grid sg = new Grid();
            searchPlaceholder = new TextBlock { Text = "Поиск: Anti-Mage, пудж, сф...", FontSize = 12.5, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center, IsHitTestVisible = false };
            searchBox = new System.Windows.Controls.TextBox
            {
                Background = Theme.Transparent,
                BorderThickness = new Thickness(0),
                Foreground = Theme.Text1,
                CaretBrush = Theme.Accent,
                FontSize = 12.5,
                MaxLength = 64,
                VerticalContentAlignment = VerticalAlignment.Center
            };
            searchBox.RequestBringIntoView += delegate(object s, RequestBringIntoViewEventArgs e) { e.Handled = true; };
            searchBox.TextChanged += delegate
            {
                searchQuery = searchBox.Text ?? "";
                searchPlaceholder.Visibility = string.IsNullOrEmpty(searchQuery) ? Visibility.Visible : Visibility.Collapsed;
                RenderHeroGrid();
            };
            sg.Children.Add(searchPlaceholder);
            sg.Children.Add(searchBox);
            sWrap.Child = sg;
            sp.Children.Add(sWrap);

            Grid attrRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            string[][] attrs = new string[][]
            {
                new string[] { "all", "Все", "" },
                new string[] { "str", "Сила", "#C76253" },
                new string[] { "agi", "Ловк.", "#5EA86D" },
                new string[] { "int", "Инт.", "#5B93C9" },
                new string[] { "uni", "Универ.", "#B8985A" }
            };
            for (int i = 0; i < attrs.Length; i++)
            {
                attrRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                string aId = attrs[i][0];
                string aLabel = attrs[i][1];
                string aCol = attrs[i][2];
                StackPanel aInner = new StackPanel { Orientation = Orientation.Horizontal };
                if (!string.IsNullOrEmpty(aCol))
                    aInner.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = Theme.B(aCol), Margin = new Thickness(0, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
                aInner.Children.Add(new TextBlock { Text = aLabel, FontSize = 11 });

                System.Windows.Controls.Button ab = MakeFlatButton(aInner, Theme.Surface2, Theme.Text2, Theme.Border, new Thickness(4, 6, 4, 6), new CornerRadius(6), delegate
                {
                    attrFilter = aId;
                    UpdateAttrButtons();
                    RenderHeroGrid();
                });
                ab.Margin = new Thickness(i == 0 ? 0 : 3, 0, 0, 0);
                attrBtns[aId] = ab;
                Grid.SetColumn(ab, i);
                attrRow.Children.Add(ab);
            }
            sp.Children.Add(attrRow);

            gridScroll = new ScrollViewer
            {
                Height = 520,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false
            };
            StackPanel gridWrap = new StackPanel { VerticalAlignment = VerticalAlignment.Top };
            heroGrid = new UniformGrid { Columns = 4, VerticalAlignment = VerticalAlignment.Top };
            heroGridEmptyText = new TextBlock
            {
                Text = "По вашему фильтру герои не найдены.",
                FontSize = 12,
                Foreground = Theme.Text3,
                TextAlignment = TextAlignment.Center,
                TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(12, 32, 12, 32),
                Visibility = Visibility.Collapsed
            };
            gridWrap.Children.Add(heroGrid);
            gridWrap.Children.Add(heroGridEmptyText);
            gridScroll.Content = gridWrap;
            sp.Children.Add(gridScroll);

            panel.Child = sp;
            return panel;
        }

        private Border BuildAnalysisPanel()
        {
            Border panel = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(14),
                VerticalAlignment = VerticalAlignment.Top
            };
            StackPanel sp = new StackPanel();

            Border tabBar = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 0, 16, 0)
            };
            DockPanel tdp = new DockPanel();
            StackPanel tabsRow = new StackPanel { Orientation = Orientation.Horizontal };
            string[][] tabs = new string[][]
            {
                new string[] { "overview", "Обзор" },
                new string[] { "recommend", "Рекомендации" },
                new string[] { "strengths", "Сильные и слабые" },
                new string[] { "items", "Предметы" }
            };
            foreach (string[] t in tabs)
            {
                string tId = t[0];
                Grid tg = new Grid { Margin = new Thickness(0, 0, 8, 0) };
                System.Windows.Controls.Button tb = MakeFlatButton(t[1], Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(12, 13, 12, 13), new CornerRadius(0), delegate
                {
                    activeTab = tId;
                    RenderAll();
                });
                tb.FontSize = 13;
                tb.FontWeight = FontWeights.Medium;
                Border ul = new Border { Height = 2, Background = Theme.Accent, CornerRadius = new CornerRadius(2, 2, 0, 0), VerticalAlignment = VerticalAlignment.Bottom, Margin = new Thickness(8, 0, 8, 0), Visibility = Visibility.Collapsed };
                tg.Children.Add(tb);
                tg.Children.Add(ul);
                tabBtns[tId] = tb;
                tabUnderlines[tId] = ul;
                tabsRow.Children.Add(tg);
            }
            tdp.Children.Add(tabsRow);

            sideSwitchWrap = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
            sideSwitchWrap.Children.Add(new TextBlock { Text = "Анализ для:", FontSize = 12, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            Border segBg = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(2) };
            StackPanel segSp = new StackPanel { Orientation = Orientation.Horizontal };
            sideRadBtn = MakeFlatButton("Свет", Theme.Surface3, Theme.Text1, Theme.Transparent, new Thickness(10, 5, 10, 5), new CornerRadius(6), delegate { viewSide = "radiant"; RenderAll(); });
            sideRadBtn.FontSize = 12;
            sideDireBtn = MakeFlatButton("Тьма", Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(10, 5, 10, 5), new CornerRadius(6), delegate { viewSide = "dire"; RenderAll(); });
            sideDireBtn.FontSize = 12;
            segSp.Children.Add(sideRadBtn);
            segSp.Children.Add(sideDireBtn);
            segBg.Child = segSp;
            sideSwitchWrap.Children.Add(segBg);
            DockPanel.SetDock(sideSwitchWrap, Dock.Right);
            tdp.Children.Add(sideSwitchWrap);

            tabBar.Child = tdp;
            sp.Children.Add(tabBar);

            tabContent = new StackPanel { Margin = new Thickness(18) };
            sp.Children.Add(tabContent);

            panel.Child = sp;
            return panel;
        }

        private void UpdateAttrButtons()
        {
            foreach (var kv in attrBtns)
            {
                bool active = kv.Key == attrFilter;
                kv.Value.Background = active ? Theme.Surface3 : Theme.Surface2;
                kv.Value.BorderBrush = active ? Theme.BorderStrong : Theme.Border;
                kv.Value.Foreground = active ? Theme.Text1 : Theme.Text2;
            }
        }

        private void UpdateTimerUI()
        {
            if (radReserveText != null) radReserveText.Text = FormatClock(radReserveSecs);
            if (direReserveText != null) direReserveText.Text = FormatClock(direReserveSecs);
            if (timerToggleBtn != null)
            {
                timerToggleBtn.Content = timerRunning ? "Пауза" : "Таймер";
                timerToggleBtn.Background = timerRunning ? Theme.AccentDim : Theme.Surface2;
                timerToggleBtn.BorderBrush = timerRunning ? Theme.AccentBorder : Theme.Border;
                timerToggleBtn.Foreground = timerRunning ? Theme.Accent : Theme.Text2;
            }

            int curIdx = GetCurrentStepIndex();
            if (curIdx >= 24)
            {
                if (turnPhaseLbl != null) turnPhaseLbl.Text = "Готово ";
                if (turnClockText != null) { turnClockText.Text = "—"; turnClockText.Foreground = Theme.Radiant; }
                if (turnClockBox != null) turnClockBox.BorderBrush = Theme.RadiantBorder;
                return;
            }
            CmStepSpec st = Sequence[curIdx];
            if (turnPhaseLbl != null) turnPhaseLbl.Text = st.IsBan ? "Бан " : "Пик ";
            if (turnClockText != null)
            {
                turnClockText.Text = FormatClock(turnSecsLeft);
                turnClockText.Foreground = st.IsBan ? Theme.Dire : Theme.Accent;
            }
            if (turnClockBox != null)
            {
                turnClockBox.BorderBrush = st.IsBan ? Theme.DireBorder : Theme.AccentBorder;
            }
        }

        private void RenderAll()
        {
            bool fpRad = firstPick == "radiant";
            fpRadBtn.Background = fpRad ? Theme.RadiantDim : Theme.Transparent;
            fpRadBtn.Foreground = fpRad ? Theme.Radiant : Theme.Text3;
            fpDireBtn.Background = !fpRad ? Theme.DireDim : Theme.Transparent;
            fpDireBtn.Foreground = !fpRad ? Theme.Dire : Theme.Text3;

            bool rMine = mySide == "radiant";
            myRadBtn.Background = rMine ? Theme.RadiantDim : Theme.Transparent;
            myRadBtn.BorderBrush = rMine ? Theme.RadiantBorder : Theme.Border;
            myRadBtn.Foreground = rMine ? Theme.Radiant : Theme.Text3;
            myDireBtn.Background = !rMine ? Theme.DireDim : Theme.Transparent;
            myDireBtn.BorderBrush = !rMine ? Theme.DireBorder : Theme.Border;
            myDireBtn.Foreground = !rMine ? Theme.Dire : Theme.Text3;

            foreach (var kv in tabBtns)
            {
                bool act = kv.Key == activeTab;
                kv.Value.Foreground = act ? Theme.Text1 : Theme.Text2;
                tabUnderlines[kv.Key].Visibility = act ? Visibility.Visible : Visibility.Collapsed;
            }

            sideRadBtn.Background = viewSide == "radiant" ? Theme.Surface3 : Theme.Transparent;
            sideRadBtn.Foreground = viewSide == "radiant" ? Theme.Text1 : Theme.Text2;
            sideDireBtn.Background = viewSide == "dire" ? Theme.Surface3 : Theme.Transparent;
            sideDireBtn.Foreground = viewSide == "dire" ? Theme.Text1 : Theme.Text2;
            sideSwitchWrap.Visibility = (activeTab == "recommend" || activeTab == "items") ? Visibility.Visible : Visibility.Hidden;

            UpdateAttrButtons();
            UpdateTimerUI();
            RenderHeroGrid();
            RefreshMainContent();
        }

        private void RenderHeroGrid()
        {
            string q = searchQuery.Trim().ToLowerInvariant();
            string mapAttr = attrFilter == "uni" ? "all" : attrFilter;
            int curIdx = GetCurrentStepIndex();
            string curSide = curIdx < 24 ? GetSideForStep(curIdx) : "";
            bool curIsBan = curIdx < 24 && Sequence[curIdx].IsBan;
            List<int> sortedTaken = GetAllTakenIds().OrderBy(x => x).ToList();
            List<int> sortedPool = myPool.OrderBy(x => x).ToList();
            string sig = mapAttr + "|" + attrFilter + "|" + q + "|" +
                         string.Join(",", sortedTaken.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                         string.Join(",", sortedPool.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                         firstPick + "|" + curIdx + "|" + curSide + "|" + (curIsBan ? "1" : "0");
            if (sig == lastGridSig && gridRenderedOnce) return;
            lastGridSig = sig;
            gridRenderedOnce = true;

            if (curIdx >= 24)
            {
                pickerActionPill.Background = Theme.Bg;
                pickerActionPill.BorderBrush = Theme.Border;
                pickerActionText.Text = "Драфт готов";
                pickerActionText.Foreground = Theme.Text3;
            }
            else
            {
                CmStepSpec st = Sequence[curIdx];
                string s = GetSideForStep(curIdx);
                pickerActionText.Text = (st.IsBan ? "Бан • " : "Пик • ") + (s == "radiant" ? "Свет" : "Тьма");
                if (st.IsBan)
                {
                    pickerActionPill.Background = Theme.DireDim;
                    pickerActionPill.BorderBrush = Theme.DireBorder;
                    pickerActionText.Foreground = Theme.Dire;
                }
                else
                {
                    pickerActionPill.Background = s == "radiant" ? Theme.RadiantDim : Theme.DireDim;
                    pickerActionPill.BorderBrush = s == "radiant" ? Theme.RadiantBorder : Theme.DireBorder;
                    pickerActionText.Foreground = s == "radiant" ? Theme.Radiant : Theme.Dire;
                }
            }

            double prevOffset = gridScroll != null ? gridScroll.VerticalOffset : 0;
            heroGridImgBindings.Clear();
            heroGrid.Children.Clear();
            HashSet<int> taken = new HashSet<int>(sortedTaken);

            foreach (HeroData h in engine.Heroes)
            {
                if (attrFilter != "all" && h.attr != mapAttr) continue;
                if (q.Length > 0)
                {
                    bool hit = h.name.ToLowerInvariant().Contains(q) || h.slug.ToLowerInvariant().Contains(q);
                    if (!hit)
                    {
                        HeroProfile hp = engine.GetProfile(h);
                        hit = hp != null && hp.ru != null && hp.ru.Any(a => a.ToLowerInvariant().Contains(q));
                    }
                    if (!hit) continue;
                }

                bool isTaken = taken.Contains(h.id);
                bool inPool = myPool.Contains(h.id);
                Border tile = new Border
                {
                    Height = 52,
                    Margin = new Thickness(0, 0, 5, 5),
                    CornerRadius = new CornerRadius(6),
                    BorderBrush = inPool ? Theme.Accent : Theme.Border,
                    BorderThickness = new Thickness(1.5),
                    Background = Theme.Bg,
                    ClipToBounds = true,
                    Opacity = isTaken ? 0.25 : 1.0,
                    Cursor = (isTaken || curIdx >= 24) ? Cursors.Arrow : Cursors.Hand,
                    ToolTip = isTaken
                        ? (h.name + " (уже в драфте)")
                        : (h.name + (inPool ? " (в вашем пуле • ПКМ — убрать)" : " (ПКМ — добавить в пул)"))
                };

                Grid g = new Grid();
                System.Windows.Controls.Image img = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.Linear);
                BindHeroImage(img, h, true);
                g.Children.Add(img);

                Border scrim = new Border
                {
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Padding = new Thickness(2, 8, 2, 2),
                    Background = Theme.HeroScrim
                };
                scrim.Child = new TextBlock { Text = h.name, FontSize = 9, Foreground = Theme.Text1, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                g.Children.Add(scrim);
                tile.Child = g;

                if (!isTaken)
                {
                    int hid = h.id;
                    HeroData hRef = h;
                    tile.MouseEnter += delegate { tile.BorderBrush = Theme.Accent; };
                    tile.MouseLeave += delegate { tile.BorderBrush = myPool.Contains(hid) ? Theme.Accent : Theme.Border; };
                    tile.MouseLeftButtonUp += delegate { AssignHeroToCurrentStep(hid); };
                    tile.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; TogglePoolHero(hRef); };
                }
                heroGrid.Children.Add(tile);
            }

            if (heroGridEmptyText != null)
            {
                if (heroGrid.Children.Count == 0)
                {
                    heroGridEmptyText.Text = q.Length > 0
                        ? ("По запросу «" + searchQuery.Trim() + "» герои не найдены.")
                        : "По выбранному атрибуту герои не найдены.";
                    heroGrid.Visibility = Visibility.Collapsed;
                    heroGridEmptyText.Visibility = Visibility.Visible;
                }
                else
                {
                    heroGrid.Visibility = Visibility.Visible;
                    heroGridEmptyText.Visibility = Visibility.Collapsed;
                }
            }

            if (gridScroll != null && prevOffset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
                {
                    if (gridScroll != null) gridScroll.ScrollToVerticalOffset(prevOffset);
                });
            }
        }

        private List<HeroRecommendation> GetFilteredRecommendations(List<HeroData> ally, List<HeroData> enemy, Dictionary<int, int> allyRoles, int rFilter, bool isLastPick, int limit, HashSet<int> poolFilter)
        {
            HashSet<int> banned = new HashSet<int>(GetAllTakenIds());
            RecommendationSet raw = engine.RecommendHeroes(ally, enemy, rFilter, allyRoles, isLastPick, 50, poolFilter);
            List<HeroRecommendation> result = new List<HeroRecommendation>();
            foreach (HeroRecommendation r in raw.Good)
            {
                if (banned.Contains(r.Hero.id)) continue;
                result.Add(r);
                if (result.Count >= limit) break;
            }
            return result;
        }

        private List<HeroRecommendation> GetBanRecommendations(string banningSide, List<HeroData> radPicks, List<HeroData> direPicks, int rFilter, int limit)
        {
            // Suggest banning the strongest heroes that the OPPONENT would want to pick against our current draft
            List<HeroData> own = banningSide == "radiant" ? radPicks : direPicks;
            List<HeroData> opp = banningSide == "radiant" ? direPicks : radPicks;
            Dictionary<int, int> oppRoles = banningSide == "radiant" ? direRoles : radRoles;
            return GetFilteredRecommendations(opp, own, oppRoles, rFilter, false, limit, null);
        }

        private void RefreshMainContent()
        {
            double prevPageOffset = pageScroll != null ? pageScroll.VerticalOffset : 0;
            bool sameTab = (activeTab == lastRenderedTab);
            lastRenderedTab = activeTab;
            activeImgBindings.Clear();

            List<HeroData> radPicks, direPicks, radBans, direBans;
            DeriveDraft(out radPicks, out direPicks, out radBans, out direBans);
            MatchupAnalysis mu = engine.AnalyzeMatchup(radPicks, direPicks, radRoles, direRoles);

            RenderTimeline();
            RenderArena(radPicks, direPicks, radBans, direBans, mu);
            RenderActionBanner(radPicks, direPicks);

            tabContent.Children.Clear();
            if (activeTab == "overview") RenderOverviewTab(mu, radPicks, direPicks);
            else if (activeTab == "recommend") RenderRecommendTab(radPicks, direPicks);
            else if (activeTab == "strengths") RenderStrengthsTab(mu);
            else if (activeTab == "items") RenderItemsTab(radPicks, direPicks);

            if (pageScroll != null && sameTab && prevPageOffset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
                {
                    if (pageScroll != null) pageScroll.ScrollToVerticalOffset(prevPageOffset);
                });
            }
        }

        private void RenderTimeline()
        {
            int curIdx = GetCurrentStepIndex();
            int[] stepHeroes = BuildStepHeroIds();
            turnSummaryWrap.Children.Clear();
            if (curIdx >= 24)
            {
                Border db = new Border { Background = Theme.RadiantDim, BorderBrush = Theme.RadiantBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 8, 0) };
                db.Child = new TextBlock { Text = "Драфт завершён", FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = Theme.Radiant };
                turnSummaryWrap.Children.Add(db);
                turnSummaryWrap.Children.Add(new TextBlock { Text = "14 банов • 10 пиков", FontSize = 11.5, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center });
            }
            else
            {
                CmStepSpec st = Sequence[curIdx];
                string s = GetSideForStep(curIdx);
                turnSummaryWrap.Children.Add(new TextBlock { Text = string.Format("Шаг {0}/24", curIdx + 1), FontSize = 11.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });

                Border bd = new Border
                {
                    Background = st.IsBan ? Theme.DireDim : (s == "radiant" ? Theme.RadiantDim : Theme.DireDim),
                    BorderBrush = st.IsBan ? Theme.DireBorder : (s == "radiant" ? Theme.RadiantBorder : Theme.DireBorder),
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(8, 2, 8, 2),
                    Margin = new Thickness(0, 0, 8, 0)
                };
                bd.Child = new TextBlock
                {
                    Text = (st.IsBan ? "БАН • " : "ПИК • ") + (s == "radiant" ? "Свет" : "Тьма"),
                    FontSize = 11.5,
                    FontWeight = FontWeights.Medium,
                    Foreground = st.IsBan ? Theme.Dire : (s == "radiant" ? Theme.Radiant : Theme.Dire)
                };
                turnSummaryWrap.Children.Add(bd);
                turnSummaryWrap.Children.Add(new TextBlock { Text = (curIdx == 23 ? "Ластпик" : ("Фаза " + st.Phase)), FontSize = 11.5, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center });
            }

            timelineGrid.Children.Clear();
            int[][] groups = new int[][]
            {
                new int[] { 0, 9 },
                new int[] { 9, 18 },
                new int[] { 18, 24 }
            };
            string[] gLabels = new string[]
            {
                "Фаза 1 • 7 банов / 2 пика",
                "Фаза 2 • 3 бана / 6 пиков",
                "Фаза 3 • 4 бана / 2 пика"
            };

            for (int gi = 0; gi < 3; gi++)
            {
                int start = groups[gi][0];
                int end = groups[gi][1];
                Border box = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(8, 7, 8, 7) };
                StackPanel bsp = new StackPanel();
                bsp.Children.Add(new TextBlock { Text = gLabels[gi], FontSize = 10.5, Foreground = Theme.Text3, Margin = new Thickness(0, 0, 0, 5) });

                Grid stepsRow = new Grid();
                for (int i = start; i < end; i++)
                {
                    stepsRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    CmStepSpec st = Sequence[i];
                    string s = GetSideForStep(i);
                    bool isDone = stepHeroes[i] > 0;
                    bool isCur = i == curIdx;
                    SolidColorBrush sideBrush = s == "radiant" ? Theme.Radiant : Theme.Dire;

                    Border cell = new Border
                    {
                        Height = 36,
                        Margin = new Thickness(i == start ? 0 : 3, 0, 0, 0),
                        CornerRadius = new CornerRadius(5),
                        BorderThickness = new Thickness(1),
                        ClipToBounds = true,
                        Background = isCur ? (st.IsBan ? Theme.DireDim : Theme.AccentDim) : (isDone ? Theme.Surface2 : Theme.Surface1),
                        BorderBrush = isCur ? (st.IsBan ? Theme.Dire : Theme.Accent) : Theme.Border
                    };

                    Grid cg = new Grid();
                    if (isDone)
                    {
                        HeroData h;
                        if (engine.HeroById.TryGetValue(stepHeroes[i], out h))
                        {
                            cell.ToolTip = string.Format("Шаг {0}: {1} ({2}) — {3}", i + 1, st.IsBan ? "Бан" : "Пик", s == "radiant" ? "Свет" : "Тьма", h.name);
                            System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill, Opacity = st.IsBan ? 0.35 : 1.0 };
                            RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear);
                            BindHeroImage(im, h, false);
                            cg.Children.Add(im);
                            if (st.IsBan) cg.Children.Add(BuildBanSlash());
                        }
                    }
                    else
                    {
                        cell.ToolTip = string.Format("Шаг {0}: {1} ({2})", i + 1, st.IsBan ? "Бан" : "Пик", s == "radiant" ? "Свет" : "Тьма");
                        cg.Children.Add(new TextBlock
                        {
                            Text = st.IsBan ? "Б" : "П",
                            FontSize = 10,
                            FontFamily = Theme.Mono,
                            FontWeight = isCur ? FontWeights.SemiBold : FontWeights.Normal,
                            Foreground = isCur ? Theme.Text1 : Theme.Text3,
                            HorizontalAlignment = HorizontalAlignment.Center,
                            VerticalAlignment = VerticalAlignment.Center
                        });
                    }

                    // Top side indicator strip
                    cg.Children.Add(new Border
                    {
                        Height = 2,
                        Background = sideBrush,
                        Opacity = (isDone || isCur) ? 1.0 : 0.38,
                        VerticalAlignment = VerticalAlignment.Top
                    });

                    // Tiny step number
                    cg.Children.Add(new TextBlock
                    {
                        Text = (i + 1).ToString(),
                        FontSize = 8.5,
                        FontFamily = Theme.Mono,
                        Foreground = isDone ? Theme.Text1 : (isCur ? sideBrush : Theme.Text3),
                        HorizontalAlignment = HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Margin = new Thickness(0, 0, 2, 0)
                    });

                    cell.Child = cg;
                    Grid.SetColumn(cell, i - start);
                    stepsRow.Children.Add(cell);
                }

                bsp.Children.Add(stepsRow);
                box.Child = bsp;
                Grid.SetColumn(box, gi * 2);
                timelineGrid.Children.Add(box);
            }
        }

        private FrameworkElement BuildBanSlash()
        {
            Grid slashHost = new Grid { IsHitTestVisible = false };
            Line l = new Line
            {
                X1 = 0,
                Y1 = 1,
                X2 = 1,
                Y2 = 0,
                Stretch = Stretch.Fill,
                Stroke = Theme.Dire,
                StrokeThickness = 1.6,
                Opacity = 0.85
            };
            slashHost.Children.Add(l);
            return slashHost;
        }

        private void RenderArena(List<HeroData> radPicks, List<HeroData> direPicks, List<HeroData> radBans, List<HeroData> direBans, MatchupAnalysis mu)
        {
            bool radIsFp = firstPick == "radiant";
            radFpTagText.Text = radIsFp ? "1-й пик" : "2-й пик";
            direFpTagText.Text = radIsFp ? "2-й пик" : "1-й пик";
            radBanSplitText.Text = radIsFp ? "3-2-2" : "4-1-2";
            direBanSplitText.Text = radIsFp ? "4-1-2" : "3-2-2";

            radMetaText.Text = string.Format("{0}/5 • {1}/7 банов", radPicks.Count, radBans.Count);
            direMetaText.Text = string.Format("{0}/5 • {1}/7 банов", direPicks.Count, direBans.Count);

            RenderPickSlots(radiantSlotsGrid, "radiant", radPicks, mu.Radiant.PosInfo);
            RenderPickSlots(direSlotsGrid, "dire", direPicks, mu.Dire.PosInfo);
            RenderBanSlots(radBansGrid, "radiant", radBans);
            RenderBanSlots(direBansGrid, "dire", direBans);

            radProbText.Text = string.Format("{0:0.0}%", mu.RadWinProb);
            direProbText.Text = string.Format("{0:0.0}%", mu.DireWinProb);
            tugFill.Width = Math.Max(0, Math.Min(244, 244.0 * (mu.RadWinProb / 100.0)));
            verdictTitle.Text = mu.VerdictTitle;
            verdictSub.Text = (radPicks.Count + direPicks.Count < 2)
                ? "Добавьте пики для расчёта прогноза"
                : string.Format("Тайминги: {0:0}/{1:0} • {2:0}/{3:0} • {4:0}/{5:0}",
                    mu.Radiant.EarlyTiming, mu.Dire.EarlyTiming,
                    mu.Radiant.MidTiming, mu.Dire.MidTiming,
                    mu.Radiant.LateTiming, mu.Dire.LateTiming);
        }

        private void RenderPickSlots(Grid container, string side, List<HeroData> list, PositionInfo posInfo)
        {
            container.Children.Clear();
            int curIdx = GetCurrentStepIndex();
            CmStepSpec curStep = curIdx < 24 ? Sequence[curIdx] : null;
            string curSide = curStep != null ? GetSideForStep(curIdx) : "";
            SolidColorBrush sideBorder = side == "radiant" ? Theme.RadiantBorder : Theme.DireBorder;

            for (int i = 0; i < 5; i++)
            {
                bool isActive = curStep != null && !curStep.IsBan && curSide == side && i == list.Count;
                Border slot = new Border
                {
                    Height = 62,
                    Margin = new Thickness(i == 0 ? 0 : 6, 0, 0, 0),
                    CornerRadius = new CornerRadius(6),
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true
                };

                if (i < list.Count)
                {
                    HeroData h = list[i];
                    int pos = i < posInfo.Assignment.Count ? posInfo.Assignment[i] : 1;
                    bool verified = i < posInfo.Sources.Count && posInfo.Sources[i] == "verified";

                    slot.Background = Theme.Surface2;
                    slot.BorderBrush = sideBorder;

                    Grid g = new Grid();
                    System.Windows.Controls.Image img = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                    RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.HighQuality);
                    BindHeroImage(img, h, false);
                    g.Children.Add(img);

                    Border scrim = new Border
                    {
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Padding = new Thickness(3, 12, 3, 3),
                        Background = Theme.HeroSlotScrim
                    };
                    scrim.Child = new TextBlock { Text = h.name, FontSize = 10, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                    g.Children.Add(scrim);

                    int hid = h.id;
                    string sSide = side;
                    Border roleBadge = new Border
                    {
                        MinWidth = 18,
                        Height = 18,
                        Padding = new Thickness(4, 0, 4, 0),
                        CornerRadius = new CornerRadius(4),
                        Background = Theme.B("#DB0E1013"),
                        BorderBrush = verified ? Theme.AccentBorder : Theme.Border,
                        BorderThickness = new Thickness(1),
                        HorizontalAlignment = HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(4, 4, 0, 0),
                        Cursor = Cursors.Hand,
                        ToolTip = string.Format("{0} (клик — сменить роль)", engine.GetPosLabel(pos))
                    };
                    roleBadge.Child = new TextBlock { Text = pos.ToString(), FontSize = 10, FontFamily = Theme.Mono, Foreground = verified ? Theme.Accent : Theme.Text2, HorizontalAlignment = HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                    roleBadge.MouseLeftButtonUp += delegate { CycleHeroRole(sSide, hid); };
                    g.Children.Add(roleBadge);
                    slot.Child = g;
                }
                else
                {
                    slot.Background = isActive ? Theme.AccentDim : Theme.Bg;
                    slot.BorderBrush = isActive ? Theme.Accent : Theme.Border;
                    slot.Child = new TextBlock
                    {
                        Text = isActive ? "ПИК" : (i + 1).ToString(),
                        FontSize = isActive ? 11 : 10,
                        FontFamily = Theme.Mono,
                        FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = isActive ? Theme.Accent : Theme.Text3,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                Grid.SetColumn(slot, i);
                container.Children.Add(slot);
            }
        }

        private void RenderBanSlots(Grid container, string side, List<HeroData> list)
        {
            container.Children.Clear();
            int curIdx = GetCurrentStepIndex();
            CmStepSpec curStep = curIdx < 24 ? Sequence[curIdx] : null;
            string curSide = curStep != null ? GetSideForStep(curIdx) : "";

            for (int i = 0; i < 7; i++)
            {
                bool isActive = curStep != null && curStep.IsBan && curSide == side && i == list.Count;
                Border slot = new Border
                {
                    Height = 32,
                    Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                    CornerRadius = new CornerRadius(5),
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true
                };

                if (i < list.Count)
                {
                    HeroData h = list[i];
                    slot.Background = Theme.Bg;
                    slot.BorderBrush = Theme.DireBorder;
                    slot.ToolTip = "Бан: " + h.name;
                    Grid g = new Grid();
                    System.Windows.Controls.Image img = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill, Opacity = 0.35 };
                    RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.Linear);
                    BindHeroImage(img, h, false);
                    g.Children.Add(img);
                    g.Children.Add(BuildBanSlash());
                    slot.Child = g;
                }
                else
                {
                    slot.Background = isActive ? Theme.DireDim : Theme.Bg;
                    slot.BorderBrush = isActive ? Theme.Dire : Theme.Border;
                    slot.Child = new TextBlock
                    {
                        Text = isActive ? "БАН" : "×",
                        FontSize = isActive ? 9 : 10,
                        FontFamily = Theme.Mono,
                        FontWeight = isActive ? FontWeights.SemiBold : FontWeights.Normal,
                        Foreground = isActive ? Theme.Dire : Theme.Text3,
                        HorizontalAlignment = HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                }
                Grid.SetColumn(slot, i);
                container.Children.Add(slot);
            }
        }

        private void RenderActionBanner(List<HeroData> radPicks, List<HeroData> direPicks)
        {
            StackPanel host = new StackPanel();
            int curIdx = GetCurrentStepIndex();
            if (curIdx >= 24)
            {
                DockPanel doneRow = new DockPanel();
                StackPanel lp = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                Border pill = new Border { Background = Theme.RadiantDim, BorderBrush = Theme.RadiantBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(8, 2, 8, 2), Margin = new Thickness(0, 0, 10, 0) };
                pill.Child = new TextBlock { Text = "Драфт готов", FontSize = 11, FontWeight = FontWeights.Medium, Foreground = Theme.Radiant };
                lp.Children.Add(pill);
                lp.Children.Add(new TextBlock { Text = "Все 14 банов и 10 пиков зафиксированы — перейдите к разбору линий и предметов.", FontSize = 12, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center });
                doneRow.Children.Add(lp);
                System.Windows.Controls.Button goItems = MakeFlatButton("Предметы →", Theme.Surface2, Theme.Text1, Theme.Border, new Thickness(10, 5, 10, 5), new CornerRadius(6), delegate { activeTab = "items"; RenderAll(); });
                goItems.FontSize = 11.5;
                DockPanel.SetDock(goItems, Dock.Right);
                doneRow.Children.Add(goItems);
                host.Children.Add(doneRow);
                actionBannerHost.Child = host;
                return;
            }

            CmStepSpec st = Sequence[curIdx];
            string side = GetSideForStep(curIdx);
            string sideGen = side == "radiant" ? "Света" : "Тьмы";
            bool isBan = st.IsBan;
            bool isLastPick = !isBan && (curIdx == 23 || (side == "radiant" && radPicks.Count == 4) || (side == "dire" && direPicks.Count == 4));

            List<HeroData> ally = side == "radiant" ? radPicks : direPicks;
            List<HeroData> opp = side == "radiant" ? direPicks : radPicks;
            Dictionary<int, int> aRoles = side == "radiant" ? radRoles : direRoles;
            HashSet<int> pf = (!isBan && side == mySide && poolOnly && myPool.Count > 0) ? myPool : null;

            List<HeroRecommendation> recs = isBan
                ? GetBanRecommendations(side, radPicks, direPicks, roleFilter, 3)
                : GetFilteredRecommendations(ally, opp, aRoles, roleFilter, isLastPick, 3, pf);

            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel hl = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border tag = new Border
            {
                Background = isBan ? Theme.DireDim : Theme.AccentDim,
                BorderBrush = isBan ? Theme.DireBorder : Theme.AccentBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 10, 0)
            };
            tag.Child = new TextBlock
            {
                Text = isBan ? "Совет на бан" : (isLastPick ? "Ластпик" : "Совет на пик"),
                FontSize = 11,
                FontWeight = FontWeights.Medium,
                Foreground = isBan ? Theme.Dire : Theme.Accent
            };
            hl.Children.Add(tag);
            hl.Children.Add(new TextBlock
            {
                Text = string.Format("Для {0} • Фаза {1}{2}", sideGen, st.Phase, roleFilter >= 1 ? (" • " + engine.GetPosLabel(roleFilter)) : ""),
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Foreground = Theme.Text1,
                VerticalAlignment = VerticalAlignment.Center
            });
            hd.Children.Add(hl);

            StackPanel hr = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            for (int r = 1; r <= 5; r++)
            {
                int rf = r;
                bool act = roleFilter == rf;
                System.Windows.Controls.Button rb = MakeFlatButton(
                    r.ToString(),
                    act ? Theme.AccentDim : Theme.Bg,
                    act ? Theme.Accent : Theme.Text3,
                    act ? Theme.AccentBorder : Theme.Border,
                    new Thickness(7, 3, 7, 3),
                    new CornerRadius(5),
                    delegate { roleFilter = (roleFilter == rf) ? 0 : rf; RefreshMainContent(); });
                rb.FontSize = 11;
                rb.FontFamily = Theme.Mono;
                rb.Margin = new Thickness(0, 0, 4, 0);
                rb.ToolTip = engine.GetPosLabel(r);
                hr.Children.Add(rb);
            }
            System.Windows.Controls.Button allBtn = MakeFlatButton("Все варианты →", Theme.Bg, Theme.Text2, Theme.Border, new Thickness(9, 4, 9, 4), new CornerRadius(5), delegate { activeTab = "recommend"; RenderAll(); });
            allBtn.FontSize = 11.5;
            allBtn.Margin = new Thickness(4, 0, 0, 0);
            hr.Children.Add(allBtn);
            DockPanel.SetDock(hr, Dock.Right);
            hd.Children.Add(hr);
            host.Children.Add(hd);

            Grid cards = new Grid();
            for (int i = 0; i < 3; i++) cards.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (int i = 0; i < recs.Count && i < 3; i++)
            {
                HeroRecommendation rec = recs[i];
                bool primary = i == 0;
                Border card = new Border
                {
                    Background = primary ? Theme.Surface2 : Theme.Bg,
                    BorderBrush = primary ? (isBan ? Theme.DireBorder : Theme.AccentBorder) : Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10),
                    Margin = new Thickness(i == 0 ? 0 : 10, 0, 0, 0)
                };
                Grid cg = new Grid();
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border imgBox = new Border { Width = 72, Height = 42, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, rec.Hero, false);
                imgBox.Child = im;
                cg.Children.Add(imgBox);

                StackPanel mid = new StackPanel { Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                StackPanel nr = new StackPanel { Orientation = Orientation.Horizontal };
                nr.Children.Add(new TextBlock { Text = "#" + (i + 1), FontFamily = Theme.Mono, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = isBan ? Theme.Dire : Theme.Accent, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
                nr.Children.Add(new TextBlock { Text = rec.Hero.name, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, TextTrimming = TextTrimming.CharacterEllipsis });
                mid.Children.Add(nr);

                string rTxt;
                if (rec.GoodReasons.Count > 0) rTxt = rec.GoodReasons[0].Text;
                else if (isBan) rTxt = string.Format("Опасный пик для соперника (WR {0:0.0}%)", rec.Wr);
                else rTxt = string.Format("Хорошая посадка в драфт (WR {0:0.0}%)", rec.Wr);
                mid.Children.Add(new TextBlock { Text = rTxt, FontSize = 10.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxHeight = 30, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
                Grid.SetColumn(mid, 1);
                cg.Children.Add(mid);

                StackPanel rt = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Right };
                Border sb = new Border
                {
                    Background = isBan ? Theme.DireDim : Theme.RadiantDim,
                    BorderBrush = isBan ? Theme.DireBorder : Theme.RadiantBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(5),
                    Padding = new Thickness(6, 2, 6, 2),
                    HorizontalAlignment = HorizontalAlignment.Right,
                    Margin = new Thickness(0, 0, 0, 5)
                };
                sb.Child = new TextBlock
                {
                    Text = isBan ? string.Format("{0:0.0}", rec.Score) : ((rec.Score > 0 ? "+" : "") + rec.Score.ToString("0.0")),
                    FontFamily = Theme.Mono,
                    FontSize = 11,
                    FontWeight = FontWeights.Medium,
                    Foreground = isBan ? Theme.Dire : Theme.Radiant
                };
                rt.Children.Add(sb);

                int hid = rec.Hero.id;
                System.Windows.Controls.Button actBtn = MakeFlatButton(
                    isBan ? "Бан" : "+ В пик",
                    isBan ? Theme.DireDim : Theme.Surface3,
                    isBan ? Theme.Dire : Theme.Text1,
                    isBan ? Theme.DireBorder : Theme.Border,
                    new Thickness(9, 3, 9, 3),
                    new CornerRadius(5),
                    delegate { AssignHeroWithCooldown(hid); });
                actBtn.FontSize = 10.5;
                rt.Children.Add(actBtn);
                Grid.SetColumn(rt, 2);
                cg.Children.Add(rt);

                card.Child = cg;
                Grid.SetColumn(card, i);
                cards.Children.Add(card);
            }
            if (recs.Count == 0)
            {
                string emptyMsg;
                if (pf != null)
                {
                    emptyMsg = roleFilter >= 1
                        ? "В вашем пуле нет свободных героев для этой позиции. Отключите «Мой пул» или выберите другую позицию."
                        : "Все герои из вашего пула уже выбраны или забанены.";
                }
                else if (roleFilter >= 1)
                {
                    emptyMsg = "Нет свободных героев для выбранной позиции.";
                }
                else
                {
                    emptyMsg = "Нет подходящих свободных героев.";
                }
                Border emptyCard = new Border
                {
                    Background = Theme.Bg,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 12, 14, 12)
                };
                emptyCard.Child = new TextBlock
                {
                    Text = emptyMsg,
                    FontSize = 12,
                    Foreground = Theme.Text3,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
                host.Children.Add(emptyCard);
            }
            else
            {
                host.Children.Add(cards);
            }
            actionBannerHost.Child = host;
        }

        private void RenderOverviewTab(MatchupAnalysis mu, List<HeroData> rad, List<HeroData> dire)
        {
            bool hasRad = rad.Count > 0;
            bool hasDire = dire.Count > 0;

            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border axCard = MakeCard();
            StackPanel axSp = new StackPanel();
            axSp.Children.Add(new TextBlock { Text = "Сравнение сторон драфта", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 12) });
            foreach (AxisDef ax in engine.Axes)
            {
                double rv = mu.Radiant.Axes[ax.key];
                double dv = mu.Dire.Axes[ax.key];
                double rRaw = mu.Radiant.AxesRaw[ax.key];
                double dRaw = mu.Dire.AxesRaw[ax.key];

                Grid row = new Grid { Margin = new Thickness(0, 0, 0, 9) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(100) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(38) });

                row.Children.Add(new TextBlock { Text = hasRad ? rRaw.ToString("0.0") : "–", FontFamily = Theme.Mono, FontSize = 12, Foreground = rv > dv + 3 ? Theme.Radiant : Theme.Text2, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });

                Grid lTrack = new Grid { Height = 8, VerticalAlignment = VerticalAlignment.Center };
                lTrack.Children.Add(new Border { Background = Theme.Bg, CornerRadius = new CornerRadius(4) });
                Grid lBarHost = new Grid();
                lBarHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 100 - rv), GridUnitType.Star) });
                lBarHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.1, rv), GridUnitType.Star) });
                Border lBar = new Border { Background = Theme.Radiant, CornerRadius = new CornerRadius(4) };
                Grid.SetColumn(lBar, 1);
                lBarHost.Children.Add(lBar);
                if (rv > 0) lTrack.Children.Add(lBarHost);
                Grid.SetColumn(lTrack, 1);
                row.Children.Add(lTrack);

                TextBlock lbl = new TextBlock { Text = ax.label, FontSize = 12, Foreground = Theme.Text2, TextAlignment = TextAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(lbl, 2);
                row.Children.Add(lbl);

                Grid rTrack = new Grid { Height = 8, VerticalAlignment = VerticalAlignment.Center };
                rTrack.Children.Add(new Border { Background = Theme.Bg, CornerRadius = new CornerRadius(4) });
                Grid rBarHost = new Grid();
                rBarHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0.1, dv), GridUnitType.Star) });
                rBarHost.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(Math.Max(0, 100 - dv), GridUnitType.Star) });
                Border rBar = new Border { Background = Theme.Dire, CornerRadius = new CornerRadius(4) };
                rBarHost.Children.Add(rBar);
                if (dv > 0) rTrack.Children.Add(rBarHost);
                Grid.SetColumn(rTrack, 3);
                row.Children.Add(rTrack);

                TextBlock rVal = new TextBlock { Text = hasDire ? dRaw.ToString("0.0") : "–", FontFamily = Theme.Mono, FontSize = 12, Foreground = dv > rv + 3 ? Theme.Dire : Theme.Text2, TextAlignment = TextAlignment.Left, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(8, 0, 0, 0) };
                Grid.SetColumn(rVal, 4);
                row.Children.Add(rVal);
                axSp.Children.Add(row);
            }
            axCard.Child = axSp;
            Grid.SetColumn(axCard, 0);
            top.Children.Add(axCard);

            Border tmCard = MakeCard();
            StackPanel tmSp = new StackPanel();
            DockPanel tmHead = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            tmHead.Children.Add(new TextBlock { Text = "Пики силы по времени", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            StackPanel leg = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            leg.Children.Add(new Border { Width = 14, Height = 2, Background = Theme.Radiant, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            leg.Children.Add(new TextBlock { Text = "Свет", FontSize = 11.5, Foreground = Theme.Text2, Margin = new Thickness(0, 0, 12, 0) });
            leg.Children.Add(new Border { Width = 14, Height = 2, Background = Theme.Dire, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            leg.Children.Add(new TextBlock { Text = "Тьма", FontSize = 11.5, Foreground = Theme.Text2 });
            DockPanel.SetDock(leg, Dock.Right);
            tmHead.Children.Add(leg);
            tmSp.Children.Add(tmHead);
            tmSp.Children.Add(BuildTimingCanvas(mu.Radiant, mu.Dire));
            tmCard.Child = tmSp;
            Grid.SetColumn(tmCard, 2);
            top.Children.Add(tmCard);
            tabContent.Children.Add(top);

            Grid cGrid = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            Border radC = BuildCounterCard("Контрпики Света", mu.RadCounters, true);
            Grid.SetColumn(radC, 0);
            cGrid.Children.Add(radC);
            Border direC = BuildCounterCard("Контрпики Тьмы", mu.DireCounters, false);
            Grid.SetColumn(direC, 2);
            cGrid.Children.Add(direC);
            tabContent.Children.Add(cGrid);

            List<LaneMatchup> lanes = engine.AnalyzeLanes(rad, dire, mu.Radiant.PosInfo, mu.Dire.PosInfo);
            if (lanes.Count > 0)
            {
                Border laneCard = MakeCard();
                StackPanel lSp = new StackPanel();
                lSp.Children.Add(new TextBlock { Text = "Линии", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 10) });
                Grid lGrid = new Grid();
                lGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                lGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                lGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                lGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(10) });
                lGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                for (int i = 0; i < lanes.Count; i++)
                {
                    LaneMatchup lm = lanes[i];
                    SolidColorBrush vColor = lm.Edge >= 1.6 ? Theme.Radiant : (lm.Edge <= -1.6 ? Theme.Dire : Theme.Text2);
                    Border lb = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(11, 10, 11, 10) };
                    StackPanel lsp = new StackPanel();
                    DockPanel lhd = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
                    lhd.Children.Add(new TextBlock { Text = lm.Name, FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                    TextBlock vt = new TextBlock { Text = lm.Verdict, FontSize = 10.5, FontWeight = FontWeights.Medium, Foreground = vColor, HorizontalAlignment = HorizontalAlignment.Right };
                    DockPanel.SetDock(vt, Dock.Right);
                    lhd.Children.Add(vt);
                    lsp.Children.Add(lhd);

                    DockPanel vs = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                    StackPanel rAv = new StackPanel { Orientation = Orientation.Horizontal };
                    foreach (HeroData h in lm.RadHeroes) { rAv.Children.Add(MakeMiniHero(h)); rAv.Children.Add(new Border { Width = 3 }); }
                    vs.Children.Add(rAv);
                    StackPanel dAv = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right };
                    foreach (HeroData h in lm.DireHeroes) { dAv.Children.Add(new Border { Width = 3 }); dAv.Children.Add(MakeMiniHero(h)); }
                    DockPanel.SetDock(dAv, Dock.Right);
                    vs.Children.Add(dAv);
                    lsp.Children.Add(vs);

                    lsp.Children.Add(new TextBlock { Text = lm.Note, FontSize = 11, Foreground = Theme.Text3, TextWrapping = TextWrapping.Wrap });
                    lb.Child = lsp;
                    Grid.SetColumn(lb, i * 2);
                    lGrid.Children.Add(lb);
                }
                lSp.Children.Add(lGrid);
                laneCard.Child = lSp;
                tabContent.Children.Add(laneCard);
            }
        }

        private FrameworkElement BuildTimingCanvas(TeamAnalysis rad, TeamAnalysis dire)
        {
            double W = 380, H = 175, padL = 32, padR = 14, padT = 16, padB = 28;
            double iw = W - padL - padR, ih = H - padT - padB;
            double[] xs = new double[] { padL, padL + iw * 0.5, padL + iw };
            Func<double, double> ym = v => padT + ih - ((Math.Max(10, Math.Min(100, v)) - 10) / 90.0) * ih;

            Canvas c = new Canvas { Width = W, Height = H };
            foreach (int val in new int[] { 25, 50, 75, 100 })
            {
                double y = ym(val);
                c.Children.Add(new Line { X1 = padL, X2 = W - padR, Y1 = y, Y2 = y, Stroke = Theme.Border, StrokeThickness = 1, StrokeDashArray = new DoubleCollection(new double[] { 3, 3 }) });
                TextBlock tb = new TextBlock { Text = val.ToString(), FontSize = 10, FontFamily = Theme.Mono, Foreground = Theme.Text3 };
                Canvas.SetLeft(tb, 4);
                Canvas.SetTop(tb, y - 7);
                c.Children.Add(tb);
            }
            string[] lbls = new string[] { "0–20 мин", "20–35 мин", "35+ мин" };
            for (int i = 0; i < 3; i++)
            {
                TextBlock tb = new TextBlock { Text = lbls[i], FontSize = 11, Foreground = Theme.Text2 };
                Canvas.SetLeft(tb, i == 0 ? xs[i] : (i == 2 ? xs[i] - 46 : xs[i] - 28));
                Canvas.SetTop(tb, H - 18);
                c.Children.Add(tb);
            }
            Action<double[], SolidColorBrush> drawCurve = (vals, brush) =>
            {
                Point p0 = new Point(xs[0], ym(vals[0]));
                Point p1 = new Point(xs[1], ym(vals[1]));
                Point p2 = new Point(xs[2], ym(vals[2]));
                PathFigure pf = new PathFigure { StartPoint = p0 };
                pf.Segments.Add(new BezierSegment(new Point((p0.X + p1.X) / 2, p0.Y), new Point((p0.X + p1.X) / 2, p1.Y), p1, true));
                pf.Segments.Add(new BezierSegment(new Point((p1.X + p2.X) / 2, p1.Y), new Point((p1.X + p2.X) / 2, p2.Y), p2, true));
                PathGeometry pg = new PathGeometry();
                pg.Figures.Add(pf);
                c.Children.Add(new Path { Data = pg, Stroke = brush, StrokeThickness = 2.2 });
                foreach (Point pt in new Point[] { p0, p1, p2 })
                {
                    Ellipse el = new Ellipse { Width = 8, Height = 8, Fill = Theme.Surface1, Stroke = brush, StrokeThickness = 2 };
                    Canvas.SetLeft(el, pt.X - 4);
                    Canvas.SetTop(el, pt.Y - 4);
                    c.Children.Add(el);
                }
            };
            drawCurve(new double[] { dire.EarlyTiming, dire.MidTiming, dire.LateTiming }, Theme.Dire);
            drawCurve(new double[] { rad.EarlyTiming, rad.MidTiming, rad.LateTiming }, Theme.Radiant);
            return new Viewbox { Child = c, Stretch = Stretch.Uniform, MaxHeight = 185 };
        }

        private Border BuildCounterCard(string title, List<CounterEntry> list, bool isRad)
        {
            Border card = MakeCard();
            StackPanel sp = new StackPanel();
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            head.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            TextBlock cnt = new TextBlock { Text = list.Count.ToString(), FontFamily = Theme.Mono, FontSize = 12, Foreground = Theme.Text3, HorizontalAlignment = HorizontalAlignment.Right };
            DockPanel.SetDock(cnt, Dock.Right);
            head.Children.Add(cnt);
            sp.Children.Add(head);
            if (list.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Явных курируемых контрпиков пока нет.", FontSize = 12, Foreground = Theme.Text3 });
            }
            else
            {
                foreach (CounterEntry ce in list.Take(5))
                {
                    Border row = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 7) };
                    StackPanel rp = new StackPanel { Orientation = Orientation.Horizontal };
                    HeroData fH, tH;
                    engine.HeroByName.TryGetValue(ce.from, out fH);
                    engine.HeroByName.TryGetValue(ce.to, out tH);
                    rp.Children.Add(MakeMiniHero(fH));
                    rp.Children.Add(new TextBlock { Text = "→", Foreground = Theme.Text3, FontSize = 12, Margin = new Thickness(5, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
                    rp.Children.Add(MakeMiniHero(tH));
                    StackPanel txt = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    TextBlock hd = new TextBlock { FontSize = 12, FontWeight = FontWeights.Medium };
                    hd.Inlines.Add(new System.Windows.Documents.Run(ce.from) { Foreground = isRad ? Theme.Radiant : Theme.Dire });
                    hd.Inlines.Add(new System.Windows.Documents.Run(" против " + ce.to) { Foreground = Theme.Text1 });
                    txt.Children.Add(hd);
                    txt.Children.Add(new TextBlock { Text = ce.reason, FontSize = 11.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 300 });
                    rp.Children.Add(txt);
                    row.Child = rp;
                    sp.Children.Add(row);
                }
            }
            card.Child = sp;
            return card;
        }

        private void RenderRecommendTab(List<HeroData> radPicks, List<HeroData> direPicks)
        {
            int curIdx = GetCurrentStepIndex();
            CmStepSpec cur = curIdx < 24 ? Sequence[curIdx] : null;
            bool isBanTurn = cur != null && cur.IsBan;

            DockPanel fRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            StackPanel chips = new StackPanel { Orientation = Orientation.Horizontal };
            string[][] filters = new string[][]
            {
                new string[] { "0", "Все позиции" },
                new string[] { "1", "Керри" },
                new string[] { "2", "Мид" },
                new string[] { "3", "Оффлейн" },
                new string[] { "4", "Четверка" },
                new string[] { "5", "Пятерка" }
            };
            foreach (string[] f in filters)
            {
                int rf = int.Parse(f[0]);
                bool act = rf == roleFilter;
                System.Windows.Controls.Button cb = MakeFlatButton(f[1], act ? Theme.AccentDim : Theme.Surface2, act ? Theme.Text1 : Theme.Text2, act ? Theme.Accent : Theme.Border, new Thickness(12, 6, 12, 6), new CornerRadius(6), delegate { roleFilter = rf; RefreshMainContent(); });
                cb.FontSize = 12;
                cb.FontWeight = FontWeights.Medium;
                cb.Margin = new Thickness(0, 0, 5, 0);
                chips.Children.Add(cb);
            }
            fRow.Children.Add(chips);

            if (!isBanTurn && viewSide == mySide)
            {
                System.Windows.Controls.Button poolBtn = MakeFlatButton(
                    myPool.Count > 0 ? ("Мой пул (" + myPool.Count + ")") : "Мой пул (ПКМ)",
                    poolOnly ? Theme.AccentDim : Theme.Surface2,
                    poolOnly ? Theme.Accent : Theme.Text2,
                    poolOnly ? Theme.Accent : Theme.Border,
                    new Thickness(10, 5, 10, 5),
                    new CornerRadius(6),
                    delegate
                    {
                        if (myPool.Count == 0) { if (onToast != null) onToast("Нажмите ПКМ по героям слева, чтобы добавить их в пул"); return; }
                        poolOnly = !poolOnly;
                        RefreshMainContent();
                    });
                poolBtn.FontSize = 11.5;
                DockPanel.SetDock(poolBtn, Dock.Right);
                fRow.Children.Add(poolBtn);
            }
            else if (isBanTurn)
            {
                Border bMode = new Border { Background = Theme.DireDim, BorderBrush = Theme.DireBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 4, 9, 4) };
                bMode.Child = new TextBlock { Text = "Советы на бан", FontSize = 11.5, Foreground = Theme.Dire };
                DockPanel.SetDock(bMode, Dock.Right);
                fRow.Children.Add(bMode);
            }
            else
            {
                Border oppMode = new Border { Background = Theme.Surface2, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(9, 4, 9, 4) };
                oppMode.Child = new TextBlock { Text = "Сторона соперника", FontSize = 11.5, Foreground = Theme.Text3 };
                DockPanel.SetDock(oppMode, Dock.Right);
                fRow.Children.Add(oppMode);
            }
            tabContent.Children.Add(fRow);

            List<HeroRecommendation> list;
            bool poolApplied = false;
            if (isBanTurn)
            {
                string banSide = GetSideForStep(curIdx);
                list = GetBanRecommendations(banSide, radPicks, direPicks, roleFilter, 10);
            }
            else
            {
                List<HeroData> ally = viewSide == "radiant" ? radPicks : direPicks;
                List<HeroData> opp = viewSide == "radiant" ? direPicks : radPicks;
                Dictionary<int, int> aRoles = viewSide == "radiant" ? radRoles : direRoles;
                HashSet<int> pf = (poolOnly && viewSide == mySide && myPool.Count > 0) ? myPool : null;
                poolApplied = (pf != null);
                list = GetFilteredRecommendations(ally, opp, aRoles, roleFilter, curIdx == 23, 10, pf);
            }

            if (list.Count == 0)
            {
                string emptyMsg;
                if (poolApplied)
                {
                    emptyMsg = roleFilter >= 1
                        ? "В вашем пуле нет свободных героев для этой позиции. Отключите «Мой пул» или выберите другую позицию."
                        : "Все герои из вашего пула уже выбраны или забанены.";
                }
                else if (roleFilter >= 1)
                {
                    emptyMsg = "Нет свободных героев для выбранной позиции.";
                }
                else
                {
                    emptyMsg = "Нет подходящих свободных героев для рекомендации.";
                }
                Border emptyBox = new Border
                {
                    Background = Theme.Bg,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(28)
                };
                emptyBox.Child = new TextBlock
                {
                    Text = emptyMsg,
                    FontSize = 12.5,
                    Foreground = Theme.Text3,
                    TextAlignment = TextAlignment.Center,
                    TextWrapping = TextWrapping.Wrap
                };
                tabContent.Children.Add(emptyBox);
                return;
            }

            string curTurnSide = curIdx < 24 ? GetSideForStep(curIdx) : "";

            Grid g2 = new Grid();
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (int i = 0; i < list.Count; i++)
            {
                HeroRecommendation item = list[i];
                Border row = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(11), Margin = new Thickness(0, 0, 0, 8) };
                Grid rg = new Grid();
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border pBox = new Border { Width = 72, Height = 42, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, item.Hero, false);
                pBox.Child = im;
                rg.Children.Add(pBox);

                StackPanel mid = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };
                StackPanel topLine = new StackPanel { Orientation = Orientation.Horizontal };
                topLine.Children.Add(new TextBlock { Text = item.Hero.name, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 7, 0) });
                string posTxt = string.Join(", ", item.Profile.pos.Take(2).Select(p => engine.GetPosLabel(p)).ToArray());
                topLine.Children.Add(new TextBlock { Text = string.Format("{0} • WR {1:0.0}%", posTxt, item.Wr), FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
                mid.Children.Add(topLine);

                string rTxt = item.GoodReasons.Count > 0
                    ? item.GoodReasons[0].Text
                    : (isBanTurn ? "Высокий потенциал угрозы против вашего драфта" : string.Format("Хороший винрейт ({0:0.0}%) и посадка в драфт", item.Wr));
                mid.Children.Add(new TextBlock { Text = rTxt, FontSize = 11.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 270, Margin = new Thickness(0, 3, 0, 0) });
                Grid.SetColumn(mid, 1);
                rg.Children.Add(mid);

                StackPanel rt = new StackPanel { HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
                Border badge = new Border
                {
                    Background = isBanTurn ? Theme.DireDim : Theme.RadiantDim,
                    BorderBrush = isBanTurn ? Theme.DireBorder : Theme.RadiantBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(7, 2, 7, 2),
                    HorizontalAlignment = HorizontalAlignment.Right
                };
                badge.Child = new TextBlock { Text = isBanTurn ? string.Format("{0:0.0}", item.Score) : ((item.Score > 0 ? "+" : "") + item.Score.ToString("0.0")), FontFamily = Theme.Mono, FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = isBanTurn ? Theme.Dire : Theme.Radiant };
                rt.Children.Add(badge);

                if (curIdx < 24)
                {
                    int hid = item.Hero.id;
                    if (isBanTurn || curTurnSide == viewSide)
                    {
                        System.Windows.Controls.Button pk = MakeFlatButton(
                            isBanTurn ? "Бан" : "+ В пик",
                            isBanTurn ? Theme.DireDim : Theme.Surface2,
                            isBanTurn ? Theme.Dire : Theme.Text1,
                            isBanTurn ? Theme.DireBorder : Theme.Border,
                            new Thickness(8, 3, 8, 3),
                            new CornerRadius(5),
                            delegate { AssignHeroWithCooldown(hid); });
                        pk.FontSize = 10.5;
                        pk.Margin = new Thickness(0, 6, 0, 0);
                        rt.Children.Add(pk);
                    }
                    else
                    {
                        Border waitPill = new Border
                        {
                            Background = Theme.Surface1,
                            BorderBrush = Theme.Border,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(5),
                            Padding = new Thickness(7, 3, 7, 3),
                            Margin = new Thickness(0, 6, 0, 0),
                            ToolTip = "Сейчас очередь пика другой команды"
                        };
                        waitPill.Child = new TextBlock
                        {
                            Text = curTurnSide == "radiant" ? "Ход Света" : "Ход Тьмы",
                            FontSize = 10,
                            Foreground = Theme.Text3
                        };
                        rt.Children.Add(waitPill);
                    }
                }
                Grid.SetColumn(rt, 2);
                rg.Children.Add(rt);

                row.Child = rg;
                int rowIdx = i / 2;
                int colIdx = (i % 2) * 2;
                while (g2.RowDefinitions.Count <= rowIdx) g2.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
                Grid.SetRow(row, rowIdx);
                Grid.SetColumn(row, colIdx);
                g2.Children.Add(row);
            }
            tabContent.Children.Add(g2);
        }

        private void RenderStrengthsTab(MatchupAnalysis mu)
        {
            Grid g2 = new Grid();
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border rCol = BuildStrengthColumn("Свет (Radiant)", Theme.Radiant, mu.Radiant);
            Grid.SetColumn(rCol, 0);
            g2.Children.Add(rCol);
            Border dCol = BuildStrengthColumn("Тьма (Dire)", Theme.Dire, mu.Dire);
            Grid.SetColumn(dCol, 2);
            g2.Children.Add(dCol);
            tabContent.Children.Add(g2);
        }

        private Border BuildStrengthColumn(string title, SolidColorBrush dotColor, TeamAnalysis ta)
        {
            Border card = MakeCard();
            card.VerticalAlignment = VerticalAlignment.Top;
            StackPanel sp = new StackPanel();
            StackPanel head = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            head.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = dotColor, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            sp.Children.Add(head);

            if (ta.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Добавьте героев, чтобы увидеть разбор драфта.", FontSize = 12, Foreground = Theme.Text3 });
                card.Child = sp;
                return card;
            }

            WrapPanel rolesWp = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            for (int p = 1; p <= 5; p++)
            {
                bool cov = ta.PosInfo.Covered.Contains(p);
                StackPanel rSp = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 4) };
                rSp.Children.Add(new TextBlock { Text = p + " " + engine.GetPosLabel(p), FontSize = 12, Foreground = cov ? Theme.Radiant : Theme.Text2 });
                if (!cov) rSp.Children.Add(new TextBlock { Text = "!", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Dire, Margin = new Thickness(3, 0, 0, 0) });
                rolesWp.Children.Add(rSp);
            }
            sp.Children.Add(rolesWp);

            Func<string, int> lRank = l => l == "high" ? 0 : (l == "mid" ? 1 : 2);
            sp.Children.Add(BuildInsightSection("Сильные стороны", ta.Strengths.OrderBy(x => lRank(x.Level)).Take(4).ToList(), Theme.Radiant, "Добавьте больше героев для оценки."));
            sp.Children.Add(BuildInsightSection("Слабые стороны", ta.Weaknesses.OrderBy(x => lRank(x.Level)).Take(4).ToList(), Theme.Dire, "Критичных пробелов не найдено."));

            card.Child = sp;
            return card;
        }

        private Border BuildInsightSection(string label, List<InsightItem> items, SolidColorBrush dotColor, string emptyMsg)
        {
            Border wrap = new Border { BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 0), Margin = new Thickness(0, 10, 0, 0) };
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = label, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text2, Margin = new Thickness(0, 0, 0, 8) });
            if (items.Count == 0)
                sp.Children.Add(new TextBlock { Text = emptyMsg, FontSize = 12, Foreground = Theme.Text3 });
            else
                foreach (InsightItem it in items)
                {
                    StackPanel row = new StackPanel { Orientation = Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 9) };
                    row.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = dotColor, Margin = new Thickness(0, 5, 10, 0), VerticalAlignment = VerticalAlignment.Top });
                    StackPanel body = new StackPanel();
                    body.Children.Add(new TextBlock { Text = it.Title, FontSize = 12.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
                    body.Children.Add(new TextBlock { Text = it.Detail, FontSize = 11.5, Foreground = Theme.Text3, TextWrapping = TextWrapping.Wrap, MaxWidth = 370, Margin = new Thickness(0, 1, 0, 0) });
                    row.Children.Add(body);
                    sp.Children.Add(row);
                }
            wrap.Child = sp;
            return wrap;
        }

        private void RenderItemsTab(List<HeroData> radPicks, List<HeroData> direPicks)
        {
            List<HeroData> enemies = viewSide == "radiant" ? direPicks : radPicks;
            string sideGen = viewSide == "radiant" ? "Света" : "Тьмы";
            string oppGen = viewSide == "radiant" ? "Тьмы" : "Света";
            if (enemies.Count == 0)
            {
                Border empty = new Border { BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(32) };
                empty.Child = new TextBlock { Text = "Добавьте героев в команду " + oppGen + ", чтобы получить советы по предметам для " + sideGen + ".", FontSize = 13, Foreground = Theme.Text3, TextAlignment = TextAlignment.Center };
                tabContent.Children.Add(empty);
                return;
            }

            ItemAdvice advice = engine.GetItemAdvice(enemies);
            Border tCard = MakeCard();
            tCard.Margin = new Thickness(0, 0, 0, 14);
            StackPanel tSp = new StackPanel();
            tSp.Children.Add(new TextBlock { Text = "Приоритетные командные предметы для " + sideGen, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 12) });
            WrapPanel wp = new WrapPanel();
            foreach (TeamItemEntry ti in advice.TeamItems)
            {
                Border ic = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 10, 10), Width = 228 };
                StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
                row.Children.Add(MakeItemIcon(ti.Item, 48, 35));
                StackPanel info = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                info.Children.Add(new TextBlock { Text = ti.Item.name, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 148 });
                info.Children.Add(new TextBlock { Text = "Против: " + string.Join(", ", ti.Against.ToArray()), FontSize = 11, Foreground = Theme.Text3, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 148, Margin = new Thickness(0, 2, 0, 0) });
                row.Children.Add(info);
                ic.Child = row;
                wp.Children.Add(ic);
            }
            if (advice.TeamItems.Count == 0)
                tSp.Children.Add(new TextBlock { Text = "Добавьте больше героев противника для сводных рекомендаций на команду.", FontSize = 12, Foreground = Theme.Text3 });
            else
                tSp.Children.Add(wp);
            tCard.Child = tSp;
            tabContent.Children.Add(tCard);

            foreach (EnemyItemBlock blk in advice.PerHero)
            {
                Border eCard = MakeCard();
                eCard.Margin = new Thickness(0, 0, 0, 12);
                StackPanel eSp = new StackPanel();
                eSp.Children.Add(new TextBlock { Text = "Против " + blk.Enemy.name, FontSize = 13.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 10) });
                WrapPanel iwp = new WrapPanel();
                foreach (CounterItemEntry ci in blk.Items)
                {
                    Border rCard = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 8, 8), Width = 285 };
                    StackPanel row = new StackPanel { Orientation = Orientation.Horizontal };
                    row.Children.Add(MakeItemIcon(ci.Item, 44, 32));
                    StackPanel body = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
                    body.Children.Add(new TextBlock { Text = ci.Item.name, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
                    body.Children.Add(new TextBlock { Text = ci.Why, FontSize = 11, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 205, Margin = new Thickness(0, 2, 0, 0) });
                    body.Children.Add(new TextBlock { Text = "Кто собирает: " + ci.Who, FontSize = 10, Foreground = Theme.Text3, Margin = new Thickness(0, 2, 0, 0) });
                    row.Children.Add(body);
                    rCard.Child = row;
                    iwp.Children.Add(rCard);
                }
                eSp.Children.Add(iwp);
                eCard.Child = eSp;
                tabContent.Children.Add(eCard);
            }
        }

        private Border MakeCard()
        {
            return new Border { Background = Theme.Surface2, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(15) };
        }

        private Border MakeMiniHero(HeroData h)
        {
            Border b = new Border { Width = 36, Height = 22, CornerRadius = new CornerRadius(3), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), Background = Theme.Bg, VerticalAlignment = VerticalAlignment.Center };
            if (h != null)
            {
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear);
                BindHeroImage(im, h, false);
                b.Child = im;
            }
            return b;
        }

        private Border MakeItemIcon(ItemData item, double w, double h)
        {
            Border b = new Border { Width = w, Height = h, CornerRadius = new CornerRadius(4), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), Background = Theme.Surface2, VerticalAlignment = VerticalAlignment.Top };
            if (item != null)
            {
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear);
                BindItemImage(im, item);
                b.Child = im;
            }
            return b;
        }
    }
}
