using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Net;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Windows.Foundation;
using Windows.Graphics.Imaging;
using Windows.Media.Ocr;
using Windows.Storage;
using Windows.Storage.Streams;

namespace KiruyhaDraft
{
    public static class EmbeddedAssets
    {
        public static Stream OpenStream(string relSlashPath)
        {
            if (string.IsNullOrEmpty(relSlashPath)) return null;
            string name = "app/" + relSlashPath.TrimStart('/').Replace('\\', '/');
            try
            {
                return Assembly.GetExecutingAssembly().GetManifestResourceStream(name);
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
        public int HotkeyMods = 0x0002; // Ctrl
        public int HotkeyVk = 0x4C;     // L
        public string HotkeyLabel = "Ctrl+L";

        public static string GetConfigPath(string baseDir)
        {
            string appDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaDrafter");
            try { if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir); } catch { }
            return Path.Combine(appDir, "calibration.json");
        }

        private static double ClampFinite(double val, double min, double max, double fallback)
        {
            if (double.IsNaN(val) || double.IsInfinity(val)) return fallback;
            if (val < min) return min;
            if (val > max) return max;
            return val;
        }

        public void Sanitize()
        {
            if (ScreenIndex < 0) ScreenIndex = 0;
            else if (ScreenIndex > 8) ScreenIndex = 8;

            RadX = ClampFinite(RadX, 0.0, 0.9, 0.1104);
            RadY = ClampFinite(RadY, 0.0, 0.5, 0.0056);
            RadW = ClampFinite(RadW, 0.05, 0.6, 0.3146);
            RadH = ClampFinite(RadH, 0.01, 0.3, 0.0593);
            if (RadX + RadW > 1.0) RadW = Math.Max(0.05, 1.0 - RadX);
            if (RadY + RadH > 1.0) RadH = Math.Max(0.01, 1.0 - RadY);

            DireX = ClampFinite(DireX, 0.1, 0.95, 0.5740);
            DireY = ClampFinite(DireY, 0.0, 0.5, 0.0056);
            DireW = ClampFinite(DireW, 0.05, 0.6, 0.3146);
            DireH = ClampFinite(DireH, 0.01, 0.3, 0.0593);
            if (DireX + DireW > 1.0) DireW = Math.Max(0.05, 1.0 - DireX);
            if (DireY + DireH > 1.0) DireH = Math.Max(0.01, 1.0 - DireY);

            SlotGap = ClampFinite(SlotGap, 0.0, 0.5, 0.148);
            MinConf = ClampFinite(MinConf, 0.30, 0.95, 0.58);

            if (HotkeyMods < 0) HotkeyMods = 0;
            else if (HotkeyMods > 15) HotkeyMods = 15;

            if (HotkeyVk < 0) HotkeyVk = 0;
            else if (HotkeyVk > 255) HotkeyVk = 255;

            string lbl = HotkeyLabel != null ? HotkeyLabel.Trim() : "";
            if (lbl.Length == 0) lbl = "Ctrl+L";
            else if (lbl.Length > 32) lbl = lbl.Substring(0, 32);
            HotkeyLabel = lbl;
        }

        public static CalibrationConfig Load(string primaryPath, string legacyPath)
        {
            string[] paths = new string[] { primaryPath, legacyPath };
            foreach (string path in paths)
            {
                if (string.IsNullOrEmpty(path) || !File.Exists(path)) continue;
                try
                {
                    string json = File.ReadAllText(path, Encoding.UTF8);
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    CalibrationConfig cfg = js.Deserialize<CalibrationConfig>(json);
                    if (cfg != null && cfg.Version >= 2)
                    {
                        if (cfg.HotkeyVk <= 0)
                        {
                            cfg.HotkeyMods = 0x0002;
                            cfg.HotkeyVk = 0x4C;
                            cfg.HotkeyLabel = "Ctrl+L";
                        }
                        cfg.Sanitize();
                        return cfg;
                    }
                }
                catch { }
            }
            return new CalibrationConfig();
        }

        public void Save(string path)
        {
            try
            {
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
                JavaScriptSerializer js = new JavaScriptSerializer();
                File.WriteAllText(path, js.Serialize(this), Encoding.UTF8);
            }
            catch { }
        }
    }

    public class TemplateEntry
    {
        public HeroData Hero;
        public float[] FullVec;
        public float[] CropVec;
        public float[] TopVec;
        public float[] GrayFullVec;
        public float[] GrayCropVec;
        public bool IsAlt;
    }

    public class SlotMatch
    {
        public int HeroId;
        public string Name;
        public double Confidence;
    }

    public class HeroMatcher
    {
        public const int VecW = 24;
        public const int VecH = 14;
        public List<TemplateEntry> Templates = new List<TemplateEntry>();
        public int AltCount = 0;
        private readonly object lk = new object();

        public int Count { get { lock (lk) { return Templates.Count; } } }

        private static string StripAltSuffix(string baseName)
        {
            string s = baseName;
            int idx = s.LastIndexOf("_persona");
            if (idx > 0) return s.Substring(0, idx);
            idx = s.LastIndexOf("_alt");
            if (idx > 0) return s.Substring(0, idx);
            return s;
        }

        private static bool IsSafeSlug(string slug)
        {
            if (string.IsNullOrEmpty(slug)) return false;
            return slug.IndexOfAny(Path.GetInvalidFileNameChars()) < 0;
        }

        public void LoadTemplates(List<HeroData> heroes, string diskDir)
        {
            List<TemplateEntry> list = new List<TemplateEntry>();
            if (heroes == null)
            {
                lock (lk) { Templates = list; AltCount = 0; }
                return;
            }
            Dictionary<string, HeroData> bySlug = new Dictionary<string, HeroData>(StringComparer.OrdinalIgnoreCase);
            foreach (HeroData h in heroes)
            {
                if (h == null || !IsSafeSlug(h.slug)) continue;
                bySlug[h.slug] = h;
                bool loaded = false;
                if (!string.IsNullOrEmpty(diskDir))
                {
                    try
                    {
                        string file = Path.Combine(diskDir, h.slug + ".png");
                        if (File.Exists(file))
                        {
                            using (Bitmap bmp = new Bitmap(file))
                            {
                                list.Add(BuildTemplate(h, bmp, false));
                                loaded = true;
                            }
                        }
                    }
                    catch { }
                }
                if (!loaded)
                {
                    try
                    {
                        using (Stream s = EmbeddedAssets.OpenStream("templates/" + h.slug + ".png"))
                        {
                            if (s != null)
                            {
                                using (Bitmap bmp = new Bitmap(s))
                                {
                                    list.Add(BuildTemplate(h, bmp, false));
                                }
                            }
                        }
                    }
                    catch { }
                }
            }

            // Load Arcana & Persona alt templates (embedded + optional disk dir)
            int alts = 0;
            HashSet<string> loadedAlts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(diskDir))
            {
                try
                {
                    string trimmedDir = diskDir.TrimEnd('\\', '/');
                    string parentDir = string.IsNullOrEmpty(trimmedDir) ? null : Path.GetDirectoryName(trimmedDir);
                    if (!string.IsNullOrEmpty(parentDir))
                    {
                        string altDir = Path.Combine(parentDir, "templates_alt");
                        if (Directory.Exists(altDir))
                        {
                            string[] files = Directory.GetFiles(altDir, "*.png");
                            foreach (string file in files)
                            {
                                string bn = Path.GetFileNameWithoutExtension(file);
                                string baseSlug = StripAltSuffix(bn);
                                HeroData h;
                                if (bySlug.TryGetValue(baseSlug, out h) && loadedAlts.Add(bn))
                                {
                                    try
                                    {
                                        using (Bitmap bmp = new Bitmap(file))
                                        {
                                            list.Add(BuildTemplate(h, bmp, true));
                                            alts++;
                                        }
                                    }
                                    catch { }
                                }
                            }
                        }
                    }
                }
                catch { }
            }
            try
            {
                Assembly asm = Assembly.GetExecutingAssembly();
                string prefix = "app/templates_alt/";
                foreach (string resName in asm.GetManifestResourceNames())
                {
                    if (!resName.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) || !resName.EndsWith(".png", StringComparison.OrdinalIgnoreCase)) continue;
                    string fileName = resName.Substring(prefix.Length);
                    string bn = Path.GetFileNameWithoutExtension(fileName);
                    if (!loadedAlts.Add(bn)) continue;
                    string baseSlug = StripAltSuffix(bn);
                    HeroData h;
                    if (!bySlug.TryGetValue(baseSlug, out h)) continue;
                    try
                    {
                        using (Stream s = asm.GetManifestResourceStream(resName))
                        {
                            if (s != null)
                            {
                                using (Bitmap bmp = new Bitmap(s))
                                {
                                    list.Add(BuildTemplate(h, bmp, true));
                                    alts++;
                                }
                            }
                        }
                    }
                    catch { }
                }
            }
            catch { }

            lock (lk) { Templates = list; AltCount = alts; }
        }

        private static TemplateEntry BuildTemplate(HeroData h, Bitmap bmp, bool isAlt)
        {
            TemplateEntry entry = new TemplateEntry();
            entry.Hero = h;
            entry.FullVec = ExtractNormalizedVector(bmp, 0.0);
            entry.CropVec = ExtractNormalizedVector(bmp, 0.08);
            entry.TopVec = ExtractTopNormalizedVector(bmp, 0.56);
            entry.GrayFullVec = ExtractNormalizedGrayVector(bmp, 0.0, false);
            entry.GrayCropVec = ExtractNormalizedGrayVector(bmp, 0.08, false);
            entry.IsAlt = isAlt;
            return entry;
        }

