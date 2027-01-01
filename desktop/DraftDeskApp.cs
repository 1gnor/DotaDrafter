using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Globalization;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace DraftDeskDesktop
{
    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        [STAThread]
        static int Main(string[] args)
        {
            try { SetProcessDPIAware(); } catch { }
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls; } catch { }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(Path.Combine(baseDir, "index.html")))
            {
                try
                {
                    DirectoryInfo parent = Directory.GetParent(baseDir.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
                    if (parent != null && File.Exists(Path.Combine(parent.FullName, "index.html")))
                    {
                        baseDir = parent.FullName;
                    }
                }
                catch { }
            }

            foreach (string a in args)
            {
                if (string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    return SelfTest.Run(baseDir);
                }
            }

            bool createdNew;
            using (Mutex m = new Mutex(true, "kiruyhadraft_SingleWindow_Mutex", out createdNew))
            {
                if (!createdNew) return 0;
                Application.Run(new SingleWindowHost(baseDir));
            }
            return 0;
        }
    }

    // ===== Embedded Resource Loader (makes kiruyhadraft.exe 100% standalone single-file!) =====
    public static class EmbeddedAssets
    {
        public static Stream OpenStream(string relSlashPath)
        {
            if (string.IsNullOrEmpty(relSlashPath)) return null;
            string name = "app/" + relSlashPath.TrimStart('/').Replace('\\', '/');
            try
            {
                return System.Reflection.Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
            }
            catch
            {
                return null;
            }
        }

        public static byte[] GetBytes(string relSlashPath)
        {
            using (Stream s = OpenStream(relSlashPath))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        public static string GetText(string relSlashPath)
        {
            byte[] b = GetBytes(relSlashPath);
            if (b == null) return null;
            return Encoding.UTF8.GetString(b);
        }
    }

    public class HeroInfo
    {
        public int id;
        public string name;
        public string slug;
        public string img;
    }

    public class TemplateEntry
    {
        public HeroInfo Hero;
        public float[] FullVec;
        public float[] CropVec;
    }

    public class SlotMatch
    {
        public int HeroId;
        public string Name;
        public double Confidence;
    }

    public class CalibrationConfig
    {
        public int Version = 2;
        public int ScreenIndex = 0;
        public double RadX = 0.1104;
        public double RadY = 0.0056;
        public double RadW = 0.3146;
        public double RadH = 0.0593;
        public double DireX = 0.5740;
        public double DireY = 0.0056;
        public double DireW = 0.3146;
        public double DireH = 0.0593;
        public double SlotGap = 0.148;
        public double MinConf = 0.58;
        // Global hotkey (default: Ctrl+L)
        public int HotkeyMods = 0x0002; // MOD_CONTROL
        public int HotkeyVk = 0x4C; // 'L'
        public string HotkeyLabel = "Ctrl+L";

        public static CalibrationConfig Load(string path)
        {
            try
            {
                if (File.Exists(path))
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    CalibrationConfig cfg = js.Deserialize<CalibrationConfig>(json);
                    if (cfg != null && cfg.Version >= 2)
                    {
                        if (cfg.MinConf < 0.42 || cfg.MinConf > 0.85) cfg.MinConf = 0.58;
                        if (cfg.SlotGap < 0 || cfg.SlotGap > 0.35) cfg.SlotGap = 0.148;
                        if (cfg.HotkeyVk <= 0)
                        {
                            cfg.HotkeyMods = 0x0002;
                            cfg.HotkeyVk = 0x4C;
                            cfg.HotkeyLabel = "Ctrl+L";
                        }
                        if (string.IsNullOrEmpty(cfg.HotkeyLabel)) cfg.HotkeyLabel = "Ctrl+L";
                        return cfg;
                    }
                }
            }
            catch { }
            return new CalibrationConfig();
        }

        public void Save(string path)
        {
            try
            {
                JavaScriptSerializer js = new JavaScriptSerializer();
                File.WriteAllText(path, js.Serialize(this), Encoding.UTF8);
            }
            catch { }
        }
    }

    public class AutoCalResult
    {
        public bool Ok;
        public string Message;
        public CalibrationConfig Config;
        public int Width;
        public int Height;
        public int FoundBars;
    }

    // ===== Automatic Dota 2 Draft Bar Detector (no manual dragging!) =====
    public static class AutoCalibrator
    {
        private struct Span
        {
            public int Start;
            public int End;
            public int Width { get { return End - Start + 1; } }
            public double Center { get { return (Start + End) / 2.0; } }
        }

        // Canonical Dota 2 top-bar player colors (RGB)
        private static readonly int[][] PlayerColors = new int[][] {
            new int[] { 51, 117, 255 },   // Radiant 1 Blue
            new int[] { 102, 255, 191 },  // Radiant 2 Teal
            new int[] { 191, 0, 191 },    // Radiant 3 Purple
            new int[] { 243, 240, 11 },   // Radiant 4 Yellow
            new int[] { 255, 107, 0 },    // Radiant 5 Orange
            new int[] { 254, 134, 194 },  // Dire 1 Pink
            new int[] { 161, 180, 71 },   // Dire 2 Olive
            new int[] { 101, 217, 247 },  // Dire 3 Cyan
            new int[] { 0, 131, 33 },     // Dire 4 Green
            new int[] { 164, 105, 0 }     // Dire 5 Brown
        };

        private static int MatchPlayerColorIndex(byte r, byte g, byte b)
        {
            int mx = Math.Max(r, Math.Max(g, b));
            int mn = Math.Min(r, Math.Min(g, b));
            if (mx - mn < 45 || mx < 95) return -1;

            int bestIdx = -1;
            int bestDist = 90 * 90;
            for (int i = 0; i < PlayerColors.Length; i++)
            {
                int dr = r - PlayerColors[i][0];
                int dg = g - PlayerColors[i][1];
                int db = b - PlayerColors[i][2];
                int dist = dr * dr + dg * dg + db * db;
                if (dist <= bestDist)
                {
                    bestDist = dist;
                    bestIdx = i;
                }
            }
            return bestIdx;
        }

        private static bool IsPlayerBarPixel(byte r, byte g, byte b)
        {
            return MatchPlayerColorIndex(r, g, b) >= 0;
        }

        private static int DominantColorIndex(byte[] buf, int stride, int y, int xStart, int xEnd)
        {
            int[] counts = new int[10];
            int row = y * stride;
            for (int x = xStart; x <= xEnd; x += 2)
            {
                int idx = MatchPlayerColorIndex(buf[row + x * 3 + 2], buf[row + x * 3 + 1], buf[row + x * 3 + 0]);
                if (idx >= 0) counts[idx]++;
            }
            int best = -1, bestC = 0;
            for (int i = 0; i < 10; i++)
            {
                if (counts[i] > bestC) { bestC = counts[i]; best = i; }
            }
            return bestC >= 5 ? best : -1;
        }

        private static List<Span> FindBarSpansOnRow(byte[] buf, int stride, int width, int y, int minW, int maxW)
        {
            List<Span> spans = new List<Span>();
            int row = y * stride;
            bool inSpan = false;
            int start = 0;
            int gapTol = 0;

            for (int x = 0; x < width; x++)
            {
                byte b = buf[row + x * 3 + 0];
                byte g = buf[row + x * 3 + 1];
                byte r = buf[row + x * 3 + 2];
                bool hit = IsPlayerBarPixel(r, g, b);

                if (hit)
                {
                    if (!inSpan) { inSpan = true; start = x; }
                    gapTol = 0;
                }
                else if (inSpan)
                {
                    gapTol++;
                    if (gapTol > 3)
                    {
                        int end = x - gapTol;
                        int w = end - start + 1;
                        if (w >= minW && w <= maxW)
                        {
                            spans.Add(new Span { Start = start, End = end });
                        }
                        inSpan = false;
                        gapTol = 0;
                    }
                }
            }
            if (inSpan)
            {
                int end = width - 1 - gapTol;
                int w = end - start + 1;
                if (w >= minW && w <= maxW) spans.Add(new Span { Start = start, End = end });
            }
            return spans;
        }

        private static double Median(List<double> vals)
        {
            if (vals.Count == 0) return 0;
            vals.Sort();
            int mid = vals.Count / 2;
            return vals.Count % 2 == 1 ? vals[mid] : (vals[mid - 1] + vals[mid]) / 2.0;
        }

        public static AutoCalResult DetectFromBitmap(Bitmap fullScreen, int screenIndex)
        {
            AutoCalResult res = new AutoCalResult();
            res.Width = fullScreen.Width;
            res.Height = fullScreen.Height;

            int W = fullScreen.Width;
            int H = fullScreen.Height;
            int scanH = Math.Min(H, Math.Max(40, (int)(H * 0.12)));
            int minBarW = Math.Max(26, (int)(W * 0.025));
            int maxBarW = Math.Max(60, (int)(W * 0.105));

            // Lock top band of the screen once for super-fast detection (~15ms)
            BitmapData bd = fullScreen.LockBits(new Rectangle(0, 0, W, scanH), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            int stride = bd.Stride;
            byte[] buf = new byte[stride * scanH];
            Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
            fullScreen.UnlockBits(bd);

            int bestScore = 0;
            int bestY = -1;
            List<Span> bestLeft = null;
            List<Span> bestRight = null;

            for (int y = 0; y < scanH; y++)
            {
                List<Span> spans = FindBarSpansOnRow(buf, stride, W, y, minBarW, maxBarW);
                if (spans.Count < 6) continue;

                List<Span> left = new List<Span>();
                List<Span> right = new List<Span>();
                double midX = W / 2.0;
                foreach (Span sp in spans)
                {
                    if (sp.Center < midX) left.Add(sp);
                    else right.Add(sp);
                }
                if (left.Count < 3 || right.Count < 3) continue;
                if (left.Count > 5) left = left.GetRange(left.Count - 5, 5);
                if (right.Count > 5) right = right.GetRange(0, 5);

                // Score how evenly sized and symmetrical the two groups are
                List<double> widths = new List<double>();
                foreach (Span sp in left) widths.Add(sp.Width);
                foreach (Span sp in right) widths.Add(sp.Width);
                double medW = Median(widths);

                int consistent = 0;
                foreach (double ww in widths)
                {
                    if (Math.Abs(ww - medW) <= medW * 0.22) consistent++;
                }

                // Prefer rows with exactly 5+5 evenly sized bars
                int score = consistent * 10 + (left.Count == 5 && right.Count == 5 ? 30 : 0);
                if (score > bestScore && consistent >= 6)
                {
                    bestScore = score;
                    bestY = y;
                    bestLeft = left;
                    bestRight = right;
                }
            }

            if (bestY < 0 || bestLeft == null || bestRight == null)
            {
                res.Ok = false;
                res.Message = "Панель драфта Dota 2 не найдена на экране. Откройте стадию пиков или стратегии и попробуйте снова.";
                return res;
            }

            // Find exact bottom of the colored player stripe
            int barBottom = bestY;
            for (int y = bestY; y < Math.Min(scanH, bestY + 18); y++)
            {
                List<Span> rowSpans = FindBarSpansOnRow(buf, stride, W, y, minBarW, maxBarW);
                if (rowSpans.Count >= Math.Max(5, (bestLeft.Count + bestRight.Count) - 2))
                {
                    barBottom = y;
                }
                else
                {
                    break;
                }
            }

            // Anchor each detected bar by its OFFICIAL Dota 2 player color index (0..4 Radiant, 5..9 Dire)!
            List<KeyValuePair<int, Span>> radAnchored = new List<KeyValuePair<int, Span>>();
            List<KeyValuePair<int, Span>> direAnchored = new List<KeyValuePair<int, Span>>();
            foreach (Span sp in bestLeft)
            {
                int cIdx = DominantColorIndex(buf, stride, bestY, sp.Start, sp.End);
                if (cIdx >= 0 && cIdx <= 4) radAnchored.Add(new KeyValuePair<int, Span>(cIdx, sp));
            }
            foreach (Span sp in bestRight)
            {
                int cIdx = DominantColorIndex(buf, stride, bestY, sp.Start, sp.End);
                if (cIdx >= 5 && cIdx <= 9) direAnchored.Add(new KeyValuePair<int, Span>(cIdx - 5, sp));
            }

            // Compute median step using exact slot index differences (handles missing/covered bars perfectly!)
            List<double> stepList = new List<double>();
            for (int i = 0; i < radAnchored.Count - 1; i++)
            {
                int di = radAnchored[i + 1].Key - radAnchored[i].Key;
                if (di > 0)
                {
                    double st = (radAnchored[i + 1].Value.Center - radAnchored[i].Value.Center) / di;
                    if (st >= minBarW && st <= maxBarW * 1.6) stepList.Add(st);
                }
            }
            for (int i = 0; i < direAnchored.Count - 1; i++)
            {
                int di = direAnchored[i + 1].Key - direAnchored[i].Key;
                if (di > 0)
                {
                    double st = (direAnchored[i + 1].Value.Center - direAnchored[i].Value.Center) / di;
                    if (st >= minBarW && st <= maxBarW * 1.6) stepList.Add(st);
                }
            }
            if (stepList.Count == 0)
            {
                for (int i = 0; i < bestLeft.Count - 1; i++)
                {
                    double st = bestLeft[i + 1].Center - bestLeft[i].Center;
                    if (st >= minBarW && st <= maxBarW * 1.6) stepList.Add(st);
                }
                for (int i = 0; i < bestRight.Count - 1; i++)
                {
                    double st = bestRight[i + 1].Center - bestRight[i].Center;
                    if (st >= minBarW && st <= maxBarW * 1.6) stepList.Add(st);
                }
            }

            List<double> wList = new List<double>();
            foreach (Span sp in bestLeft) wList.Add(sp.Width);
            foreach (Span sp in bestRight) wList.Add(sp.Width);

            // Official Dota 2 top-bar ratio: portrait width = 108, gap = 16 => gapRatio = 0.148, aspect = 108/64 = 1.6875
            const double dotaGapRatio = 0.148;
            double stepPx = stepList.Count > 0 ? Median(stepList) : Median(wList) * (1.0 + dotaGapRatio);
            double slotW = stepPx / (1.0 + dotaGapRatio);
            double gapPx = stepPx - slotW;
            double totalTeamW = 5.0 * slotW + 4.0 * gapPx;

            // Anchor Radiant slot 0 & Dire slot 0 using color indices when available
            double radAnchor = 0;
            if (radAnchored.Count > 0)
            {
                foreach (var kv in radAnchored) radAnchor += kv.Value.Center - kv.Key * stepPx;
                radAnchor /= radAnchored.Count;
            }
            else
            {
                for (int i = 0; i < bestLeft.Count; i++)
                {
                    int slotIdx = bestLeft.Count == 5 ? i : (5 - bestLeft.Count + i);
                    radAnchor += bestLeft[i].Center - slotIdx * stepPx;
                }
                radAnchor /= bestLeft.Count;
            }

            double direAnchor = 0;
            if (direAnchored.Count > 0)
            {
                foreach (var kv in direAnchored) direAnchor += kv.Value.Center - kv.Key * stepPx;
                direAnchor /= direAnchored.Count;
            }
            else
            {
                for (int i = 0; i < bestRight.Count; i++) direAnchor += bestRight[i].Center - i * stepPx;
                direAnchor /= bestRight.Count;
            }

            // Dota 2 top-bar portraits lean slightly inward toward the center clock
            double radStartX = (radAnchor - slotW / 2.0) + slotW * 0.018;
            double direStartX = (direAnchor - slotW / 2.0) - slotW * 0.056;

            // Symmetry sanity check around center clock (rejects false desktop/browser matches!)
            double midScreen = W / 2.0;
            double radRight = radStartX + totalTeamW;
            double leftClockGap = midScreen - radRight;
            double rightClockGap = direStartX - midScreen;
            double clockGapTotal = direStartX - radRight;
            if (clockGapTotal < slotW * 1.6 || clockGapTotal > slotW * 3.8 || Math.Abs(leftClockGap - rightClockGap) > W * 0.03)
            {
                res.Ok = false;
                res.Message = "Найдены несимметричные элементы вместо панели драфта — откройте стадию пиков/стратегии Dota 2.";
                return res;
            }

            int portraitTop = barBottom + 1;
            int portraitH = (int)Math.Round(slotW / 1.6875);

            CalibrationConfig cfg = new CalibrationConfig();
            cfg.Version = 2;
            cfg.ScreenIndex = screenIndex;
            cfg.RadX = Math.Max(0, Math.Min(0.9, radStartX / W));
            cfg.RadY = Math.Max(0, Math.Min(0.5, portraitTop / (double)H));
            cfg.RadW = Math.Max(0.1, Math.Min(0.45, totalTeamW / W));
            cfg.RadH = Math.Max(0.02, Math.Min(0.2, portraitH / (double)H));

            cfg.DireX = Math.Max(0, Math.Min(0.9, direStartX / W));
            cfg.DireY = cfg.RadY;
            cfg.DireW = cfg.RadW;
            cfg.DireH = cfg.RadH;
            cfg.SlotGap = Math.Round(dotaGapRatio, 3);
            cfg.MinConf = 0.58;

            res.Ok = true;
            res.Config = cfg;
            res.FoundBars = bestLeft.Count + bestRight.Count;
            res.Message = string.Format("Авто-калибровка выполнена ({0}×{1}, найдено полос: {2}/10)", W, H, res.FoundBars);
            return res;
        }
    }

    public class HeroCatalog
    {
        public List<HeroInfo> Heroes = new List<HeroInfo>();
        public List<TemplateEntry> Templates = new List<TemplateEntry>();
        public string TemplatesDir;
        public readonly object SyncLock = new object();

        public const int VecW = 24;
        public const int VecH = 14;

        public HeroCatalog(string baseDir)
        {
            TemplatesDir = Path.Combine(baseDir, "templates");
            LoadFromGeneratedJs(Path.Combine(baseDir, "data", "generated.js"));
        }

        private void LoadFromGeneratedJs(string path)
        {
            string content = null;
            if (File.Exists(path))
            {
                content = File.ReadAllText(path, Encoding.UTF8);
            }
            else
            {
                content = EmbeddedAssets.GetText("data/generated.js");
            }
            if (string.IsNullOrEmpty(content)) return;
            Match m = Regex.Match(content, @"window\.DOTA_HEROES\s*=\s*(\[[\s\S]*?\]);");
            if (!m.Success) return;

            JavaScriptSerializer js = new JavaScriptSerializer();
            js.MaxJsonLength = 20 * 1024 * 1024;
            List<Dictionary<string, object>> list = js.Deserialize<List<Dictionary<string, object>>>(m.Groups[1].Value);
            foreach (Dictionary<string, object> item in list)
            {
                HeroInfo h = new HeroInfo();
                h.id = Convert.ToInt32(item["id"]);
                h.name = Convert.ToString(item["name"]);
                h.slug = Convert.ToString(item["slug"]);
                h.img = Convert.ToString(item["img"]);
                Heroes.Add(h);
            }
        }

        public void LoadCachedTemplates()
        {
            List<TemplateEntry> loaded = new List<TemplateEntry>();
            foreach (HeroInfo h in Heroes)
            {
                string file = Path.Combine(TemplatesDir, h.slug + ".png");
                if (File.Exists(file))
                {
                    try
                    {
                        using (Bitmap bmp = new Bitmap(file))
                        {
                            loaded.Add(BuildTemplate(h, bmp));
                            continue;
                        }
                    }
                    catch { }
                }

                // Fallback to embedded hero portrait inside kiruyhadraft.exe
                try
                {
                    using (Stream s = EmbeddedAssets.OpenStream("templates/" + h.slug + ".png"))
                    {
                        if (s != null)
                        {
                            using (Bitmap bmp = new Bitmap(s))
                            {
                                loaded.Add(BuildTemplate(h, bmp));
                            }
                        }
                    }
                }
                catch { }
            }
            lock (SyncLock) { Templates = loaded; }
        }

        public void EnsureTemplatesDownloaded()
        {
            HashSet<int> have = new HashSet<int>();
            lock (SyncLock)
            {
                foreach (TemplateEntry te in Templates) have.Add(te.Hero.id);
            }
            List<HeroInfo> missing = new List<HeroInfo>();
            foreach (HeroInfo h in Heroes)
            {
                if (!have.Contains(h.id) && !File.Exists(Path.Combine(TemplatesDir, h.slug + ".png")))
                {
                    missing.Add(h);
                }
            }
            if (missing.Count == 0) return;

            if (!Directory.Exists(TemplatesDir)) Directory.CreateDirectory(TemplatesDir);
            int batchSize = 8;
            for (int i = 0; i < missing.Count; i += batchSize)
            {
                int end = Math.Min(missing.Count, i + batchSize);
                List<Thread> threads = new List<Thread>();
                for (int j = i; j < end; j++)
                {
                    HeroInfo hero = missing[j];
                    Thread t = new Thread(delegate()
                    {
                        string file = Path.Combine(TemplatesDir, hero.slug + ".png");
                        try
                        {
                            using (WebClient wc = new WebClient())
                            {
                                wc.Headers.Add("User-Agent", "DraftDesk/1.0");
                                byte[] data = wc.DownloadData(hero.img);
                                using (MemoryStream ms = new MemoryStream(data))
                                using (Bitmap src = new Bitmap(ms))
                                using (Bitmap small = new Bitmap(48, 28, PixelFormat.Format24bppRgb))
                                using (Graphics g = Graphics.FromImage(small))
                                {
                                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                                    g.DrawImage(src, 0, 0, 48, 28);
                                    small.Save(file, ImageFormat.Png);
                                }
                            }
                        }
                        catch { }
                    });
                    t.IsBackground = true;
                    t.Start();
                    threads.Add(t);
                }
                foreach (Thread t in threads) t.Join(12000);
            }
            LoadCachedTemplates();
        }

        public static TemplateEntry BuildTemplate(HeroInfo h, Bitmap bmp)
        {
            TemplateEntry entry = new TemplateEntry();
            entry.Hero = h;
            entry.FullVec = ExtractNormalizedVector(bmp, 0.0);
            entry.CropVec = ExtractNormalizedVector(bmp, 0.08);
            return entry;
        }

        public static float[] ExtractNormalizedVector(Bitmap src, double cropFraction)
        {
            int sx = (int)(src.Width * cropFraction);
            int sy = (int)(src.Height * cropFraction);
            int sw = Math.Max(4, src.Width - sx * 2);
            int sh = Math.Max(4, src.Height - sy * 2);

            Bitmap scaled = new Bitmap(VecW, VecH, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(scaled))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                g.DrawImage(src, new Rectangle(0, 0, VecW, VecH), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
            }

            int len = VecW * VecH * 3;
            float[] vec = new float[len];
            float[] weights = new float[len];
            double wSum = 0;
            double wTotal = 0;

            BitmapData bd = scaled.LockBits(new Rectangle(0, 0, VecW, VecH), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                byte[] buf = new byte[bd.Stride * VecH];
                Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                int idx = 0;
                for (int y = 0; y < VecH; y++)
                {
                    int row = y * bd.Stride;
                    for (int x = 0; x < VecW; x++)
                    {
                        float b = buf[row + x * 3 + 0];
                        float g = buf[row + x * 3 + 1];
                        float r = buf[row + x * 3 + 2];

                        // Mask Dota 2 corner badges: bottom-left (i) & top-right Dota+ level
                        float wt = 1f;
                        if (x < 5 && y >= VecH - 5) wt = 0f;
                        else if (x >= VecW - 5 && y < 5) wt = 0f;
                        else if (y == 0 || y == VecH - 1) wt = 0.4f;

                        vec[idx] = r; weights[idx] = wt; idx++;
                        vec[idx] = g; weights[idx] = wt; idx++;
                        vec[idx] = b; weights[idx] = wt; idx++;

                        wSum += (r + g + b) * wt;
                        wTotal += 3.0 * wt;
                    }
                }
            }
            finally
            {
                scaled.UnlockBits(bd);
                scaled.Dispose();
            }

            float totalMean = wTotal > 1e-4 ? (float)(wSum / wTotal) : 0f;
            double sq = 0;
            for (int i = 0; i < len; i++)
            {
                float d = (vec[i] - totalMean) * weights[i];
                vec[i] = d;
                sq += d * d;
            }
            double norm = Math.Sqrt(sq);
            if (norm > 1e-4)
            {
                float inv = (float)(1.0 / norm);
                for (int i = 0; i < len; i++) vec[i] *= inv;
            }
            else
            {
                for (int i = 0; i < len; i++) vec[i] = 0;
            }
            return vec;
        }

        private static double Dot(float[] a, float[] b)
        {
            double s = 0;
            for (int i = 0; i < a.Length; i++) s += a[i] * b[i];
            return s;
        }

        private static double ComputeVariance(Bitmap src)
        {
            int w = 16, h = 10;
            using (Bitmap small = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            using (Graphics g = Graphics.FromImage(small))
            {
                g.DrawImage(src, 0, 0, w, h);
                double sum = 0, sq = 0;
                int n = w * h;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color c = small.GetPixel(x, y);
                        double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                        sum += lum;
                        sq += lum * lum;
                    }
                }
                double mean = sum / n;
                return sq / n - mean * mean;
            }
        }

        private static Bitmap AutoTrimChrome(Bitmap slotBmp)
        {
            int top = 0;
            int bottom = slotBmp.Height;
            int maxTopTrim = Math.Min(10, slotBmp.Height / 6);
            int maxBotTrim = (int)(slotBmp.Height * 0.30);

            for (int y = 0; y < maxTopTrim; y++)
            {
                int satHits = 0, samples = 0;
                for (int x = slotBmp.Width / 6; x < slotBmp.Width * 5 / 6; x += 4)
                {
                    Color c = slotBmp.GetPixel(x, y);
                    int mx = Math.Max(c.R, Math.Max(c.G, c.B));
                    int mn = Math.Min(c.R, Math.Min(c.G, c.B));
                    if (mx - mn > 55 && mx > 100) satHits++;
                    samples++;
                }
                if (samples > 0 && satHits >= samples * 0.75) top = y + 1;
                else break;
            }

            for (int y = slotBmp.Height - 1; y >= slotBmp.Height - maxBotTrim; y--)
            {
                double lumSum = 0, lumSq = 0;
                int samples = 0;
                for (int x = slotBmp.Width / 8; x < slotBmp.Width * 7 / 8; x += 4)
                {
                    Color c = slotBmp.GetPixel(x, y);
                    double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                    lumSum += lum;
                    lumSq += lum * lum;
                    samples++;
                }
                if (samples == 0) break;
                double mean = lumSum / samples;
                double sd = Math.Sqrt(Math.Max(0, lumSq / samples - mean * mean));
                if (mean < 36 && sd < 20) bottom = y;
                else break;
            }

            if (top == 0 && bottom == slotBmp.Height) return new Bitmap(slotBmp);
            int newH = Math.Max(20, bottom - top);
            Bitmap trimmed = new Bitmap(slotBmp.Width, newH, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(trimmed))
            {
                g.DrawImage(slotBmp, new Rectangle(0, 0, slotBmp.Width, newH), new Rectangle(0, top, slotBmp.Width, newH), GraphicsUnit.Pixel);
            }
            return trimmed;
        }

        public SlotMatch MatchSlot(Bitmap rawSlotBmp, HashSet<int> alreadyUsed, double minScore)
        {
            SlotMatch result = new SlotMatch();
            using (Bitmap slotBmp = AutoTrimChrome(rawSlotBmp))
            {
                double variance = ComputeVariance(slotBmp);
                if (variance < 160.0)
                {
                    result.HeroId = 0;
                    result.Name = "";
                    result.Confidence = 0;
                    return result;
                }

                float[] qFull = ExtractNormalizedVector(slotBmp, 0.0);
                float[] qCrop = ExtractNormalizedVector(slotBmp, 0.06);

                List<TemplateEntry> snap;
                lock (SyncLock) { snap = Templates; }

                double best = -1, second = -1;
                HeroInfo bestHero = null;

                foreach (TemplateEntry te in snap)
                {
                    if (alreadyUsed != null && alreadyUsed.Contains(te.Hero.id)) continue;
                    double s1 = Dot(qFull, te.FullVec);
                    double s2 = Dot(qCrop, te.CropVec);
                    double s3 = Dot(qFull, te.CropVec);
                    double s4 = Dot(qCrop, te.FullVec);
                    double score = Math.Max(Math.Max(s1, s2), Math.Max(s3, s4));
                    if (score > best)
                    {
                        second = best;
                        best = score;
                        bestHero = te.Hero;
                    }
                    else if (score > second)
                    {
                        second = score;
                    }
                }

                double gap = best - Math.Max(0, second);
                bool accepted = bestHero != null && (best >= minScore && (gap >= 0.04 || best >= 0.72));
                if (accepted)
                {
                    result.HeroId = bestHero.id;
                    result.Name = bestHero.name;
                    result.Confidence = Math.Round(best * 100.0, 1);
                }
                else
                {
                    result.HeroId = 0;
                    result.Name = "";
                    result.Confidence = best > 0 ? Math.Round(best * 100.0, 1) : 0;
                }
                return result;
            }
        }
    }

    // ===== Built-in Windows 10/11 OCR Role Reader (RU + EN, batched 10-slot strip) =====
    public static class RoleOcrReader
    {
        private static OcrEngine ruEngine;
        private static OcrEngine enEngine;
        private static bool initialized = false;
        private static readonly object ocrLock = new object();

        private static void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            try
            {
                ruEngine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("ru"));
            }
            catch { ruEngine = null; }
            try
            {
                enEngine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US"));
            }
            catch { enEngine = null; }
        }

        public static int ParseRoleText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 0;
            string s = raw.ToLowerInvariant().Replace('ё', 'е').Replace("0", "o").Replace("[", "l").Replace("1", "l");

            // Check Pos 5 (Hard Support / Полная поддержка) BEFORE Pos 4 (Поддержка)
            if (s.Contains("полн") || s.Contains("nonh") || s.Contains("hard sup") || s.Contains("hard 5") ||
                s.Contains("h.sup") || s.Contains("hsup") || s.Contains("поз 5") || s.Contains("pos 5") ||
                s.Contains("пятер") || (s.Contains("hard") && s.Contains("sup")))
            {
                return 5;
            }

            // Pos 4 (Soft Support / Поддержка)
            if (s.Contains("поддер") || s.Contains("noggep") || s.Contains("nogaep") || s.Contains("soft sup") ||
                s.Contains("soft") || s.Contains("поз 4") || s.Contains("pos 4") || s.Contains("четвер") ||
                s.Contains("частич") || s.Contains("роум") || s.Contains("roam") || s.Contains("support") || s.Contains("supp"))
            {
                return 4;
            }

            // Pos 1 (Safe Lane / Лёгкая линия / Основа / Керри)
            if (s.Contains("легк") || s.Contains("nerx") || s.Contains("основ") || s.Contains("керри") ||
                s.Contains("кэрри") || s.Contains("safe") || s.Contains("carry") || s.Contains("поз 1") || s.Contains("pos 1"))
            {
                return 1;
            }

            // Pos 2 (Mid Lane / Центр / Центральная / Мид)
            if (s.Contains("центр") || s.Contains("мид") || s.Contains("средн") || s.Contains("mid") ||
                s.Contains("поз 2") || s.Contains("pos 2") || s.Contains("m1d"))
            {
                return 2;
            }

            // Pos 3 (Off Lane / Сложная линия / Оффлейн)
            if (s.Contains("сложн") || s.Contains("cnox") || s.Contains("оффл") || s.Contains("офл") ||
                s.Contains("off lane") || s.Contains("offlane") || s.Contains("off") || s.Contains("0ff") ||
                s.Contains("поз 3") || s.Contains("pos 3") || s.Contains("хард"))
            {
                return 3;
            }

            return 0;
        }

        private static Bitmap BuildCompositeRoleImage(Bitmap[] roleStrips, out int cellH)
        {
            // Arrange 10 role labels vertically (1 column, 10 rows) with generous white margin
            // Upscaled 3x & inverted (dark text on crisp white background) for peak Windows OCR accuracy
            int targetW = 420;
            cellH = 120;
            int pad = 16;
            Bitmap comp = new Bitmap(targetW, cellH * 10, PixelFormat.Format24bppRgb);

            ColorMatrix invertCm = new ColorMatrix(new float[][] {
                new float[] { -1f, 0f, 0f, 0f, 0f },
                new float[] { 0f, -1f, 0f, 0f, 0f },
                new float[] { 0f, 0f, -1f, 0f, 0f },
                new float[] { 0f, 0f, 0f, 1f, 0f },
                new float[] { 1f, 1f, 1f, 0f, 1f }
            });

            using (Graphics g = Graphics.FromImage(comp))
            using (ImageAttributes ia = new ImageAttributes())
            {
                g.Clear(Color.White);
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                ia.SetColorMatrix(invertCm);

                for (int i = 0; i < 10; i++)
                {
                    if (roleStrips[i] == null) continue;
                    Bitmap src = roleStrips[i];
                    int drawW = Math.Min(targetW - pad * 2, src.Width * 3);
                    int drawH = Math.Min(cellH - pad * 2, src.Height * 3);
                    int dy = i * cellH + (cellH - drawH) / 2;
                    g.DrawImage(src, new Rectangle(pad, dy, drawW, drawH), 0, 0, src.Width, src.Height, GraphicsUnit.Pixel, ia);
                }
            }
            return comp;
        }

        private static T AwaitOp<T>(IAsyncOperation<T> op)
        {
            while (op.Status == AsyncStatus.Started) Thread.Sleep(4);
            if (op.Status != AsyncStatus.Completed) return default(T);
            return op.GetResults();
        }

        private static string[] RunEnginePerRow(OcrEngine engine, SoftwareBitmap sb, int cellH)
        {
            string[] rowTexts = new string[10];
            for (int i = 0; i < 10; i++) rowTexts[i] = "";
            if (engine == null) return rowTexts;

            OcrResult ocrRes = AwaitOp(engine.RecognizeAsync(sb));
            if (ocrRes == null || ocrRes.Lines == null) return rowTexts;

            foreach (OcrLine line in ocrRes.Lines)
            {
                if (line.Words == null || line.Words.Count == 0) continue;
                double cy = line.Words[0].BoundingRect.Y + line.Words[0].BoundingRect.Height / 2.0;
                int row = (int)Math.Floor(cy / cellH);
                if (row >= 0 && row < 10)
                {
                    rowTexts[row] += " " + line.Text;
                }
            }
            return rowTexts;
        }

        public static int[] ReadRolesFromStrips(Bitmap[] roleStrips)
        {
            int[] roles = new int[10];
            lock (ocrLock)
            {
                EnsureInit();
                if (ruEngine == null && enEngine == null) return roles;

                int cellH;
                string tmpFile = Path.Combine(Path.GetTempPath(), "draftdesk_roles_" + Guid.NewGuid().ToString("N") + ".png");
                try
                {
                    using (Bitmap comp = BuildCompositeRoleImage(roleStrips, out cellH))
                    {
                        comp.Save(tmpFile, ImageFormat.Png);
                    }

                    StorageFile file = AwaitOp(StorageFile.GetFileFromPathAsync(tmpFile));
                    if (file == null) return roles;
                    using (IRandomAccessStream stream = AwaitOp(file.OpenAsync(FileAccessMode.Read)))
                    {
                        if (stream == null) return roles;
                        BitmapDecoder decoder = AwaitOp(BitmapDecoder.CreateAsync(stream));
                        if (decoder == null) return roles;
                        using (SoftwareBitmap sb = AwaitOp(decoder.GetSoftwareBitmapAsync()))
                        {
                            if (sb == null) return roles;
                            string[] ruRows = RunEnginePerRow(ruEngine, sb, cellH);
                            for (int i = 0; i < 10; i++)
                            {
                                roles[i] = ParseRoleText(ruRows[i]);
                            }

                            // Run EN engine only if any slot was unresolved
                            bool anyMissing = false;
                            for (int i = 0; i < 10; i++) if (roles[i] == 0) { anyMissing = true; break; }
                            if (anyMissing && enEngine != null)
                            {
                                string[] enRows = RunEnginePerRow(enEngine, sb, cellH);
                                for (int i = 0; i < 10; i++)
                                {
                                    if (roles[i] == 0) roles[i] = ParseRoleText(enRows[i]);
                                }
                            }
                        }
                    }
                }
                catch { }
                finally
                {
                    try { if (File.Exists(tmpFile)) File.Delete(tmpFile); } catch { }
                }
            }
            return roles;
        }
    }

    public class ScreenScanner
    {
        public static Bitmap CaptureFullScreen(CalibrationConfig cfg)
        {
            Screen[] screens = Screen.AllScreens;
            int idx = Math.Max(0, Math.Min(screens.Length - 1, cfg.ScreenIndex));
            Rectangle bounds = screens[idx].Bounds;
            Bitmap bmp = new Bitmap(bounds.Width, bounds.Height, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(bounds.X, bounds.Y, 0, 0, bounds.Size, CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }

        public static Bitmap CaptureTeamRegion(CalibrationConfig cfg, bool isRadiant)
        {
            return CaptureTeamRegionEx(cfg, isRadiant, 0.0, 1.0);
        }

        public static Bitmap CaptureTeamRegionEx(CalibrationConfig cfg, bool isRadiant, double yOffsetFrac, double hScale)
        {
            Screen[] screens = Screen.AllScreens;
            int idx = Math.Max(0, Math.Min(screens.Length - 1, cfg.ScreenIndex));
            Rectangle bounds = screens[idx].Bounds;

            double nx = isRadiant ? cfg.RadX : cfg.DireX;
            double ny = (isRadiant ? cfg.RadY : cfg.DireY) + (isRadiant ? cfg.RadH : cfg.DireH) * yOffsetFrac;
            double nw = isRadiant ? cfg.RadW : cfg.DireW;
            double nh = (isRadiant ? cfg.RadH : cfg.DireH) * hScale;

            int x = bounds.X + (int)Math.Round(nx * bounds.Width);
            int y = bounds.Y + (int)Math.Round(ny * bounds.Height);
            int w = Math.Max(50, (int)Math.Round(nw * bounds.Width));
            int h = Math.Max(14, (int)Math.Round(nh * bounds.Height));

            Bitmap bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(w, h), CopyPixelOperation.SourceCopy);
            }
            return bmp;
        }

        public static Bitmap[] SplitFiveSlots(Bitmap teamStrip, double gapFraction)
        {
            Bitmap[] slots = new Bitmap[5];
            double totalW = teamStrip.Width;
            double slotW = totalW / (5.0 + 4.0 * gapFraction);
            double gapW = slotW * gapFraction;

            for (int i = 0; i < 5; i++)
            {
                int sx = (int)Math.Round(i * (slotW + gapW));
                int sw = Math.Max(8, (int)Math.Round(slotW));
                if (sx + sw > teamStrip.Width) sw = teamStrip.Width - sx;
                Rectangle src = new Rectangle(sx, 0, sw, teamStrip.Height);
                Bitmap slot = new Bitmap(sw, teamStrip.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(slot))
                {
                    g.DrawImage(teamStrip, new Rectangle(0, 0, sw, teamStrip.Height), src, GraphicsUnit.Pixel);
                }
                slots[i] = slot;
            }
            return slots;
        }
    }

    // ===== Global Key-State Listener (GetAsyncKeyState — works inside Dota 2 Vulkan/DX11!) =====
    public class GlobalHotkeyPoller : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;    // Alt
        private const int VK_SHIFT = 0x10;
        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;

        private readonly object lk = new object();
        private int targetMods = MOD_CONTROL | MOD_SHIFT;
        private int targetVk = 0x44;
        private bool paused = false;
        private bool wasDown = false;
        private volatile bool disposed = false;
        private Thread pollThread;

        public event Action HotkeyPressed;

        public GlobalHotkeyPoller()
        {
            pollThread = new Thread(Loop);
            pollThread.IsBackground = true;
            pollThread.Start();
        }

        public bool SetHotkey(int mods, int vk)
        {
            if (vk <= 0) return false;
            lock (lk)
            {
                targetMods = mods;
                targetVk = vk;
                wasDown = IsComboDownNoLock();
            }
            return true;
        }

        public void SetPaused(bool p)
        {
            lock (lk)
            {
                paused = p;
                wasDown = IsComboDownNoLock();
            }
        }

        private bool IsKeyDown(int vk)
        {
            return (GetAsyncKeyState(vk) & 0x8000) != 0;
        }

        private bool IsComboDownNoLock()
        {
            if (targetVk <= 0) return false;
            if (!IsKeyDown(targetVk)) return false;

            bool needCtrl = (targetMods & MOD_CONTROL) != 0;
            bool needAlt = (targetMods & MOD_ALT) != 0;
            bool needShift = (targetMods & MOD_SHIFT) != 0;

            bool hasCtrl = IsKeyDown(VK_CONTROL) || IsKeyDown(0xA2) || IsKeyDown(0xA3);
            bool hasAlt = IsKeyDown(VK_MENU) || IsKeyDown(0xA4) || IsKeyDown(0xA5);
            bool hasShift = IsKeyDown(VK_SHIFT) || IsKeyDown(0xA0) || IsKeyDown(0xA1);

            return (needCtrl == hasCtrl) && (needAlt == hasAlt) && (needShift == hasShift);
        }

        private void Loop()
        {
            while (!disposed)
            {
                bool fire = false;
                lock (lk)
                {
                    if (!paused)
                    {
                        bool down = IsComboDownNoLock();
                        if (down && !wasDown)
                        {
                            fire = true;
                        }
                        wasDown = down;
                    }
                }
                if (fire)
                {
                    Action cb = HotkeyPressed;
                    if (cb != null) cb();
                }
                Thread.Sleep(20);
            }
        }

        public void Dispose()
        {
            disposed = true;
        }
    }

    // ===== Single-Window Host: 1 hotkey press scans every 2s for 3 minutes (fixed 16:9 coords) =====
    public class SingleWindowHost : ApplicationContext
    {
        private const int ScanDurationSeconds = 180; // 3 minutes

        private string baseDir;
        private string calPath;
        private CalibrationConfig cal;
        private HeroCatalog catalog;
        private HttpListener listener;
        private Thread serverThread;
        private int port = 18423;
        private volatile bool shuttingDown = false;
        private Control marshaller;
        private GlobalHotkeyPoller hotkeyPoller;
        private System.Windows.Forms.Timer scanTimer;
        private DateTime scanUntilUtc = DateTime.MinValue;

        private readonly object stateLock = new object();
        private List<int> detectedRad = new List<int>();
        private List<int> detectedDire = new List<int>();
        private List<int> detectedRadRoles = new List<int>();
        private List<int> detectedDireRoles = new List<int>();
        private long revision = 0;
        private string lastStatusMsg = "Нажмите горячую клавишу для сканирования на 3 минуты";
        private string lastSignature = "";
        private int scanBusy = 0;
        private NotifyIcon tray;
        private MenuItem trayScanItem;

        public SingleWindowHost(string dir)
        {
            baseDir = dir;
            string appDataDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "kiruyhadraft");
            try { if (!Directory.Exists(appDataDir)) Directory.CreateDirectory(appDataDir); } catch { }
            string legacyCal = Path.Combine(baseDir, "calibration.json");
            string localCal = Path.Combine(appDataDir, "calibration.json");
            calPath = localCal;
            cal = CalibrationConfig.Load(File.Exists(localCal) ? localCal : legacyCal);
            catalog = new HeroCatalog(baseDir);

            marshaller = new Control();
            IntPtr h = marshaller.Handle;

            // 2-second scan timer — runs automatically for 3 minutes after pressing hotkey
            scanTimer = new System.Windows.Forms.Timer();
            scanTimer.Interval = 2000;
            scanTimer.Tick += delegate
            {
                if (GetRemainingSeconds() <= 0)
                {
                    scanTimer.Stop();
                    lock (stateLock) { lastStatusMsg = "Сканирование завершено (3 мин)"; }
                    if (tray != null) tray.Text = "kiruyhadraft";
                    return;
                }
                if (Interlocked.CompareExchange(ref scanBusy, 1, 0) == 0)
                {
                    ThreadPool.QueueUserWorkItem(delegate
                    {
                        try { RunScan(); }
                        finally { Interlocked.Exchange(ref scanBusy, 0); }
                    });
                }
            };

            hotkeyPoller = new GlobalHotkeyPoller();
            hotkeyPoller.SetHotkey(cal.HotkeyMods, cal.HotkeyVk);
            hotkeyPoller.HotkeyPressed += delegate
            {
                if (!shuttingDown && marshaller != null && marshaller.IsHandleCreated)
                {
                    try { marshaller.BeginInvoke((Action)(delegate { StartTimedScan(); })); } catch { }
                }
            };
            lastStatusMsg = "Ожидание (" + cal.HotkeyLabel + ")";

            catalog.LoadCachedTemplates();
            StartHttpServer();

            Thread dl = new Thread(delegate() { catalog.EnsureTemplatesDownloaded(); });
            dl.IsBackground = true;
            dl.Start();

            tray = new NotifyIcon();
            string icoFile = Path.Combine(baseDir, "assets", "dota.ico");
            if (File.Exists(icoFile))
            {
                try { tray.Icon = new Icon(icoFile); } catch { tray.Icon = SystemIcons.Application; }
            }
            else
            {
                try
                {
                    using (Stream icoStream = EmbeddedAssets.OpenStream("assets/dota.ico"))
                    {
                        if (icoStream != null) tray.Icon = new Icon(icoStream);
                        else tray.Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
                    }
                }
                catch
                {
                    tray.Icon = SystemIcons.Application;
                }
            }
            tray.Text = "kiruyhadraft";
            tray.Visible = true;
            ContextMenu menu = new ContextMenu();
            menu.MenuItems.Add("Открыть kiruyhadraft", delegate { OpenSingleWindow(); });
            trayScanItem = new MenuItem("Запустить скан на 3 мин (" + cal.HotkeyLabel + ")", delegate { StartTimedScan(); });
            menu.MenuItems.Add(trayScanItem);
            menu.MenuItems.Add("Выход", delegate { Shutdown(); });
            tray.ContextMenu = menu;
            tray.DoubleClick += delegate { OpenSingleWindow(); };

            OpenSingleWindow();
        }

        private int GetRemainingSeconds()
        {
            double left = (scanUntilUtc - DateTime.UtcNow).TotalSeconds;
            return left > 0 ? (int)Math.Ceiling(left) : 0;
        }

        private void StartTimedScan()
        {
            scanUntilUtc = DateTime.UtcNow.AddSeconds(ScanDurationSeconds);
            scanTimer.Stop();
            scanTimer.Start();
            lock (stateLock) { lastStatusMsg = "Сканирование запущено на 3 минуты (раз в 2 сек)"; }
            if (tray != null) tray.Text = "kiruyhadraft — сканирование (3 мин)";

            // Immediately run the first scan without waiting 2 seconds
            if (Interlocked.CompareExchange(ref scanBusy, 1, 0) == 0)
            {
                ThreadPool.QueueUserWorkItem(delegate
                {
                    try { RunScan(); }
                    finally { Interlocked.Exchange(ref scanBusy, 0); }
                });
            }
        }

        private DateTime lastClientUtc = DateTime.MinValue;
        private int clientConnected = 0;

        private bool IsAppBrowserAlive(string browserExeName, string profileDir, Process launched)
        {
            try
            {
                if (launched != null && !launched.HasExited) return true;
            }
            catch { }

            // Handle Edge/Chrome launcher handoff (when Startup Boost or helper PID exits immediately!)
            try
            {
                string query = string.Format("SELECT ProcessId, CommandLine FROM Win32_Process WHERE Name = '{0}.exe'", browserExeName);
                using (System.Management.ManagementObjectSearcher searcher = new System.Management.ManagementObjectSearcher(query))
                {
                    foreach (System.Management.ManagementObject obj in searcher.Get())
                    {
                        string cmd = obj["CommandLine"] as string;
                        if (!string.IsNullOrEmpty(cmd) &&
                            (cmd.IndexOf(profileDir, StringComparison.OrdinalIgnoreCase) >= 0 ||
                             cmd.IndexOf(string.Format("127.0.0.1:{0}", port), StringComparison.OrdinalIgnoreCase) >= 0))
                        {
                            return true;
                        }
                    }
                }
            }
            catch { }
            return false;
        }

        private void OpenSingleWindow()
        {
            string url = string.Format("http://127.0.0.1:{0}/", port);
            string[] candidates = new string[] {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe"
            };
            string browserPath = null;
            foreach (string c in candidates)
            {
                if (File.Exists(c)) { browserPath = c; break; }
            }

            try
            {
                if (browserPath != null)
                {
                    string browserName = Path.GetFileNameWithoutExtension(browserPath);
                    string profileDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "kiruyhadraft", "app-profile");
                    if (!Directory.Exists(profileDir)) Directory.CreateDirectory(profileDir);
                    ProcessStartInfo psi = new ProcessStartInfo();
                    psi.FileName = browserPath;
                    psi.Arguments = string.Format("--app={0} --window-size=1440,920 --user-data-dir=\"{1}\" --no-first-run --no-default-browser-check", url, profileDir);
                    Process p = Process.Start(psi);
                    DateTime launchUtc = DateTime.UtcNow;

                    Thread watcher = new Thread(delegate()
                    {
                        // Give Edge/Chrome time to finish spawning the real app window
                        Thread.Sleep(4000);
                        int missStreak = 0;
                        while (!shuttingDown)
                        {
                            bool alive = IsAppBrowserAlive(browserName, profileDir, p);
                            double secSinceLaunch = (DateTime.UtcNow - launchUtc).TotalSeconds;
                            double secSinceHttp = lastClientUtc == DateTime.MinValue ? 9999 : (DateTime.UtcNow - lastClientUtc).TotalSeconds;

                            if (alive)
                            {
                                missStreak = 0;
                            }
                            else if (secSinceLaunch < 12.0 || secSinceHttp < 3.0)
                            {
                                // Still starting up or receiving active requests
                                missStreak = 0;
                            }
                            else
                            {
                                missStreak++;
                                // Only exit after 2 consecutive checks (~4s) confirm the window is really closed
                                if (missStreak >= 2)
                                {
                                    if (!shuttingDown && marshaller != null && marshaller.IsHandleCreated)
                                    {
                                        try { marshaller.BeginInvoke((Action)(delegate { Shutdown(); })); } catch { }
                                    }
                                    break;
                                }
                            }
                            Thread.Sleep(2000);
                        }
                    });
                    watcher.IsBackground = true;
                    watcher.Start();
                    return;
                }
            }
            catch { }

            // Fallback: default browser (keep tray running until user clicks Выход)
            try { Process.Start(url); } catch { }
        }

        private void Shutdown()
        {
            if (shuttingDown) return;
            shuttingDown = true;
            try { if (scanTimer != null) { scanTimer.Stop(); scanTimer.Dispose(); } } catch { }
            try { if (hotkeyPoller != null) hotkeyPoller.Dispose(); } catch { }
            try { if (listener != null) listener.Stop(); } catch { }
            try { if (tray != null) { tray.Visible = false; tray.Dispose(); } } catch { }
            try { if (marshaller != null) marshaller.Dispose(); } catch { }
            ExitThread();
        }

        private void RunScan()
        {
            if (catalog.Templates.Count == 0) return;

            // Always use exact verified 16:9 Dota 2 coordinates (never overwritten by auto-calibration)
            CalibrationConfig cSnap;
            double minConf, gap;
            lock (stateLock)
            {
                cSnap = cal;
                minConf = cal.MinConf;
                gap = cal.SlotGap;
            }

            HashSet<int> used = new HashSet<int>();
            List<int> radIds = new List<int>();
            List<int> direIds = new List<int>();
            List<int> radRoles = new List<int>();
            List<int> direRoles = new List<int>();
            bool[] radFoundMask = new bool[5];
            bool[] direFoundMask = new bool[5];

            try
            {
                using (Bitmap rStrip = ScreenScanner.CaptureTeamRegion(cSnap, true))
                using (Bitmap dStrip = ScreenScanner.CaptureTeamRegion(cSnap, false))
                {
                    Bitmap[] rSlots = ScreenScanner.SplitFiveSlots(rStrip, gap);
                    Bitmap[] dSlots = ScreenScanner.SplitFiveSlots(dStrip, gap);

                    for (int i = 0; i < 5; i++)
                    {
                        SlotMatch m = catalog.MatchSlot(rSlots[i], used, minConf);
                        if (m.HeroId > 0) { used.Add(m.HeroId); radIds.Add(m.HeroId); radFoundMask[i] = true; }
                        rSlots[i].Dispose();
                    }
                    for (int i = 0; i < 5; i++)
                    {
                        SlotMatch m = catalog.MatchSlot(dSlots[i], used, minConf);
                        if (m.HeroId > 0) { used.Add(m.HeroId); direIds.Add(m.HeroId); direFoundMask[i] = true; }
                        dSlots[i].Dispose();
                    }
                }
            }
            catch (Exception ex)
            {
                lock (stateLock) { lastStatusMsg = "Ошибка захвата: " + ex.Message; }
                return;
            }

            // Read ranked roles separately so OCR errors can never block hero updates
            if (radIds.Count + direIds.Count > 0)
            {
                Bitmap[] roleStrips = new Bitmap[10];
                try
                {
                    using (Bitmap rrStrip = ScreenScanner.CaptureTeamRegionEx(cSnap, true, 1.0, 0.78))
                    using (Bitmap drStrip = ScreenScanner.CaptureTeamRegionEx(cSnap, false, 1.0, 0.78))
                    {
                        Bitmap[] rRS = ScreenScanner.SplitFiveSlots(rrStrip, gap);
                        Bitmap[] dRS = ScreenScanner.SplitFiveSlots(drStrip, gap);
                        for (int i = 0; i < 5; i++)
                        {
                            if (radFoundMask[i]) roleStrips[i] = rRS[i];
                            else rRS[i].Dispose();
                        }
                        for (int i = 0; i < 5; i++)
                        {
                            if (direFoundMask[i]) roleStrips[5 + i] = dRS[i];
                            else dRS[i].Dispose();
                        }
                    }

                    int[] ocrRoles = RoleOcrReader.ReadRolesFromStrips(roleStrips);
                    for (int i = 0; i < 5; i++) if (radFoundMask[i]) radRoles.Add(ocrRoles[i]);
                    for (int i = 0; i < 5; i++) if (direFoundMask[i]) direRoles.Add(ocrRoles[5 + i]);
                }
                catch { }
                finally
                {
                    for (int i = 0; i < 10; i++) if (roleStrips[i] != null) roleStrips[i].Dispose();
                }
            }

            if (radIds.Count + direIds.Count == 0) return;

            string sig = string.Join(",", radIds.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                         string.Join(",", direIds.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                         string.Join(",", radRoles.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                         string.Join(",", direRoles.ConvertAll(x => x.ToString()).ToArray());

            lock (stateLock)
            {
                if (sig != lastSignature)
                {
                    lastSignature = sig;
                    detectedRad = radIds;
                    detectedDire = direIds;
                    detectedRadRoles = radRoles;
                    detectedDireRoles = direRoles;
                    revision++;
                    lastStatusMsg = string.Format("С экрана: Свет {0}/5 • Тьма {1}/5", radIds.Count, direIds.Count);
                }
            }
        }

        private bool UpdateHotkey(int mods, int vk, string label, out string msg)
        {
            bool ok = hotkeyPoller.SetHotkey(mods, vk);
            if (ok)
            {
                lock (stateLock)
                {
                    cal.HotkeyMods = mods;
                    cal.HotkeyVk = vk;
                    cal.HotkeyLabel = label;
                    cal.Save(calPath);
                    lastStatusMsg = "Горячая клавиша обновлена: " + label;
                }
                if (trayScanItem != null) trayScanItem.Text = "Запустить скан на 3 мин (" + label + ")";
                msg = "Горячая клавиша сохранена: " + label;
            }
            else
            {
                msg = "Недопустимая клавиша";
            }
            return ok;
        }

        private string BuildStatusJson(string overrideMsg = null)
        {
            int rem = GetRemainingSeconds();
            lock (stateLock)
            {
                string msg = (overrideMsg ?? lastStatusMsg ?? "").Replace("\\", "\\\\").Replace("\"", "\\\"");
                string hk = (cal.HotkeyLabel ?? "Ctrl+Shift+D").Replace("\\", "\\\\").Replace("\"", "\\\"");
                return string.Format(
                    "{{\"desktop\":true,\"scanning\":{0},\"remainingSec\":{1},\"hotkey\":\"{2}\",\"templates\":{3},\"total\":{4},\"revision\":{5},\"radiant\":[{6}],\"dire\":[{7}],\"radRoles\":[{8}],\"direRoles\":[{9}],\"message\":\"{10}\"}}",
                    rem > 0 ? "true" : "false",
                    rem,
                    hk,
                    catalog.Templates.Count,
                    catalog.Heroes.Count,
                    revision,
                    string.Join(",", detectedRad.ConvertAll(x => x.ToString()).ToArray()),
                    string.Join(",", detectedDire.ConvertAll(x => x.ToString()).ToArray()),
                    string.Join(",", detectedRadRoles.ConvertAll(x => x.ToString()).ToArray()),
                    string.Join(",", detectedDireRoles.ConvertAll(x => x.ToString()).ToArray()),
                    msg
                );
            }
        }

        private void StartHttpServer()
        {
            for (int p = 18423; p <= 18440; p++)
            {
                try
                {
                    HttpListener l = new HttpListener();
                    l.Prefixes.Add(string.Format("http://127.0.0.1:{0}/", p));
                    l.Start();
                    listener = l;
                    port = p;
                    break;
                }
                catch { }
            }
            if (listener == null) return;

            serverThread = new Thread(delegate()
            {
                while (!shuttingDown && listener != null && listener.IsListening)
                {
                    try
                    {
                        HttpListenerContext ctx = listener.GetContext();
                        ThreadPool.QueueUserWorkItem(delegate { HandleRequest(ctx); });
                    }
                    catch { break; }
                }
            });
            serverThread.IsBackground = true;
            serverThread.Start();
        }

        private void HandleRequest(HttpListenerContext ctx)
        {
            try
            {
                lastClientUtc = DateTime.UtcNow;
                Interlocked.Exchange(ref clientConnected, 1);
                string path = ctx.Request.Url.AbsolutePath;
                if (path == "/api/status" || path == "/api/detected")
                {
                    WriteJson(ctx, BuildStatusJson());
                    return;
                }
                if (path == "/api/scan" || path == "/api/start")
                {
                    marshaller.Invoke((Action)(delegate { StartTimedScan(); }));
                    WriteJson(ctx, BuildStatusJson());
                    return;
                }
                if (path == "/api/hotkey-pause")
                {
                    bool p = ctx.Request.Url.Query.Contains("1");
                    hotkeyPoller.SetPaused(p);
                    WriteJson(ctx, "{\"ok\":true}");
                    return;
                }
                if (path == "/api/hotkey" && ctx.Request.HttpMethod == "POST")
                {
                    using (StreamReader sr = new StreamReader(ctx.Request.InputStream, Encoding.UTF8))
                    {
                        string body = sr.ReadToEnd();
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        Dictionary<string, object> obj = js.Deserialize<Dictionary<string, object>>(body);
                        int mods = obj.ContainsKey("mods") ? Convert.ToInt32(obj["mods"]) : 0;
                        int vk = obj.ContainsKey("vk") ? Convert.ToInt32(obj["vk"]) : 0;
                        string label = obj.ContainsKey("label") ? Convert.ToString(obj["label"]) : "";
                        string msg;
                        UpdateHotkey(mods, vk, label, out msg);
                        WriteJson(ctx, BuildStatusJson(msg));
                    }
                    return;
                }

                // Static files (disk override for dev, embedded resources for standalone single-file exe!)
                if (path == "/") path = "/index.html";
                if (path.Contains(".."))
                {
                    ctx.Response.StatusCode = 403;
                    ctx.Response.Close();
                    return;
                }
                string relSlash = path.TrimStart('/');
                string rel = relSlash.Replace('/', Path.DirectorySeparatorChar);
                byte[] fileBytes = null;
                string ext = Path.GetExtension(relSlash);

                try
                {
                    string fullPath = Path.GetFullPath(Path.Combine(baseDir, rel));
                    if (fullPath.StartsWith(baseDir, StringComparison.OrdinalIgnoreCase) && File.Exists(fullPath))
                    {
                        fileBytes = File.ReadAllBytes(fullPath);
                    }
                }
                catch { }

                if (fileBytes == null)
                {
                    fileBytes = EmbeddedAssets.GetBytes(relSlash);
                }

                if (fileBytes == null)
                {
                    ctx.Response.StatusCode = 404;
                    ctx.Response.Close();
                    return;
                }

                ctx.Response.ContentType = GetMime(ext);
                ctx.Response.Headers["Cache-Control"] = "no-cache";
                ctx.Response.ContentLength64 = fileBytes.Length;
                ctx.Response.OutputStream.Write(fileBytes, 0, fileBytes.Length);
                ctx.Response.Close();
            }
            catch
            {
                try { ctx.Response.Close(); } catch { }
            }
        }

        private void WriteJson(HttpListenerContext ctx, string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            ctx.Response.ContentType = "application/json; charset=utf-8";
            ctx.Response.ContentLength64 = bytes.Length;
            ctx.Response.OutputStream.Write(bytes, 0, bytes.Length);
            ctx.Response.Close();
        }

        private string GetMime(string ext)
        {
            switch ((ext ?? "").ToLowerInvariant())
            {
                case ".html": return "text/html; charset=utf-8";
                case ".css": return "text/css; charset=utf-8";
                case ".js": return "application/javascript; charset=utf-8";
                case ".json": return "application/json; charset=utf-8";
                case ".svg": return "image/svg+xml";
                case ".png": return "image/png";
                case ".ico": return "image/x-icon";
                default: return "application/octet-stream";
            }
        }
    }

    static class SelfTest
    {
        public static int Run(string baseDir)
        {
            HeroCatalog cat = new HeroCatalog(baseDir);
            cat.LoadCachedTemplates();
            cat.EnsureTemplatesDownloaded();
            Console.WriteLine("Loaded templates: " + cat.Templates.Count);
            return cat.Templates.Count >= 120 ? 0 : 1;
        }
    }
}