        private static float[] ExtractTopNormalizedVector(Bitmap src, double heightFraction)
        {
            int len = VecW * VecH * 3;
            float[] vec = new float[len];
            if (src == null || src.Width <= 0 || src.Height <= 0) return vec;
            int sh = Math.Max(4, Math.Min(src.Height, (int)Math.Round(src.Height * heightFraction)));

            using (Bitmap scaled = new Bitmap(VecW, VecH, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(src, new Rectangle(0, 0, VecW, VecH), new Rectangle(0, 0, src.Width, sh), GraphicsUnit.Pixel);
                }

                BitmapData bd = scaled.LockBits(new Rectangle(0, 0, VecW, VecH), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                try
                {
                    byte[] buf = new byte[bd.Stride * VecH];
                    Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                    float[] weights = new float[len];
                    double sum = 0, wTotal = 0;
                    int idx = 0;
                    for (int y = 0; y < VecH; y++)
                    {
                        int row = y * bd.Stride;
                        for (int x = 0; x < VecW; x++)
                        {
                            float b = buf[row + x * 3 + 0];
                            float g = buf[row + x * 3 + 1];
                            float r = buf[row + x * 3 + 2];
                            float wt = 1f;
                            if (x < 5 && y >= VecH - 5) wt = 0f;          // (i) badge / rank edge
                            else if (x >= VecW - 5 && y < 5) wt = 0f;     // Dota+ level badge
                            else if (y == 0 || y == VecH - 1) wt = 0.4f;

                            vec[idx] = r; weights[idx] = wt; idx++;
                            vec[idx] = g; weights[idx] = wt; idx++;
                            vec[idx] = b; weights[idx] = wt; idx++;
                            sum += (r + g + b) * wt;
                            wTotal += 3.0 * wt;
                        }
                    }
                    float mean = wTotal > 1e-4 ? (float)(sum / wTotal) : 0f;
                    double sq = 0;
                    for (int i = 0; i < len; i++)
                    {
                        float d = (vec[i] - mean) * weights[i];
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
                }
                finally
                {
                    scaled.UnlockBits(bd);
                }
            }
            return vec;
        }

        private static double ComputeTopMetrics(Bitmap src, double heightFraction, out double avgSat)
        {
            avgSat = 0;
            if (src == null || src.Width <= 0 || src.Height <= 0) return 0;
            int sh = Math.Max(4, Math.Min(src.Height, (int)Math.Round(src.Height * heightFraction)));
            int w = 16, h = 10;
            using (Bitmap small = new Bitmap(w, h, PixelFormat.Format24bppRgb))
            using (Graphics g = Graphics.FromImage(small))
            {
                g.DrawImage(src, new Rectangle(0, 0, w, h), new Rectangle(0, 0, src.Width, sh), GraphicsUnit.Pixel);
                double sum = 0, sq = 0, satSum = 0;
                int n = w * h;
                for (int y = 0; y < h; y++)
                {
                    for (int x = 0; x < w; x++)
                    {
                        Color c = small.GetPixel(x, y);
                        double lum = 0.299 * c.R + 0.587 * c.G + 0.114 * c.B;
                        sum += lum;
                        sq += lum * lum;
                        satSum += c.GetSaturation();
                    }
                }
                double mean = sum / n;
                avgSat = satSum / n;
                return sq / n - mean * mean;
            }
        }

        private static float[] ExtractNormalizedGrayVector(Bitmap src, double cropFraction, bool maskRedX)
        {
            int len = VecW * VecH;
            float[] vec = new float[len];
            if (src == null || src.Width <= 0 || src.Height <= 0) return vec;

            int sx = (int)(src.Width * cropFraction);
            int sy = (int)(src.Height * cropFraction);
            int sw = Math.Max(1, Math.Min(src.Width - sx, Math.Max(4, src.Width - sx * 2)));
            int sh = Math.Max(1, Math.Min(src.Height - sy, Math.Max(4, src.Height - sy * 2)));

            float[] weights = new float[len];
            double wSum = 0;
            double wTotal = 0;

            using (Bitmap scaled = new Bitmap(VecW, VecH, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(src, new Rectangle(0, 0, VecW, VecH), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
                }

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

                            float wt = 1f;
                            if (y == 0 || y == VecH - 1 || x == 0 || x == VecW - 1) wt = 0.35f;
                            // Mask Valve's red BanX (#c00) overlay on locked CM ban icons
                            if (maskRedX && r > g + 26f && r > b + 26f && r > 60f) wt = 0f;

                            float lum = 0.299f * r + 0.587f * g + 0.114f * b;
                            vec[idx] = lum;
                            weights[idx] = wt;
                            wSum += lum * wt;
                            wTotal += wt;
                            idx++;
                        }
                    }
                }
                finally
                {
                    scaled.UnlockBits(bd);
                }
            }

            float mean = wTotal > 1e-4 ? (float)(wSum / wTotal) : 0f;
            double sq = 0;
            for (int i = 0; i < len; i++)
            {
                float d = (vec[i] - mean) * weights[i];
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

        private static float[] ExtractNormalizedVector(Bitmap src, double cropFraction)
        {
            int len = VecW * VecH * 3;
            float[] vec = new float[len];
            if (src == null || src.Width <= 0 || src.Height <= 0) return vec;

            int sx = (int)(src.Width * cropFraction);
            int sy = (int)(src.Height * cropFraction);
            int sw = Math.Max(1, Math.Min(src.Width - sx, Math.Max(4, src.Width - sx * 2)));
            int sh = Math.Max(1, Math.Min(src.Height - sy, Math.Max(4, src.Height - sy * 2)));

            float[] weights = new float[len];
            double wSum = 0;
            double wTotal = 0;

            using (Bitmap scaled = new Bitmap(VecW, VecH, PixelFormat.Format24bppRgb))
            {
                using (Graphics g = Graphics.FromImage(scaled))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(src, new Rectangle(0, 0, VecW, VecH), new Rectangle(sx, sy, sw, sh), GraphicsUnit.Pixel);
                }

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

                            float wt = 1f;
                            if (x < 5 && y >= VecH - 5) wt = 0f;          // (i) badge
                            else if (x >= VecW - 5 && y < 5) wt = 0f;     // Dota+ level badge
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
                }
            }

            float mean = wTotal > 1e-4 ? (float)(wSum / wTotal) : 0f;
            double sq = 0;
            for (int i = 0; i < len; i++)
            {
                float d = (vec[i] - mean) * weights[i];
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
            if (a == null || b == null) return 0;
            int len = Math.Min(a.Length, b.Length);
            double s = 0;
            for (int i = 0; i < len; i++) s += a[i] * b[i];
            return s;
        }

        private static double ComputeVariance(Bitmap src)
        {
            if (src == null || src.Width <= 0 || src.Height <= 0) return 0;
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
            if (slotBmp == null || slotBmp.Width < 1 || slotBmp.Height < 20) return null;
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

            if (top == 0 && bottom == slotBmp.Height)
            {
                try { return new Bitmap(slotBmp); } catch { return null; }
            }
            int newH = Math.Min(slotBmp.Height, Math.Max(20, bottom - top));
            if (top + newH > slotBmp.Height) top = Math.Max(0, slotBmp.Height - newH);
            Bitmap trimmed = null;
            try
            {
                trimmed = new Bitmap(slotBmp.Width, newH, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(trimmed))
                {
                    g.DrawImage(slotBmp, new Rectangle(0, 0, slotBmp.Width, newH), new Rectangle(0, top, slotBmp.Width, newH), GraphicsUnit.Pixel);
                }
                return trimmed;
            }
            catch
            {
                if (trimmed != null) { try { trimmed.Dispose(); } catch { } }
                return null;
            }
        }

        public SlotMatch MatchSlot(Bitmap rawSlotBmp, HashSet<int> alreadyUsed, double minScore)
        {
            if (rawSlotBmp == null) return new SlotMatch();
            try
            {
                SlotMatch res;
                using (Bitmap slotBmp = AutoTrimChrome(rawSlotBmp))
                {
                    if (slotBmp == null) return new SlotMatch();
                    res = MatchSlotCore(slotBmp, alreadyUsed, minScore, 160.0);
                }
                // Fallback for Strategy-screen rank bar / Dota+ badge covering bottom ~44% of portrait
                if (res.HeroId == 0)
                {
                    SlotMatch topRes = MatchSlotTopFallback(rawSlotBmp, alreadyUsed);
                    if (topRes.HeroId > 0) return topRes;
                }
                return res;
            }
            catch
            {
                return new SlotMatch();
            }
        }

        private SlotMatch MatchSlotTopFallback(Bitmap rawSlotBmp, HashSet<int> alreadyUsed)
        {
            SlotMatch result = new SlotMatch();
            if (rawSlotBmp == null) return result;
            double avgSat;
            double topVar = ComputeTopMetrics(rawSlotBmp, 0.56, out avgSat);
            // Reject blank, solid, or greyscale unrendered/hover portraits
            if (topVar < 180.0 || avgSat < 0.18) return result;

            float[] qTop = ExtractTopNormalizedVector(rawSlotBmp, 0.56);
            List<TemplateEntry> snap;
            lock (lk) { snap = Templates; }

            double best = -1, secondDistinct = -1;
            HeroData bestHero = null;
            Dictionary<int, double> bestPerHero = new Dictionary<int, double>();

            foreach (TemplateEntry te in snap)
            {
                if (te == null || te.Hero == null || te.TopVec == null) continue;
                if (alreadyUsed != null && alreadyUsed.Contains(te.Hero.id)) continue;
                double score = Dot(qTop, te.TopVec);
                double prev;
                if (!bestPerHero.TryGetValue(te.Hero.id, out prev) || score > prev)
                    bestPerHero[te.Hero.id] = score;
                if (score > best)
                {
                    best = score;
                    bestHero = te.Hero;
                }
            }

            if (bestHero != null)
            {
                foreach (KeyValuePair<int, double> kv in bestPerHero)
                {
                    if (kv.Key != bestHero.id && kv.Value > secondDistinct)
                        secondDistinct = kv.Value;
                }
            }

            double gap = best - Math.Max(0, secondDistinct);
            if (bestHero != null && best >= 0.75 && gap >= 0.10)
            {
                result.HeroId = bestHero.id;
                result.Name = bestHero.name;
                result.Confidence = Math.Round(best * 100.0, 1);
            }
            return result;
        }

        public SlotMatch MatchSlotExact(Bitmap slotBmp, HashSet<int> alreadyUsed, double minScore)
        {
            if (slotBmp == null) return new SlotMatch();
            try
            {
                return MatchSlotCore(slotBmp, alreadyUsed, minScore, 45.0);
            }
            catch
            {
                return new SlotMatch();
            }
        }

        private SlotMatch MatchSlotCore(Bitmap slotBmp, HashSet<int> alreadyUsed, double minScore, double minVar)
        {
            SlotMatch result = new SlotMatch();
            if (slotBmp == null || ComputeVariance(slotBmp) < minVar) return result;

            float[] qFull = ExtractNormalizedVector(slotBmp, 0.0);
            float[] qCrop = ExtractNormalizedVector(slotBmp, 0.06);

            List<TemplateEntry> snap;
            lock (lk) { snap = Templates; }

            double best = -1, secondDistinct = -1;
            HeroData bestHero = null;
            Dictionary<int, double> bestPerHero = new Dictionary<int, double>();

            foreach (TemplateEntry te in snap)
            {
                if (te == null || te.Hero == null || te.FullVec == null || te.CropVec == null) continue;
                if (alreadyUsed != null && alreadyUsed.Contains(te.Hero.id)) continue;
                double s1 = Dot(qFull, te.FullVec);
                double s2 = Dot(qCrop, te.CropVec);
                double s3 = Dot(qFull, te.CropVec);
                double s4 = Dot(qCrop, te.FullVec);
                double score = Math.Max(Math.Max(s1, s2), Math.Max(s3, s4));
                double prev;
                if (!bestPerHero.TryGetValue(te.Hero.id, out prev) || score > prev)
                    bestPerHero[te.Hero.id] = score;
                if (score > best)
                {
                    best = score;
                    bestHero = te.Hero;
                }
            }

            if (bestHero != null)
            {
                foreach (KeyValuePair<int, double> kv in bestPerHero)
                {
                    if (kv.Key != bestHero.id && kv.Value > secondDistinct)
                        secondDistinct = kv.Value;
                }
            }

            double gap = best - Math.Max(0, secondDistinct);
            bool accepted = bestHero != null && (best >= minScore && (gap >= 0.04 || best >= 0.72));
            if (accepted)
            {
                result.HeroId = bestHero.id;
                result.Name = bestHero.name;
                result.Confidence = Math.Round(best * 100.0, 1);
            }
            return result;
        }

        public SlotMatch MatchBanSlot(Bitmap slotBmp, HashSet<int> alreadyUsed, double minScore)
        {
            SlotMatch result = new SlotMatch();
            if (slotBmp == null) return result;
            try
            {
                // Do NOT call AutoTrimChrome on CM ban icons (Valve wash-color:#888 darkens bottom armor rows!)
                if (ComputeVariance(slotBmp) < 18.0) return result;

                float[] qFull = ExtractNormalizedGrayVector(slotBmp, 0.0, true);
                float[] qCrop = ExtractNormalizedGrayVector(slotBmp, 0.06, true);

                List<TemplateEntry> snap;
                lock (lk) { snap = Templates; }

                double best = -1, secondDistinct = -1;
                HeroData bestHero = null;
                Dictionary<int, double> bestPerHero = new Dictionary<int, double>();

                foreach (TemplateEntry te in snap)
                {
                    if (te == null || te.Hero == null) continue;
                    if (alreadyUsed != null && alreadyUsed.Contains(te.Hero.id)) continue;
                    if (te.GrayFullVec == null || te.GrayCropVec == null) continue;
                    double s1 = Dot(qFull, te.GrayFullVec);
                    double s2 = Dot(qCrop, te.GrayCropVec);
                    double s3 = Dot(qFull, te.GrayCropVec);
                    double s4 = Dot(qCrop, te.GrayFullVec);
                    double score = Math.Max(Math.Max(s1, s2), Math.Max(s3, s4));
                    double prev;
                    if (!bestPerHero.TryGetValue(te.Hero.id, out prev) || score > prev)
                        bestPerHero[te.Hero.id] = score;
                    if (score > best)
                    {
                        best = score;
                        bestHero = te.Hero;
                    }
                }

                if (bestHero != null)
                {
                    foreach (KeyValuePair<int, double> kv in bestPerHero)
                    {
                        if (kv.Key != bestHero.id && kv.Value > secondDistinct)
                            secondDistinct = kv.Value;
                    }
                }

                double gap = best - Math.Max(0, secondDistinct);
                bool accepted = bestHero != null && (best >= minScore && (gap >= 0.035 || best >= 0.72));
                if (accepted)
                {
                    result.HeroId = bestHero.id;
                    result.Name = bestHero.name;
                    result.Confidence = Math.Round(best * 100.0, 1);
                }
            }
            catch { }
            return result;
        }
    }

    public static class RoleOcrReader
    {
        private static OcrEngine ruEngine;
        private static OcrEngine enEngine;
        private static bool initialized = false;
        private static readonly object ocrLock = new object();

        private const int OcrTimeoutMs = 4000;

        private static void EnsureInit()
        {
            if (initialized) return;
            initialized = true;
            try { ruEngine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("ru")); } catch { ruEngine = null; }
            try { enEngine = OcrEngine.TryCreateFromLanguage(new Windows.Globalization.Language("en-US")); } catch { enEngine = null; }
            if (enEngine == null)
            {
                try
                {
                    OcrEngine fb = OcrEngine.TryCreateFromUserProfileLanguages();
                    if (fb != null)
                    {
                        bool sameAsRu = ruEngine != null && ruEngine.RecognizerLanguage != null && fb.RecognizerLanguage != null &&
                                        string.Equals(fb.RecognizerLanguage.LanguageTag, ruEngine.RecognizerLanguage.LanguageTag, StringComparison.OrdinalIgnoreCase);
                        if (!sameAsRu) enEngine = fb;
                    }
                }
                catch { }
            }
        }

        public static int ParseRoleText(string raw)
        {
            if (string.IsNullOrEmpty(raw)) return 0;
            string s = raw.ToLowerInvariant().Replace('ё', 'е').Replace("0", "o").Replace("[", "l").Replace("1", "l").Replace("|", "l");

            // Official Dota 2 top-bar strings (from dota_russian.txt & dota_english.txt):
            // 1: "Лёгкая" / "Safe Lane"
            // 2: "Центр" / "Mid Lane"
            // 3: "Сложная" / "Off Lane"
            // 4: "Поддержка" / "Support"
            // 5: "Полная поддержка" / "Hard Support"
            // Check 5 before 4 because "полная поддержка" / "hard support" contains "поддержка" / "support"!
            if (s.Contains("полн") || s.Contains("попн") || s.Contains("попна") || s.Contains("полна") ||
                s.Contains("пэл") || s.Contains("пол-") || s.Contains("поп-") || s.Contains("пола") ||
                s.Contains("nonh") || s.Contains("h0nh") || s.Contains("nолн") || s.Contains("попи") ||
                s.Contains("hard sup") || s.Contains("hard 5") || s.Contains("h.sup") || s.Contains("hsup") ||
                s.Contains("поз 5") || s.Contains("pos 5") || s.Contains("пятер") || s.Contains("хард сап") ||
                (s.Contains("hard") && (s.Contains("sup") || s.Contains("eup") || s.Contains("pp") || s.Contains("oc") || s.Contains("p"))))
                return 5;

            // Distinguish "Полная поддержка" (2 words, ~16 chars) from "Поддержка" (1 word, ~9 chars)
            // even when OCR drops letters from the first word "Полная"!
            string trimmed = s.Trim();
            if (!s.Contains("част") && !s.Contains("soft") &&
                (s.Contains("поддер") || s.Contains("подаер") || s.Contains("держ") || s.Contains("подд") || s.Contains("псдд") || s.Contains("support") || s.Contains("supp")) &&
                (trimmed.Length >= 13 && trimmed.Contains(" ")))
                return 5;

            if (s.Contains("частич") || s.Contains("поддер") || s.Contains("подаер") || s.Contains("держ") ||
                s.Contains("noggep") || s.Contains("nogaep") || s.Contains("noagep") || s.Contains("подд") ||
                s.Contains("псдд") || s.Contains("подер") || s.Contains("одерж") ||
                s.Contains("soft sup") || s.Contains("soft") || s.Contains("поз 4") || s.Contains("pos 4") ||
                s.Contains("четвер") || s.Contains("роум") || s.Contains("roam") ||
                s.Contains("suppo") || s.Contains("supp") || s.Contains("eupoc") || s.Contains("3-zpp"))
                return 4;

            if (s.Contains("легк") || s.Contains("лепк") || s.Contains("пегк") || s.Contains("nerx") ||
                s.Contains("лег") || s.Contains("лeг") || s.Contains("егкая") || s.Contains("основ") ||
                s.Contains("керри") || s.Contains("кэрри") || s.Contains("safe") || s.Contains("eafe") || s.Contains("eefe") ||
                s.Contains("carry") || s.Contains("easy") || s.Contains("поз 1") || s.Contains("pos 1"))
                return 1;

            if (s.Contains("центр") || s.Contains("иентр") || s.Contains("цснтр") || s.Contains("uентр") ||
                s.Contains("цeнт") || s.Contains("ентр") || s.Contains("мид") || s.Contains("средн") ||
                s.Contains("cpeg") || s.Contains("mid") || s.Contains("mld") || s.Contains("поз 2") || s.Contains("pos 2"))
                return 2;

            if (s.Contains("слож") || s.Contains("спож") || s.Contains("cnox") || s.Contains("cnoж") ||
                s.Contains("cnож") || s.Contains("ложн") || s.Contains("оффл") || s.Contains("офл") ||
                s.Contains("off lane") || s.Contains("offlane") || s.Contains("off") || s.Contains("cff") ||
                s.Contains("поз 3") || s.Contains("pos 3") || s.Contains("хард"))
                return 3;

            return 0;
        }

        private static Bitmap BuildCompositeRoleImage(Bitmap[] roleStrips, bool threshold, double hiFrac, out int cellH)
        {
            int maxW = 0, maxH = 0;
            for (int i = 0; i < 10; i++)
            {
                if (roleStrips[i] == null) continue;
                try
                {
                    if (roleStrips[i].Width > maxW) maxW = roleStrips[i].Width;
                    if (roleStrips[i].Height > maxH) maxH = roleStrips[i].Height;
                }
                catch { }
            }
            if (maxW == 0) maxW = 108;
            if (maxH == 0) maxH = 66;

            // Uniform upscale (ZERO vertical squish!) — keeps Cyrillic & Latin strokes crisp for Windows OCR
            double scale = Math.Min(4.0, 480.0 / maxW);
            int drawMaxW = (int)Math.Ceiling(maxW * scale);
            int drawMaxH = (int)Math.Ceiling(maxH * scale);
            int padX = 24, padY = 20;
            int targetW = drawMaxW + padX * 2;
            cellH = drawMaxH + padY * 2;

            Bitmap comp = null;
            try
            {
                comp = new Bitmap(targetW, cellH * 10, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(comp))
                {
                    g.Clear(Color.White);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;

                    for (int i = 0; i < 10; i++)
                    {
                        Bitmap src = roleStrips[i];
                        if (src == null) continue;
                        try
                        {
                            int sw = src.Width;
                            int sh = src.Height;
                            if (sw <= 0 || sh <= 0) continue;
                            using (Bitmap proc = new Bitmap(sw, sh, PixelFormat.Format24bppRgb))
                            {
                                BitmapData sbd = src.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                                BitmapData dbd = proc.LockBits(new Rectangle(0, 0, sw, sh), ImageLockMode.WriteOnly, PixelFormat.Format24bppRgb);
                                try
                                {
                                    byte[] sb = new byte[sbd.Stride * sh];
                                    byte[] db = new byte[dbd.Stride * sh];
                                    Marshal.Copy(sbd.Scan0, sb, 0, sb.Length);

                                    double minL = 255, maxL = 0;
                                    for (int y = 0; y < sh; y++)
                                    {
                                        int sr = y * sbd.Stride;
                                        for (int x = 0; x < sw; x++)
                                        {
                                            double lum = 0.299 * sb[sr + x * 3 + 2] + 0.587 * sb[sr + x * 3 + 1] + 0.114 * sb[sr + x * 3 + 0];
                                            if (lum < minL) minL = lum;
                                            if (lum > maxL) maxL = lum;
                                        }
                                    }
                                    double range = Math.Max(30.0, maxL - minL);
                                    double lo = minL + range * 0.14;
                                    double hi = minL + range * hiFrac;
                                    double invR = 255.0 / Math.Max(10.0, hi - lo);

                                    for (int y = 0; y < sh; y++)
                                    {
                                        int sr = y * sbd.Stride;
                                        int dr = y * dbd.Stride;
                                        for (int x = 0; x < sw; x++)
                                        {
                                            double lum = 0.299 * sb[sr + x * 3 + 2] + 0.587 * sb[sr + x * 3 + 1] + 0.114 * sb[sr + x * 3 + 0];
                                            double norm = (lum - lo) * invR;
                                            if (norm < 0) norm = 0;
                                            else if (norm > 255) norm = 255;
                                            byte v = threshold ? (byte)(norm > 95 ? 0 : 255) : (byte)(255.0 - norm);
                                            db[dr + x * 3 + 0] = v;
                                            db[dr + x * 3 + 1] = v;
                                            db[dr + x * 3 + 2] = v;
                                        }
                                    }
                                    Marshal.Copy(db, 0, dbd.Scan0, db.Length);
                                }
                                finally
                                {
                                    src.UnlockBits(sbd);
                                    proc.UnlockBits(dbd);
                                }

                                int dw = (int)Math.Round(sw * scale);
                                int dh = (int)Math.Round(sh * scale);
                                g.DrawImage(proc, new Rectangle(padX, i * cellH + padY, dw, dh), 0, 0, sw, sh, GraphicsUnit.Pixel);
                            }
                        }
                        catch { }
                    }
                }
                return comp;
            }
            catch
            {
                if (comp != null) { try { comp.Dispose(); } catch { } }
                return null;
            }
        }

        private static T AwaitOp<T>(IAsyncOperation<T> op)
        {
            if (op == null) return default(T);
            System.Diagnostics.Stopwatch sw = System.Diagnostics.Stopwatch.StartNew();
            while (op.Status == AsyncStatus.Started)
            {
                if (sw.ElapsedMilliseconds >= OcrTimeoutMs)
                {
                    try { op.Cancel(); } catch { }
                    return default(T);
                }
                Thread.Sleep(4);
            }
            if (op.Status != AsyncStatus.Completed) return default(T);
            try { return op.GetResults(); }
            catch { return default(T); }
        }

        private static int[] RunEnginePerRow(OcrEngine engine, SoftwareBitmap sb, int cellH)
        {
            int[] roles = new int[10];
            if (engine == null) return roles;

            OcrResult ocrRes = AwaitOp(engine.RecognizeAsync(sb));
            if (ocrRes == null || ocrRes.Lines == null) return roles;

            // Group lines by row and sort BOTTOM-to-TOP so the ranked role line is tested BEFORE the player nickname!
            List<KeyValuePair<double, string>>[] rowLines = new List<KeyValuePair<double, string>>[10];
            for (int i = 0; i < 10; i++) rowLines[i] = new List<KeyValuePair<double, string>>();

            foreach (OcrLine line in ocrRes.Lines)
            {
                if (line.Words == null || line.Words.Count == 0) continue;
                double cy = line.Words[0].BoundingRect.Y + line.Words[0].BoundingRect.Height / 2.0;
                int row = (int)Math.Floor(cy / cellH);
                if (row >= 0 && row < 10)
                    rowLines[row].Add(new KeyValuePair<double, string>(cy - row * cellH, line.Text));
            }

            for (int i = 0; i < 10; i++)
            {
                if (rowLines[i].Count == 0) continue;
                rowLines[i].Sort((a, b) => b.Key.CompareTo(a.Key));
                // First try lines in the lower portion of the cell (actual ranked role below the nickname!)
                foreach (KeyValuePair<double, string> ln in rowLines[i])
                {
                    if (rowLines[i].Count > 1 && ln.Key < cellH * 0.30) continue;
                    int r = ParseRoleText(ln.Value);
                    if (r >= 1 && r <= 5) { roles[i] = r; break; }
                }
                // Fallback: combined lower lines (handles 2-word role wrapping like "Полная / поддержка" or "Hard / Support")
                if (roles[i] == 0)
                {
                    StringBuilder sbTxt = new StringBuilder();
                    foreach (KeyValuePair<double, string> ln in rowLines[i])
                    {
                        if (rowLines[i].Count > 1 && ln.Key < cellH * 0.30) continue;
                        sbTxt.Append(' ').Append(ln.Value);
                    }
                    roles[i] = ParseRoleText(sbTxt.ToString());
                }
            }
            return roles;
        }

        private static void RunPass(Bitmap[] roleStrips, bool threshold, double hiFrac, int[] roles)
        {
            int cellH;
            string tmpFile = Path.Combine(Path.GetTempPath(), "dotadrafter_roles_" + Guid.NewGuid().ToString("N") + ".png");
            try
            {
                using (Bitmap comp = BuildCompositeRoleImage(roleStrips, threshold, hiFrac, out cellH))
                {
                    if (comp == null) return;
                    comp.Save(tmpFile, ImageFormat.Png);
                }

                StorageFile file = AwaitOp(StorageFile.GetFileFromPathAsync(tmpFile));
                if (file == null) return;
                using (IRandomAccessStream stream = AwaitOp(file.OpenAsync(FileAccessMode.Read)))
                {
                    if (stream == null) return;
                    BitmapDecoder decoder = AwaitOp(BitmapDecoder.CreateAsync(stream));
                    if (decoder == null) return;
                    using (SoftwareBitmap sb = AwaitOp(decoder.GetSoftwareBitmapAsync()))
                    {
                        if (sb == null) return;
                        if (ruEngine != null)
                        {
                            int[] ruRoles = RunEnginePerRow(ruEngine, sb, cellH);
                            for (int i = 0; i < 10; i++) if (roles[i] == 0) roles[i] = ruRoles[i];
                        }
                        bool anyMissing = false;
                        for (int i = 0; i < 10; i++) if (roles[i] == 0) { anyMissing = true; break; }
                        if (anyMissing && enEngine != null)
                        {
                            int[] enRoles = RunEnginePerRow(enEngine, sb, cellH);
                            for (int i = 0; i < 10; i++) if (roles[i] == 0) roles[i] = enRoles[i];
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

        public static int[] ReadRolesFromStrips(Bitmap[] roleStrips)
        {
            int[] roles = new int[10];
            if (roleStrips == null || roleStrips.Length < 10) return roles;
            bool anyNonNull = false;
            for (int i = 0; i < 10; i++) if (roleStrips[i] != null) { anyNonNull = true; break; }
            if (!anyNonNull) return roles;

            lock (ocrLock)
            {
                EnsureInit();
                if (ruEngine == null && enEngine == null) return roles;

                // Pass 1: smooth adaptive contrast invert (best for normal RU/EN top-bar labels)
                RunPass(roleStrips, false, 0.85, roles);

                // Pass 2: boosted contrast for dim gray role labels under bright-white local nickname
                bool anyMissing = false;
                for (int i = 0; i < 10; i++) if (roleStrips[i] != null && roles[i] == 0) { anyMissing = true; break; }
                if (anyMissing) RunPass(roleStrips, false, 0.60, roles);

                // Pass 3: binary threshold fallback for any remaining ultra-dim slots
                anyMissing = false;
                for (int i = 0; i < 10; i++) if (roleStrips[i] != null && roles[i] == 0) { anyMissing = true; break; }
                if (anyMissing) RunPass(roleStrips, true, 0.65, roles);
            }
            return roles;
        }
    }

    // Detects which team (radiant | dire) the local player belongs to using Dota 2's bright-white player name text
    // vs dimmed-gray text on the other 9 players in the top bar (100% VAC-safe pixel check).
    public static class LocalPlayerTeamDetector
    {
        public static string DetectSide(Bitmap[] roleStrips, out int localSlot)
        {
            localSlot = -1;
            if (roleStrips == null || roleStrips.Length < 10) return "";

            double bestRadScore = 0, bestDireScore = 0;
            double bestRadRatio = 0, bestDireRatio = 0;
            double bestRadLum = 0, bestDireLum = 0;
            int bestRadHi = 0, bestDireHi = 0;
            int bestRadSlot = -1, bestDireSlot = -1;

            for (int i = 0; i < 10; i++)
            {
                Bitmap bmp = roleStrips[i];
                if (bmp == null) continue;
                int bw, bh;
                try { bw = bmp.Width; bh = bmp.Height; } catch { continue; }
                if (bw < 16 || bh < 16) continue;

                // Strictly nickname strip below portrait border (skip top 6% border, end at 44% before role line)
                int y0 = Math.Max(2, (int)(bh * 0.06));
                int y1 = Math.Min(bh, Math.Max(y0 + 10, (int)(bh * 0.44)));
                int x0 = 2;
                int x1 = Math.Max(x0 + 6, bw - 2);

                int textPx = 0, hiPx = 0;
                double lumSum = 0;
                try
                {
                    BitmapData bd = bmp.LockBits(new Rectangle(0, 0, bw, bh), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                    try
                    {
                        byte[] buf = new byte[bd.Stride * bh];
                        Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                        for (int y = y0; y < y1; y++)
                        {
                            int row = y * bd.Stride;
                            for (int x = x0; x < x1; x++)
                            {
                                int b = buf[row + x * 3 + 0];
                                int g = buf[row + x * 3 + 1];
                                int r = buf[row + x * 3 + 2];
                                int mx = Math.Max(r, Math.Max(g, b));
                                int mn = Math.Min(r, Math.Min(g, b));
                                if (mx - mn > 45) continue; // ignore colored UI badges/glow
                                double lum = 0.299 * r + 0.587 * g + 0.114 * b;
                                if (lum > 115.0)
                                {
                                    textPx++;
                                    lumSum += lum;
                                    if (lum > 180.0) hiPx++;
                                }
                            }
                        }
                    }
                    finally { bmp.UnlockBits(bd); }
                }
                catch { continue; }

                if (textPx < 16) continue;
                double ratio = hiPx / (double)textPx;
                double avgLum = lumSum / textPx;
                double score = ratio * 100.0 + Math.Max(0, avgLum - 150.0);

                if (i < 5)
                {
                    if (score > bestRadScore) { bestRadScore = score; bestRadRatio = ratio; bestRadLum = avgLum; bestRadHi = hiPx; bestRadSlot = i; }
                }
                else
                {
                    if (score > bestDireScore) { bestDireScore = score; bestDireRatio = ratio; bestDireLum = avgLum; bestDireHi = hiPx; bestDireSlot = i; }
                }
            }

            bool radWin = bestRadHi >= 10 && bestRadRatio >= 0.18 && bestRadRatio >= bestDireRatio + 0.14 && bestRadLum >= bestDireLum + 14.0;
            bool direWin = bestDireHi >= 10 && bestDireRatio >= 0.18 && bestDireRatio >= bestRadRatio + 0.14 && bestDireLum >= bestRadLum + 14.0;
            if (radWin && !direWin) { localSlot = bestRadSlot; return "radiant"; }
            if (direWin && !radWin) { localSlot = bestDireSlot; return "dire"; }
            return "";
        }
    }

    public class CaptureBoundsInfo
    {
        public Rectangle Rect;
        public string Source; // "dota2" | "screen"
        public bool IsCenteredScale;
    }

    public static class DotaWindowHelper
    {
        [DllImport("user32.dll")]
        private static extern bool GetClientRect(IntPtr hWnd, out RECT lpRect);

        [DllImport("user32.dll")]
        private static extern bool ClientToScreen(IntPtr hWnd, ref POINT lpPoint);

        [DllImport("user32.dll")]
        private static extern bool IsIconic(IntPtr hWnd);

        [DllImport("user32.dll")]
        private static extern bool IsWindowVisible(IntPtr hWnd);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr FindWindow(string lpClassName, string lpWindowName);

        [StructLayout(LayoutKind.Sequential)]
        private struct RECT { public int Left, Top, Right, Bottom; }

        [StructLayout(LayoutKind.Sequential)]
        private struct POINT { public int X, Y; }

        private static bool TryGetWindowBounds(IntPtr h, out CaptureBoundsInfo info)
        {
            info = null;
            if (h == IntPtr.Zero || !IsWindowVisible(h) || IsIconic(h)) return false;
            RECT cr;
            if (!GetClientRect(h, out cr)) return false;
            int cw = cr.Right - cr.Left;
            int ch = cr.Bottom - cr.Top;
            if (cw < 640 || ch < 360) return false;
            POINT origin = new POINT { X = 0, Y = 0 };
            if (!ClientToScreen(h, ref origin)) return false;
            info = new CaptureBoundsInfo();
            info.Rect = new Rectangle(origin.X, origin.Y, cw, ch);
            info.Source = "dota2";
            double aspect = cw / (double)ch;
            info.IsCenteredScale = Math.Abs(aspect - (16.0 / 9.0)) > 0.04;
            return true;
        }

        public static CaptureBoundsInfo GetCaptureBounds(CalibrationConfig cfg)
        {
            CaptureBoundsInfo info;
            CaptureBoundsInfo found = null;
            try
            {
                System.Diagnostics.Process[] procs = System.Diagnostics.Process.GetProcessesByName("dota2");
                if (procs != null)
                {
                    foreach (System.Diagnostics.Process p in procs)
                    {
                        if (p == null) continue;
                        try
                        {
                            if (found == null)
                            {
                                IntPtr hwnd = p.MainWindowHandle;
                                if (TryGetWindowBounds(hwnd, out info)) found = info;
                            }
                        }
                        catch { }
                        finally
                        {
                            try { p.Dispose(); } catch { }
                        }
                    }
                }
            }
            catch { }
            if (found != null) return found;

            try
            {
                // Fallback: SDL window handle (works even when MainWindowHandle is empty or on secondary monitor)
                IntPtr sdl = FindWindow("SDL_app", "Dota 2");
                if (TryGetWindowBounds(sdl, out info)) return info;
                IntPtr byTitle = FindWindow(null, "Dota 2");
                if (TryGetWindowBounds(byTitle, out info)) return info;
            }
            catch { }

            info = new CaptureBoundsInfo();
            Screen[] screens = null;
            try { screens = Screen.AllScreens; } catch { screens = null; }
            if (screens == null || screens.Length == 0)
            {
                info.Rect = new Rectangle(0, 0, 1920, 1080);
                info.Source = "screen";
                info.IsCenteredScale = false;
                return info;
            }
            int idx = Math.Max(0, Math.Min(screens.Length - 1, cfg != null ? cfg.ScreenIndex : 0));
            info.Rect = screens[idx].Bounds;
            info.Source = "screen";
            double sAspect = info.Rect.Width / (double)Math.Max(1, info.Rect.Height);
            info.IsCenteredScale = Math.Abs(sAspect - (16.0 / 9.0)) > 0.04;
            return info;
        }
    }

    public static class ScreenCapture
    {
        public static Bitmap CaptureTeamRegion(CalibrationConfig cfg, CaptureBoundsInfo boundsInfo, bool isRadiant, double yOffsetFrac, double hScale)
        {
            CalibrationConfig safeCfg = new CalibrationConfig();
            if (cfg != null)
            {
                safeCfg.Version = cfg.Version;
                safeCfg.ScreenIndex = cfg.ScreenIndex;
                safeCfg.RadX = cfg.RadX;
                safeCfg.RadY = cfg.RadY;
                safeCfg.RadW = cfg.RadW;
                safeCfg.RadH = cfg.RadH;
                safeCfg.DireX = cfg.DireX;
                safeCfg.DireY = cfg.DireY;
                safeCfg.DireW = cfg.DireW;
                safeCfg.DireH = cfg.DireH;
                safeCfg.SlotGap = cfg.SlotGap;
                safeCfg.MinConf = cfg.MinConf;
                safeCfg.HotkeyMods = cfg.HotkeyMods;
                safeCfg.HotkeyVk = cfg.HotkeyVk;
                safeCfg.HotkeyLabel = cfg.HotkeyLabel;
            }
            safeCfg.Sanitize();

            if (double.IsNaN(yOffsetFrac) || double.IsInfinity(yOffsetFrac)) yOffsetFrac = 0.0;
            if (double.IsNaN(hScale) || double.IsInfinity(hScale) || hScale <= 0.0) hScale = 1.0;

            if (boundsInfo == null) boundsInfo = DotaWindowHelper.GetCaptureBounds(safeCfg);
            if (boundsInfo == null || boundsInfo.Rect.Width <= 0 || boundsInfo.Rect.Height <= 0) return null;
            Rectangle bounds = boundsInfo.Rect;
            int x, y, w, h;

            // Height-anchored geometry works accurately on 16:9, 16:10, and 21:9 ultrawide Dota 2 windows!
            if (boundsInfo.IsCenteredScale)
            {
                double s = bounds.Height / 1080.0;
                double cx = bounds.X + bounds.Width / 2.0;
                double teamW = 604.0 * s;
                double baseH = 64.0 * s;
                double baseY = bounds.Y + 6.0 * s;
                x = (int)Math.Round(isRadiant ? (cx - 748.0 * s) : (cx + 142.0 * s));
                y = (int)Math.Round(baseY + baseH * yOffsetFrac);
                w = (int)Math.Round(teamW);
                h = (int)Math.Round(baseH * hScale);
            }
            else
            {
                double nx = isRadiant ? safeCfg.RadX : safeCfg.DireX;
                double ny = (isRadiant ? safeCfg.RadY : safeCfg.DireY) + (isRadiant ? safeCfg.RadH : safeCfg.DireH) * yOffsetFrac;
                double nw = isRadiant ? safeCfg.RadW : safeCfg.DireW;
                double nh = (isRadiant ? safeCfg.RadH : safeCfg.DireH) * hScale;
                x = bounds.X + (int)Math.Round(nx * bounds.Width);
                y = bounds.Y + (int)Math.Round(ny * bounds.Height);
                w = (int)Math.Round(nw * bounds.Width);
                h = (int)Math.Round(nh * bounds.Height);
            }

            if (w < 50) w = 50;
            else if (w > 4096) w = 4096;
            if (h < 14) h = 14;
            else if (h > 2160) h = 2160;

            Bitmap bmp = null;
            try
            {
                bmp = new Bitmap(w, h, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(x, y, 0, 0, new System.Drawing.Size(w, h), CopyPixelOperation.SourceCopy);
                }
                return bmp;
            }
            catch
            {
                if (bmp != null) { try { bmp.Dispose(); } catch { } }
                return null;
            }
        }

        public static Bitmap CaptureTeamRegion(CalibrationConfig cfg, bool isRadiant, double yOffsetFrac, double hScale)
        {
            return CaptureTeamRegion(cfg, DotaWindowHelper.GetCaptureBounds(cfg), isRadiant, yOffsetFrac, hScale);
        }

        public static Bitmap[] SplitFiveSlots(Bitmap teamStrip, double gapFraction)
        {
            Bitmap[] slots = new Bitmap[5];
            if (teamStrip == null) return slots;
            int stripW, stripH;
            try
            {
                stripW = teamStrip.Width;
                stripH = teamStrip.Height;
            }
            catch
            {
                return slots;
            }
            if (stripW <= 0 || stripH <= 0) return slots;

            if (double.IsNaN(gapFraction) || double.IsInfinity(gapFraction)) gapFraction = 0.148;
            if (gapFraction < 0.0) gapFraction = 0.0;
            else if (gapFraction > 0.5) gapFraction = 0.5;

            double totalW = stripW;
            double slotW = totalW / (5.0 + 4.0 * gapFraction);
            double gapW = slotW * gapFraction;

            try
            {
                for (int i = 0; i < 5; i++)
                {
                    int sx = (int)Math.Round(i * (slotW + gapW));
                    if (sx < 0) sx = 0;
                    else if (sx >= stripW) sx = stripW - 1;
                    int sw = Math.Max(1, Math.Min(stripW - sx, Math.Max(8, (int)Math.Round(slotW))));
                    int sh = Math.Max(1, stripH);

                    Bitmap slot = null;
                    try
                    {
                        slot = new Bitmap(sw, sh, PixelFormat.Format24bppRgb);
                        using (Graphics g = Graphics.FromImage(slot))
                        {
                            g.DrawImage(teamStrip, new Rectangle(0, 0, sw, sh), new Rectangle(sx, 0, sw, sh), GraphicsUnit.Pixel);
                        }
                        slots[i] = slot;
                    }
                    catch
                    {
                        if (slot != null) { try { slot.Dispose(); } catch { } }
                        throw;
                    }
                }
                return slots;
            }
            catch
            {
                for (int i = 0; i < 5; i++)
                {
                    if (slots[i] != null)
                    {
                        try { slots[i].Dispose(); } catch { }
                        slots[i] = null;
                    }
                }
                return slots;
            }
        }
    }

    public class ScanResult
    {
        public List<int> RadiantIds = new List<int>();
        public List<int> DireIds = new List<int>();
        public Dictionary<int, int> RadRoles = new Dictionary<int, int>();
        public Dictionary<int, int> DireRoles = new Dictionary<int, int>();
        public int RadEmptyRole = 0;
        public int DireEmptyRole = 0;
        public string DetectedSide = ""; // "" | "radiant" | "dire"
        public string Signature = "";
        public string BoundsLabel = "";
    }

    // Anti-flicker stabilizer: prevents losing a hero if a cursor/tooltip covers a slot for 1 frame!
    public class SlotStabilizer
    {
        private readonly object syncLock = new object();
        private int[] stableHero = new int[10];
        private int[] pendingHero = new int[10];
        private int[] pendingCount = new int[10];
        private int[] stableRole = new int[10];
        private int[] slotOcrRole = new int[10];
        private int radSideVotes = 0;
        private int direSideVotes = 0;
        private string lockedSide = "";

        public void Reset()
        {
            lock (syncLock)
            {
                for (int i = 0; i < 10; i++)
                {
                    stableHero[i] = 0;
                    pendingHero[i] = 0;
                    pendingCount[i] = 0;
                    stableRole[i] = 0;
                    slotOcrRole[i] = 0;
                }
                radSideVotes = 0;
                direSideVotes = 0;
                lockedSide = "";
            }
        }

        public void UpdateDetectedSide(string side)
        {
            lock (syncLock)
            {
                if (side == "radiant")
                {
                    radSideVotes++;
                    if (radSideVotes >= 2 && radSideVotes >= direSideVotes + 1) lockedSide = "radiant";
                }
                else if (side == "dire")
                {
                    direSideVotes++;
                    if (direSideVotes >= 2 && direSideVotes >= radSideVotes + 1) lockedSide = "dire";
                }
            }
        }

        public void UpdateSlot(int idx, int heroId, double confidence, int ocrRole)
        {
            if (idx < 0 || idx >= 10) return;

            lock (syncLock)
            {
                if (heroId > 0)
                {
                    if (stableHero[idx] == 0)
                    {
                        if (confidence >= 66.0)
                        {
                            stableHero[idx] = heroId;
                            pendingHero[idx] = 0;
                            pendingCount[idx] = 0;
                        }
                        else if (pendingHero[idx] == heroId)
                        {
                            pendingCount[idx]++;
                            if (pendingCount[idx] >= 2)
                            {
                                stableHero[idx] = heroId;
                                pendingHero[idx] = 0;
                                pendingCount[idx] = 0;
                            }
                        }
                        else
                        {
                            pendingHero[idx] = heroId;
                            pendingCount[idx] = 1;
                        }
                    }
                    else if (stableHero[idx] == heroId)
                    {
                        pendingHero[idx] = 0;
                        pendingCount[idx] = 0;
                    }
                    else
                    {
                        // Require 2 consecutive frames to overwrite an already locked hero
                        if (pendingHero[idx] == heroId)
                        {
                            pendingCount[idx]++;
                            if (pendingCount[idx] >= 2)
                            {
                                stableHero[idx] = heroId;
                                stableRole[idx] = 0;
                                pendingHero[idx] = 0;
                                pendingCount[idx] = 0;
                            }
                        }
                        else
                        {
                            pendingHero[idx] = heroId;
                            pendingCount[idx] = 1;
                        }
                    }
                }
                // If heroId == 0 on this frame: KEEP stableHero[idx] (anti-flicker!)

                // Always remember OCR role for the slot — INCLUDING empty last-pick slots!
                if (ocrRole >= 1 && ocrRole <= 5)
                {
                    slotOcrRole[idx] = ocrRole;
                    if (stableHero[idx] > 0) stableRole[idx] = ocrRole;
                }
                else if (stableHero[idx] > 0 && stableRole[idx] == 0 && slotOcrRole[idx] >= 1 && slotOcrRole[idx] <= 5)
                {
                    stableRole[idx] = slotOcrRole[idx];
                }
            }
        }

        public ScanResult BuildStableResult(string boundsLabel)
        {
            ScanResult res = new ScanResult();
            res.BoundsLabel = boundsLabel;
            lock (syncLock)
            {
                res.DetectedSide = lockedSide;
                HashSet<int> used = new HashSet<int>();
                for (int i = 0; i < 5; i++)
                {
                    int hid = stableHero[i];
                    if (hid > 0 && used.Add(hid))
                    {
                        res.RadiantIds.Add(hid);
                        int r = stableRole[i] > 0 ? stableRole[i] : slotOcrRole[i];
                        if (r >= 1 && r <= 5) res.RadRoles[hid] = r;
                    }
                    else if (hid == 0 && res.RadEmptyRole == 0 && slotOcrRole[i] >= 1 && slotOcrRole[i] <= 5)
                    {
                        res.RadEmptyRole = slotOcrRole[i];
                    }
                }
                for (int i = 5; i < 10; i++)
                {
                    int hid = stableHero[i];
                    if (hid > 0 && used.Add(hid))
                    {
                        res.DireIds.Add(hid);
                        int r = stableRole[i] > 0 ? stableRole[i] : slotOcrRole[i];
                        if (r >= 1 && r <= 5) res.DireRoles[hid] = r;
                    }
                    else if (hid == 0 && res.DireEmptyRole == 0 && slotOcrRole[i] >= 1 && slotOcrRole[i] <= 5)
                    {
                        res.DireEmptyRole = slotOcrRole[i];
                    }
                }
            }
            res.Signature = string.Join(",", res.RadiantIds.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                            string.Join(",", res.DireIds.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                            string.Join(",", ToRoleSig(res.RadRoles).ToArray()) + "|" +
                            string.Join(",", ToRoleSig(res.DireRoles).ToArray()) + "|" +
                            res.RadEmptyRole + ":" + res.DireEmptyRole + "|" + res.DetectedSide;
            return res;
        }

        private static List<string> ToRoleSig(Dictionary<int, int> roles)
        {
            List<int> keys = new List<int>(roles.Keys);
            keys.Sort();
            List<string> parts = new List<string>();
            foreach (int k in keys) parts.Add(k + ":" + roles[k]);
            return parts;
        }
    }

    public class CmPanelRawResult
    {
        public List<SlotMatch> RadPicks = new List<SlotMatch>();
        public List<SlotMatch> DirePicks = new List<SlotMatch>();
        public List<SlotMatch> RadBans = new List<SlotMatch>();
        public List<SlotMatch> DireBans = new List<SlotMatch>();
    }

    public class CmScanResult
    {
        public List<int> RadPicks = new List<int>();
        public List<int> DirePicks = new List<int>();
        public List<int> RadBans = new List<int>();
        public List<int> DireBans = new List<int>();
        public Dictionary<int, int> RadRoles = new Dictionary<int, int>();
        public Dictionary<int, int> DireRoles = new Dictionary<int, int>();
        public string DetectedSide = "";
        public string Signature = "";
        public string BoundsLabel = "";
    }

    public static class CaptainsModeScanner
    {
        // Derived directly from Valve Panorama CSS (dota_hud_pregame.vcss_c & dota_hud_hero_picking_captains_mode.vcss_c):
        // #ScreenContainer: width 1920px centered; #HeroPickScreen: margin-top 112px
        // #MainHeroPickScreenContents: margin-right 200px (16:9), 103px (16:10), 92px (4:3)
        // #HeroPickRightColumn: width 376px, horizontal-align right
        // #CaptainsModePicksBans: height 606px, padding 8px
        //   HeroPick #HeroBox: 71x40px (full color)
        //   HeroBan  #HeroBox: 57x32px (saturation 0.0, wash #888, red #c00 BanX on inner edge)
        private const int RefW = 448;  // 376 + 36 left/right margin
        private const int RefH = 638;  // 606 + 16 top/bottom margin
        private const int RefPadX = 36;
        private const int RefPadY = 16;

        public static Rectangle GetPanelScreenRect(CaptureBoundsInfo bi)
        {
            if (bi == null || bi.Rect.Width <= 0 || bi.Rect.Height <= 0) return Rectangle.Empty;
            double s = Math.Max(0.2, bi.Rect.Height / 1080.0);
            double vw = bi.Rect.Width / s;
            double aspect = (double)bi.Rect.Width / Math.Max(1.0, bi.Rect.Height);
            double marginRight = aspect >= 1.70 ? 200.0 : (aspect >= 1.50 ? 103.0 : 92.0);
            double scW = Math.Min(1920.0, vw);
            double scLeft = (vw - scW) * 0.5;
            double panelRight = scLeft + scW - marginRight;
            double panelLeft = panelRight - 376.0;
            double panelTop = 112.0;

            int x = bi.Rect.X + (int)Math.Round((panelLeft - RefPadX) * s);
            int y = bi.Rect.Y + (int)Math.Round((panelTop - RefPadY) * s);
            int w = Math.Max(64, Math.Min(4096, (int)Math.Round(RefW * s)));
            int h = Math.Max(100, Math.Min(2160, (int)Math.Round(RefH * s)));

            int maxX = bi.Rect.X + bi.Rect.Width;
            int maxY = bi.Rect.Y + bi.Rect.Height;
            if (x < bi.Rect.X) x = bi.Rect.X;
            if (y < bi.Rect.Y) y = bi.Rect.Y;
            if (x + w > maxX) w = maxX - x;
            if (y + h > maxY) h = maxY - y;
            return new Rectangle(x, y, Math.Max(32, Math.Min(4096, w)), Math.Max(32, Math.Min(2160, h)));
        }

        public static Bitmap CapturePanel(CaptureBoundsInfo bi)
        {
            if (bi == null) return null;
            Rectangle r = GetPanelScreenRect(bi);
            if (r.IsEmpty || r.Width <= 0 || r.Height <= 0 || r.Width > 4096 || r.Height > 2160) return null;
            Bitmap bmp = null;
            try
            {
                bmp = new Bitmap(r.Width, r.Height, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(bmp))
                {
                    g.CopyFromScreen(r.X, r.Y, 0, 0, new System.Drawing.Size(r.Width, r.Height), CopyPixelOperation.SourceCopy);
                }
                return bmp;
            }
            catch
            {
                if (bmp != null) { try { bmp.Dispose(); } catch { } }
                return null;
            }
        }

        private static Bitmap NormalizePanel(Bitmap rawPanel)
        {
            if (rawPanel == null) return null;
            Bitmap norm = null;
            try
            {
                norm = new Bitmap(RefW, RefH, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(norm))
                {
                    g.InterpolationMode = InterpolationMode.HighQualityBilinear;
                    g.DrawImage(rawPanel, 0, 0, RefW, RefH);
                }
                return norm;
            }
            catch
            {
                if (norm != null) { try { norm.Dispose(); } catch { } }
                return null;
            }
        }

        private static int FindColumnCenterX(byte[] buf, int stride, int w, int h)
        {
            int bestCx = w / 2;
            double bestScore = -1e18;
            int y0 = 40;
            int y1 = h - 30;
            for (int cx = (w / 2) - 28; cx <= (w / 2) + 28; cx += 2)
            {
                double sym = 0;
                double centerDark = 0;
                for (int y = y0; y < y1; y += 3)
                {
                    int row = y * stride;
                    for (int dx = -12; dx <= 12; dx += 4)
                    {
                        int x = cx + dx;
                        if (x < 0 || x >= w) continue;
                        double lum = 0.299 * buf[row + x * 3 + 2] + 0.587 * buf[row + x * 3 + 1] + 0.114 * buf[row + x * 3 + 0];
                        centerDark -= lum * 0.25;
                    }
                    for (int dx = 48; dx <= 108; dx += 6)
                    {
                        int xl = cx - dx;
                        int xr = cx + dx;
                        if (xl < 0 || xr >= w) continue;
                        double ll = 0.299 * buf[row + xl * 3 + 2] + 0.587 * buf[row + xl * 3 + 1] + 0.114 * buf[row + xl * 3 + 0];
                        double lr = 0.299 * buf[row + xr * 3 + 2] + 0.587 * buf[row + xr * 3 + 1] + 0.114 * buf[row + xr * 3 + 0];
                        if (ll > 32 && lr > 32) sym += Math.Min(ll, lr);
                    }
                }
                double total = sym + centerDark;
                if (total > bestScore)
                {
                    bestScore = total;
                    bestCx = cx;
                }
            }
            return bestCx;
        }

        private static void SampleRowBg(byte[] buf, int stride, int w, int y, out int bgR, out int bgG, out int bgB)
        {
            int row = y * stride;
            int rSum = 0, gSum = 0, bSum = 0, cnt = 0;
            // Outer margins of the grabbed CM panel are always pure gradient background (#08090D..#171A25)
            int[] xs = new int[] { 6, 12, 18, 24, w - 25, w - 19, w - 13, w - 7 };
            foreach (int x in xs)
            {
                if (x < 0 || x >= w) continue;
                bSum += buf[row + x * 3 + 0];
                gSum += buf[row + x * 3 + 1];
                rSum += buf[row + x * 3 + 2];
                cnt++;
            }
            if (cnt == 0) { bgR = 16; bgG = 18; bgB = 24; return; }
            bgR = rSum / cnt;
            bgG = gSum / cnt;
            bgB = bSum / cnt;
        }

        private static List<int[]> FindVerticalSlotBands(byte[] buf, int stride, int w, int h, int xStart, int xEnd)
        {
            if (xStart < 0) xStart = 0;
            if (xEnd > w) xEnd = w;
            int yStart = 50; // cleanly skip #Titles ("RADIANT" / "DIRE")
            int yEnd = h - 14;
            bool[] active = new bool[h];
            double[] energy = new double[h];

            for (int y = yStart; y < yEnd; y++)
            {
                int bgR, bgG, bgB;
                SampleRowBg(buf, stride, w, y, out bgR, out bgG, out bgB);
                int row = y * stride;
                int hits = 0;
                int samples = 0;
                double dSum = 0;
                for (int x = xStart; x < xEnd; x += 2)
                {
                    int b = buf[row + x * 3 + 0];
                    int g = buf[row + x * 3 + 1];
                    int r = buf[row + x * 3 + 2];
                    int d = Math.Abs(r - bgR) + Math.Abs(g - bgG) + Math.Abs(b - bgB);
                    dSum += d;
                    if (d >= 26) hits++;
                    samples++;
                }
                if (samples == 0) continue;
                double meanD = dSum / samples;
                energy[y] = meanD;
                if (hits >= samples * 0.24 && meanD >= 18.0)
                    active[y] = true;
            }

            List<int[]> bands = new List<int[]>();
            int i = yStart;
            while (i < yEnd)
            {
                if (!active[i]) { i++; continue; }
                int s = i;
                while (i < yEnd && active[i]) i++;
                while (i + 1 < yEnd && !active[i] && active[i + 1])
                {
                    i += 1;
                    while (i < yEnd && active[i]) i++;
                }
                int e = i - 1;
                int bh = e - s + 1;
                if (bh < 21) continue;

                if (bh > 48) SplitTallBand(energy, s, e, bands);
                else bands.Add(new int[] { s, e });
            }
            return bands;
        }

        private static void SplitTallBand(double[] energy, int s, int e, List<int[]> output)
        {
            int bh = e - s + 1;
            if (bh <= 48)
            {
                if (bh >= 21) output.Add(new int[] { s, e });
                return;
            }
            int searchMin = s + 28;
            int searchMax = Math.Min(e - 24, s + 48);
            int cut = s + 36;
            double bestVal = 1e18;
            for (int y = searchMin; y <= searchMax; y++)
            {
                if (energy[y] < bestVal)
                {
                    bestVal = energy[y];
                    cut = y;
                }
            }
            if (cut - s >= 23) output.Add(new int[] { s, cut - 1 });
            SplitTallBand(energy, cut + 1, e, output);
        }

        private static Rectangle RefineHorizontalBox(byte[] buf, int stride, int w, int y0, int y1, int bandX0, int bandX1, bool isRadiant)
        {
            if (bandX0 < 0) bandX0 = 0;
            if (bandX1 > w) bandX1 = w;
            int bh = y1 - y0 + 1;
            double[] colEnergy = new double[bandX1 - bandX0];
            for (int x = bandX0; x < bandX1; x++)
            {
                int hits = 0;
                double dSum = 0;
                int samples = 0;
                for (int y = y0 + 2; y < y1 - 2; y += 2)
                {
                    int bgR, bgG, bgB;
                    SampleRowBg(buf, stride, w, y, out bgR, out bgG, out bgB);
                    int row = y * stride;
                    int b = buf[row + x * 3 + 0];
                    int g = buf[row + x * 3 + 1];
                    int r = buf[row + x * 3 + 2];
                    int d = Math.Abs(r - bgR) + Math.Abs(g - bgG) + Math.Abs(b - bgB);
                    dSum += d;
                    if (d >= 22) hits++;
                    samples++;
                }
                if (samples == 0) continue;
                double meanD = dSum / samples;
                colEnergy[x - bandX0] = (hits >= samples * 0.25 && meanD >= 18.0) ? meanD : 0;
            }

            int bestL = -1, bestR = -1, bestLen = 0;
            int k = 0;
            while (k < colEnergy.Length)
            {
                if (colEnergy[k] <= 0) { k++; continue; }
                int l = k;
                while (k < colEnergy.Length)
                {
                    if (colEnergy[k] > 0) k++;
                    else if (k + 1 < colEnergy.Length && colEnergy[k + 1] > 0) k += 2;
                    else if (k + 2 < colEnergy.Length && colEnergy[k + 2] > 0) k += 3;
                    else if (k + 3 < colEnergy.Length && colEnergy[k + 3] > 0) k += 4;
                    else break;
                }
                int r = k - 1;
                int len = r - l + 1;
                if (len > bestLen)
                {
                    bestLen = len;
                    bestL = bandX0 + l;
                    bestR = bandX0 + r;
                }
            }

            if (bestLen < 34) return Rectangle.Empty;

            int expectedW = bh >= 37 ? 71 : 57;
            if (bestLen > expectedW + 6)
            {
                if (isRadiant) bestR = bestL + expectedW - 1;
                else bestL = bestR - expectedW + 1;
            }
            return new Rectangle(bestL, y0, Math.Max(20, bestR - bestL + 1), Math.Max(18, bh));
        }

        private static void MeasureBanSignals(Bitmap crop, out double meanChroma, out double grayFrac)
        {
            meanChroma = 0;
            grayFrac = 0;
            if (crop == null || crop.Width < 5 || crop.Height < 5) return;
            int nonRed = 0;
            int grayCount = 0;
            BitmapData bd = crop.LockBits(new Rectangle(0, 0, crop.Width, crop.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
            try
            {
                byte[] buf = new byte[bd.Stride * crop.Height];
                Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                double cSum = 0;
                for (int y = 2; y < crop.Height - 2; y++)
                {
                    int row = y * bd.Stride;
                    for (int x = 2; x < crop.Width - 2; x++)
                    {
                        int b = buf[row + x * 3 + 0];
                        int g = buf[row + x * 3 + 1];
                        int r = buf[row + x * 3 + 2];
                        if (r > g + 30 && r > b + 30 && r > 70)
                        {
                            // ignore red BanX pixels when computing grayness
                            continue;
                        }
                        int mx = Math.Max(r, Math.Max(g, b));
                        int mn = Math.Min(r, Math.Min(g, b));
                        int chr = mx - mn;
                        cSum += chr;
                        nonRed++;
                        if (chr <= 10) grayCount++;
                    }
                }
                if (nonRed > 0)
                {
                    meanChroma = cSum / nonRed;
                    grayFrac = (double)grayCount / nonRed;
                }
            }
            finally
            {
                crop.UnlockBits(bd);
            }
        }

        private static Bitmap CropRect(Bitmap src, Rectangle rect)
        {
            if (src == null || rect.Width <= 0 || rect.Height <= 0) return null;
            Bitmap dst = null;
            try
            {
                int x = Math.Max(0, rect.X);
                int y = Math.Max(0, rect.Y);
                int w = Math.Min(src.Width - x, rect.Width);
                int h = Math.Min(src.Height - y, rect.Height);
                if (w <= 0 || h <= 0) return null;
                Rectangle safeRect = new Rectangle(x, y, w, h);
                dst = new Bitmap(w, h, PixelFormat.Format24bppRgb);
                using (Graphics g = Graphics.FromImage(dst))
                {
                    g.DrawImage(src, new Rectangle(0, 0, w, h), safeRect, GraphicsUnit.Pixel);
                }
                return dst;
            }
            catch
            {
                if (dst != null) { try { dst.Dispose(); } catch { } }
                return null;
            }
        }

        public static CmPanelRawResult ScanPanel(Bitmap rawPanel, HeroMatcher matcher, HashSet<int> excludeIds, double pickMinConf, double banMinConf)
        {
            CmPanelRawResult res = new CmPanelRawResult();
            if (rawPanel == null || matcher == null || matcher.Count == 0) return res;

            try
            {
                using (Bitmap norm = NormalizePanel(rawPanel))
                {
                    if (norm == null) return res;
                    BitmapData bd = norm.LockBits(new Rectangle(0, 0, norm.Width, norm.Height), ImageLockMode.ReadOnly, PixelFormat.Format24bppRgb);
                    byte[] buf = new byte[bd.Stride * norm.Height];
                    int stride = bd.Stride;
                    try
                    {
                        Marshal.Copy(bd.Scan0, buf, 0, buf.Length);
                    }
                    finally
                    {
                        norm.UnlockBits(bd);
                    }

                    int cx = FindColumnCenterX(buf, stride, norm.Width, norm.Height);
                    HashSet<int> used = excludeIds != null ? new HashSet<int>(excludeIds) : new HashSet<int>();

                    for (int sideIdx = 0; sideIdx < 2; sideIdx++)
                    {
                        bool isRad = (sideIdx == 0);
                        int bandX0 = isRad ? (cx - 128) : (cx + 38);
                        int bandX1 = isRad ? (cx - 38) : (cx + 128);

                        List<int[]> bands = FindVerticalSlotBands(buf, stride, norm.Width, norm.Height, bandX0, bandX1);
                        foreach (int[] b in bands)
                        {
                            Rectangle box = RefineHorizontalBox(buf, stride, norm.Width, b[0], b[1], bandX0, bandX1, isRad);
                            if (box.IsEmpty || box.Width < 34 || box.Height < 21) continue;

                            using (Bitmap rawCrop = CropRect(norm, box))
                            {
                                if (rawCrop == null) continue;
                                double meanChroma;
                                double grayFrac;
                                MeasureBanSignals(rawCrop, out meanChroma, out grayFrac);

                                // Locked CM bans are pure grayscale (saturation:0.0, wash #888) so grayFrac >= 0.78
                                // (Never send a 71x40 Pick like Axe into Bans just because its armor is low-chroma!)
                                bool looksLikeBan = (grayFrac >= 0.78) || (box.Height <= 34 && meanChroma <= 12.0);
                                int targetW = looksLikeBan ? 57 : 71;
                                int targetH = looksLikeBan ? 32 : 40;
                                int padX = Math.Max(0, (targetW - box.Width) / 2);
                                int padY = Math.Max(0, (targetH - box.Height) / 2);
                                Rectangle fullBox = new Rectangle(
                                    Math.Max(0, box.X - padX),
                                    Math.Max(0, box.Y - padY),
                                    Math.Min(norm.Width - Math.Max(0, box.X - padX), Math.Max(box.Width, targetW)),
                                    Math.Min(norm.Height - Math.Max(0, box.Y - padY), Math.Max(box.Height, targetH)));

                                using (Bitmap crop = CropRect(norm, fullBox))
                                {
                                    if (crop == null) continue;
                                    if (looksLikeBan)
                                    {
                                        if ((isRad ? res.RadBans.Count : res.DireBans.Count) >= 7) continue;
                                        SlotMatch bm = matcher.MatchBanSlot(crop, used, banMinConf);
                                        if (bm.HeroId > 0)
                                        {
                                            used.Add(bm.HeroId);
                                            if (isRad) res.RadBans.Add(bm);
                                            else res.DireBans.Add(bm);
                                        }
                                    }
                                    else
                                    {
                                        if ((isRad ? res.RadPicks.Count : res.DirePicks.Count) >= 5) continue;
                                        SlotMatch pm = matcher.MatchSlotExact(crop, used, pickMinConf);
                                        if (pm.HeroId > 0)
                                        {
                                            used.Add(pm.HeroId);
                                            if (isRad) res.RadPicks.Add(pm);
                                            else res.DirePicks.Add(pm);
                                        }
                                    }
                                }
                            }
                        }
                    }
                }
            }
            catch { }
            return res;
        }
    }

    public class CmSlotStabilizer
    {
        private class Bucket
        {
            public List<int> Locked = new List<int>();
            public Dictionary<int, int> PendingVotes = new Dictionary<int, int>();
        }

        private readonly object syncLock = new object();
        private Bucket radPicks = new Bucket();
        private Bucket direPicks = new Bucket();
        private Bucket radBans = new Bucket();
        private Bucket direBans = new Bucket();
        private int radSideVotes = 0;
        private int direSideVotes = 0;
        private string lockedSide = "";

        public void Reset()
        {
            lock (syncLock)
            {
                radPicks = new Bucket();
                direPicks = new Bucket();
                radBans = new Bucket();
                direBans = new Bucket();
                radSideVotes = 0;
                direSideVotes = 0;
                lockedSide = "";
            }
        }

        public void UpdateDetectedSide(string side)
        {
            lock (syncLock)
            {
                if (side == "radiant")
                {
                    radSideVotes++;
                    if (radSideVotes >= 2 && radSideVotes >= direSideVotes + 1) lockedSide = "radiant";
                }
                else if (side == "dire")
                {
                    direSideVotes++;
                    if (direSideVotes >= 2 && direSideVotes >= radSideVotes + 1) lockedSide = "dire";
                }
            }
        }

        private bool IsAlreadyLocked(int heroId)
        {
            return radPicks.Locked.Contains(heroId) || direPicks.Locked.Contains(heroId) ||
                   radBans.Locked.Contains(heroId) || direBans.Locked.Contains(heroId);
        }

        public void UpdateHero(string bucketName, int heroId, double confidence, int maxCount, double instantConf)
        {
            if (heroId <= 0 || maxCount <= 0) return;
            lock (syncLock)
            {
                if (IsAlreadyLocked(heroId)) return;
                Bucket b = null;
                if (bucketName == "rp") b = radPicks;
                else if (bucketName == "dp") b = direPicks;
                else if (bucketName == "rb") b = radBans;
                else if (bucketName == "db") b = direBans;
                else return;

                if (b.Locked.Count >= maxCount) return;

                if (confidence >= instantConf)
                {
                    b.Locked.Add(heroId);
                    b.PendingVotes.Remove(heroId);
                    return;
                }
                int v;
                b.PendingVotes.TryGetValue(heroId, out v);
                v++;
                if (v >= 2)
                {
                    b.Locked.Add(heroId);
                    b.PendingVotes.Remove(heroId);
                }
                else
                {
                    b.PendingVotes[heroId] = v;
                }
            }
        }

        public CmScanResult BuildStableResult(string boundsLabel, Dictionary<int, int> radRoles, Dictionary<int, int> direRoles)
        {
            CmScanResult r = new CmScanResult();
            lock (syncLock)
            {
                r.RadPicks = new List<int>(radPicks.Locked);
                r.DirePicks = new List<int>(direPicks.Locked);
                r.RadBans = new List<int>(radBans.Locked);
                r.DireBans = new List<int>(direBans.Locked);
                r.DetectedSide = lockedSide;
            }
            r.RadRoles = radRoles != null ? new Dictionary<int, int>(radRoles) : new Dictionary<int, int>();
            r.DireRoles = direRoles != null ? new Dictionary<int, int>(direRoles) : new Dictionary<int, int>();
            r.BoundsLabel = boundsLabel;
            r.Signature = string.Join(",", r.RadPicks.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                          string.Join(",", r.DirePicks.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                          string.Join(",", r.RadBans.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                          string.Join(",", r.DireBans.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                          string.Join(",", ToRoleSig(r.RadRoles).ToArray()) + "|" +
                          string.Join(",", ToRoleSig(r.DireRoles).ToArray()) + "|" +
                          r.DetectedSide;
            return r;
        }

        private static List<string> ToRoleSig(Dictionary<int, int> roles)
        {
            List<int> keys = new List<int>(roles.Keys);
            keys.Sort();
            List<string> parts = new List<string>();
            foreach (int k in keys) parts.Add(k + ":" + roles[k]);
            return parts;
        }
    }

    public class GlobalHotkeyPoller : IDisposable
    {
        [DllImport("user32.dll")]
        private static extern short GetAsyncKeyState(int vKey);

        private const int VK_CONTROL = 0x11;
        private const int VK_MENU = 0x12;
        private const int VK_SHIFT = 0x10;
        private const int MOD_ALT = 0x0001;
        private const int MOD_CONTROL = 0x0002;
        private const int MOD_SHIFT = 0x0004;

        private readonly object lk = new object();
        private int targetMods = MOD_CONTROL;
        private int targetVk = 0x4C;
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
            if (targetVk <= 0 || !IsKeyDown(targetVk)) return false;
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
                try
                {
                    lock (lk)
                    {
                        if (!paused && !disposed)
                        {
                            bool down = IsComboDownNoLock();
                            if (down && !wasDown) fire = true;
                            wasDown = down;
                        }
                    }
                    if (fire && !disposed)
                    {
                        Action cb = HotkeyPressed;
                        if (cb != null && !disposed)
                        {
                            try { cb(); } catch { }
                        }
                    }
                }
                catch { }
                Thread.Sleep(20);
            }
        }

        public void Dispose()
        {
            disposed = true;
            HotkeyPressed = null;
            Thread t = pollThread;
            if (t != null && t != Thread.CurrentThread && t.IsAlive)
            {
                try { t.Join(200); } catch { }
            }
        }
    }
}
