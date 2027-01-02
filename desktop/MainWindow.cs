using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Shapes;
using System.Windows.Threading;
using System.Windows.Forms;

namespace KiruyhaDraft
{
    public static class Theme
    {
        public static SolidColorBrush Bg = B("#0E1013");
        public static SolidColorBrush Surface1 = B("#15181D");
        public static SolidColorBrush Surface2 = B("#1C2027");
        public static SolidColorBrush Surface3 = B("#242933");
        public static SolidColorBrush Border = B("#14EBEEF2");
        public static SolidColorBrush BorderStrong = B("#29EBEEF2");

        public static SolidColorBrush Text1 = B("#EBEDF0");
        public static SolidColorBrush Text2 = B("#9BA3AF");
        public static SolidColorBrush Text3 = B("#68717F");

        public static SolidColorBrush Accent = B("#D4A853");
        public static SolidColorBrush AccentDim = B("#24D4A853");
        public static SolidColorBrush AccentBorder = B("#70D4A853");
        public static SolidColorBrush Radiant = B("#5EA86D");
        public static SolidColorBrush RadiantDim = B("#245EA86D");
        public static SolidColorBrush RadiantBorder = B("#595EA86D");
        public static SolidColorBrush Dire = B("#C95C4E");
        public static SolidColorBrush DireDim = B("#24C95C4E");
        public static SolidColorBrush DireBorder = B("#59C95C4E");

        public static SolidColorBrush Str = B("#C76253");
        public static SolidColorBrush Agi = B("#5EA86D");
        public static SolidColorBrush Int = B("#5B93C9");
        public static SolidColorBrush All = B("#B8985A");

        public static SolidColorBrush Transparent = System.Windows.Media.Brushes.Transparent;
        public static System.Windows.Media.FontFamily Mono = new System.Windows.Media.FontFamily("Consolas");
        public static System.Windows.Media.FontFamily Sans = new System.Windows.Media.FontFamily("Segoe UI");
        public static LinearGradientBrush HeroScrim = LG(System.Windows.Media.Color.FromArgb(0, 10, 12, 14), System.Windows.Media.Color.FromArgb(235, 10, 12, 14), 90);
        public static LinearGradientBrush HeroSlotScrim = LG(System.Windows.Media.Color.FromArgb(0, 10, 12, 14), System.Windows.Media.Color.FromArgb(240, 10, 12, 14), 90);

        public static SolidColorBrush B(string hex)
        {
            SolidColorBrush b = (SolidColorBrush)new BrushConverter().ConvertFromString(hex);
            b.Freeze();
            return b;
        }

        public static LinearGradientBrush LG(System.Windows.Media.Color start, System.Windows.Media.Color end, double angle)
        {
            LinearGradientBrush g = new LinearGradientBrush(start, end, angle);
            g.Freeze();
            return g;
        }

        public static Style CreateDarkScrollBarStyle()
        {
            string sbXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ScrollBar'>" +
                "<Setter Property='Width' Value='7'/>" +
                "<Setter Property='MinWidth' Value='7'/>" +
                "<Setter Property='Background' Value='Transparent'/>" +
                "<Setter Property='Template'><Setter.Value>" +
                "<ControlTemplate TargetType='ScrollBar'>" +
                "<Grid Background='Transparent'>" +
                "<Track x:Name='PART_Track' IsDirectionReversed='True'>" +
                "<Track.Thumb><Thumb>" +
                "<Thumb.Template><ControlTemplate TargetType='Thumb'>" +
                "<Border Background='#242933' CornerRadius='3' Margin='1,0'/>" +
                "</ControlTemplate></Thumb.Template>" +
                "</Thumb></Track.Thumb>" +
                "</Track></Grid></ControlTemplate></Setter.Value></Setter></Style>";
            return (Style)System.Windows.Markup.XamlReader.Parse(sbXaml);
        }

        public static Style CreateDarkToolTipStyle()
        {
            string ttXaml =
                "<Style xmlns='http://schemas.microsoft.com/winfx/2006/xaml/presentation' " +
                "xmlns:x='http://schemas.microsoft.com/winfx/2006/xaml' TargetType='ToolTip'>" +
                "<Setter Property='Background' Value='#1C2027'/>" +
                "<Setter Property='Foreground' Value='#EBEDF0'/>" +
                "<Setter Property='BorderBrush' Value='#29EBEEF2'/>" +
                "<Setter Property='BorderThickness' Value='1'/>" +
                "<Setter Property='FontFamily' Value='Segoe UI'/>" +
                "<Setter Property='FontSize' Value='11.5'/>" +
                "<Setter Property='Padding' Value='10,6'/>" +
                "<Setter Property='HasDropShadow' Value='False'/>" +
                "<Setter Property='SnapsToDevicePixels' Value='True'/>" +
                "<Setter Property='UseLayoutRounding' Value='True'/>" +
                "<Setter Property='Template'><Setter.Value>" +
                "<ControlTemplate TargetType='ToolTip'>" +
                "<Grid Margin='4'>" +
                "<Border Background='{TemplateBinding Background}' " +
                "BorderBrush='{TemplateBinding BorderBrush}' " +
                "BorderThickness='{TemplateBinding BorderThickness}' " +
                "CornerRadius='6'>" +
                "<Border.Effect>" +
                "<DropShadowEffect Color='#000000' BlurRadius='8' ShadowDepth='2' Opacity='0.45'/>" +
                "</Border.Effect>" +
                "</Border>" +
                "<Border CornerRadius='6' Padding='{TemplateBinding Padding}'>" +
                "<ContentPresenter TextElement.Foreground='{TemplateBinding Foreground}' " +
                "TextElement.FontFamily='{TemplateBinding FontFamily}' " +
                "TextElement.FontSize='{TemplateBinding FontSize}'/>" +
                "</Border>" +
                "</Grid>" +
                "</ControlTemplate></Setter.Value></Setter></Style>";
            return (Style)System.Windows.Markup.XamlReader.Parse(ttXaml);
        }
    }

    public class ImageCache
    {
        private readonly object lk = new object();
        private Dictionary<string, BitmapSource> mem = new Dictionary<string, BitmapSource>();
        private HashSet<string> failed = new HashSet<string>();
        private HashSet<string> queued = new HashSet<string>();
        private Queue<KeyValuePair<string, string>> downloadQueue = new Queue<KeyValuePair<string, string>>();
        private int activeWorkers = 0;
        private const int MaxWorkers = 4;
        private string cacheDir;
        private Dispatcher dispatcher;
        public event Action<string, BitmapSource> ImageLoaded;

        public ImageCache(Dispatcher disp)
        {
            dispatcher = disp;
            cacheDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaDrafter", "imgcache");
            try { if (!Directory.Exists(cacheDir)) Directory.CreateDirectory(cacheDir); } catch { }
            try { ServicePointManager.DefaultConnectionLimit = 12; } catch { }
        }

        private string KeyToFile(string key)
        {
            string safe = key.Replace("/", "_").Replace("\\", "_").Replace(":", "_");
            return System.IO.Path.Combine(cacheDir, safe + ".png");
        }

        public BitmapSource GetHeroImage(HeroData hero, out string hdKeyOut)
        {
            hdKeyOut = hero != null ? ("hero_hd_" + hero.slug) : "";
            if (hero == null) return null;
            string hdKey = hdKeyOut;
            bool skipDisk = false;
            lock (lk)
            {
                BitmapSource src;
                if (mem.TryGetValue(hdKey, out src)) return src;
                skipDisk = failed.Contains(hdKey);
            }

            if (!skipDisk)
            {
                string diskHd = KeyToFile(hdKey);
                if (File.Exists(diskHd))
                {
                    BitmapSource loaded = LoadFromFile(diskHd);
                    if (loaded != null)
                    {
                        lock (lk) { mem[hdKey] = loaded; }
                        return loaded;
                    }
                    try { File.Delete(diskHd); } catch { }
                }
                QueueDownload(hdKey, hero.img);
            }

            // Immediately return embedded template portrait (works 100% offline!)
            string tplKey = "hero_tpl_" + hero.slug;
            lock (lk)
            {
                BitmapSource src;
                if (mem.TryGetValue(tplKey, out src)) return src;
            }
            byte[] bytes = EmbeddedAssets.GetBytes("templates/" + hero.slug + ".png");
            if (bytes != null)
            {
                BitmapSource loaded = LoadFromBytes(bytes);
                if (loaded != null)
                {
                    lock (lk) { mem[tplKey] = loaded; }
                    return loaded;
                }
            }
            return null;
        }

        public BitmapSource GetItemImage(ItemData item, out string keyOut)
        {
            keyOut = item != null ? ("item_" + item.key) : "";
            if (item == null) return null;
            string key = keyOut;
            lock (lk)
            {
                BitmapSource src;
                if (mem.TryGetValue(key, out src)) return src;
                if (failed.Contains(key)) return null;
            }
            string disk = KeyToFile(key);
            if (File.Exists(disk))
            {
                BitmapSource loaded = LoadFromFile(disk);
                if (loaded != null)
                {
                    lock (lk) { mem[key] = loaded; }
                    return loaded;
                }
                try { File.Delete(disk); } catch { }
            }
            QueueDownload(key, item.img);
            return null;
        }

        public BitmapSource GetUrlImage(string key, string url)
        {
            if (string.IsNullOrEmpty(key) || string.IsNullOrEmpty(url)) return null;
            lock (lk)
            {
                BitmapSource src;
                if (mem.TryGetValue(key, out src)) return src;
                if (failed.Contains(key)) return null;
            }
            string disk = KeyToFile(key);
            if (File.Exists(disk))
            {
                BitmapSource loaded = LoadFromFile(disk);
                if (loaded != null)
                {
                    lock (lk) { mem[key] = loaded; }
                    return loaded;
                }
                try { File.Delete(disk); } catch { }
            }
            QueueDownload(key, url);
            return null;
        }

        private void QueueDownload(string key, string url)
        {
            if (string.IsNullOrEmpty(url)) return;
            bool startWorker = false;
            lock (lk)
            {
                if (queued.Contains(key) || mem.ContainsKey(key) || failed.Contains(key)) return;
                queued.Add(key);
                downloadQueue.Enqueue(new KeyValuePair<string, string>(key, url));
                if (activeWorkers < MaxWorkers)
                {
                    activeWorkers++;
                    startWorker = true;
                }
            }
            if (startWorker)
            {
                Thread t = new Thread(WorkerLoop);
                t.IsBackground = true;
                t.Start();
            }
        }

        private void WorkerLoop()
        {
            while (true)
            {
                KeyValuePair<string, string> job;
                lock (lk)
                {
                    if (downloadQueue.Count == 0)
                    {
                        activeWorkers--;
                        return;
                    }
                    job = downloadQueue.Dequeue();
                }

                BitmapSource loadedBmp = null;
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(job.Value);
                    req.Proxy = null;
                    req.Timeout = 6000;
                    req.ReadWriteTimeout = 6000;
                    req.UserAgent = "DotaDrafter/1.0";
                    using (WebResponse resp = req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (MemoryStream ms = new MemoryStream())
                    {
                        if (rs != null)
                        {
                            rs.CopyTo(ms);
                            byte[] data = ms.ToArray();
                            if (data.Length > 200)
                            {
                                loadedBmp = LoadFromBytes(data);
                                if (loadedBmp != null)
                                {
                                    try { File.WriteAllBytes(KeyToFile(job.Key), data); } catch { }
                                }
                            }
                        }
                    }
                }
                catch { }

                lock (lk)
                {
                    queued.Remove(job.Key);
                    if (loadedBmp != null) mem[job.Key] = loadedBmp;
                    else failed.Add(job.Key);
                }

                if (loadedBmp != null && ImageLoaded != null)
                {
                    string k = job.Key;
                    BitmapSource b = loadedBmp;
                    try
                    {
                        if (dispatcher != null && !dispatcher.HasShutdownStarted && !dispatcher.HasShutdownFinished)
                        {
                            dispatcher.BeginInvoke(DispatcherPriority.Background, (Action)delegate
                            {
                                Action<string, BitmapSource> handler = ImageLoaded;
                                if (handler != null) handler(k, b);
                            });
                        }
                    }
                    catch { }
                }
            }
        }

        private static BitmapSource LoadFromBytes(byte[] data)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(data))
                {
                    BitmapImage bi = new BitmapImage();
                    bi.BeginInit();
                    bi.CacheOption = BitmapCacheOption.OnLoad;
                    bi.StreamSource = ms;
                    bi.EndInit();
                    bi.Freeze();
                    return bi;
                }
            }
            catch { return null; }
        }

        private static BitmapSource LoadFromFile(string path)
        {
            try { return LoadFromBytes(File.ReadAllBytes(path)); }
            catch { return null; }
        }

        public static BitmapSource BuildDotaLogoBitmap(int size)
        {
            try
            {
                byte[] pngBytes = EmbeddedAssets.GetBytes("assets/dotadrafter-logo.png");
                if (pngBytes != null && pngBytes.Length > 32)
                    return LoadFromBytes(pngBytes);
            }
            catch { }
            try
            {
                byte[] icoBytes = EmbeddedAssets.GetBytes("assets/dota.ico");
                if (icoBytes != null && icoBytes.Length > 22)
                {
                    // Extract the best PNG frame directly from the ICO container (lossless alpha cutout!)
                    int count = BitConverter.ToUInt16(icoBytes, 4);
                    int bestOff = -1, bestLen = 0, bestSz = -1;
                    for (int i = 0; i < count; i++)
                    {
                        int ent = 6 + i * 16;
                        int w = icoBytes[ent] == 0 ? 256 : icoBytes[ent];
                        int len = BitConverter.ToInt32(icoBytes, ent + 8);
                        int off = BitConverter.ToInt32(icoBytes, ent + 12);
                        if (off > 0 && len > 8 && off + len <= icoBytes.Length)
                        {
                            // Prefer PNG signature 89 50 4E 47
                            if (icoBytes[off] == 0x89 && icoBytes[off + 1] == 0x50)
                            {
                                if (w >= size && (bestSz < size || w < bestSz))
                                {
                                    bestSz = w; bestOff = off; bestLen = len;
                                }
                                else if (bestOff < 0 || (bestSz < size && w > bestSz))
                                {
                                    bestSz = w; bestOff = off; bestLen = len;
                                }
                            }
                        }
                    }
                    if (bestOff > 0)
                    {
                        byte[] png = new byte[bestLen];
                        Buffer.BlockCopy(icoBytes, bestOff, png, 0, bestLen);
                        return LoadFromBytes(png);
                    }
                }
            }
            catch { }
            return null;
        }
    }

    public class SavedState
    {
        public List<int> radiant = new List<int>();
        public List<int> dire = new List<int>();
        public Dictionary<string, int> radRoles = new Dictionary<string, int>();
        public Dictionary<string, int> direRoles = new Dictionary<string, int>();
        public List<int> myPool = new List<int>();
        public string mySide = "radiant";
        public string viewSide = "radiant";
        public bool poolOnly = false;
        public double overlayLeft = -1;
        public double overlayTop = -1;
        public double overlayWidth = 680;
        public string settingsUpdatedAt = "";
    }

    // ===== Floating War-Room Draft Overlay (always-on-top, draggable, never steals focus from Dota 2!) =====
    public class MiniOverlayWindow : Window
    {
        private StackPanel body;
        private TextBlock statusTb;
        private ImageCache imgCache;
        private DraftEngine engine;
        private Action onCloseRequest;
        private Action onBoundsChanged;
        private bool closing = false;

        public static void ClampToVirtualScreen(ref double left, ref double top, double width, double height, out bool valid)
        {
            valid = false;
            if (double.IsNaN(left) || double.IsInfinity(left) || double.IsNaN(top) || double.IsInfinity(top))
                return;
            double vLeft = SystemParameters.VirtualScreenLeft;
            double vTop = SystemParameters.VirtualScreenTop;
            double vW = SystemParameters.VirtualScreenWidth;
            double vH = SystemParameters.VirtualScreenHeight;
            if (double.IsNaN(vW) || double.IsInfinity(vW) || vW < 200) vW = SystemParameters.PrimaryScreenWidth;
            if (double.IsNaN(vH) || double.IsInfinity(vH) || vH < 200) vH = SystemParameters.PrimaryScreenHeight;
            if (double.IsNaN(vLeft) || double.IsInfinity(vLeft)) vLeft = 0;
            if (double.IsNaN(vTop) || double.IsInfinity(vTop)) vTop = 0;

            double w = (double.IsNaN(width) || double.IsInfinity(width) || width < 100) ? 680 : width;
            double h = (double.IsNaN(height) || double.IsInfinity(height) || height < 40) ? 140 : height;

            double maxLeft = vLeft + Math.Max(0, vW - Math.Min(w, vW));
            double maxTop = vTop + Math.Max(0, vH - Math.Min(h, vH));
            if (left < vLeft) left = vLeft;
            if (left > maxLeft) left = maxLeft;
            if (top < vTop) top = vTop;
            if (top > maxTop) top = maxTop;
            valid = true;
        }

        public MiniOverlayWindow(DraftEngine eng, ImageCache ic, Action onClose, Action onMoved, double savedLeft, double savedTop, double savedWidth)
        {
            engine = eng;
            imgCache = ic;
            onCloseRequest = onClose;
            onBoundsChanged = onMoved;

            Title = "DotaDrafter mini";
            Width = (!double.IsNaN(savedWidth) && !double.IsInfinity(savedWidth) && savedWidth >= 420 && savedWidth <= 1400) ? savedWidth : 680;
            SizeToContent = SizeToContent.Height;
            WindowStyle = WindowStyle.None;
            AllowsTransparency = true;
            Background = Theme.Transparent;
            Topmost = true;
            ShowInTaskbar = false;
            ShowActivated = false;
            ResizeMode = ResizeMode.NoResize;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;
            MainWindow.AttachFastDragHook(this);

            bool hasSavedPos = !(savedLeft == -1 && savedTop == -1) &&
                               !double.IsNaN(savedLeft) && !double.IsInfinity(savedLeft) &&
                               !double.IsNaN(savedTop) && !double.IsInfinity(savedTop);
            if (hasSavedPos)
            {
                double cl = savedLeft;
                double ct = savedTop;
                bool ok;
                ClampToVirtualScreen(ref cl, ref ct, Width, 140, out ok);
                if (ok)
                {
                    Left = cl;
                    Top = ct;
                }
                else
                {
                    Left = SystemParameters.WorkArea.Left + Math.Max(20, (SystemParameters.WorkArea.Width - Width) / 2.0);
                    Top = SystemParameters.WorkArea.Top + 76;
                }
            }
            else
            {
                Left = SystemParameters.WorkArea.Left + Math.Max(20, (SystemParameters.WorkArea.Width - Width) / 2.0);
                Top = SystemParameters.WorkArea.Top + 76;
            }

            Loaded += delegate
            {
                double cl = Left;
                double ct = Top;
                bool ok;
                ClampToVirtualScreen(ref cl, ref ct, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : 140, out ok);
                if (ok)
                {
                    if (Math.Abs(Left - cl) > 0.5) Left = cl;
                    if (Math.Abs(Top - ct) > 0.5) Top = ct;
                }
            };

            Border outer = new Border
            {
                Background = Theme.B("#EC15181D"),
                BorderBrush = Theme.BorderStrong,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Padding = new Thickness(14, 11, 14, 13)
            };
            outer.MouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (closing) return;
                if (e.ButtonState == MouseButtonState.Pressed)
                {
                    double prevL = Left;
                    double prevT = Top;
                    try { DragMove(); } catch { }
                    double cl = Left;
                    double ct = Top;
                    bool ok;
                    ClampToVirtualScreen(ref cl, ref ct, ActualWidth > 0 ? ActualWidth : Width, ActualHeight > 0 ? ActualHeight : 140, out ok);
                    if (ok)
                    {
                        if (Math.Abs(Left - cl) > 0.5) Left = cl;
                        if (Math.Abs(Top - ct) > 0.5) Top = ct;
                    }
                    if ((Math.Abs(Left - prevL) > 0.5 || Math.Abs(Top - prevT) > 0.5) && onBoundsChanged != null)
                        onBoundsChanged();
                }
            };

            StackPanel sp = new StackPanel();
            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            Border closeBtn = new Border
            {
                Width = 26,
                Height = 22,
                CornerRadius = new CornerRadius(5),
                Background = Theme.Transparent,
                Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(6, -2, -4, -2),
                ToolTip = "Закрыть оверлей"
            };
            TextBlock closeX = new TextBlock
            {
                Text = "×",
                FontSize = 15,
                Foreground = Theme.Text2,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center,
                Margin = new Thickness(0, -1, 0, 0)
            };
            closeBtn.Child = closeX;
            closeBtn.MouseEnter += delegate { closeBtn.Background = Theme.Surface3; closeX.Foreground = Theme.Text1; };
            closeBtn.MouseLeave += delegate { closeBtn.Background = Theme.Transparent; closeX.Foreground = Theme.Text2; };
            closeBtn.PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                if (closing) return;
                closing = true;
                if (onCloseRequest != null)
                    Dispatcher.BeginInvoke((Action)delegate { onCloseRequest(); });
            };
            DockPanel.SetDock(closeBtn, Dock.Right);
            hd.Children.Add(closeBtn);

            StackPanel left = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            BitmapSource logo = ImageCache.BuildDotaLogoBitmap(32);
            if (logo != null)
            {
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Source = logo, Width = 17, Height = 17, Margin = new Thickness(0, 0, 7, 0) };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                left.Children.Add(im);
            }
            StackPanel ovTitleStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 10, 0) };
            ovTitleStack.Children.Add(new TextBlock { Text = "DotaDrafter", FontSize = 12.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, LineHeight = 14 });
            ovTitleStack.Children.Add(new TextBlock { Text = "version " + MainWindow.AppVersion, FontSize = 8.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, Margin = new Thickness(0, 0, 0, 0) });
            left.Children.Add(ovTitleStack);
            statusTb = new TextBlock { Text = "", FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center };
            left.Children.Add(statusTb);
            hd.Children.Add(left);
            sp.Children.Add(hd);

            body = new StackPanel();
            sp.Children.Add(body);
            outer.Child = sp;
            Content = outer;
        }

        public void UpdateStatus(string text, bool scanning)
        {
            statusTb.Text = text;
            statusTb.Foreground = scanning ? Theme.Radiant : Theme.Text3;
        }

        private class CounterDisplayRow
        {
            public CounterEntry Entry;
            public bool IsMine;
        }

        private Border BuildOverlaySectionHeader(string text, SolidColorBrush color, string rightText)
        {
            Border wrap = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Padding = new Thickness(0, 7, 0, 0),
                Margin = new Thickness(0, 8, 0, 6)
            };
            DockPanel dp = new DockPanel();
            if (!string.IsNullOrEmpty(rightText))
            {
                TextBlock rt = new TextBlock
                {
                    Text = rightText,
                    FontSize = 9.5,
                    FontFamily = Theme.Sans,
                    Foreground = Theme.Text3,
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right
                };
                DockPanel.SetDock(rt, Dock.Right);
                dp.Children.Add(rt);
            }
            dp.Children.Add(new TextBlock
            {
                Text = text,
                FontSize = 9.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = color
            });
            wrap.Child = dp;
            return wrap;
        }

        private Border MakeOverlayMiniHero(HeroData h)
        {
            Border b = new Border
            {
                Width = 28,
                Height = 17,
                CornerRadius = new CornerRadius(3),
                ClipToBounds = true,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                Background = Theme.Bg,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (h != null)
            {
                string hk;
                BitmapSource hbs = imgCache.GetHeroImage(h, out hk);
                if (hbs != null)
                {
                    System.Windows.Controls.Image im = new System.Windows.Controls.Image { Source = hbs, Stretch = Stretch.UniformToFill };
                    RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.Linear);
                    b.Child = im;
                }
            }
            return b;
        }

        private StackPanel BuildTeamDraftBlock(string label, SolidColorBrush sideColor, SolidColorBrush sideBorder, SolidColorBrush sideDim, List<HeroData> heroes, PositionInfo posInfo, bool isMine, bool alignRight)
        {
            StackPanel block = new StackPanel();
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
            TextBlock cnt = new TextBlock { Text = heroes.Count + "/5", FontFamily = Theme.Mono, FontSize = 9.5, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center };
            DockPanel.SetDock(cnt, alignRight ? Dock.Left : Dock.Right);
            head.Children.Add(cnt);

            StackPanel titleSp = new StackPanel
            {
                Orientation = System.Windows.Controls.Orientation.Horizontal,
                HorizontalAlignment = alignRight ? System.Windows.HorizontalAlignment.Right : System.Windows.HorizontalAlignment.Left,
                VerticalAlignment = VerticalAlignment.Center
            };
            if (!alignRight)
            {
                titleSp.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(2), Background = sideColor, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
                titleSp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
                if (isMine)
                {
                    Border mb = new Border { Background = sideDim, BorderBrush = sideBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Padding = new Thickness(4, 0, 4, 0), Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    mb.Child = new TextBlock { Text = "Моя", FontSize = 9, FontWeight = FontWeights.Medium, Foreground = sideColor };
                    titleSp.Children.Add(mb);
                }
            }
            else
            {
                if (isMine)
                {
                    Border mb = new Border { Background = sideDim, BorderBrush = sideBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(3), Padding = new Thickness(4, 0, 4, 0), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
                    mb.Child = new TextBlock { Text = "Моя", FontSize = 9, FontWeight = FontWeights.Medium, Foreground = sideColor };
                    titleSp.Children.Add(mb);
                }
                titleSp.Children.Add(new TextBlock { Text = label, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
                titleSp.Children.Add(new Border { Width = 7, Height = 7, CornerRadius = new CornerRadius(2), Background = sideColor, Margin = new Thickness(5, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center });
            }
            head.Children.Add(titleSp);
            block.Children.Add(head);

            Grid slots = new Grid();
            for (int i = 0; i < 5; i++) slots.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            for (int i = 0; i < 5; i++)
            {
                Border slot = new Border
                {
                    Height = 36,
                    Margin = new Thickness(i == 0 ? 0 : 4, 0, 0, 0),
                    CornerRadius = new CornerRadius(4),
                    BorderThickness = new Thickness(1),
                    ClipToBounds = true
                };
                if (i < heroes.Count)
                {
                    HeroData h = heroes[i];
                    int pos = i < posInfo.Assignment.Count ? posInfo.Assignment[i] : 0;
                    bool verified = i < posInfo.Sources.Count && posInfo.Sources[i] == "verified";
                    slot.Background = Theme.Surface2;
                    slot.BorderBrush = sideBorder;

                    Grid sg = new Grid();
                    string hk;
                    BitmapSource hbs = imgCache.GetHeroImage(h, out hk);
                    if (hbs != null)
                    {
                        System.Windows.Controls.Image him = new System.Windows.Controls.Image { Source = hbs, Stretch = Stretch.UniformToFill };
                        RenderOptions.SetBitmapScalingMode(him, BitmapScalingMode.Linear);
                        sg.Children.Add(him);
                    }
                    Border scrim = new Border
                    {
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Padding = new Thickness(1, 5, 1, 1),
                        Background = Theme.HeroScrim
                    };
                    scrim.Child = new TextBlock { Text = h.name, FontSize = 7.5, Foreground = Theme.Text1, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis };
                    sg.Children.Add(scrim);

                    if (pos >= 1 && pos <= 5)
                    {
                        Border rb = new Border
                        {
                            MinWidth = 13,
                            Height = 13,
                            Padding = new Thickness(2, 0, 2, 0),
                            CornerRadius = new CornerRadius(3),
                            Background = Theme.B("#DE0E1013"),
                            BorderBrush = verified ? Theme.AccentBorder : Theme.Border,
                            BorderThickness = new Thickness(1),
                            HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                            VerticalAlignment = VerticalAlignment.Top,
                            Margin = new Thickness(2, 2, 0, 0)
                        };
                        rb.Child = new TextBlock { Text = pos.ToString(), FontSize = 8, FontFamily = Theme.Mono, Foreground = verified ? Theme.Accent : Theme.Text2, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                        sg.Children.Add(rb);
                    }
                    slot.Child = sg;
                }
                else
                {
                    slot.Background = Theme.B("#AA0E1013");
                    slot.BorderBrush = Theme.Border;
                    slot.Child = new TextBlock { Text = "–", FontSize = 10, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
                }
                Grid.SetColumn(slot, i);
                slots.Children.Add(slot);
            }
            block.Children.Add(slots);
            return block;
        }

        private Border BuildStrengthWeaknessCard(string title, SolidColorBrush sideColor, TeamAnalysis ta)
        {
            Border card = new Border
            {
                Background = Theme.B("#B80E1013"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(9, 7, 9, 8)
            };
            StackPanel sp = new StackPanel();

            StackPanel hd = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 5) };
            hd.Children.Add(new Border { Width = 6, Height = 6, CornerRadius = new CornerRadius(2), Background = sideColor, Margin = new Thickness(0, 0, 5, 0), VerticalAlignment = VerticalAlignment.Center });
            hd.Children.Add(new TextBlock { Text = title, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
            sp.Children.Add(hd);

            if (ta.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Нет героев.", FontSize = 9.5, Foreground = Theme.Text3 });
                card.Child = sp;
                return card;
            }

            Func<string, int> lRank = l => l == "high" ? 0 : (l == "mid" ? 1 : 2);
            List<InsightItem> topS = ta.Strengths.OrderBy(x => lRank(x.Level)).Take(2).ToList();
            List<InsightItem> topW = ta.Weaknesses.OrderBy(x => lRank(x.Level)).Take(2).ToList();

            Grid swGrid = new Grid();
            swGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            swGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            swGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel sCol = new StackPanel();
            sCol.Children.Add(new TextBlock { Text = "Сильные", FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = Theme.Radiant, Margin = new Thickness(0, 0, 0, 3) });
            if (topS.Count == 0)
                sCol.Children.Add(new TextBlock { Text = "Мало данных", FontSize = 9.5, Foreground = Theme.Text3 });
            else
                foreach (InsightItem it in topS)
                {
                    StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 3) };
                    rp.Children.Add(new Ellipse { Width = 4.5, Height = 4.5, Fill = Theme.Radiant, Margin = new Thickness(0, 4, 5, 0), VerticalAlignment = VerticalAlignment.Top });
                    rp.Children.Add(new TextBlock { Text = it.Title, FontSize = 9.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 128 });
                    sCol.Children.Add(rp);
                }
            Grid.SetColumn(sCol, 0);
            swGrid.Children.Add(sCol);

            StackPanel wCol = new StackPanel();
            wCol.Children.Add(new TextBlock { Text = "Слабые", FontSize = 9, FontWeight = FontWeights.SemiBold, Foreground = Theme.Dire, Margin = new Thickness(0, 0, 0, 3) });
            if (topW.Count == 0)
                wCol.Children.Add(new TextBlock { Text = "Без пробелов", FontSize = 9.5, Foreground = Theme.Text3 });
            else
                foreach (InsightItem it in topW)
                {
                    StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 3) };
                    rp.Children.Add(new Ellipse { Width = 4.5, Height = 4.5, Fill = Theme.Dire, Margin = new Thickness(0, 4, 5, 0), VerticalAlignment = VerticalAlignment.Top });
                    rp.Children.Add(new TextBlock { Text = it.Title, FontSize = 9.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 128 });
                    wCol.Children.Add(rp);
                }
            Grid.SetColumn(wCol, 2);
            swGrid.Children.Add(wCol);

            sp.Children.Add(swGrid);
            card.Child = sp;
            return card;
        }

        public void UpdateContent(MatchupAnalysis mu, List<HeroData> radHeroes, List<HeroData> direHeroes, LastPickAdvice lp, RecommendationSet recs, string targetSide, bool isLastPick, bool poolFiltered, string hotkeyLabel)
        {
            body.Children.Clear();
            bool hasRad = mu.Radiant.Count > 0;
            bool hasDire = mu.Dire.Count > 0;
            bool anyHero = hasRad || hasDire;
            bool bothTeams = hasRad && hasDire;

            TeamAnalysis own = targetSide == "radiant" ? mu.Radiant : mu.Dire;
            string sideName = targetSide == "radiant" ? "Свет" : "Тьма";

            // 1. Both Teams Draft Arena + Center Win-Prob & Verdict
            Grid arena = new Grid { Margin = new Thickness(0, 0, 0, 8) };
            arena.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            arena.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(168) });
            arena.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            StackPanel radBlock = BuildTeamDraftBlock("Свет", Theme.Radiant, Theme.RadiantBorder, Theme.RadiantDim, radHeroes, mu.Radiant.PosInfo, targetSide == "radiant", false);
            Grid.SetColumn(radBlock, 0);
            arena.Children.Add(radBlock);

            Border vc = new Border
            {
                Background = Theme.B("#CC0E1013"),
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(9, 6, 9, 6),
                Margin = new Thickness(10, 0, 10, 0),
                VerticalAlignment = VerticalAlignment.Bottom
            };
            StackPanel vcSp = new StackPanel();
            Grid probRow = new Grid { Margin = new Thickness(0, 0, 0, 3) };
            probRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            probRow.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            probRow.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            probRow.Children.Add(new TextBlock { Text = string.Format("{0:0.0}%", mu.RadWinProb), FontFamily = Theme.Mono, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Radiant });
            TextBlock dp = new TextBlock { Text = string.Format("{0:0.0}%", mu.DireWinProb), FontFamily = Theme.Mono, FontSize = 11.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Dire };
            Grid.SetColumn(dp, 2);
            probRow.Children.Add(dp);
            vcSp.Children.Add(probRow);

            double barW = 128.0;
            Grid bar = new Grid { Height = 5, Margin = new Thickness(0, 0, 0, 4) };
            bar.Children.Add(new Border { Background = Theme.Dire, CornerRadius = new CornerRadius(2.5) });
            bar.Children.Add(new Border { Background = Theme.Radiant, CornerRadius = new CornerRadius(2.5, 0, 0, 2.5), HorizontalAlignment = System.Windows.HorizontalAlignment.Left, Width = Math.Max(0, Math.Min(barW, barW * (mu.RadWinProb / 100.0))) });
            bar.Children.Add(new Border { Width = 1.5, Background = Theme.Bg, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            vcSp.Children.Add(bar);

            SolidColorBrush vBrush = mu.Edge >= 4.5 ? Theme.Radiant : (mu.Edge <= -4.5 ? Theme.Dire : Theme.Text2);
            string vTxt;
            if (!anyHero) vTxt = "Нажмите " + hotkeyLabel;
            else if (!bothTeams) vTxt = "Неполный драфт";
            else if (mu.Edge >= 4.5) vTxt = "Перевес Света";
            else if (mu.Edge >= 1.6) vTxt = "Чуть лучше Свет";
            else if (mu.Edge <= -4.5) vTxt = "Перевес Тьмы";
            else if (mu.Edge <= -1.6) vTxt = "Чуть лучше Тьма";
            else vTxt = "Равный драфт";
            vcSp.Children.Add(new TextBlock { Text = vTxt, FontSize = 9.5, Foreground = vBrush, TextAlignment = TextAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis });
            vc.Child = vcSp;
            Grid.SetColumn(vc, 1);
            arena.Children.Add(vc);

            StackPanel direBlock = BuildTeamDraftBlock("Тьма", Theme.Dire, Theme.DireBorder, Theme.DireDim, direHeroes, mu.Dire.PosInfo, targetSide == "dire", true);
            Grid.SetColumn(direBlock, 2);
            arena.Children.Add(direBlock);

            body.Children.Add(arena);

            if (!anyHero)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "Нажмите " + hotkeyLabel + " во время пиков в Dota 2 — оверлей автоматически покажет оба драфта, контрпики, ластпик и сильные/слабые стороны.",
                    FontSize = 11,
                    Foreground = Theme.Text3,
                    TextWrapping = TextWrapping.Wrap,
                    TextAlignment = TextAlignment.Center,
                    Margin = new Thickness(10, 6, 10, 4)
                });
                return;
            }

            // 2. Compact timing peaks bar (single slim row)
            if (bothTeams)
            {
                Grid tGrid = new Grid { Margin = new Thickness(0, 0, 0, 2) };
                tGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                tGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
                tGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                tGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(6) });
                tGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                string[] tLbls = new string[] { "0–20 мин", "20–35 мин", "35+ мин" };
                double[] rVals = new double[] { mu.Radiant.EarlyTiming, mu.Radiant.MidTiming, mu.Radiant.LateTiming };
                double[] dVals = new double[] { mu.Dire.EarlyTiming, mu.Dire.MidTiming, mu.Dire.LateTiming };

                for (int i = 0; i < 3; i++)
                {
                    double diff = rVals[i] - dVals[i];
                    SolidColorBrush rCol = diff >= 4 ? Theme.Radiant : Theme.Text2;
                    SolidColorBrush dCol = diff <= -4 ? Theme.Dire : Theme.Text2;
                    SolidColorBrush lineCol = diff >= 4 ? Theme.Radiant : (diff <= -4 ? Theme.Dire : Theme.Border);

                    Border tb = new Border
                    {
                        Background = Theme.B("#B80E1013"),
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(5),
                        Padding = new Thickness(8, 4, 8, 3)
                    };
                    StackPanel tsp = new StackPanel();
                    DockPanel td = new DockPanel();
                    TextBlock nums = new TextBlock { FontFamily = Theme.Mono, FontSize = 10.5, FontWeight = FontWeights.SemiBold, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
                    nums.Inlines.Add(new System.Windows.Documents.Run(rVals[i].ToString("0")) { Foreground = rCol });
                    nums.Inlines.Add(new System.Windows.Documents.Run(" / ") { Foreground = Theme.Text3 });
                    nums.Inlines.Add(new System.Windows.Documents.Run(dVals[i].ToString("0")) { Foreground = dCol });
                    DockPanel.SetDock(nums, Dock.Right);
                    td.Children.Add(nums);
                    td.Children.Add(new TextBlock { Text = tLbls[i], FontSize = 9.5, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
                    tsp.Children.Add(td);
                    tsp.Children.Add(new Border { Height = 2, CornerRadius = new CornerRadius(1), Background = lineCol, Margin = new Thickness(0, 3, 0, 0) });
                    tb.Child = tsp;
                    Grid.SetColumn(tb, i * 2);
                    tGrid.Children.Add(tb);
                }
                body.Children.Add(tGrid);
            }

            // 3. Proposed Last-Picks / Draft Recommendations (3 cards side-by-side)
            List<HeroRecommendation> heroPicks = null;
            string pickHeader = null;
            SolidColorBrush pickColor = Theme.Accent;
            if (isLastPick && lp != null && lp.Top.Count > 0)
            {
                heroPicks = lp.Top;
                pickHeader = "ЛАСТПИК • " + lp.RoleMeta.Label.ToUpperInvariant() + (poolFiltered ? " • ПУЛ" : "");
                pickColor = Theme.Accent;
            }
            else if (own.Count < 5 && recs != null && recs.Good.Count > 0)
            {
                heroPicks = recs.Good.Take(3).ToList();
                pickHeader = "РЕКОМЕНДАЦИИ • " + sideName.ToUpperInvariant() + (poolFiltered ? " • ПУЛ" : "");
                pickColor = targetSide == "radiant" ? Theme.Radiant : Theme.Dire;
            }

            if (heroPicks != null && heroPicks.Count > 0)
            {
                body.Children.Add(BuildOverlaySectionHeader(pickHeader, pickColor, "для " + (targetSide == "radiant" ? "Света" : "Тьмы")));
                Grid pGrid = new Grid();
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                for (int i = 0; i < heroPicks.Count && i < 3; i++)
                {
                    HeroRecommendation r = heroPicks[i];
                    bool primary = isLastPick && i == 0;
                    Border card = new Border
                    {
                        Background = primary ? Theme.B("#DD1C2027") : Theme.B("#CC0E1013"),
                        BorderBrush = primary ? Theme.AccentBorder : Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(7),
                        Padding = new Thickness(7, 6, 7, 6)
                    };
                    StackPanel csp = new StackPanel();
                    DockPanel topR = new DockPanel { Margin = new Thickness(0, 0, 0, 4) };
                    SolidColorBrush scBrush = r.Score >= 0 ? Theme.Radiant : Theme.Dire;
                    TextBlock sc = new TextBlock { Text = (r.Score > 0 ? "+" : "") + r.Score.ToString("0.0"), FontFamily = Theme.Mono, FontSize = 10.5, FontWeight = FontWeights.SemiBold, Foreground = scBrush, VerticalAlignment = VerticalAlignment.Top };
                    DockPanel.SetDock(sc, Dock.Right);
                    topR.Children.Add(sc);

                    Border ib = new Border { Width = 44, Height = 26, CornerRadius = new CornerRadius(4), ClipToBounds = true, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
                    string hk;
                    BitmapSource hbs = imgCache.GetHeroImage(r.Hero, out hk);
                    if (hbs != null)
                    {
                        System.Windows.Controls.Image him = new System.Windows.Controls.Image { Source = hbs, Stretch = Stretch.UniformToFill };
                        RenderOptions.SetBitmapScalingMode(him, BitmapScalingMode.Linear);
                        ib.Child = him;
                    }
                    DockPanel.SetDock(ib, Dock.Left);
                    topR.Children.Add(ib);

                    StackPanel nameSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                    nameSp.Children.Add(new TextBlock { Text = (i + 1) + ". " + r.Hero.name, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, TextTrimming = TextTrimming.CharacterEllipsis });
                    int showPos = r.Profile.pos.FirstOrDefault(p => own.PosInfo.Missing.Contains(p));
                    if (showPos < 1 && r.Profile.pos.Count > 0) showPos = r.Profile.pos[0];
                    string metaTxt = !isLastPick && showPos >= 1 ? engine.GetPosLabel(showPos) : string.Format("WR {0:0.0}%", r.Wr);
                    nameSp.Children.Add(new TextBlock { Text = metaTxt, FontSize = 9, Foreground = Theme.Text3 });
                    topR.Children.Add(nameSp);
                    csp.Children.Add(topR);

                    string reasonTxt = r.GoodReasons.Count > 0
                        ? r.GoodReasons[0].Text
                        : (isLastPick && lp != null ? ("Хорошая посадка на роль " + lp.RoleMeta.Label.ToLowerInvariant()) : "Нейтральная посадка в драфт");
                    csp.Children.Add(new TextBlock { Text = reasonTxt, FontSize = 9.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxHeight = 28, TextTrimming = TextTrimming.CharacterEllipsis });
                    card.Child = csp;
                    Grid.SetColumn(card, i * 2);
                    pGrid.Children.Add(card);
                }
                body.Children.Add(pGrid);
            }

            // 4. Active Counterpicks (2-column grid, up to 4 strongest)
            if (bothTeams)
            {
                List<CounterDisplayRow> allCounters = new List<CounterDisplayRow>();
                bool mineRad = targetSide == "radiant";
                foreach (CounterEntry c in mu.RadCounters) allCounters.Add(new CounterDisplayRow { Entry = c, IsMine = mineRad });
                foreach (CounterEntry c in mu.DireCounters) allCounters.Add(new CounterDisplayRow { Entry = c, IsMine = !mineRad });
                List<CounterDisplayRow> topCounters = allCounters.OrderByDescending(x => x.Entry.w).Take(4).ToList();

                body.Children.Add(BuildOverlaySectionHeader("КОНТРПИКИ", Theme.Text2, allCounters.Count.ToString()));
                if (topCounters.Count == 0)
                {
                    body.Children.Add(new TextBlock { Text = "Явных контрпиков в текущем драфте пока нет.", FontSize = 10, Foreground = Theme.Text3, Margin = new Thickness(2, 0, 0, 2) });
                }
                else
                {
                    Grid cGrid = new Grid();
                    cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(7) });
                    cGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                    int rows = (topCounters.Count + 1) / 2;
                    for (int r = 0; r < rows; r++) cGrid.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });

                    for (int i = 0; i < topCounters.Count; i++)
                    {
                        CounterDisplayRow cr = topCounters[i];
                        CounterEntry ce = cr.Entry;
                        HeroData fH, tH;
                        engine.HeroByName.TryGetValue(ce.from, out fH);
                        engine.HeroByName.TryGetValue(ce.to, out tH);

                        Border row = new Border
                        {
                            Background = Theme.B("#B80E1013"),
                            BorderBrush = Theme.Border,
                            BorderThickness = new Thickness(1),
                            CornerRadius = new CornerRadius(6),
                            Padding = new Thickness(7, 5, 7, 5),
                            Margin = new Thickness(0, 0, 0, (i / 2 < rows - 1) ? 5 : 0)
                        };
                        StackPanel rsp = new StackPanel();
                        StackPanel topR = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                        topR.Children.Add(MakeOverlayMiniHero(fH));
                        topR.Children.Add(new TextBlock { Text = "→", FontSize = 9.5, Foreground = Theme.Text3, Margin = new Thickness(4, 0, 4, 0), VerticalAlignment = VerticalAlignment.Center });
                        topR.Children.Add(MakeOverlayMiniHero(tH));
                        TextBlock names = new TextBlock { FontSize = 10, FontWeight = FontWeights.Medium, Margin = new Thickness(6, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 225 };
                        names.Inlines.Add(new System.Windows.Documents.Run(ce.from) { Foreground = cr.IsMine ? Theme.Radiant : Theme.Dire });
                        names.Inlines.Add(new System.Windows.Documents.Run(" → " + ce.to) { Foreground = Theme.Text1 });
                        topR.Children.Add(names);
                        rsp.Children.Add(topR);
                        rsp.Children.Add(new TextBlock { Text = ce.reason, FontSize = 9.2, Foreground = Theme.Text3, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
                        row.Child = rsp;
                        Grid.SetRow(row, i / 2);
                        Grid.SetColumn(row, (i % 2) * 2);
                        if (topCounters.Count == 1) Grid.SetColumnSpan(row, 3);
                        cGrid.Children.Add(row);
                    }
                    body.Children.Add(cGrid);
                }
            }

            // 5. Strengths & Weaknesses (both teams side-by-side)
            body.Children.Add(BuildOverlaySectionHeader("СИЛЬНЫЕ И СЛАБЫЕ СТОРОНЫ", Theme.Text2, ""));
            Grid swTeams = new Grid();
            swTeams.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            swTeams.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(8) });
            swTeams.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border rSW = BuildStrengthWeaknessCard("Свет", Theme.Radiant, mu.Radiant);
            Grid.SetColumn(rSW, 0);
            swTeams.Children.Add(rSW);

            Border dSW = BuildStrengthWeaknessCard("Тьма", Theme.Dire, mu.Dire);
            Grid.SetColumn(dSW, 2);
            swTeams.Children.Add(dSW);

            body.Children.Add(swTeams);
        }
    }

    public class MainWindow : Window
    {
        [DllImport("dwmapi.dll")]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attr, ref int attrValue, int attrSize);

        // Suppresses redundant GDI background erases inside the client area while keeping
        // the native Windows dark title bar (WM_NCPAINT / DWM frame) completely untouched.
        public static void AttachFastDragHook(Window win)
        {
            const int WM_ERASEBKGND = 0x0014;

            win.SourceInitialized += delegate
            {
                try
                {
                    IntPtr hwnd = new WindowInteropHelper(win).Handle;
                    HwndSource src = HwndSource.FromHwnd(hwnd);
                    if (src == null) return;
                    src.AddHook(delegate(IntPtr h, int msg, IntPtr wp, IntPtr lp, ref bool handled)
                    {
                        if (msg == WM_ERASEBKGND)
                        {
                            handled = true;
                            return new IntPtr(1);
                        }
                        return IntPtr.Zero;
                    });
                }
                catch { }
            };
        }

        public const string AppVersion = "1.5.1";
        private const int ScanDurationSeconds = 130;
        private const int CmScanDurationSeconds = 360;

        private string baseDir;
        private string calPath;
        private string statePath;
        private CalibrationConfig cal;
        private DraftEngine engine;
        private HeroMatcher matcher;
        private ImageCache imgCache;
        private Grid rootGrid;
        private CaptainsModeView cmView;
        private MatchAnalyzerView ruinerView;
        private bool cmDemoActive = false;
        private bool ruinerActive = false;
        private GlobalHotkeyPoller hotkeyPoller;
        private DispatcherTimer scanTimer;
        private DispatcherTimer uiTick;
        private DispatcherTimer toastTimer;
        private DateTime scanUntilUtc = DateTime.MinValue;
        private int scanBusy = 0;
        private int scanGen = 0;
        private string lastScanSig = "";
        private string lastCmScanSig = "";
        private string lastBoundsLabel = "";
        private SlotStabilizer stabilizer = new SlotStabilizer();
        private CmSlotStabilizer cmStabilizer = new CmSlotStabilizer();
        private MiniOverlayWindow overlayWin;
        private bool listeningHotkey = false;
        private NotifyIcon tray;
        private bool ownsTrayIcon = false;
        private bool forceExit = false;
        private bool isClosing = false;
        private bool cleanedUp = false;
        private Action matchupUpdatedHandler;
        private Action hotkeyPressedHandler;

        // App state
        private List<int> radiantIds = new List<int>();
        private List<int> direIds = new List<int>();
        private Dictionary<int, int> radRoles = new Dictionary<int, int>();
        private Dictionary<int, int> direRoles = new Dictionary<int, int>();
        private HashSet<int> manualRadRoles = new HashSet<int>();
        private HashSet<int> manualDireRoles = new HashSet<int>();
        private HashSet<int> myPool = new HashSet<int>();
        private bool poolOnly = false;
        private string mySide = "radiant";
        private double overlayLeft = -1;
        private double overlayTop = -1;
        private double overlayWidth = 680;
        private string settingsUpdatedAt = "";
        private string lastSavedSettingsSig = "";
        private bool manualSideLock = false;
        private int radEmptyRole = 0;
        private int direEmptyRole = 0;
        private string activeTarget = "radiant"; // radiant | dire
        private string activeTab = "overview";   // overview | recommend | strengths | items
        private string viewSide = "radiant";     // radiant | dire
        private int roleFilter = 0;              // 0 = all, 1..5
        private int lastPickRoleOverride = 0;
        private string lastPickRoleSide = "";
        private string attrFilter = "all";       // all | str | agi | int | uni
        private string searchQuery = "";

        // Core UI refs
        private Border hotkeyBtn;
        private Ellipse hotkeyDot;
        private TextBlock hotkeyText;
        private Border discordBtn;
        private Ellipse discordDot;
        private TextBlock discordText;
        private System.Windows.Controls.Button feedbackBtn;
        private DiscordSession discordSession;
        private DispatcherTimer cloudPushTimer;
        private string lastCloudSettingsSig = "";
        private System.Windows.Controls.Button overlayToggleBtn;
        private System.Windows.Controls.Button updateBtn;
        private ReleaseInfo pendingUpdate;
        private bool updatingNow = false;
        private System.Windows.Controls.Button myRadBtn;
        private System.Windows.Controls.Button myDireBtn;
        private Grid radiantSlotsGrid;
        private Grid direSlotsGrid;
        private TextBlock radMetaText;
        private TextBlock direMetaText;
        private TextBlock radProbText;
        private TextBlock direProbText;
        private Border tugFill;
        private TextBlock verdictTitle;
        private TextBlock verdictNote;
        private Border lastPickContainer;
        private StackPanel lastPickHost;
        private System.Windows.Controls.Button targetRadBtn;
        private System.Windows.Controls.Button targetDireBtn;
        private System.Windows.Controls.TextBox searchBox;
        private TextBlock searchPlaceholder;
        private Dictionary<string, System.Windows.Controls.Button> attrBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private UniformGrid heroGrid;
        private ScrollViewer pageScroll;
        private ScrollViewer gridScroll;
        private string lastGridSig = "";
        private bool gridRenderedOnce = false;
        private string lastRenderedTab = "";
        private Dictionary<string, System.Windows.Controls.Button> tabBtns = new Dictionary<string, System.Windows.Controls.Button>();
        private Dictionary<string, Border> tabUnderlines = new Dictionary<string, Border>();
        private StackPanel sideSwitchWrap;
        private System.Windows.Controls.Button sideRadBtn;
        private System.Windows.Controls.Button sideDireBtn;
        private StackPanel tabContent;
        private Border toastBorder;
        private TextBlock toastText;

        private Dictionary<string, List<System.Windows.Controls.Image>> activeImgBindings = new Dictionary<string, List<System.Windows.Controls.Image>>();
        private Dictionary<string, List<System.Windows.Controls.Image>> heroGridImgBindings = new Dictionary<string, List<System.Windows.Controls.Image>>();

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
            if (isClosing || string.IsNullOrEmpty(key)) return;
            if (key.StartsWith("discord_av_", StringComparison.Ordinal))
            {
                UpdateDiscordButtonUI();
                return;
            }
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

        private static bool IsFinite(double v)
        {
            return !double.IsNaN(v) && !double.IsInfinity(v);
        }

        private static bool IsDescendantOf(DependencyObject src, DependencyObject target)
        {
            DependencyObject cur = src;
            while (cur != null)
            {
                if (cur == target) return true;
                try
                {
                    if (cur is Visual) cur = VisualTreeHelper.GetParent(cur);
                    else cur = LogicalTreeHelper.GetParent(cur);
                }
                catch { return false; }
            }
            return false;
        }

        public MainWindow(string dir)
        {
            baseDir = dir;
            string appDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaDrafter");
            try { if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir); } catch { }
            calPath = CalibrationConfig.GetConfigPath(baseDir);
            statePath = System.IO.Path.Combine(appDir, "state.json");
            cal = CalibrationConfig.Load(calPath, System.IO.Path.Combine(baseDir, "calibration.json"));

            engine = new DraftEngine(baseDir);
            matchupUpdatedHandler = delegate
            {
                if (isClosing) return;
                try
                {
                    Dispatcher d = Dispatcher;
                    if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                    d.BeginInvoke((Action)delegate
                    {
                        if (!isClosing) RefreshAnalysisAndArena();
                    });
                }
                catch { }
            };
            engine.MatchupCacheUpdated += matchupUpdatedHandler;

            matcher = new HeroMatcher();
            matcher.LoadTemplates(engine.Heroes, System.IO.Path.Combine(baseDir, "templates"));

            imgCache = new ImageCache(Dispatcher);
            imgCache.ImageLoaded += ApplyLoadedImage;

            LoadState();
            lastSavedSettingsSig = ComputeCloudSettingsSig();
            discordSession = CloudSyncService.LoadSession();
            lastCloudSettingsSig = lastSavedSettingsSig;
            ConfigureWindow();
            BuildStyles();
            BuildLayout();
            InitTrayAndTimers();

            RenderAll();
            SyncDraftMatchups();
            CheckForAppUpdates(false);
            if (discordSession != null && CloudSyncService.IsCloudApiConfigured())
            {
                PullCloudSettings(false, null);
            }
        }

        private void ConfigureWindow()
        {
            Title = "DotaDrafter";
            Rect wa = SystemParameters.WorkArea;
            double maxW = Math.Max(480, wa.Width - 16);
            double maxH = Math.Max(360, wa.Height - 16);
            MinWidth = Math.Min(980, maxW);
            MinHeight = Math.Min(640, maxH);
            Width = Math.Min(1420, maxW);
            Height = Math.Min(880, maxH);
            Left = wa.Left + Math.Max(0, (wa.Width - Width) / 2.0);
            Top = wa.Top + Math.Max(0, (wa.Height - Height) / 2.0);
            Background = Theme.Bg;
            Foreground = Theme.Text1;
            FontFamily = Theme.Sans;
            WindowStartupLocation = WindowStartupLocation.Manual;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            BitmapSource iconBmp = ImageCache.BuildDotaLogoBitmap(64);
            if (iconBmp != null) Icon = iconBmp;

            SourceInitialized += delegate
            {
                try
                {
                    IntPtr hwnd = new WindowInteropHelper(this).Handle;
                    int dark = 1;
                    DwmSetWindowAttribute(hwnd, 20, ref dark, sizeof(int));
                    DwmSetWindowAttribute(hwnd, 19, ref dark, sizeof(int));
                }
                catch { }
            };
            AttachFastDragHook(this);

            PreviewKeyDown += OnWindowPreviewKeyDown;
            PreviewMouseLeftButtonDown += delegate(object s, MouseButtonEventArgs e)
            {
                if (listeningHotkey && hotkeyBtn != null && !IsDescendantOf(e.OriginalSource as DependencyObject, hotkeyBtn))
                    CancelHotkeyListening();
            };
            Deactivated += delegate { CancelHotkeyListening(); };
            Closing += delegate
            {
                isClosing = true;
                Cleanup();
            };
            Closed += delegate
            {
                Environment.Exit(0);
            };
        }

        private void BuildStyles()
        {
            Resources.Add(typeof(System.Windows.Controls.Primitives.ScrollBar), Theme.CreateDarkScrollBarStyle());
        }

        private void SafeTrayInvoke(Action action)
        {
            if (isClosing || action == null) return;
            try
            {
                Dispatcher d = Dispatcher;
                if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                d.BeginInvoke((Action)delegate
                {
                    if (isClosing) return;
                    try { action(); } catch { }
                });
            }
            catch { }
        }

        private void InitTrayAndTimers()
        {
            scanTimer = new DispatcherTimer();
            scanTimer.Interval = TimeSpan.FromMilliseconds(2000);
            scanTimer.Tick += delegate
            {
                if (isClosing) return;
                if (hotkeyBtn != null && !string.IsNullOrEmpty(lastBoundsLabel))
                {
                    hotkeyBtn.ToolTip = "Нажмите, чтобы изменить клавишу • " + lastBoundsLabel;
                }
                if (overlayWin != null)
                {
                    int rLeft = GetRemainingSeconds();
                    overlayWin.UpdateStatus(rLeft > 0 ? string.Format("{0}:{1:D2}", rLeft / 60, rLeft % 60) : cal.HotkeyLabel, rLeft > 0);
                }
                int rem = GetRemainingSeconds();
                UpdateHotkeyButtonUI();
                if (rem <= 0)
                {
                    scanTimer.Stop();
                    if (tray != null) tray.Text = "DotaDrafter";
                    ShowToast("Сканирование завершено");
                    return;
                }
                TriggerScanAsync();
            };

            // Update countdown every second cleanly while scanning
            uiTick = new DispatcherTimer();
            uiTick.Interval = TimeSpan.FromSeconds(1);
            uiTick.Tick += delegate
            {
                if (isClosing) return;
                if (GetRemainingSeconds() > 0 || (scanTimer != null && scanTimer.IsEnabled))
                    UpdateHotkeyButtonUI();
            };
            uiTick.Start();

            toastTimer = new DispatcherTimer();
            toastTimer.Interval = TimeSpan.FromMilliseconds(2400);
            toastTimer.Tick += delegate
            {
                toastTimer.Stop();
                if (toastBorder != null) toastBorder.Visibility = Visibility.Collapsed;
            };

            cloudPushTimer = new DispatcherTimer();
            cloudPushTimer.Interval = TimeSpan.FromSeconds(3);
            cloudPushTimer.Tick += delegate
            {
                cloudPushTimer.Stop();
                if (isClosing) return;
                if (discordSession != null && CloudSyncService.IsCloudApiConfigured())
                {
                    string sig = ComputeCloudSettingsSig();
                    if (sig != lastCloudSettingsSig)
                    {
                        PushCloudSettings(false, null);
                    }
                }
            };

            hotkeyPoller = new GlobalHotkeyPoller();
            hotkeyPoller.SetHotkey(cal.HotkeyMods, cal.HotkeyVk);
            hotkeyPressedHandler = delegate
            {
                if (isClosing) return;
                try
                {
                    Dispatcher d = Dispatcher;
                    if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                    d.BeginInvoke((Action)delegate
                    {
                        if (!isClosing) StartTimedScan();
                    });
                }
                catch { }
            };
            hotkeyPoller.HotkeyPressed += hotkeyPressedHandler;

            tray = new NotifyIcon();
            try
            {
                using (Stream s = EmbeddedAssets.OpenStream("assets/dota.ico"))
                {
                    if (s != null) { tray.Icon = new Icon(s); ownsTrayIcon = true; }
                    else tray.Icon = SystemIcons.Application;
                }
            }
            catch { tray.Icon = SystemIcons.Application; }
            tray.Text = "DotaDrafter";
            tray.Visible = true;
            System.Windows.Forms.ContextMenu cm = new System.Windows.Forms.ContextMenu();
            cm.MenuItems.Add("Открыть DotaDrafter", delegate
            {
                SafeTrayInvoke(delegate { Show(); WindowState = WindowState.Normal; Activate(); });
            });
            cm.MenuItems.Add("Запустить скан (All Pick 2:10 / CM 6:00)", delegate
            {
                SafeTrayInvoke(delegate { StartTimedScan(); });
            });
            cm.MenuItems.Add("Проверить обновления", delegate
            {
                SafeTrayInvoke(delegate { CheckForAppUpdates(true); });
            });
            cm.MenuItems.Add("Выход", delegate
            {
                if (isClosing) return;
                forceExit = true;
                SafeTrayInvoke(delegate { Close(); });
            });
            tray.ContextMenu = cm;
            tray.DoubleClick += delegate
            {
                SafeTrayInvoke(delegate { Show(); WindowState = WindowState.Normal; Activate(); });
            };
        }

        public void Cleanup()
        {
            isClosing = true;
            if (cleanedUp) return;
            cleanedUp = true;

            try { if (engine != null && matchupUpdatedHandler != null) engine.MatchupCacheUpdated -= matchupUpdatedHandler; } catch { }
            try { if (imgCache != null) imgCache.ImageLoaded -= ApplyLoadedImage; } catch { }
            try { if (hotkeyPoller != null && hotkeyPressedHandler != null) hotkeyPoller.HotkeyPressed -= hotkeyPressedHandler; } catch { }

            try { if (cmView != null) { cmView.DisposeTimers(); cmView = null; } } catch { }
            try
            {
                MiniOverlayWindow ow = overlayWin;
                overlayWin = null;
                if (ow != null) ow.Close();
            }
            catch { }
            try { if (scanTimer != null) scanTimer.Stop(); } catch { }
            try { if (uiTick != null) uiTick.Stop(); } catch { }
            try { if (toastTimer != null) toastTimer.Stop(); } catch { }
            try { if (cloudPushTimer != null) cloudPushTimer.Stop(); } catch { }
            try { if (hotkeyPoller != null) hotkeyPoller.Dispose(); } catch { }
            try
            {
                if (tray != null)
                {
                    tray.Visible = false;
                    try
                    {
                        Icon ic = tray.Icon;
                        tray.Icon = null;
                        if (ownsTrayIcon && ic != null) ic.Dispose();
                    }
                    catch { }
                    try
                    {
                        System.Windows.Forms.ContextMenu cm = tray.ContextMenu;
                        tray.ContextMenu = null;
                        if (cm != null) cm.Dispose();
                    }
                    catch { }
                    tray.Dispose();
                    tray = null;
                }
            }
            catch { }
            if (!forceExit) { /* allow full exit on window close */ }
        }

        private void CheckForAppUpdates(bool manual)
        {
            if (updatingNow) return;
            AppUpdater.CheckForUpdatesAsync(AppVersion, delegate(ReleaseInfo info, string err)
            {
                Dispatcher.BeginInvoke((Action)delegate
                {
                    if (info != null)
                    {
                        pendingUpdate = info;
                        if (updateBtn != null)
                        {
                            updateBtn.Content = "Обновить → " + info.TagName;
                            string tip = "Доступна новая версия " + info.TagName + " (клик — скачать и перезапустить)";
                            if (!string.IsNullOrEmpty(info.Notes)) tip += "\n\n" + info.Notes;
                            updateBtn.ToolTip = tip;
                            updateBtn.Visibility = Visibility.Visible;
                        }
                        ShowToast("Доступно обновление: " + info.TagName);
                    }
                    else if (manual)
                    {
                        if (!string.IsNullOrEmpty(err)) ShowToast("Не удалось проверить обновления");
                        else ShowToast("У вас последняя версия (" + AppVersion + ")");
                    }
                });
            });
        }

        private void ApplyPendingUpdate()
        {
            if (pendingUpdate == null || updatingNow) return;
            updatingNow = true;
            if (updateBtn != null)
            {
                updateBtn.IsEnabled = false;
                updateBtn.Content = "Загрузка...";
            }
            ShowToast("Скачивание " + pendingUpdate.TagName + "...");
            AppUpdater.DownloadAndApplyAsync(
                pendingUpdate,
                delegate(string err)
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        updatingNow = false;
                        if (updateBtn != null)
                        {
                            updateBtn.IsEnabled = true;
                            updateBtn.Content = "Обновить → " + pendingUpdate.TagName;
                        }
                        ShowToast("Ошибка обновления: " + err);
                    });
                },
                delegate
                {
                    Dispatcher.BeginInvoke((Action)delegate
                    {
                        forceExit = true;
                        Cleanup();
                        Environment.Exit(0);
                    });
                });
        }

        private void UpdateOverlayButtonUI(bool active)
        {
            if (overlayToggleBtn == null) return;
            overlayToggleBtn.Background = active ? Theme.AccentDim : Theme.Transparent;
            overlayToggleBtn.BorderBrush = active ? Theme.Accent : Theme.Border;
            overlayToggleBtn.Foreground = active ? Theme.Accent : Theme.Text2;
        }

        private void CloseOverlay()
        {
            MiniOverlayWindow ow = overlayWin;
            overlayWin = null;
            UpdateOverlayButtonUI(false);
            if (ow != null)
            {
                try { ow.Close(); } catch { }
            }
        }

        private void ToggleOverlay()
        {
            CancelHotkeyListening();
            if (overlayWin == null)
            {
                MiniOverlayWindow created = new MiniOverlayWindow(
                    engine,
                    imgCache,
                    CloseOverlay,
                    delegate
                    {
                        if (overlayWin != null)
                        {
                            double nl = overlayWin.Left;
                            double nt = overlayWin.Top;
                            double nw = overlayWin.Width;
                            bool ok;
                            MiniOverlayWindow.ClampToVirtualScreen(ref nl, ref nt, overlayWin.ActualWidth > 0 ? overlayWin.ActualWidth : nw, overlayWin.ActualHeight > 0 ? overlayWin.ActualHeight : 140, out ok);
                            if (!ok) return;
                            if (Math.Abs(nl - overlayWin.Left) > 0.5) overlayWin.Left = nl;
                            if (Math.Abs(nt - overlayWin.Top) > 0.5) overlayWin.Top = nt;
                            if (Math.Abs(nl - overlayLeft) > 0.5 || Math.Abs(nt - overlayTop) > 0.5 || Math.Abs(nw - overlayWidth) > 0.5)
                            {
                                overlayLeft = nl;
                                overlayTop = nt;
                                overlayWidth = nw;
                                SaveState(true);
                            }
                        }
                    },
                    overlayLeft,
                    overlayTop,
                    overlayWidth);
                overlayWin = created;
                created.Closed += delegate
                {
                    if (overlayWin == created)
                    {
                        overlayWin = null;
                        UpdateOverlayButtonUI(false);
                    }
                };
                created.Show();
                UpdateOverlayButtonUI(true);
                RefreshOverlay();
                ShowToast("Оверлей включён (можно перетаскивать мышкой)");
            }
            else
            {
                CloseOverlay();
            }
        }

        private bool TryResolveLastPickSide(out string lpSide, out bool bothFour)
        {
            int rc = radiantIds.Count, dc = direIds.Count;
            bothFour = false;
            if (rc == 4 && dc == 4) { lpSide = viewSide; bothFour = true; return true; }
            if (rc == 4 && dc == 5) { lpSide = "radiant"; return true; }
            if (rc == 5 && dc == 4) { lpSide = "dire"; return true; }
            if (rc == 4 && dc < 4 && mySide == "radiant") { lpSide = "radiant"; return true; }
            if (dc == 4 && rc < 4 && mySide == "dire") { lpSide = "dire"; return true; }
            lpSide = mySide;
            return false;
        }

        private void RefreshOverlay()
        {
            if (overlayWin == null) return;
            int rem = GetRemainingSeconds();
            overlayWin.UpdateStatus(rem > 0 ? string.Format("{0}:{1:D2}", rem / 60, rem % 60) : cal.HotkeyLabel, rem > 0);
            List<HeroData> rad = GetTeamHeroes("radiant");
            List<HeroData> dire = GetTeamHeroes("dire");
            MatchupAnalysis mu = engine.AnalyzeMatchup(rad, dire, radRoles, direRoles);

            string lpSide;
            bool bothFour;
            bool isLp = TryResolveLastPickSide(out lpSide, out bothFour);
            string side = isLp ? lpSide : mySide;
            string opp = side == "radiant" ? "dire" : "radiant";
            List<HeroData> ally = GetTeamHeroes(side);
            List<HeroData> enemy = GetTeamHeroes(opp);
            Dictionary<int, int> aRoles = side == "radiant" ? radRoles : direRoles;
            bool usePool = poolOnly && myPool.Count > 0;
            HashSet<int> pf = usePool ? myPool : null;
            int emptyRole = side == "radiant" ? radEmptyRole : direEmptyRole;
            int lpOverride = (lastPickRoleSide == side) ? lastPickRoleOverride : 0;
            LastPickAdvice lp = isLp ? engine.GetLastPickAdvice(ally, enemy, aRoles, lpOverride, pf, emptyRole) : null;
            RecommendationSet recs = (!isLp && ally.Count < 5 && (ally.Count + enemy.Count) > 0)
                ? engine.RecommendHeroes(ally, enemy, 0, aRoles, false, 3, pf)
                : null;
            overlayWin.UpdateContent(mu, rad, dire, lp, recs, side, isLp, usePool, cal.HotkeyLabel);
        }

        private int GetRemainingSeconds()
        {
            double left = (scanUntilUtc - DateTime.UtcNow).TotalSeconds;
            return left > 0 ? (int)Math.Ceiling(left) : 0;
        }

        private void StartTimedScan()
        {
            if (isClosing) return;
            // Ignore hotkey while a scan session is already running (do not reset the timer)
            if (GetRemainingSeconds() > 0) return;
            bool isCm = cmDemoActive;
            int duration = isCm ? CmScanDurationSeconds : ScanDurationSeconds;
            if (!isCm && radiantIds.Count == 0 && direIds.Count == 0) stabilizer.Reset();
            scanUntilUtc = DateTime.UtcNow.AddSeconds(duration);
            scanTimer.Stop();
            scanTimer.Start();
            UpdateHotkeyButtonUI();
            if (isCm)
            {
                if (tray != null) tray.Text = "DotaDrafter — скан CM (6:00)";
                ShowToast("Скан Captains Mode запущен на 6 мин (пики и баны, раз в 2 сек)");
            }
            else
            {
                if (tray != null) tray.Text = "DotaDrafter — сканирование (2:10)";
                ShowToast("Сканирование запущено на 2 мин 10 сек (раз в 2 сек)");
            }
            TriggerScanAsync();
        }

        private void TriggerScanAsync()
        {
            if (isClosing || matcher.Count == 0) return;
            if (Interlocked.CompareExchange(ref scanBusy, 1, 0) != 0) return;
            CalibrationConfig cSnap = cal;
            bool isCm = cmDemoActive;
            int gen = Thread.VolatileRead(ref scanGen);
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    if (gen != Thread.VolatileRead(ref scanGen) || isClosing) return;
                    if (isCm)
                    {
                        CmScanResult csr = RunCmScanCore(cSnap);
                        if (gen != Thread.VolatileRead(ref scanGen) || isClosing) return;
                        int totalFound = csr != null ? ((csr.RadPicks != null ? csr.RadPicks.Count : 0) + (csr.DirePicks != null ? csr.DirePicks.Count : 0) + (csr.RadBans != null ? csr.RadBans.Count : 0) + (csr.DireBans != null ? csr.DireBans.Count : 0)) : 0;
                        if (csr != null && (totalFound > 0 || !string.IsNullOrEmpty(csr.DetectedSide)) && csr.Signature != lastCmScanSig)
                        {
                            try
                            {
                                Dispatcher d = Dispatcher;
                                if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                                d.BeginInvoke((Action)delegate
                                {
                                    if (gen != Thread.VolatileRead(ref scanGen) || isClosing || !cmDemoActive) return;
                                    if (csr.Signature == lastCmScanSig) return;
                                    lastCmScanSig = csr.Signature;
                                    if (cmView != null) cmView.ApplyScanResult(csr, manualSideLock);
                                    List<int> allIds = new List<int>();
                                    if (csr.RadPicks != null) allIds.AddRange(csr.RadPicks);
                                    if (csr.DirePicks != null) allIds.AddRange(csr.DirePicks);
                                    if (allIds.Count > 0) engine.SyncMatchupsAsync(allIds);
                                    ShowToast(string.Format("CM скан: Свет {0}/5 (баны {1}/7) • Тьма {2}/5 (баны {3}/7)",
                                        csr.RadPicks != null ? csr.RadPicks.Count : 0,
                                        csr.RadBans != null ? csr.RadBans.Count : 0,
                                        csr.DirePicks != null ? csr.DirePicks.Count : 0,
                                        csr.DireBans != null ? csr.DireBans.Count : 0));
                                });
                            }
                            catch { }
                        }
                        return;
                    }

                    ScanResult sr = RunScanCore(cSnap);
                    if (gen != Thread.VolatileRead(ref scanGen) || isClosing) return;
                    int srCount = sr != null ? ((sr.RadiantIds != null ? sr.RadiantIds.Count : 0) + (sr.DireIds != null ? sr.DireIds.Count : 0)) : 0;
                    if (sr != null && (srCount > 0 || !string.IsNullOrEmpty(sr.DetectedSide)) && sr.Signature != lastScanSig)
                    {
                        try
                        {
                            Dispatcher d = Dispatcher;
                            if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                            d.BeginInvoke((Action)delegate
                            {
                                if (gen != Thread.VolatileRead(ref scanGen) || isClosing || cmDemoActive) return;
                                if (sr.Signature == lastScanSig) return;
                                lastScanSig = sr.Signature;

                                HashSet<int> seen = new HashSet<int>();
                                List<int> newRad = new List<int>();
                                if (sr.RadiantIds != null)
                                {
                                    foreach (int id in sr.RadiantIds)
                                    {
                                        if (newRad.Count >= 5) break;
                                        if (engine.HeroById.ContainsKey(id) && seen.Add(id)) newRad.Add(id);
                                    }
                                }
                                List<int> newDire = new List<int>();
                                if (sr.DireIds != null)
                                {
                                    foreach (int id in sr.DireIds)
                                    {
                                        if (newDire.Count >= 5) break;
                                        if (engine.HeroById.ContainsKey(id) && seen.Add(id)) newDire.Add(id);
                                    }
                                }

                                HashSet<int> radSet = new HashSet<int>(newRad);
                                HashSet<int> direSet = new HashSet<int>(newDire);
                                Dictionary<int, int> mergedRadRoles = new Dictionary<int, int>();
                                if (sr.RadRoles != null)
                                {
                                    foreach (var kv in sr.RadRoles)
                                        if (radSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) mergedRadRoles[kv.Key] = kv.Value;
                                }
                                HashSet<int> keepManualRad = new HashSet<int>();
                                foreach (int hid in manualRadRoles)
                                {
                                    int manualRole;
                                    if (radSet.Contains(hid) && radRoles.TryGetValue(hid, out manualRole) && manualRole >= 1 && manualRole <= 5)
                                    {
                                        mergedRadRoles[hid] = manualRole;
                                        keepManualRad.Add(hid);
                                    }
                                }
                                manualRadRoles = keepManualRad;

                                Dictionary<int, int> mergedDireRoles = new Dictionary<int, int>();
                                if (sr.DireRoles != null)
                                {
                                    foreach (var kv in sr.DireRoles)
                                        if (direSet.Contains(kv.Key) && kv.Value >= 1 && kv.Value <= 5) mergedDireRoles[kv.Key] = kv.Value;
                                }
                                HashSet<int> keepManualDire = new HashSet<int>();
                                foreach (int hid in manualDireRoles)
                                {
                                    int manualRole;
                                    if (direSet.Contains(hid) && direRoles.TryGetValue(hid, out manualRole) && manualRole >= 1 && manualRole <= 5)
                                    {
                                        mergedDireRoles[hid] = manualRole;
                                        keepManualDire.Add(hid);
                                    }
                                }
                                manualDireRoles = keepManualDire;

                                radiantIds = newRad;
                                direIds = newDire;
                                radRoles = mergedRadRoles;
                                direRoles = mergedDireRoles;
                                radEmptyRole = sr.RadEmptyRole;
                                direEmptyRole = sr.DireEmptyRole;
                                bool sideAutoChanged = false;
                                if (!manualSideLock && (sr.DetectedSide == "radiant" || sr.DetectedSide == "dire") && sr.DetectedSide != mySide)
                                {
                                    mySide = sr.DetectedSide;
                                    viewSide = sr.DetectedSide;
                                    sideAutoChanged = true;
                                    if (cmView != null) cmView.SyncMySide(mySide);
                                }
                                SaveState();
                                RenderAll();
                                SyncDraftMatchups();
                                int rc = radRoles.Count + direRoles.Count;
                                string sideSuffix = sideAutoChanged ? (" • Вы: " + (mySide == "radiant" ? "Свет" : "Тьма")) : "";
                                string emptyRoleNote = "";
                                int myEmpty = mySide == "radiant" ? radEmptyRole : direEmptyRole;
                                if ((mySide == "radiant" ? radiantIds.Count : direIds.Count) == 4 && myEmpty >= 1 && myEmpty <= 5)
                                    emptyRoleNote = " • Ластпик: " + engine.GetPosLabel(myEmpty);
                                ShowToast((rc > 0
                                    ? string.Format("С экрана: Свет {0}/5 • Тьма {1}/5 • Ролей: {2}", radiantIds.Count, direIds.Count, rc)
                                    : string.Format("С экрана: Свет {0}/5 • Тьма {1}/5", radiantIds.Count, direIds.Count)) + sideSuffix + emptyRoleNote);
                            });
                        }
                        catch { }
                    }
                }
                catch { }
                finally
                {
                    Interlocked.Exchange(ref scanBusy, 0);
                }
            });
        }

        private ScanResult RunScanCore(CalibrationConfig cSnap)
        {
            CaptureBoundsInfo bi = DotaWindowHelper.GetCaptureBounds(cSnap);
            string bLabel = string.Format("{0} ({1}×{2})", bi.Source == "dota2" ? "окно Dota 2" : "экран", bi.Rect.Width, bi.Rect.Height);

            HashSet<int> used = new HashSet<int>();
            int[] foundHero = new int[10];
            double[] foundConf = new double[10];
            bool[] foundMask = new bool[10];

            using (Bitmap rStrip = ScreenCapture.CaptureTeamRegion(cSnap, bi, true, 0.0, 1.0))
            using (Bitmap dStrip = ScreenCapture.CaptureTeamRegion(cSnap, bi, false, 0.0, 1.0))
            {
                Bitmap[] rSlots = ScreenCapture.SplitFiveSlots(rStrip, cSnap.SlotGap);
                Bitmap[] dSlots = ScreenCapture.SplitFiveSlots(dStrip, cSnap.SlotGap);
                for (int i = 0; i < 5; i++)
                {
                    SlotMatch m = matcher.MatchSlot(rSlots[i], used, cSnap.MinConf);
                    if (m.HeroId > 0) { used.Add(m.HeroId); foundHero[i] = m.HeroId; foundConf[i] = m.Confidence; foundMask[i] = true; }
                    rSlots[i].Dispose();
                }
                for (int i = 0; i < 5; i++)
                {
                    SlotMatch m = matcher.MatchSlot(dSlots[i], used, cSnap.MinConf);
                    if (m.HeroId > 0) { used.Add(m.HeroId); foundHero[5 + i] = m.HeroId; foundConf[5 + i] = m.Confidence; foundMask[5 + i] = true; }
                    dSlots[i].Dispose();
                }
            }

            int[] ocr = new int[10];
            string detectedSide = "";
            if (used.Count > 0 || bi.Source == "dota2")
            {
                Bitmap[] roleStrips = new Bitmap[10];
                try
                {
                    using (Bitmap rr = ScreenCapture.CaptureTeamRegion(cSnap, bi, true, 1.0, 1.05))
                    using (Bitmap dr = ScreenCapture.CaptureTeamRegion(cSnap, bi, false, 1.0, 1.05))
                    {
                        Bitmap[] rRS = ScreenCapture.SplitFiveSlots(rr, cSnap.SlotGap);
                        Bitmap[] dRS = ScreenCapture.SplitFiveSlots(dr, cSnap.SlotGap);
                        // Capture ALL 10 slots so empty last-pick slot role and local player nickname are ALWAYS read!
                        for (int i = 0; i < 5; i++) roleStrips[i] = rRS[i];
                        for (int i = 0; i < 5; i++) roleStrips[5 + i] = dRS[i];
                    }
                    int localSlot;
                    detectedSide = LocalPlayerTeamDetector.DetectSide(roleStrips, out localSlot);
                    ocr = RoleOcrReader.ReadRolesFromStrips(roleStrips);
                }
                catch { }
                finally
                {
                    for (int i = 0; i < 10; i++) if (roleStrips[i] != null) roleStrips[i].Dispose();
                }
            }

            // Anti-flicker update (locks confident heroes, roles including empty slots, and detected team side)
            stabilizer.UpdateDetectedSide(detectedSide);
            for (int i = 0; i < 10; i++)
            {
                stabilizer.UpdateSlot(i, foundHero[i], foundConf[i], ocr[i]);
            }
            lastBoundsLabel = bLabel;
            return stabilizer.BuildStableResult(bLabel);
        }

        private CmScanResult RunCmScanCore(CalibrationConfig cSnap)
        {
            CaptureBoundsInfo bi = DotaWindowHelper.GetCaptureBounds(cSnap);
            string bLabel = string.Format("{0} ({1}×{2})", bi.Source == "dota2" ? "окно Dota 2" : "экран", bi.Rect.Width, bi.Rect.Height);

            HashSet<int> usedTop = new HashSet<int>();
            int[] topHero = new int[10];
            double[] topConf = new double[10];
            int[] ocr = new int[10];
            string detectedSide = "";

            // 1. Top bar picks + OCR roles + local team detection (same proven path as All Pick)
            using (Bitmap rStrip = ScreenCapture.CaptureTeamRegion(cSnap, bi, true, 0.0, 1.0))
            using (Bitmap dStrip = ScreenCapture.CaptureTeamRegion(cSnap, bi, false, 0.0, 1.0))
            {
                Bitmap[] rSlots = ScreenCapture.SplitFiveSlots(rStrip, cSnap.SlotGap);
                Bitmap[] dSlots = ScreenCapture.SplitFiveSlots(dStrip, cSnap.SlotGap);
                for (int i = 0; i < 5; i++)
                {
                    SlotMatch m = matcher.MatchSlot(rSlots[i], usedTop, cSnap.MinConf);
                    if (m.HeroId > 0) { usedTop.Add(m.HeroId); topHero[i] = m.HeroId; topConf[i] = m.Confidence; }
                    rSlots[i].Dispose();
                }
                for (int i = 0; i < 5; i++)
                {
                    SlotMatch m = matcher.MatchSlot(dSlots[i], usedTop, cSnap.MinConf);
                    if (m.HeroId > 0) { usedTop.Add(m.HeroId); topHero[5 + i] = m.HeroId; topConf[5 + i] = m.Confidence; }
                    dSlots[i].Dispose();
                }
            }

            if (usedTop.Count > 0 || bi.Source == "dota2")
            {
                Bitmap[] roleStrips = new Bitmap[10];
                try
                {
                    using (Bitmap rr = ScreenCapture.CaptureTeamRegion(cSnap, bi, true, 1.0, 1.05))
                    using (Bitmap dr = ScreenCapture.CaptureTeamRegion(cSnap, bi, false, 1.0, 1.05))
                    {
                        Bitmap[] rRS = ScreenCapture.SplitFiveSlots(rr, cSnap.SlotGap);
                        Bitmap[] dRS = ScreenCapture.SplitFiveSlots(dr, cSnap.SlotGap);
                        for (int i = 0; i < 5; i++) roleStrips[i] = rRS[i];
                        for (int i = 0; i < 5; i++) roleStrips[5 + i] = dRS[i];
                    }
                    int localSlot;
                    detectedSide = LocalPlayerTeamDetector.DetectSide(roleStrips, out localSlot);
                    ocr = RoleOcrReader.ReadRolesFromStrips(roleStrips);
                }
                catch { }
                finally
                {
                    for (int i = 0; i < 10; i++) if (roleStrips[i] != null) roleStrips[i].Dispose();
                }
            }

            Dictionary<int, int> rRoles = new Dictionary<int, int>();
            Dictionary<int, int> dRoles = new Dictionary<int, int>();
            cmStabilizer.UpdateDetectedSide(detectedSide);
            for (int i = 0; i < 5; i++)
            {
                if (topHero[i] > 0)
                {
                    cmStabilizer.UpdateHero("rp", topHero[i], topConf[i], 5, 66.0);
                    if (ocr[i] >= 1 && ocr[i] <= 5) rRoles[topHero[i]] = ocr[i];
                }
            }
            for (int i = 5; i < 10; i++)
            {
                if (topHero[i] > 0)
                {
                    cmStabilizer.UpdateHero("dp", topHero[i], topConf[i], 5, 66.0);
                    if (ocr[i] >= 1 && ocr[i] <= 5) dRoles[topHero[i]] = ocr[i];
                }
            }

            // 2. Vertical #CaptainsModePicksBans panel (10 picks + 14 desaturated/red-X bans)
            try
            {
                using (Bitmap panel = CaptainsModeScanner.CapturePanel(bi))
                {
                    CmPanelRawResult raw = CaptainsModeScanner.ScanPanel(panel, matcher, usedTop, cSnap.MinConf, 0.62);
                    foreach (SlotMatch m in raw.RadPicks) cmStabilizer.UpdateHero("rp", m.HeroId, m.Confidence, 5, 68.0);
                    foreach (SlotMatch m in raw.DirePicks) cmStabilizer.UpdateHero("dp", m.HeroId, m.Confidence, 5, 68.0);
                    foreach (SlotMatch m in raw.RadBans) cmStabilizer.UpdateHero("rb", m.HeroId, m.Confidence, 7, 72.0);
                    foreach (SlotMatch m in raw.DireBans) cmStabilizer.UpdateHero("db", m.HeroId, m.Confidence, 7, 72.0);
                }
            }
            catch { }

            lastBoundsLabel = bLabel;
            return cmStabilizer.BuildStableResult(bLabel, rRoles, dRoles);
        }

        private void CancelHotkeyListening()
        {
            if (!listeningHotkey) return;
            listeningHotkey = false;
            if (hotkeyPoller != null) hotkeyPoller.SetPaused(false);
            if (hotkeyBtn != null) hotkeyBtn.BorderBrush = Theme.Border;
            if (hotkeyText != null) hotkeyText.Foreground = Theme.Text2;
            UpdateHotkeyButtonUI();
        }

        private void OnWindowPreviewKeyDown(object sender, System.Windows.Input.KeyEventArgs e)
        {
            if (!listeningHotkey) return;
            e.Handled = true;

            Key key = (e.Key == Key.System) ? e.SystemKey : e.Key;
            if (key == Key.LeftCtrl || key == Key.RightCtrl || key == Key.LeftAlt || key == Key.RightAlt ||
                key == Key.LeftShift || key == Key.RightShift || key == Key.LWin || key == Key.RWin)
                return;

            ModifierKeys mk = Keyboard.Modifiers;
            if (key == Key.Escape)
            {
                if ((mk & ModifierKeys.Control) != 0)
                {
                    ShowToast("Ctrl+Esc открывает меню Пуск — выберите другое сочетание");
                    return;
                }
                CancelHotkeyListening();
                return;
            }

            int mods = 0;
            List<string> parts = new List<string>();
            if ((mk & ModifierKeys.Control) != 0) { mods |= 0x0002; parts.Add("Ctrl"); }
            if ((mk & ModifierKeys.Alt) != 0) { mods |= 0x0001; parts.Add("Alt"); }
            if ((mk & ModifierKeys.Shift) != 0) { mods |= 0x0004; parts.Add("Shift"); }

            int vk = KeyInterop.VirtualKeyFromKey(key);
            if (vk <= 0 || vk > 255)
            {
                ShowToast("Эта клавиша не поддерживается для хоткея");
                return;
            }

            bool ctrl = (mods & 0x0002) != 0;
            bool alt = (mods & 0x0001) != 0;
            bool shift = (mods & 0x0004) != 0;
            if (alt && vk == 0x73)
            {
                ShowToast("Alt+F4 нельзя назначить — закроет Dota 2");
                return;
            }
            if (shift && !ctrl && !alt && ((vk >= 0x41 && vk <= 0x5A) || (vk >= 0x30 && vk <= 0x39)))
            {
                ShowToast("Shift+буква/цифра нельзя назначить — мешает вводу текста");
                return;
            }
            if (ctrl && !alt && !shift && (vk == 0x43 || vk == 0x56 || vk == 0x58 || vk == 0x41 || vk == 0x5A))
            {
                ShowToast("Ctrl+C/V/X/A/Z заняты системными командами");
                return;
            }
            if (alt && vk == 0x0D)
            {
                ShowToast("Alt+Enter нельзя назначить — системная комбинация");
                return;
            }
            if (ctrl && vk == 0x1B)
            {
                ShowToast("Ctrl+Esc открывает меню Пуск — выберите другое сочетание");
                return;
            }
            if (alt && vk == 0x20)
            {
                ShowToast("Alt+Space открывает системное меню окна");
                return;
            }

            bool isFn = (vk >= 112 && vk <= 123) || vk == 19 || vk == 33 || vk == 34 || vk == 35 || vk == 36 || vk == 45 || vk == 145;
            if (mods == 0 && !isFn)
            {
                ShowToast("Используйте F1–F12 или сочетание с Ctrl / Alt / Shift");
                return;
            }

            string kName = key.ToString();
            if (kName.Length == 2 && kName[0] == 'D' && char.IsDigit(kName[1])) kName = kName.Substring(1);
            parts.Add(kName);
            string label = string.Join("+", parts.ToArray()).Trim();
            if (label.Length > 32) label = label.Substring(0, 32).Trim();
            if (label.Length == 0) label = "Ctrl+L";

            listeningHotkey = false;
            if (hotkeyPoller != null)
            {
                hotkeyPoller.SetHotkey(mods, vk);
                hotkeyPoller.SetPaused(false);
            }
            if (hotkeyBtn != null) hotkeyBtn.BorderBrush = Theme.Border;
            if (hotkeyText != null) hotkeyText.Foreground = Theme.Text2;
            cal.HotkeyMods = mods;
            cal.HotkeyVk = vk;
            cal.HotkeyLabel = label;
            cal.Sanitize();
            cal.Save(calPath);
            UpdateHotkeyButtonUI();
            SaveState(true);
            ShowToast("Клавиша сохранена: " + label);
        }

        private void UpdateHotkeyButtonUI()
        {
            if (hotkeyText == null || hotkeyDot == null) return;
            if (listeningHotkey)
            {
                hotkeyDot.Fill = Theme.Accent;
                hotkeyText.Text = "Нажмите клавиши... (Esc)";
                return;
            }
            if (hotkeyBtn != null && !string.IsNullOrEmpty(lastBoundsLabel))
            {
                hotkeyBtn.ToolTip = "Нажмите, чтобы изменить клавишу • " + lastBoundsLabel;
            }
            if (overlayWin != null)
            {
                int rLeft = GetRemainingSeconds();
                overlayWin.UpdateStatus(rLeft > 0 ? string.Format("{0}:{1:D2}", rLeft / 60, rLeft % 60) : cal.HotkeyLabel, rLeft > 0);
            }
            int rem = GetRemainingSeconds();
            if (rem > 0)
            {
                hotkeyDot.Fill = Theme.Radiant;
                hotkeyText.Text = string.Format("Скан: {0}:{1:D2}", rem / 60, rem % 60);
            }
            else
            {
                hotkeyDot.Fill = Theme.Text3;
                hotkeyText.Text = "Скан: " + cal.HotkeyLabel;
            }
            if (cmView != null)
            {
                string cmLbl = rem > 0 ? string.Format("Скан: {0}:{1:D2}", rem / 60, rem % 60) : ("Скан: " + cal.HotkeyLabel);
                string cmTip = "Клик или " + cal.HotkeyLabel + " — скан CM на 6 мин (пики и баны)" +
                               (!string.IsNullOrEmpty(lastBoundsLabel) ? (" • " + lastBoundsLabel) : "");
                cmView.UpdateScanUI(cmLbl, rem > 0, cmTip);
            }
        }

        // ===== Persistence =====
        private void LoadState()
        {
            try
            {
                if (!File.Exists(statePath)) return;
                JavaScriptSerializer js = new JavaScriptSerializer();
                SavedState st = js.Deserialize<SavedState>(File.ReadAllText(statePath, Encoding.UTF8));
                if (st == null) return;
                HashSet<int> seen = new HashSet<int>();
                radiantIds = new List<int>();
                if (st.radiant != null)
                {
                    foreach (int id in st.radiant)
                    {
                        if (radiantIds.Count >= 5) break;
                        if (engine.HeroById.ContainsKey(id) && seen.Add(id))
                            radiantIds.Add(id);
                    }
                }
                direIds = new List<int>();
                if (st.dire != null)
                {
                    foreach (int id in st.dire)
                    {
                        if (direIds.Count >= 5) break;
                        if (engine.HeroById.ContainsKey(id) && seen.Add(id))
                            direIds.Add(id);
                    }
                }
                HashSet<int> radSet = new HashSet<int>(radiantIds);
                HashSet<int> direSet = new HashSet<int>(direIds);
                radRoles = new Dictionary<int, int>();
                direRoles = new Dictionary<int, int>();
                if (st.radRoles != null) foreach (var kv in st.radRoles) { int id; if (int.TryParse(kv.Key, out id) && radSet.Contains(id) && kv.Value >= 1 && kv.Value <= 5) radRoles[id] = kv.Value; }
                if (st.direRoles != null) foreach (var kv in st.direRoles) { int id; if (int.TryParse(kv.Key, out id) && direSet.Contains(id) && kv.Value >= 1 && kv.Value <= 5) direRoles[id] = kv.Value; }
                if (st.viewSide == "radiant" || st.viewSide == "dire") viewSide = st.viewSide;
                if (st.mySide == "radiant" || st.mySide == "dire") mySide = st.mySide;
                myPool.Clear();
                if (st.myPool != null)
                {
                    foreach (int id in st.myPool)
                    {
                        if (engine.HeroById.ContainsKey(id)) myPool.Add(id);
                    }
                }
                poolOnly = st.poolOnly && myPool.Count > 0;
                overlayLeft = IsFinite(st.overlayLeft) ? st.overlayLeft : -1;
                overlayTop = IsFinite(st.overlayTop) ? st.overlayTop : -1;
                overlayWidth = (IsFinite(st.overlayWidth) && st.overlayWidth >= 420 && st.overlayWidth <= 1400) ? st.overlayWidth : 680;
                if (!(overlayLeft == -1 && overlayTop == -1))
                {
                    bool validPos;
                    MiniOverlayWindow.ClampToVirtualScreen(ref overlayLeft, ref overlayTop, overlayWidth, 140, out validPos);
                    if (!validPos) { overlayLeft = -1; overlayTop = -1; }
                }
                settingsUpdatedAt = st.settingsUpdatedAt ?? "";
            }
            catch { }
        }

        private void SaveState()
        {
            SaveState(true);
        }

        private void SaveState(bool syncCloud)
        {
            try
            {
                string curSig = ComputeCloudSettingsSig();
                if (syncCloud && !string.IsNullOrEmpty(curSig) && curSig != lastSavedSettingsSig)
                {
                    settingsUpdatedAt = DateTime.UtcNow.ToString("o");
                    lastSavedSettingsSig = curSig;
                }
                else if (!syncCloud && !string.IsNullOrEmpty(curSig))
                {
                    lastSavedSettingsSig = curSig;
                }

                SavedState st = new SavedState();
                st.radiant = radiantIds;
                st.dire = direIds;
                foreach (var kv in radRoles) st.radRoles[kv.Key.ToString()] = kv.Value;
                foreach (var kv in direRoles) st.direRoles[kv.Key.ToString()] = kv.Value;
                st.myPool = myPool.ToList();
                st.mySide = mySide;
                st.poolOnly = poolOnly;
                st.viewSide = viewSide;
                st.overlayLeft = overlayLeft;
                st.overlayTop = overlayTop;
                st.overlayWidth = overlayWidth;
                st.settingsUpdatedAt = settingsUpdatedAt;
                JavaScriptSerializer js = new JavaScriptSerializer();
                File.WriteAllText(statePath, js.Serialize(st), new UTF8Encoding(false));
            }
            catch { }
            if (syncCloud) ScheduleCloudPush();
        }

        // ===== Discord Account & Cloud Sync =====
        private SyncedSettings BuildSyncedSettings()
        {
            SyncedSettings s = new SyncedSettings();
            s.hotkeyMods = cal.HotkeyMods;
            s.hotkeyVk = cal.HotkeyVk;
            s.hotkeyLabel = cal.HotkeyLabel;
            s.myPool = myPool.OrderBy(x => x).ToList();
            s.mySide = (mySide == "dire") ? "dire" : "radiant";
            s.poolOnly = poolOnly;
            s.appVersion = AppVersion;
            s.calibration = new CloudCalibrationData
            {
                ScreenIndex = cal.ScreenIndex,
                RadX = cal.RadX,
                RadY = cal.RadY,
                RadW = cal.RadW,
                RadH = cal.RadH,
                DireX = cal.DireX,
                DireY = cal.DireY,
                DireW = cal.DireW,
                DireH = cal.DireH,
                SlotGap = cal.SlotGap,
                MinConf = cal.MinConf
            };
            s.overlay = new CloudOverlayData
            {
                left = overlayLeft,
                top = overlayTop,
                width = overlayWidth
            };
            return s;
        }

        private string ComputeCloudSettingsSig()
        {
            try
            {
                SyncedSettings s = BuildSyncedSettings();
                s.appVersion = "";
                s.updatedAt = "";
                JavaScriptSerializer js = new JavaScriptSerializer();
                return js.Serialize(s);
            }
            catch { return ""; }
        }

        private void ScheduleCloudPush()
        {
            if (discordSession == null || !CloudSyncService.IsCloudApiConfigured() || cloudPushTimer == null) return;
            if (ComputeCloudSettingsSig() == lastCloudSettingsSig) return;
            cloudPushTimer.Stop();
            cloudPushTimer.Start();
        }

        private void ApplyCloudSettings(SyncedSettings s)
        {
            if (s == null) return;
            if (s.hotkeyVk >= 1 && s.hotkeyVk <= 255 && s.hotkeyMods >= 0 && s.hotkeyMods <= 15)
            {
                cal.HotkeyMods = s.hotkeyMods;
                cal.HotkeyVk = s.hotkeyVk;
                string lbl = s.hotkeyLabel != null ? s.hotkeyLabel.Trim() : "";
                if (lbl.Length > 32) lbl = lbl.Substring(0, 32).Trim();
                cal.HotkeyLabel = lbl.Length > 0 ? lbl : "Ctrl+L";
                if (hotkeyPoller != null) hotkeyPoller.SetHotkey(cal.HotkeyMods, cal.HotkeyVk);
            }
            if (s.calibration != null)
            {
                CloudCalibrationData cc = s.calibration;
                if (cc.ScreenIndex >= 0 && cc.ScreenIndex <= 8) cal.ScreenIndex = cc.ScreenIndex;
                if (IsFinite(cc.RadX) && IsFinite(cc.RadW) && cc.RadX >= 0.0 && cc.RadX <= 0.9 && cc.RadW >= 0.05 && cc.RadW <= 0.6 && (cc.RadX + cc.RadW) <= 1.0)
                {
                    cal.RadX = cc.RadX;
                    cal.RadW = cc.RadW;
                }
                if (IsFinite(cc.RadY) && IsFinite(cc.RadH) && cc.RadY >= 0.0 && cc.RadY <= 0.5 && cc.RadH >= 0.01 && cc.RadH <= 0.3 && (cc.RadY + cc.RadH) <= 1.0)
                {
                    cal.RadY = cc.RadY;
                    cal.RadH = cc.RadH;
                }
                if (IsFinite(cc.DireX) && IsFinite(cc.DireW) && cc.DireX >= 0.1 && cc.DireX <= 0.95 && cc.DireW >= 0.05 && cc.DireW <= 0.6 && (cc.DireX + cc.DireW) <= 1.0)
                {
                    cal.DireX = cc.DireX;
                    cal.DireW = cc.DireW;
                }
                if (IsFinite(cc.DireY) && IsFinite(cc.DireH) && cc.DireY >= 0.0 && cc.DireY <= 0.5 && cc.DireH >= 0.01 && cc.DireH <= 0.3 && (cc.DireY + cc.DireH) <= 1.0)
                {
                    cal.DireY = cc.DireY;
                    cal.DireH = cc.DireH;
                }
                if (IsFinite(cc.SlotGap) && cc.SlotGap >= 0.0 && cc.SlotGap <= 0.5) cal.SlotGap = cc.SlotGap;
                if (IsFinite(cc.MinConf) && cc.MinConf >= 0.30 && cc.MinConf <= 0.95) cal.MinConf = cc.MinConf;
            }
            cal.Sanitize();
            cal.Save(calPath);

            if (s.overlay != null && IsFinite(s.overlay.width) && s.overlay.width >= 420 && s.overlay.width <= 1400)
            {
                overlayWidth = s.overlay.width;
                if (IsFinite(s.overlay.left) && IsFinite(s.overlay.top))
                {
                    double cl = s.overlay.left;
                    double ct = s.overlay.top;
                    if (cl == -1 && ct == -1)
                    {
                        overlayLeft = -1;
                        overlayTop = -1;
                    }
                    else
                    {
                        bool ok;
                        double oh = (overlayWin != null && overlayWin.ActualHeight > 0) ? overlayWin.ActualHeight : 140;
                        MiniOverlayWindow.ClampToVirtualScreen(ref cl, ref ct, overlayWidth, oh, out ok);
                        if (ok)
                        {
                            overlayLeft = cl;
                            overlayTop = ct;
                        }
                    }
                }
                if (overlayWin != null)
                {
                    overlayWin.Width = overlayWidth;
                    if (!(overlayLeft == -1 && overlayTop == -1) && IsFinite(overlayLeft) && IsFinite(overlayTop))
                    {
                        overlayWin.Left = overlayLeft;
                        overlayWin.Top = overlayTop;
                    }
                }
            }

            if (s.myPool != null)
            {
                myPool.Clear();
                foreach (int id in s.myPool)
                {
                    if (engine.HeroById.ContainsKey(id)) myPool.Add(id);
                }
            }
            if (s.mySide == "radiant" || s.mySide == "dire")
            {
                mySide = s.mySide;
                if (cmView != null) cmView.SyncMySide(mySide);
            }
            poolOnly = s.poolOnly && myPool.Count > 0;
            if (!string.IsNullOrEmpty(s.updatedAt)) settingsUpdatedAt = s.updatedAt;
            SaveState(false);

            lastCloudSettingsSig = ComputeCloudSettingsSig();
            UpdateHotkeyButtonUI();
            RenderHeroGrid();
            RefreshAnalysisAndArena();
        }

        private void PushCloudSettings(bool notifyUser, Action<string> onDone)
        {
            DiscordSession expectedSession = discordSession;
            if (expectedSession == null)
            {
                if (onDone != null) onDone("Не выполнен вход в Discord.");
                return;
            }
            SyncedSettings snap = BuildSyncedSettings();
            string snapSig = ComputeCloudSettingsSig();
            CloudSyncService.PushSettingsAsync(expectedSession, snap, delegate(string updatedAt, string err)
            {
                try
                {
                    Dispatcher d = Dispatcher;
                    if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                    d.BeginInvoke((Action)delegate
                    {
                        if (isClosing || discordSession == null || !object.ReferenceEquals(discordSession, expectedSession))
                        {
                            if (onDone != null) onDone(discordSession == null ? "Вы вышли из аккаунта." : err);
                            return;
                        }
                        if (string.IsNullOrEmpty(err))
                        {
                            lastCloudSettingsSig = snapSig;
                            if (notifyUser) ShowToast("Настройки сохранены в облако");
                        }
                        else if (notifyUser)
                        {
                            ShowToast("Ошибка облака: " + err);
                        }
                        if (onDone != null) onDone(err);
                    });
                }
                catch { }
            });
        }

        private void PullCloudSettings(bool pushIfEmpty, Action<string> onDone)
        {
            DiscordSession expectedSession = discordSession;
            if (expectedSession == null)
            {
                if (onDone != null) onDone("Не выполнен вход в Discord.");
                return;
            }
            CloudSyncService.PullSettingsAsync(expectedSession, delegate(SyncedSettings s, DiscordUserInfo u, string err)
            {
                try
                {
                    Dispatcher d = Dispatcher;
                    if (d == null || d.HasShutdownStarted || d.HasShutdownFinished) return;
                    d.BeginInvoke((Action)delegate
                    {
                        if (isClosing || discordSession == null || !object.ReferenceEquals(discordSession, expectedSession))
                        {
                            if (onDone != null) onDone(discordSession == null ? "Вы вышли из аккаунта." : err);
                            return;
                        }
                        if (string.IsNullOrEmpty(err))
                        {
                            if (u != null)
                            {
                                discordSession.User = u;
                                if (s != null && !string.IsNullOrEmpty(s.updatedAt)) discordSession.LastSyncUtc = s.updatedAt;
                                CloudSyncService.SaveSession(discordSession);
                                UpdateDiscordButtonUI();
                            }
                            if (s != null)
                            {
                                DateTime cloudDt = DateTime.MinValue, localDt = DateTime.MinValue;
                                bool hasCloudDt = !string.IsNullOrEmpty(s.updatedAt) && DateTime.TryParse(s.updatedAt, out cloudDt);
                                bool hasLocalDt = !string.IsNullOrEmpty(settingsUpdatedAt) && DateTime.TryParse(settingsUpdatedAt, out localDt);
                                if (hasCloudDt && hasLocalDt && localDt.ToUniversalTime() > cloudDt.ToUniversalTime().AddSeconds(2))
                                {
                                    // Local settings are newer (e.g. edited offline) -> push to cloud instead of overwriting
                                    PushCloudSettings(false, null);
                                }
                                else
                                {
                                    ApplyCloudSettings(s);
                                    ShowToast("Настройки загружены из облака");
                                }
                            }
                            else if (pushIfEmpty)
                            {
                                PushCloudSettings(false, null);
                            }
                        }
                        if (onDone != null) onDone(err);
                    });
                }
                catch { }
            });
        }

        private ImageSource GetDiscordAvatar(DiscordUserInfo user)
        {
            if (user == null || imgCache == null) return null;
            string url = user.GetAvatarUrl();
            if (string.IsNullOrEmpty(url)) return null;
            string key = "discord_av_" + user.id + "_" + user.avatar;
            return imgCache.GetUrlImage(key, url);
        }

        private void UpdateDiscordButtonUI()
        {
            if (discordText == null || discordDot == null) return;
            if (discordSession != null && discordSession.User != null)
            {
                string name = discordSession.User.DisplayName;
                if (name.Length > 12) name = name.Substring(0, 11) + "…";
                discordText.Text = name;
                ImageSource av = GetDiscordAvatar(discordSession.User);
                if (av != null)
                {
                    discordDot.Width = 18;
                    discordDot.Height = 18;
                    discordDot.Fill = new ImageBrush(av) { Stretch = Stretch.UniformToFill };
                }
                else
                {
                    discordDot.Width = 6;
                    discordDot.Height = 6;
                    discordDot.Fill = CloudSyncService.IsCloudApiConfigured() ? Theme.Radiant : new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x58, 0x65, 0xF2));
                }
                if (discordBtn != null)
                    discordBtn.ToolTip = "Discord: @" + discordSession.User.username + (CloudSyncService.IsCloudApiConfigured() ? " • автосинхронизация включена" : " • ожидание Cloudflare Worker");
            }
            else
            {
                discordText.Text = "Discord";
                discordDot.Width = 6;
                discordDot.Height = 6;
                discordDot.Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x58, 0x65, 0xF2));
                if (discordBtn != null)
                    discordBtn.ToolTip = "Войти через Discord для сохранения настроек в облаке";
            }
        }

        private void OpenDiscordDialog()
        {
            CancelHotkeyListening();
            DiscordAccountDialog dlg = new DiscordAccountDialog(
                this,
                delegate { return discordSession; },
                delegate(DiscordUserInfo u) { return GetDiscordAvatar(u); },
                delegate(DiscordSession s)
                {
                    discordSession = s;
                    UpdateDiscordButtonUI();
                    ShowToast("Вход выполнен: " + s.User.DisplayName);
                    if (CloudSyncService.IsCloudApiConfigured())
                    {
                        PullCloudSettings(true, null);
                    }
                },
                delegate
                {
                    discordSession = null;
                    UpdateDiscordButtonUI();
                    ShowToast("Вы вышли из аккаунта Discord");
                });
            dlg.ShowDialog();
        }

        private void OpenFeedbackDialog()
        {
            CancelHotkeyListening();
            string mode = ruinerActive ? "Разбор матча" : (cmDemoActive ? "Captains Mode" : "All Pick");
            FeedbackDialog dlg = new FeedbackDialog(this, delegate { return discordSession; }, AppVersion, mode);
            dlg.ShowDialog();
        }

        // ===== Helpers =====
        private List<HeroData> GetTeamHeroes(string side)
        {
            List<int> ids = side == "radiant" ? radiantIds : direIds;
            List<HeroData> list = new List<HeroData>();
            foreach (int id in ids)
            {
                HeroData h;
                if (engine.HeroById.TryGetValue(id, out h)) list.Add(h);
            }
            return list;
        }

        private void SyncDraftMatchups()
        {
            List<int> all = new List<int>();
            all.AddRange(radiantIds);
            all.AddRange(direIds);
            if (all.Count > 0) engine.SyncMatchupsAsync(all);
        }

        private void ShowToast(string msg)
        {
            if (toastBorder == null || toastText == null) return;
            toastText.Text = msg;
            toastBorder.Visibility = Visibility.Visible;
            toastTimer.Stop();
            toastTimer.Start();
        }

        private void AddHero(int heroId, string explicitSide)
        {
            string side = explicitSide ?? activeTarget;
            if (radiantIds.Contains(heroId) || direIds.Contains(heroId))
            {
                ShowToast("Этот герой уже в драфте");
                return;
            }
            List<int> target = side == "radiant" ? radiantIds : direIds;
            if (target.Count >= 5)
            {
                ShowToast(side == "radiant" ? "У Света уже 5 героев" : "У Тьмы уже 5 героев");
                return;
            }
            target.Add(heroId);
            SaveState();
            RenderAll();
            engine.SyncMatchupsAsync(new List<int> { heroId });
        }

        private void RemoveHero(string side, int heroId)
        {
            if (side == "radiant") { radiantIds.Remove(heroId); radRoles.Remove(heroId); manualRadRoles.Remove(heroId); }
            else { direIds.Remove(heroId); direRoles.Remove(heroId); manualDireRoles.Remove(heroId); }
            SaveState();
            RenderAll();
        }

        private void CycleHeroRole(string side, int heroId)
        {
            Dictionary<int, int> map = side == "radiant" ? radRoles : direRoles;
            HashSet<int> manualSet = side == "radiant" ? manualRadRoles : manualDireRoles;
            int cur = map.ContainsKey(heroId) ? map[heroId] : 0;
            int next = cur >= 5 ? 0 : cur + 1;
            if (next == 0) { map.Remove(heroId); manualSet.Remove(heroId); ShowToast("Позиция: авто-подбор"); }
            else { map[heroId] = next; manualSet.Add(heroId); ShowToast("Позиция: " + next + " (" + engine.GetPosLabel(next) + ")"); }
            SaveState();
            RefreshAnalysisAndArena();
        }

        private void ClearDraft()
        {
            CancelHotkeyListening();
            Interlocked.Increment(ref scanGen);
            if (scanTimer != null) scanTimer.Stop();
            scanUntilUtc = DateTime.MinValue;
            if (tray != null) tray.Text = "DotaDrafter";
            radiantIds.Clear();
            direIds.Clear();
            radRoles.Clear();
            direRoles.Clear();
            manualRadRoles.Clear();
            manualDireRoles.Clear();
            radEmptyRole = 0;
            direEmptyRole = 0;
            manualSideLock = false;
            stabilizer.Reset();
            lastPickRoleOverride = 0;
            lastPickRoleSide = "";
            lastScanSig = "";
            UpdateHotkeyButtonUI();
            SaveState();
            RenderAll();
            ShowToast("Драфт очищен");
        }

        private void TogglePoolHero(HeroData h)
        {
            if (myPool.Contains(h.id))
            {
                myPool.Remove(h.id);
                if (myPool.Count == 0) poolOnly = false;
                ShowToast(h.name + " убран из вашего пула");
            }
            else
            {
                myPool.Add(h.id);
                ShowToast(h.name + " добавлен в ваш пул (" + myPool.Count + ")");
            }
            SaveState();
            RenderHeroGrid();
            RefreshAnalysisAndArena();
        }

        private void SetMySide(string side)
        {
            mySide = side;
            viewSide = side;
            manualSideLock = true;
            lastPickRoleOverride = 0;
            lastPickRoleSide = "";
            if (cmView != null) cmView.SyncMySide(mySide);
            SaveState();
            RenderAll();
            ShowToast("Моя команда: " + (side == "radiant" ? "Свет" : "Тьма"));
        }

        // ===== Clean Styled Button Factory =====
        private System.Windows.Controls.Button MakeFlatButton(object content, SolidColorBrush bg, SolidColorBrush fg, SolidColorBrush borderBrush, Thickness pad, CornerRadius radius, Action onClick)
        {
            System.Windows.Controls.Button btn = new System.Windows.Controls.Button();
            btn.Content = content;
            btn.Background = bg;
            btn.Foreground = fg;
            btn.BorderBrush = borderBrush;
            btn.BorderThickness = new Thickness(borderBrush == Theme.Transparent ? 0 : 1);
            btn.Padding = pad;
            btn.Cursor = System.Windows.Input.Cursors.Hand;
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
            cp.SetValue(FrameworkElement.HorizontalAlignmentProperty, System.Windows.HorizontalAlignment.Center);
            cp.SetValue(FrameworkElement.VerticalAlignmentProperty, VerticalAlignment.Center);
            bd.AppendChild(cp);
            tpl.VisualTree = bd;
            btn.Template = tpl;

            if (onClick != null) btn.Click += delegate { onClick(); };
            return btn;
        }

        private void ToggleCaptainsModeDemo(bool show)
        {
            SwitchAppMode(show ? "cm" : "allpick");
        }

        private void SwitchAppMode(string mode)
        {
            CancelHotkeyListening();
            bool wantCm = mode == "cm";
            bool wantRuiner = mode == "ruiner";
            if (wantCm == cmDemoActive && wantRuiner == ruinerActive) return;

            Interlocked.Increment(ref scanGen);
            if (scanTimer != null) scanTimer.Stop();
            scanUntilUtc = DateTime.MinValue;
            if (tray != null) tray.Text = "DotaDrafter";

            cmDemoActive = wantCm;
            ruinerActive = wantRuiner;
            UpdateHotkeyButtonUI();

            if (wantCm)
            {
                if (cmView == null)
                {
                    cmView = new CaptainsModeView(
                        engine,
                        imgCache,
                        myPool,
                        mySide,
                        delegate { SwitchAppMode("allpick"); },
                        delegate { SwitchAppMode("ruiner"); },
                        delegate { SaveState(); RenderHeroGrid(); RefreshAnalysisAndArena(); },
                        delegate(string msg) { ShowToast(msg); },
                        delegate { StartTimedScan(); },
                        delegate { cmStabilizer.Reset(); lastCmScanSig = ""; });
                    int toastIdx = rootGrid.Children.IndexOf(toastBorder);
                    if (toastIdx >= 0) rootGrid.Children.Insert(toastIdx, cmView);
                    else rootGrid.Children.Add(cmView);
                    UpdateHotkeyButtonUI();
                }
                else
                {
                    cmView.SyncMySide(mySide);
                }
            }

            if (wantRuiner && ruinerView == null)
            {
                ruinerView = new MatchAnalyzerView(
                    engine,
                    imgCache,
                    delegate { SwitchAppMode("allpick"); },
                    delegate { SwitchAppMode("cm"); },
                    delegate(string msg) { ShowToast(msg); });
                int toastIdx = rootGrid.Children.IndexOf(toastBorder);
                if (toastIdx >= 0) rootGrid.Children.Insert(toastIdx, ruinerView);
                else rootGrid.Children.Add(ruinerView);
            }

            pageScroll.Visibility = (!wantCm && !wantRuiner) ? Visibility.Visible : Visibility.Collapsed;
            if (cmView != null) cmView.SetVisible(wantCm);
            if (ruinerView != null) ruinerView.SetVisible(wantRuiner);

            if (!wantCm && !wantRuiner)
            {
                RenderHeroGrid();
                RefreshAnalysisAndArena();
            }
        }

        private void BuildLayout()
        {
            rootGrid = new Grid();
            pageScroll = new ScrollViewer();
            pageScroll.VerticalScrollBarVisibility = ScrollBarVisibility.Visible;
            pageScroll.HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled;
            pageScroll.Focusable = false;
            pageScroll.Background = Theme.Bg;

            StackPanel shell = new StackPanel();
            shell.Margin = new Thickness(20, 14, 20, 28);
            shell.MaxWidth = 1520;

            shell.Children.Add(BuildTopBar());
            shell.Children.Add(BuildArena());
            shell.Children.Add(BuildWorkspace());

            pageScroll.Content = shell;
            rootGrid.Children.Add(pageScroll);

            // Toast overlay
            toastBorder = new Border();
            toastBorder.Background = Theme.Surface3;
            toastBorder.BorderBrush = Theme.BorderStrong;
            toastBorder.BorderThickness = new Thickness(1);
            toastBorder.CornerRadius = new CornerRadius(8);
            toastBorder.Padding = new Thickness(14, 9, 14, 9);
            toastBorder.HorizontalAlignment = System.Windows.HorizontalAlignment.Right;
            toastBorder.VerticalAlignment = VerticalAlignment.Bottom;
            toastBorder.Margin = new Thickness(0, 0, 22, 22);
            toastBorder.Visibility = Visibility.Collapsed;
            toastBorder.IsHitTestVisible = false;
            toastText = new TextBlock { Foreground = Theme.Text1, FontSize = 12 };
            toastBorder.Child = toastText;
            rootGrid.Children.Add(toastBorder);

            Content = rootGrid;
        }

        private Border BuildTopBar()
        {
            Border bar = new Border();
            bar.Background = Theme.Surface1;
            bar.BorderBrush = Theme.Border;
            bar.BorderThickness = new Thickness(1);
            bar.CornerRadius = new CornerRadius(14);
            bar.Padding = new Thickness(16, 11, 16, 11);
            bar.Margin = new Thickness(0, 0, 0, 14);

            DockPanel dp = new DockPanel();

            // Left: Dota 2 logo + DotaDrafter
            StackPanel brand = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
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
                brand.Children.Add(img);
            }
            StackPanel brandText = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            TextBlock nameTb = new TextBlock
            {
                Text = "DotaDrafter",
                FontSize = 16,
                FontWeight = FontWeights.SemiBold,
                Foreground = Theme.Text1,
                LineHeight = 18
            };
            TextBlock verTb = new TextBlock
            {
                Text = "version " + AppVersion,
                FontSize = 9.5,
                FontFamily = Theme.Mono,
                Foreground = Theme.Text3,
                Margin = new Thickness(0, 1, 0, 0)
            };
            brandText.Children.Add(nameTb);
            brandText.Children.Add(verTb);
            brand.Children.Add(brandText);

            Border modeSeg = MatchAnalyzerView.BuildModeSwitcher(
                "allpick",
                null,
                delegate { SwitchAppMode("cm"); },
                delegate { SwitchAppMode("ruiner"); });
            modeSeg.Margin = new Thickness(14, 0, 0, 0);
            brand.Children.Add(modeSeg);

            DockPanel.SetDock(brand, Dock.Left);
            dp.Children.Add(brand);

            // Right: Update pill (hidden unless newer release exists) + Hotkey button + Overlay + Clear
            StackPanel ctrls = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };

            updateBtn = MakeFlatButton("Обновить", Theme.AccentDim, Theme.Accent, Theme.AccentBorder, new Thickness(11, 6, 11, 6), new CornerRadius(8), ApplyPendingUpdate);
            updateBtn.FontSize = 12;
            updateBtn.FontWeight = FontWeights.Medium;
            updateBtn.Margin = new Thickness(0, 0, 8, 0);
            updateBtn.Visibility = Visibility.Collapsed;
            ctrls.Children.Add(updateBtn);

            hotkeyBtn = new Border
            {
                Background = Theme.Bg,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(11, 6, 11, 6),
                Margin = new Thickness(0, 0, 8, 0),
                MinWidth = 118,
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = "Нажмите, чтобы изменить клавишу (скан запускается на 2 мин 10 сек каждые 2 сек)"
            };
            StackPanel hkInner = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            hotkeyDot = new Ellipse { Width = 6, Height = 6, Fill = Theme.Text3, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center };
            hotkeyText = new TextBlock { FontSize = 12, Foreground = Theme.Text2, FontFamily = Theme.Mono, VerticalAlignment = VerticalAlignment.Center };
            hkInner.Children.Add(hotkeyDot);
            hkInner.Children.Add(hotkeyText);
            hotkeyBtn.Child = hkInner;
            hotkeyBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
            {
                e.Handled = true;
                listeningHotkey = !listeningHotkey;
                if (hotkeyPoller != null) hotkeyPoller.SetPaused(listeningHotkey);
                hotkeyBtn.BorderBrush = listeningHotkey ? Theme.AccentBorder : Theme.Border;
                hotkeyText.Foreground = listeningHotkey ? Theme.Accent : Theme.Text2;
                UpdateHotkeyButtonUI();
                Focus();
            };
            hotkeyBtn.MouseEnter += delegate { hotkeyBtn.BorderBrush = listeningHotkey ? Theme.AccentBorder : Theme.BorderStrong; hotkeyText.Foreground = listeningHotkey ? Theme.Accent : Theme.Text1; };
            hotkeyBtn.MouseLeave += delegate { hotkeyBtn.BorderBrush = listeningHotkey ? Theme.AccentBorder : Theme.Border; hotkeyText.Foreground = listeningHotkey ? Theme.Accent : Theme.Text2; };
            ctrls.Children.Add(hotkeyBtn);
            UpdateHotkeyButtonUI();

            overlayToggleBtn = MakeFlatButton("Оверлей", Theme.Transparent, Theme.Text2, Theme.Border, new Thickness(11, 6, 11, 6), new CornerRadius(8), ToggleOverlay);
            overlayToggleBtn.FontSize = 12;
            overlayToggleBtn.Margin = new Thickness(0, 0, 8, 0);
            overlayToggleBtn.ToolTip = "Компактное окно поверх Dota 2 (герои, контрпики и сводка драфта)";
            ctrls.Children.Add(overlayToggleBtn);

            discordBtn = new Border
            {
                Background = Theme.Transparent,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 6, 10, 6),
                Margin = new Thickness(0, 0, 8, 0),
                Cursor = System.Windows.Input.Cursors.Hand
            };
            StackPanel dcInner = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            discordDot = new Ellipse { Width = 6, Height = 6, Fill = new SolidColorBrush(System.Windows.Media.Color.FromRgb(0x58, 0x65, 0xF2)), Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center };
            discordText = new TextBlock { FontSize = 12, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center };
            dcInner.Children.Add(discordDot);
            dcInner.Children.Add(discordText);
            discordBtn.Child = dcInner;
            discordBtn.MouseLeftButtonUp += delegate { OpenDiscordDialog(); };
            discordBtn.MouseEnter += delegate { discordBtn.Background = Theme.Surface2; discordBtn.BorderBrush = Theme.BorderStrong; discordText.Foreground = Theme.Text1; };
            discordBtn.MouseLeave += delegate { discordBtn.Background = Theme.Transparent; discordBtn.BorderBrush = Theme.Border; discordText.Foreground = Theme.Text2; };
            ctrls.Children.Add(discordBtn);
            UpdateDiscordButtonUI();

            feedbackBtn = MakeFlatButton("Отзыв", Theme.Transparent, Theme.Text2, Theme.Border, new Thickness(10, 6, 10, 6), new CornerRadius(8), OpenFeedbackDialog);
            feedbackBtn.FontSize = 12;
            feedbackBtn.Margin = new Thickness(0, 0, 8, 0);
            feedbackBtn.ToolTip = "Отправить замечание, ошибку или просьбу";
            feedbackBtn.MouseEnter += delegate { feedbackBtn.Background = Theme.Surface2; feedbackBtn.Foreground = Theme.Text1; };
            feedbackBtn.MouseLeave += delegate { feedbackBtn.Background = Theme.Transparent; feedbackBtn.Foreground = Theme.Text2; };
            ctrls.Children.Add(feedbackBtn);

            System.Windows.Controls.Button clearBtn = MakeFlatButton("Очистить", Theme.Transparent, Theme.Text2, Theme.Border, new Thickness(12, 6, 12, 6), new CornerRadius(8), ClearDraft);
            clearBtn.FontSize = 12;
            clearBtn.MouseEnter += delegate { clearBtn.Background = Theme.Surface2; clearBtn.Foreground = Theme.Text1; };
            clearBtn.MouseLeave += delegate { clearBtn.Background = Theme.Transparent; clearBtn.Foreground = Theme.Text2; };
            ctrls.Children.Add(clearBtn);

            DockPanel.SetDock(ctrls, Dock.Right);
            dp.Children.Add(ctrls);

            bar.Child = dp;
            return bar;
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
                Margin = new Thickness(0, 0, 0, 14)
            };

            StackPanel sp = new StackPanel();

            Grid main = new Grid();
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(272) });
            main.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // Radiant block
            StackPanel radBlock = new StackPanel { Margin = new Thickness(0, 0, 14, 0) };
            DockPanel radHead = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            StackPanel radTitle = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            radTitle.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = Theme.Radiant, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center });
            radTitle.Children.Add(new TextBlock { Text = "Свет (Radiant)", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
            myRadBtn = MakeFlatButton("Моя", Theme.Transparent, Theme.Text3, Theme.Border, new Thickness(6, 1, 6, 1), new CornerRadius(4), delegate { SetMySide("radiant"); });
            myRadBtn.FontSize = 10;
            myRadBtn.Margin = new Thickness(8, 0, 0, 0);
            radTitle.Children.Add(myRadBtn);
            radHead.Children.Add(radTitle);
            radMetaText = new TextBlock { Text = "0/5 героев", FontSize = 11.5, Foreground = Theme.Text3, FontFamily = Theme.Mono, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            DockPanel.SetDock(radMetaText, Dock.Right);
            radHead.Children.Add(radMetaText);
            radBlock.Children.Add(radHead);
            radiantSlotsGrid = new Grid();
            for (int i = 0; i < 5; i++) radiantSlotsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            radBlock.Children.Add(radiantSlotsGrid);
            Grid.SetColumn(radBlock, 0);
            main.Children.Add(radBlock);

            // Center Verdict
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
            TextBlock vLbl = new TextBlock { Text = "Оценка драфта", FontSize = 11, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Center, VerticalAlignment = VerticalAlignment.Center };
            direProbText = new TextBlock { Text = "50.0%", FontSize = 17, FontWeight = FontWeights.SemiBold, FontFamily = Theme.Mono, Foreground = Theme.Dire };
            Grid.SetColumn(vLbl, 1);
            Grid.SetColumn(direProbText, 2);
            vTop.Children.Add(radProbText);
            vTop.Children.Add(vLbl);
            vTop.Children.Add(direProbText);
            vcSp.Children.Add(vTop);

            Grid barGrid = new Grid { Height = 8, Margin = new Thickness(0, 0, 0, 8) };
            barGrid.Children.Add(new Border { Background = Theme.Dire, CornerRadius = new CornerRadius(4) });
            tugFill = new Border { Background = Theme.Radiant, CornerRadius = new CornerRadius(4, 0, 0, 4), HorizontalAlignment = System.Windows.HorizontalAlignment.Left, Width = 122 };
            barGrid.Children.Add(tugFill);
            barGrid.Children.Add(new Border { Width = 2, Background = Theme.Bg, HorizontalAlignment = System.Windows.HorizontalAlignment.Center });
            vcSp.Children.Add(barGrid);

            verdictTitle = new TextBlock { Text = "Добавьте героев для анализа", FontSize = 12.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, TextAlignment = TextAlignment.Center, Margin = new Thickness(0, 0, 0, 3) };
            verdictNote = new TextBlock { Text = "", FontSize = 11, Foreground = Theme.Text2, TextAlignment = TextAlignment.Center, TextWrapping = TextWrapping.Wrap };
            vcSp.Children.Add(verdictTitle);
            vcSp.Children.Add(verdictNote);
            vc.Child = vcSp;
            Grid.SetColumn(vc, 1);
            main.Children.Add(vc);

            // Dire block
            StackPanel direBlock = new StackPanel { Margin = new Thickness(14, 0, 0, 0) };
            DockPanel direHead = new DockPanel { Margin = new Thickness(0, 0, 0, 7) };
            StackPanel direTitle = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            direTitle.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = Theme.Dire, Margin = new Thickness(0, 0, 7, 0), VerticalAlignment = VerticalAlignment.Center });
            direTitle.Children.Add(new TextBlock { Text = "Тьма (Dire)", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
            myDireBtn = MakeFlatButton("Моя", Theme.Transparent, Theme.Text3, Theme.Border, new Thickness(6, 1, 6, 1), new CornerRadius(4), delegate { SetMySide("dire"); });
            myDireBtn.FontSize = 10;
            myDireBtn.Margin = new Thickness(8, 0, 0, 0);
            direTitle.Children.Add(myDireBtn);
            direHead.Children.Add(direTitle);
            direMetaText = new TextBlock { Text = "0/5 героев", FontSize = 11.5, Foreground = Theme.Text3, FontFamily = Theme.Mono, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            DockPanel.SetDock(direMetaText, Dock.Right);
            direHead.Children.Add(direMetaText);
            direBlock.Children.Add(direHead);
            direSlotsGrid = new Grid();
            for (int i = 0; i < 5; i++) direSlotsGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            direBlock.Children.Add(direSlotsGrid);
            Grid.SetColumn(direBlock, 2);
            main.Children.Add(direBlock);

            sp.Children.Add(main);

            // Last-Pick Spotlight Container (auto-shown at 4v4 / 4v5)
            lastPickContainer = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 1, 0, 0),
                Margin = new Thickness(0, 12, 0, 0),
                Padding = new Thickness(0, 12, 0, 0),
                Visibility = Visibility.Collapsed
            };
            lastPickHost = new StackPanel();
            lastPickContainer.Child = lastPickHost;
            sp.Children.Add(lastPickContainer);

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

            // Header + Radiant/Dire toggle
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            head.Children.Add(new TextBlock { Text = "Выбор героя", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, VerticalAlignment = VerticalAlignment.Center });
            StackPanel targetSp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            targetRadBtn = MakeFlatButton("Свет", Theme.RadiantDim, Theme.Text1, Theme.Radiant, new Thickness(11, 5, 11, 5), new CornerRadius(6), delegate { activeTarget = "radiant"; RenderAll(); });
            targetRadBtn.FontSize = 12;
            targetRadBtn.Margin = new Thickness(0, 0, 4, 0);
            targetDireBtn = MakeFlatButton("Тьма", Theme.Bg, Theme.Text2, Theme.Border, new Thickness(11, 5, 11, 5), new CornerRadius(6), delegate { activeTarget = "dire"; RenderAll(); });
            targetDireBtn.FontSize = 12;
            targetSp.Children.Add(targetRadBtn);
            targetSp.Children.Add(targetDireBtn);
            DockPanel.SetDock(targetSp, Dock.Right);
            head.Children.Add(targetSp);
            sp.Children.Add(head);

            // Search box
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
            searchBox.GotKeyboardFocus += delegate { CancelHotkeyListening(); };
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

            // Attribute filter row
            Grid attrRow = new Grid { Margin = new Thickness(0, 0, 0, 10) };
            string[][] attrs = new string[][] {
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

                StackPanel aInner = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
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

            // Hero grid inside scroll viewer (NO attribute dots, NO footer!)
            gridScroll = new ScrollViewer
            {
                Height = 560,
                VerticalScrollBarVisibility = ScrollBarVisibility.Visible,
                HorizontalScrollBarVisibility = ScrollBarVisibility.Disabled,
                Focusable = false
            };
            heroGrid = new UniformGrid { Columns = 4, VerticalAlignment = VerticalAlignment.Top };
            gridScroll.Content = heroGrid;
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

            // Tabs header bar
            Border tabBar = new Border
            {
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(0, 0, 0, 1),
                Padding = new Thickness(16, 0, 16, 0)
            };
            DockPanel tdp = new DockPanel();
            StackPanel tabsRow = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };

            string[][] tabs = new string[][] {
                new string[] { "overview", "Обзор" },
                new string[] { "recommend", "Рекомендации" },
                new string[] { "strengths", "Сильные и слабые" },
                new string[] { "items", "Предметы" }
            };
            foreach (string[] t in tabs)
            {
                string tId = t[0];
                string tLbl = t[1];
                Grid tg = new Grid { Margin = new Thickness(0, 0, 8, 0) };
                System.Windows.Controls.Button tb = MakeFlatButton(tLbl, Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(12, 14, 12, 14), new CornerRadius(0), delegate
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

            // Side switcher (shown on Recommend & Items tabs)
            sideSwitchWrap = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            sideSwitchWrap.Children.Add(new TextBlock { Text = "Анализ для:", FontSize = 12, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) });
            Border segBg = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(2) };
            StackPanel segSp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            sideRadBtn = MakeFlatButton("Свет", Theme.Surface3, Theme.Text1, Theme.Transparent, new Thickness(10, 5, 10, 5), new CornerRadius(6), delegate { viewSide = "radiant"; SaveState(); RenderAll(); });
            sideRadBtn.FontSize = 12;
            sideDireBtn = MakeFlatButton("Тьма", Theme.Transparent, Theme.Text2, Theme.Transparent, new Thickness(10, 5, 10, 5), new CornerRadius(6), delegate { viewSide = "dire"; SaveState(); RenderAll(); });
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

        // ===== Render Helpers =====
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

        private void RenderAll()
        {
            targetRadBtn.Background = activeTarget == "radiant" ? Theme.RadiantDim : Theme.Bg;
            targetRadBtn.BorderBrush = activeTarget == "radiant" ? Theme.Radiant : Theme.Border;
            targetRadBtn.Foreground = activeTarget == "radiant" ? Theme.Text1 : Theme.Text2;

            targetDireBtn.Background = activeTarget == "dire" ? Theme.DireDim : Theme.Bg;
            targetDireBtn.BorderBrush = activeTarget == "dire" ? Theme.Dire : Theme.Border;
            targetDireBtn.Foreground = activeTarget == "dire" ? Theme.Text1 : Theme.Text2;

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
            RenderHeroGrid();
            RefreshAnalysisAndArena();
        }

        private void RenderHeroGrid()
        {
            string q = searchQuery.Trim().ToLowerInvariant();
            string mapAttr = attrFilter == "uni" ? "all" : attrFilter;
            List<int> sortedTaken = radiantIds.Concat(direIds).OrderBy(x => x).ToList();
            List<int> sortedPool = myPool.OrderBy(x => x).ToList();
            string gridSig = mapAttr + "|" + attrFilter + "|" + q + "|" +
                             string.Join(",", sortedTaken.ConvertAll(x => x.ToString()).ToArray()) + "|" +
                             string.Join(",", sortedPool.ConvertAll(x => x.ToString()).ToArray());
            if (gridRenderedOnce && gridSig == lastGridSig) return;
            lastGridSig = gridSig;
            gridRenderedOnce = true;

            double prevGridOffset = gridScroll != null ? gridScroll.VerticalOffset : 0;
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
                        hit = hp.ru.Any(a => a.ToLowerInvariant().Contains(q));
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
                    Cursor = isTaken ? System.Windows.Input.Cursors.Arrow : System.Windows.Input.Cursors.Hand,
                    ToolTip = isTaken ? (h.name + " (уже в драфте)") : (h.name + (inPool ? " (в вашем пуле • ПКМ — убрать)" : " (ПКМ — добавить в пул)"))
                };

                Grid g = new Grid();
                System.Windows.Controls.Image img = new System.Windows.Controls.Image
                {
                    Stretch = Stretch.UniformToFill
                };
                RenderOptions.SetBitmapScalingMode(img, BitmapScalingMode.Linear);
                BindHeroImage(img, h, true);
                g.Children.Add(img);

                // Bottom gradient scrim + hero name (NO attribute dots!)
                Border scrim = new Border
                {
                    VerticalAlignment = VerticalAlignment.Bottom,
                    Padding = new Thickness(2, 8, 2, 2),
                    Background = Theme.HeroScrim
                };
                scrim.Child = new TextBlock
                {
                    Text = h.name,
                    FontSize = 9,
                    Foreground = Theme.Text1,
                    TextAlignment = TextAlignment.Center,
                    TextTrimming = TextTrimming.CharacterEllipsis
                };
                g.Children.Add(scrim);
                tile.Child = g;

                if (!isTaken)
                {
                    int hid = h.id;
                    HeroData hRef = h;
                    tile.MouseEnter += delegate { tile.BorderBrush = Theme.Accent; };
                    tile.MouseLeave += delegate { tile.BorderBrush = myPool.Contains(hid) ? Theme.Accent : Theme.Border; };
                    tile.MouseLeftButtonUp += delegate { AddHero(hid, null); };
                    tile.MouseRightButtonUp += delegate(object s, MouseButtonEventArgs e) { e.Handled = true; TogglePoolHero(hRef); };
                }

                heroGrid.Children.Add(tile);
            }
            if (gridScroll != null && prevGridOffset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
                {
                    if (gridScroll != null) gridScroll.ScrollToVerticalOffset(prevGridOffset);
                });
            }
        }

        private void RefreshAnalysisAndArena()
        {
            double prevPageOffset = pageScroll != null ? pageScroll.VerticalOffset : 0;
            bool sameTab = (activeTab == lastRenderedTab);
            lastRenderedTab = activeTab;
            activeImgBindings.Clear();
            List<HeroData> rad = GetTeamHeroes("radiant");
            List<HeroData> dire = GetTeamHeroes("dire");
            MatchupAnalysis mu = engine.AnalyzeMatchup(rad, dire, radRoles, direRoles);

            if (myRadBtn != null && myDireBtn != null)
            {
                bool rMine = mySide == "radiant";
                myRadBtn.Background = rMine ? Theme.RadiantDim : Theme.Transparent;
                myRadBtn.BorderBrush = rMine ? Theme.RadiantBorder : Theme.Border;
                myRadBtn.Foreground = rMine ? Theme.Radiant : Theme.Text3;

                myDireBtn.Background = !rMine ? Theme.DireDim : Theme.Transparent;
                myDireBtn.BorderBrush = !rMine ? Theme.DireBorder : Theme.Border;
                myDireBtn.Foreground = !rMine ? Theme.Dire : Theme.Text3;
            }

            radMetaText.Text = string.Format("{0}/5 героев", rad.Count);
            direMetaText.Text = string.Format("{0}/5 героев", dire.Count);
            RenderTeamSlots(radiantSlotsGrid, "radiant", rad, mu.Radiant.PosInfo);
            RenderTeamSlots(direSlotsGrid, "dire", dire, mu.Dire.PosInfo);

            radProbText.Text = string.Format("{0:0.0}%", mu.RadWinProb);
            direProbText.Text = string.Format("{0:0.0}%", mu.DireWinProb);
            tugFill.Width = Math.Max(0, Math.Min(244, 244.0 * (mu.RadWinProb / 100.0)));
            verdictTitle.Text = mu.VerdictTitle;
            verdictNote.Text = mu.VerdictNote;

            RenderLastPickBanner();

            tabContent.Children.Clear();
            if (activeTab == "overview") RenderOverviewTab(mu, rad, dire);
            else if (activeTab == "recommend") RenderRecommendTab();
            else if (activeTab == "strengths") RenderStrengthsTab(mu);
            else if (activeTab == "items") RenderItemsTab();
            RefreshOverlay();
            if (pageScroll != null && sameTab && prevPageOffset > 0)
            {
                Dispatcher.BeginInvoke(DispatcherPriority.Loaded, (Action)delegate
                {
                    if (pageScroll != null) pageScroll.ScrollToVerticalOffset(prevPageOffset);
                });
            }
        }

        private void RenderTeamSlots(Grid container, string side, List<HeroData> list, PositionInfo posInfo)
        {
            container.Children.Clear();
            SolidColorBrush sideBorder = side == "radiant" ? Theme.RadiantBorder : Theme.DireBorder;

            for (int i = 0; i < 5; i++)
            {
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

                    // Bottom name
                    Border scrim = new Border
                    {
                        VerticalAlignment = VerticalAlignment.Bottom,
                        Padding = new Thickness(3, 12, 3, 3),
                        Background = Theme.HeroSlotScrim
                    };
                    scrim.Child = new TextBlock
                    {
                        Text = h.name,
                        FontSize = 10,
                        FontWeight = FontWeights.Medium,
                        Foreground = Theme.Text1,
                        TextAlignment = TextAlignment.Center,
                        TextTrimming = TextTrimming.CharacterEllipsis
                    };
                    g.Children.Add(scrim);

                    // Role badge (click to cycle 1..5 -> auto)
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
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Left,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(4, 4, 0, 0),
                        Cursor = System.Windows.Input.Cursors.Hand,
                        ToolTip = string.Format("{0} (клик — сменить роль)", engine.GetPosLabel(pos))
                    };
                    roleBadge.Child = new TextBlock
                    {
                        Text = pos.ToString(),
                        FontSize = 10,
                        FontFamily = Theme.Mono,
                        Foreground = verified ? Theme.Accent : Theme.Text2,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    roleBadge.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                    {
                        e.Handled = true;
                        CycleHeroRole(sSide, hid);
                    };
                    g.Children.Add(roleBadge);

                    // Remove X button (shown on hover)
                    Border rmBtn = new Border
                    {
                        Width = 18,
                        Height = 18,
                        CornerRadius = new CornerRadius(4),
                        Background = Theme.B("#DB0E1013"),
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1),
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Right,
                        VerticalAlignment = VerticalAlignment.Top,
                        Margin = new Thickness(0, 4, 4, 0),
                        Cursor = System.Windows.Input.Cursors.Hand,
                        Opacity = 0
                    };
                    rmBtn.Child = new TextBlock
                    {
                        Text = "×",
                        FontSize = 12,
                        Foreground = Theme.Text2,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center,
                        Margin = new Thickness(0, -1, 0, 0)
                    };
                    rmBtn.MouseLeftButtonUp += delegate(object s, MouseButtonEventArgs e)
                    {
                        e.Handled = true;
                        RemoveHero(sSide, hid);
                    };
                    g.Children.Add(rmBtn);
                    slot.MouseEnter += delegate { rmBtn.Opacity = 1; };
                    slot.MouseLeave += delegate { rmBtn.Opacity = 0; };

                    slot.Child = g;
                }
                else
                {
                    bool isNext = activeTarget == side && i == list.Count;
                    slot.Background = Theme.Bg;
                    slot.BorderBrush = isNext ? Theme.Accent : Theme.BorderStrong;
                    slot.Cursor = System.Windows.Input.Cursors.Hand;
                    string sSide = side;
                    slot.Child = new TextBlock
                    {
                        Text = "Слот " + (i + 1),
                        FontSize = 11,
                        Foreground = Theme.Text3,
                        HorizontalAlignment = System.Windows.HorizontalAlignment.Center,
                        VerticalAlignment = VerticalAlignment.Center
                    };
                    slot.MouseLeftButtonUp += delegate
                    {
                        CancelHotkeyListening();
                        activeTarget = sSide;
                        RenderAll();
                        searchBox.Focus();
                    };
                }

                Grid.SetColumn(slot, i);
                container.Children.Add(slot);
            }
        }

        // ===== Last-Pick Spotlight (4v4 / 4v5 / 5v4) =====
        private void RenderLastPickBanner()
        {
            lastPickHost.Children.Clear();
            string side;
            bool bothFour;
            bool active = TryResolveLastPickSide(out side, out bothFour);

            if (!active)
            {
                lastPickRoleOverride = 0;
                lastPickRoleSide = "";
                lastPickContainer.Visibility = Visibility.Collapsed;
                return;
            }

            if (!string.IsNullOrEmpty(lastPickRoleSide) && lastPickRoleSide != side)
            {
                lastPickRoleOverride = 0;
                lastPickRoleSide = "";
            }

            string opp = side == "radiant" ? "dire" : "radiant";
            List<HeroData> ally = GetTeamHeroes(side);
            List<HeroData> enemy = GetTeamHeroes(opp);
            Dictionary<int, int> aRoles = side == "radiant" ? radRoles : direRoles;
            HashSet<int> pf = (poolOnly && myPool.Count > 0) ? myPool : null;
            int emptyRole = side == "radiant" ? radEmptyRole : direEmptyRole;
            LastPickAdvice lp = engine.GetLastPickAdvice(ally, enemy, aRoles, lastPickRoleOverride, pf, emptyRole);

            lastPickContainer.Visibility = Visibility.Visible;

            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            StackPanel hl = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
            Border badge = new Border
            {
                Background = Theme.AccentDim,
                BorderBrush = Theme.AccentBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(5),
                Padding = new Thickness(8, 2, 8, 2),
                Margin = new Thickness(0, 0, 10, 0)
            };
            badge.Child = new TextBlock { Text = "Ластпик", FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Accent };
            hl.Children.Add(badge);
            string sideGen = side == "radiant" ? "Света" : "Тьмы";
            string roleNote = lp.RoleMeta.Source == "exact" ? ("свободная роль: " + lp.RoleMeta.Label)
                : lp.RoleMeta.Source == "manual" ? ("выбрана роль: " + lp.RoleMeta.Label)
                : ("основная свободная роль: " + lp.RoleMeta.Label);
            hl.Children.Add(new TextBlock { Text = "Рекомендация для " + sideGen, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            hl.Children.Add(new TextBlock { Text = "• " + roleNote, FontSize = 12, Foreground = Theme.Text2, VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(hl);

            StackPanel hr = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            if (bothFour)
            {
                Border swBg = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(2), Margin = new Thickness(0, 0, 10, 0) };
                StackPanel swSp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                System.Windows.Controls.Button bR = MakeFlatButton("Свет", side == "radiant" ? Theme.RadiantDim : Theme.Transparent, side == "radiant" ? Theme.Text1 : Theme.Text2, Theme.Transparent, new Thickness(9, 4, 9, 4), new CornerRadius(4), delegate { viewSide = "radiant"; lastPickRoleOverride = 0; lastPickRoleSide = ""; SaveState(); RenderAll(); });
                bR.FontSize = 11;
                System.Windows.Controls.Button bD = MakeFlatButton("Тьма", side == "dire" ? Theme.DireDim : Theme.Transparent, side == "dire" ? Theme.Text1 : Theme.Text2, Theme.Transparent, new Thickness(9, 4, 9, 4), new CornerRadius(4), delegate { viewSide = "dire"; lastPickRoleOverride = 0; lastPickRoleSide = ""; SaveState(); RenderAll(); });
                bD.FontSize = 11;
                swSp.Children.Add(bR);
                swSp.Children.Add(bD);
                swBg.Child = swSp;
                hr.Children.Add(swBg);
            }

            // Role override pills 1..5
            for (int p = 1; p <= 5; p++)
            {
                int pos = p;
                bool isAct = pos == lp.RoleMeta.Role;
                bool isMiss = lp.RoleMeta.Missing.Contains(pos);
                System.Windows.Controls.Button rb = MakeFlatButton(
                    pos.ToString(),
                    isAct ? Theme.AccentDim : Theme.Bg,
                    isAct ? Theme.Accent : (isMiss ? Theme.Text1 : Theme.Text2),
                    isAct ? Theme.Accent : (isMiss ? Theme.AccentBorder : Theme.Border),
                    new Thickness(7, 3, 7, 3),
                    new CornerRadius(5),
                    delegate { lastPickRoleOverride = pos; lastPickRoleSide = side; RefreshAnalysisAndArena(); });
                rb.FontFamily = Theme.Mono;
                rb.FontSize = 11;
                rb.ToolTip = engine.GetPosLabel(pos);
                rb.Margin = new Thickness(0, 0, 4, 0);
                hr.Children.Add(rb);
            }

            System.Windows.Controls.Button allBtn = MakeFlatButton("Все варианты →", Theme.Surface2, Theme.Text2, Theme.Border, new Thickness(10, 4, 10, 4), new CornerRadius(6), delegate
            {
                viewSide = side;
                roleFilter = lp.RoleMeta.Role;
                activeTab = "recommend";
                SaveState();
                RenderAll();
            });
            allBtn.FontSize = 11;
            allBtn.Margin = new Thickness(6, 0, 0, 0);
            hr.Children.Add(allBtn);

            DockPanel.SetDock(hr, Dock.Right);
            head.Children.Add(hr);
            lastPickHost.Children.Add(head);

            // Top 3 recommendation cards (or empty state)
            if (lp.Top.Count == 0)
            {
                Border emptyLp = new Border
                {
                    Background = Theme.Bg,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(14, 12, 14, 12)
                };
                string emptyMsg = pf != null
                    ? ("В вашем пуле нет свободных героев для роли «" + lp.RoleMeta.Label + "». Отключите фильтр «Мой пул» или выберите другую роль.")
                    : ("Нет подходящих свободных героев для роли «" + lp.RoleMeta.Label + "».");
                emptyLp.Child = new TextBlock { Text = emptyMsg, FontSize = 12, Foreground = Theme.Text3, TextWrapping = TextWrapping.Wrap };
                lastPickHost.Children.Add(emptyLp);
                return;
            }

            Grid picks = new Grid();
            picks.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.45, GridUnitType.Star) });
            picks.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            picks.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            for (int i = 0; i < lp.Top.Count; i++)
            {
                HeroRecommendation item = lp.Top[i];
                bool primary = i == 0;
                Border card = new Border
                {
                    Background = primary ? Theme.Surface2 : Theme.Bg,
                    BorderBrush = primary ? Theme.AccentBorder : Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(10),
                    Margin = new Thickness(i == 0 ? 0 : 10, 0, 0, 0)
                };
                Grid cg = new Grid();
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(primary ? 88 : 72) });
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                cg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border imgBox = new Border { Width = primary ? 84 : 68, Height = primary ? 48 : 40, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, item.Hero, false);
                imgBox.Child = im;
                cg.Children.Add(imgBox);

                StackPanel body = new StackPanel { Margin = new Thickness(8, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center };
                StackPanel nr = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                nr.Children.Add(new TextBlock { Text = "#" + (i + 1), FontFamily = Theme.Mono, FontSize = 11, FontWeight = FontWeights.SemiBold, Foreground = Theme.Accent, Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
                nr.Children.Add(new TextBlock { Text = item.Hero.name, FontSize = primary ? 13.5 : 12.5, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 6, 0) });
                nr.Children.Add(new TextBlock { Text = string.Format("WR {0:0.0}%", item.Wr), FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
                body.Children.Add(nr);
                string rTxt = item.GoodReasons.Count > 0
                    ? string.Join(" • ", item.GoodReasons.Take(primary ? 2 : 1).Select(r => r.Text).ToArray())
                    : string.Format("Хорошая посадка на роль {0} и винрейт {1:0.0}%.", lp.RoleMeta.Label.ToLowerInvariant(), item.Wr);
                body.Children.Add(new TextBlock { Text = rTxt, FontSize = 11, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxHeight = 32, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) });
                Grid.SetColumn(body, 1);
                cg.Children.Add(body);

                StackPanel right = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
                Border sb = new Border { Background = Theme.RadiantDim, BorderBrush = Theme.RadiantBorder, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(5), Padding = new Thickness(7, 2, 7, 2), HorizontalAlignment = System.Windows.HorizontalAlignment.Right, Margin = new Thickness(0, 0, 0, 5) };
                sb.Child = new TextBlock { Text = (item.Score > 0 ? "+" : "") + item.Score.ToString("0.0"), FontFamily = Theme.Mono, FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = Theme.Radiant };
                right.Children.Add(sb);
                int hid = item.Hero.id;
                string sSide = side;
                System.Windows.Controls.Button pk = MakeFlatButton("+ В пик", Theme.Surface3, Theme.Text1, Theme.Border, new Thickness(8, 3, 8, 3), new CornerRadius(5), delegate { AddHero(hid, sSide); });
                pk.FontSize = 10.5;
                right.Children.Add(pk);
                Grid.SetColumn(right, 2);
                cg.Children.Add(right);

                card.Child = cg;
                Grid.SetColumn(card, i);
                picks.Children.Add(card);
            }
            lastPickHost.Children.Add(picks);
        }

        // ===== Tab: Overview (no 4-box strip, no extra captions + Lane Breakdown!) =====
        private void RenderOverviewTab(MatchupAnalysis mu, List<HeroData> rad, List<HeroData> dire)
        {
            bool hasRad = rad.Count > 0;
            bool hasDire = dire.Count > 0;
            Grid top = new Grid { Margin = new Thickness(0, 0, 0, 14) };
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1.25, GridUnitType.Star) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            top.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            // 8-axis comparison card
            Border axCard = MakeCard();
            StackPanel axSp = new StackPanel();
            axSp.Children.Add(new TextBlock { Text = "Сравнение сторон драфта", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 12) });
            foreach (AxisDef ax in engine.Axes)
            {
                if (ax.key == "surv") continue;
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

                TextBlock lVal = new TextBlock { Text = hasRad ? rRaw.ToString("0.0") : "–", FontFamily = Theme.Mono, FontSize = 12, Foreground = rv > dv + 3 ? Theme.Radiant : Theme.Text2, TextAlignment = TextAlignment.Right, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 8, 0) };
                row.Children.Add(lVal);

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

            // Timing curve card (NO bottom explanation caption!)
            Border tmCard = MakeCard();
            StackPanel tmSp = new StackPanel();
            DockPanel tmHead = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            tmHead.Children.Add(new TextBlock { Text = "Пики силы по времени", FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            StackPanel leg = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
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

            // Counterpicks 2-col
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

            // Lanes Breakdown (Top / Mid / Bot)
            List<LaneMatchup> lanes = engine.AnalyzeLanes(rad, dire, mu.Radiant.PosInfo, mu.Dire.PosInfo);
            if (lanes.Count > 0)
            {
                Border laneCard = MakeCard();
                laneCard.Margin = new Thickness(0, 0, 0, 14);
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
                    TextBlock vt = new TextBlock { Text = lm.Verdict, FontSize = 10.5, FontWeight = FontWeights.Medium, Foreground = vColor, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
                    DockPanel.SetDock(vt, Dock.Right);
                    lhd.Children.Add(vt);
                    lsp.Children.Add(lhd);

                    DockPanel vs = new DockPanel { Margin = new Thickness(0, 0, 0, 6) };
                    StackPanel rAv = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                    foreach (HeroData h in lm.RadHeroes) { rAv.Children.Add(MakeMiniHero(h)); rAv.Children.Add(new Border { Width = 3 }); }
                    vs.Children.Add(rAv);
                    StackPanel dAv = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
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

            // Gameplans
            if (mu.RadPlan.Count > 0 || mu.DirePlan.Count > 0)
            {
                Grid pGrid = new Grid();
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
                pGrid.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

                Border radP = BuildPlanCard("План на игру: Свет", mu.RadPlan, Theme.Radiant);
                Grid.SetColumn(radP, 0);
                pGrid.Children.Add(radP);

                Border direP = BuildPlanCard("План на игру: Тьма", mu.DirePlan, Theme.Dire);
                Grid.SetColumn(direP, 2);
                pGrid.Children.Add(direP);
                tabContent.Children.Add(pGrid);
            }
        }

        private FrameworkElement BuildTimingCanvas(TeamAnalysis rad, TeamAnalysis dire)
        {
            double W = 380, H = 175, padL = 32, padR = 14, padT = 16, padB = 28;
            double iw = W - padL - padR, ih = H - padT - padB;
            double[] xs = new double[] { padL, padL + iw * 0.5, padL + iw };
            Func<double, double> ym = v => padT + ih - ((Math.Max(10, Math.Min(100, v)) - 10) / 90.0) * ih;

            Canvas c = new Canvas { Width = W, Height = H };
            int[] ticks = new int[] { 25, 50, 75, 100 };
            foreach (int val in ticks)
            {
                double y = ym(val);
                Line ln = new Line { X1 = padL, X2 = W - padR, Y1 = y, Y2 = y, Stroke = Theme.Border, StrokeThickness = 1, StrokeDashArray = new DoubleCollection(new double[] { 3, 3 }) };
                c.Children.Add(ln);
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
                System.Windows.Point p0 = new System.Windows.Point(xs[0], ym(vals[0]));
                System.Windows.Point p1 = new System.Windows.Point(xs[1], ym(vals[1]));
                System.Windows.Point p2 = new System.Windows.Point(xs[2], ym(vals[2]));

                PathFigure pf = new PathFigure { StartPoint = p0 };
                pf.Segments.Add(new BezierSegment(new System.Windows.Point((p0.X + p1.X) / 2, p0.Y), new System.Windows.Point((p0.X + p1.X) / 2, p1.Y), p1, true));
                pf.Segments.Add(new BezierSegment(new System.Windows.Point((p1.X + p2.X) / 2, p1.Y), new System.Windows.Point((p1.X + p2.X) / 2, p2.Y), p2, true));
                PathGeometry pg = new PathGeometry();
                pg.Figures.Add(pf);
                System.Windows.Shapes.Path path = new System.Windows.Shapes.Path { Data = pg, Stroke = brush, StrokeThickness = 2.2 };
                c.Children.Add(path);

                foreach (System.Windows.Point pt in new System.Windows.Point[] { p0, p1, p2 })
                {
                    Ellipse el = new Ellipse { Width = 8, Height = 8, Fill = Theme.Surface1, Stroke = brush, StrokeThickness = 2 };
                    Canvas.SetLeft(el, pt.X - 4);
                    Canvas.SetTop(el, pt.Y - 4);
                    c.Children.Add(el);
                }
            };

            drawCurve(new double[] { dire.EarlyTiming, dire.MidTiming, dire.LateTiming }, Theme.Dire);
            drawCurve(new double[] { rad.EarlyTiming, rad.MidTiming, rad.LateTiming }, Theme.Radiant);

            Viewbox vb = new Viewbox { Child = c, Stretch = Stretch.Uniform, MaxHeight = 185 };
            return vb;
        }

        private Border BuildCounterCard(string title, List<CounterEntry> list, bool isRad)
        {
            Border card = MakeCard();
            StackPanel sp = new StackPanel();
            DockPanel head = new DockPanel { Margin = new Thickness(0, 0, 0, 10) };
            head.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            TextBlock cnt = new TextBlock { Text = list.Count.ToString(), FontFamily = Theme.Mono, FontSize = 12, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            DockPanel.SetDock(cnt, Dock.Right);
            head.Children.Add(cnt);
            sp.Children.Add(head);

            if (list.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Явных курируемых контрпиков пока нет.", FontSize = 12, Foreground = Theme.Text3, Margin = new Thickness(0, 4, 0, 4) });
            }
            else
            {
                foreach (CounterEntry ce in list.Take(5))
                {
                    Border row = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 0, 7) };
                    StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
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

        private Border BuildPlanCard(string title, List<string> pts, SolidColorBrush dotColor)
        {
            Border card = MakeCard();
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 10) });
            foreach (string pt in pts)
            {
                Border row = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10, 8, 10, 8), Margin = new Thickness(0, 0, 0, 6) };
                StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                rp.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = dotColor, Margin = new Thickness(0, 5, 9, 0), VerticalAlignment = VerticalAlignment.Top });
                rp.Children.Add(new TextBlock { Text = pt, FontSize = 12, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 360 });
                row.Child = rp;
                sp.Children.Add(row);
            }
            card.Child = sp;
            return card;
        }

        // ===== Tab: Recommendations (no numbers in parens, no right-side text, no OpenDota lines!) =====
        private void RenderRecommendTab()
        {
            string side = viewSide;
            string opp = side == "radiant" ? "dire" : "radiant";
            List<HeroData> ally = GetTeamHeroes(side);
            List<HeroData> enemy = GetTeamHeroes(opp);
            Dictionary<int, int> aRoles = side == "radiant" ? radRoles : direRoles;
            string lpSideTmp;
            bool lpBothFourTmp;
            bool isLpSide = TryResolveLastPickSide(out lpSideTmp, out lpBothFourTmp) && lpSideTmp == side;
            HashSet<int> pf = (poolOnly && myPool.Count > 0) ? myPool : null;
            RecommendationSet recs = engine.RecommendHeroes(ally, enemy, roleFilter, aRoles, isLpSide && roleFilter > 0, 10, pf);
            bool isFull = ally.Count >= 5;

            DockPanel fRow = new DockPanel { Margin = new Thickness(0, 0, 0, 14) };
            StackPanel chips = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
            string[][] filters = new string[][] {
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
                System.Windows.Controls.Button cb = MakeFlatButton(
                    f[1],
                    act ? Theme.AccentDim : Theme.Surface2,
                    act ? Theme.Text1 : Theme.Text2,
                    act ? Theme.Accent : Theme.Border,
                    new Thickness(12, 6, 12, 6),
                    new CornerRadius(6),
                    delegate { roleFilter = rf; RefreshAnalysisAndArena(); });
                cb.FontSize = 12;
                cb.FontWeight = FontWeights.Medium;
                cb.Margin = new Thickness(0, 0, 5, 0);
                chips.Children.Add(cb);
            }
            fRow.Children.Add(chips);

            // Personal Hero Pool toggle chip (right-click heroes in picker to add/remove)
            System.Windows.Controls.Button poolBtn = MakeFlatButton(
                myPool.Count > 0 ? ("Мой пул (" + myPool.Count + ")") : "Мой пул (ПКМ)",
                poolOnly ? Theme.AccentDim : Theme.Surface2,
                poolOnly ? Theme.Accent : Theme.Text2,
                poolOnly ? Theme.Accent : Theme.Border,
                new Thickness(10, 5, 10, 5),
                new CornerRadius(6),
                delegate
                {
                    if (myPool.Count == 0) { ShowToast("Нажмите ПКМ по героям слева, чтобы добавить их в пул"); return; }
                    poolOnly = !poolOnly;
                    SaveState();
                    RefreshAnalysisAndArena();
                });
            poolBtn.FontSize = 11.5;
            poolBtn.Margin = new Thickness(6, 0, 0, 0);
            DockPanel.SetDock(poolBtn, Dock.Right);
            fRow.Children.Add(poolBtn);

            if (isLpSide)
            {
                int emptyRole = side == "radiant" ? radEmptyRole : direEmptyRole;
                int lpOverride = (lastPickRoleSide == side) ? lastPickRoleOverride : 0;
                LastPickRoleMeta lpMeta = engine.PickLastPickRole(engine.AssignPositions(ally, aRoles), lpOverride, emptyRole);
                if (roleFilter != lpMeta.Role)
                {
                    System.Windows.Controls.Button hint = MakeFlatButton("Ластпик: " + lpMeta.Label + " →", Theme.Transparent, Theme.Accent, Theme.Transparent, new Thickness(6, 4, 6, 4), new CornerRadius(4), delegate { roleFilter = lpMeta.Role; RefreshAnalysisAndArena(); });
                    hint.FontSize = 12;
                    DockPanel.SetDock(hint, Dock.Right);
                    fRow.Children.Add(hint);
                }
            }
            tabContent.Children.Add(fRow);

            Grid g2 = new Grid();
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(14) });
            g2.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            Border goodCard = BuildRecColumn("Хорошо подойдут", recs.Good, true, isFull, side);
            Grid.SetColumn(goodCard, 0);
            g2.Children.Add(goodCard);

            Border badCard = BuildRecColumn("Плохо подойдут", recs.Bad, false, isFull, side);
            Grid.SetColumn(badCard, 2);
            g2.Children.Add(badCard);

            tabContent.Children.Add(g2);
        }

        private Border BuildRecColumn(string title, List<HeroRecommendation> list, bool isGood, bool isFull, string side)
        {
            Border card = MakeCard();
            StackPanel sp = new StackPanel();
            sp.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 12) });

            if (list.Count == 0)
            {
                string emptyMsg;
                if (poolOnly && myPool.Count > 0)
                    emptyMsg = "В вашем пуле нет подходящих свободных героев под выбранные фильтры.";
                else if (roleFilter >= 1 && roleFilter <= 5)
                    emptyMsg = "Нет свободных героев для роли «" + engine.GetPosLabel(roleFilter) + "».";
                else
                    emptyMsg = "Подходящих свободных героев не найдено.";
                sp.Children.Add(new TextBlock { Text = emptyMsg, FontSize = 12, Foreground = Theme.Text3, TextWrapping = TextWrapping.Wrap, Margin = new Thickness(0, 4, 0, 4) });
                card.Child = sp;
                return card;
            }

            foreach (HeroRecommendation item in list)
            {
                Border row = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(11), Margin = new Thickness(0, 0, 0, 8) };
                Grid rg = new Grid();
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(76) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
                rg.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

                Border pBox = new Border { Width = 72, Height = 42, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), VerticalAlignment = VerticalAlignment.Top };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, item.Hero, false);
                pBox.Child = im;
                rg.Children.Add(pBox);

                StackPanel mid = new StackPanel { Margin = new Thickness(8, 0, 8, 0) };
                StackPanel topLine = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                topLine.Children.Add(new TextBlock { Text = item.Hero.name, FontSize = 13, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 7, 0) });
                List<int> pList = new List<int>(item.Profile.pos);
                if (roleFilter >= 1 && roleFilter <= 5) pList = pList.OrderBy(p => p == roleFilter ? 0 : 1).ToList();
                string posTxt = string.Join(", ", pList.Take(3).Select(p => engine.GetPosLabel(p)).ToArray());
                topLine.Children.Add(new TextBlock { Text = string.Format("{0} • WR {1:0.0}%", posTxt, item.Wr), FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, VerticalAlignment = VerticalAlignment.Center });
                mid.Children.Add(topLine);

                List<ReasonEntry> reasons = isGood ? item.GoodReasons : item.BadReasons;
                if (reasons.Count > 0)
                {
                    foreach (ReasonEntry r in reasons)
                    {
                        StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
                        SolidColorBrush dc = r.Type == "synergy" ? Theme.Accent : (isGood ? Theme.Radiant : Theme.Dire);
                        rp.Children.Add(new Ellipse { Width = 5, Height = 5, Fill = dc, Margin = new Thickness(0, 5, 6, 0), VerticalAlignment = VerticalAlignment.Top });
                        rp.Children.Add(new TextBlock { Text = r.Text, FontSize = 11.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 });
                        mid.Children.Add(rp);
                    }
                }
                else
                {
                    string fb = isGood
                        ? string.Format("Хороший мета-винрейт ({0:0.0}%) и нейтральная посадка в драфт.", item.Wr)
                        : string.Format("Низкий винрейт в патче ({0:0.0}%) или слабое соответствие драфту.", item.Wr);
                    StackPanel rp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 3, 0, 0) };
                    rp.Children.Add(new Ellipse { Width = 5, Height = 5, Fill = isGood ? Theme.Radiant : Theme.Dire, Margin = new Thickness(0, 5, 6, 0), VerticalAlignment = VerticalAlignment.Top });
                    rp.Children.Add(new TextBlock { Text = fb, FontSize = 11.5, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 280 });
                    mid.Children.Add(rp);
                }
                Grid.SetColumn(mid, 1);
                rg.Children.Add(mid);

                StackPanel rt = new StackPanel { HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Top };
                Border badge = new Border
                {
                    Background = isGood ? Theme.RadiantDim : Theme.DireDim,
                    BorderBrush = isGood ? Theme.RadiantBorder : Theme.DireBorder,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(6),
                    Padding = new Thickness(7, 2, 7, 2),
                    HorizontalAlignment = System.Windows.HorizontalAlignment.Right
                };
                badge.Child = new TextBlock { Text = (item.Score > 0 ? "+" : "") + item.Score.ToString("0.0"), FontFamily = Theme.Mono, FontSize = 11.5, FontWeight = FontWeights.Medium, Foreground = isGood ? Theme.Radiant : Theme.Dire };
                rt.Children.Add(badge);
                if (!isFull)
                {
                    int hid = item.Hero.id;
                    System.Windows.Controls.Button pk = MakeFlatButton("+ В пик", Theme.Surface2, Theme.Text1, Theme.Border, new Thickness(8, 3, 8, 3), new CornerRadius(5), delegate { AddHero(hid, side); });
                    pk.FontSize = 10.5;
                    pk.Margin = new Thickness(0, 6, 0, 0);
                    rt.Children.Add(pk);
                }
                Grid.SetColumn(rt, 2);
                rg.Children.Add(rt);

                row.Child = rg;
                sp.Children.Add(row);
            }

            card.Child = sp;
            return card;
        }

        // ===== Tab: Strengths & Weaknesses (clean, compact, no Balance label, red ! for missing roles) =====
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

            StackPanel head = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            head.Children.Add(new Border { Width = 8, Height = 8, CornerRadius = new CornerRadius(2), Background = dotColor, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            head.Children.Add(new TextBlock { Text = title, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
            sp.Children.Add(head);

            if (ta.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = "Добавьте героев, чтобы увидеть разбор драфта.", FontSize = 12, Foreground = Theme.Text3 });
                card.Child = sp;
                return card;
            }

            // Inline role coverage (covered green, missing neutral gray + small red !)
            WrapPanel rolesWp = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            for (int p = 1; p <= 5; p++)
            {
                bool cov = ta.PosInfo.Covered.Contains(p);
                StackPanel rSp = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 12, 4), ToolTip = cov ? "Роль закрыта" : "Роль не закрыта" };
                rSp.Children.Add(new TextBlock { Text = p + " " + engine.GetPosLabel(p), FontSize = 12, Foreground = cov ? Theme.Radiant : Theme.Text2 });
                if (!cov)
                    rSp.Children.Add(new TextBlock { Text = "!", FontSize = 12, FontWeight = FontWeights.Bold, Foreground = Theme.Dire, Margin = new Thickness(3, 0, 0, 0) });
                rolesWp.Children.Add(rSp);
            }
            sp.Children.Add(rolesWp);

            Func<string, int> lRank = l => l == "high" ? 0 : (l == "mid" ? 1 : 2);
            List<InsightItem> topS = ta.Strengths.OrderBy(x => lRank(x.Level)).Take(4).ToList();
            List<InsightItem> topW = ta.Weaknesses.OrderBy(x => lRank(x.Level)).Take(4).ToList();
            List<SynergyEntry> topSyn = ta.Synergies.Take(3).ToList();

            sp.Children.Add(BuildInsightSection("Сильные стороны", topS, Theme.Radiant, "Добавьте больше героев для оценки."));
            sp.Children.Add(BuildInsightSection("Слабые стороны", topW, Theme.Dire, "Критичных пробелов не найдено."));

            // Synergies
            Border synWrap = new Border { BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 0), Margin = new Thickness(0, 12, 0, 0) };
            StackPanel synSp = new StackPanel();
            DockPanel synHead = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            synHead.Children.Add(new TextBlock { Text = "Синергии", FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text2 });
            TextBlock sc = new TextBlock { Text = topSyn.Count.ToString(), FontSize = 11, FontFamily = Theme.Mono, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            DockPanel.SetDock(sc, Dock.Right);
            synHead.Children.Add(sc);
            synSp.Children.Add(synHead);
            if (topSyn.Count == 0)
            {
                synSp.Children.Add(new TextBlock { Text = "Явных комбо внутри команды нет.", FontSize = 12, Foreground = Theme.Text3 });
            }
            else
            {
                foreach (SynergyEntry s in topSyn)
                {
                    StackPanel row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 8) };
                    HeroData ha, hb;
                    engine.HeroByName.TryGetValue(s.a, out ha);
                    engine.HeroByName.TryGetValue(s.b, out hb);
                    row.Children.Add(MakeMiniHero(ha));
                    Border gap = new Border { Width = 3 };
                    row.Children.Add(gap);
                    row.Children.Add(MakeMiniHero(hb));
                    StackPanel stxt = new StackPanel { Margin = new Thickness(9, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    stxt.Children.Add(new TextBlock { Text = s.a + " + " + s.b, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
                    stxt.Children.Add(new TextBlock { Text = s.reason, FontSize = 11, Foreground = Theme.Text3, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 280 });
                    row.Children.Add(stxt);
                    synSp.Children.Add(row);
                }
            }
            synWrap.Child = synSp;
            sp.Children.Add(synWrap);

            card.Child = sp;
            return card;
        }

        private Border BuildInsightSection(string label, List<InsightItem> items, SolidColorBrush dotColor, string emptyMsg)
        {
            Border wrap = new Border { BorderBrush = Theme.Border, BorderThickness = new Thickness(0, 1, 0, 0), Padding = new Thickness(0, 12, 0, 0), Margin = new Thickness(0, 10, 0, 0) };
            StackPanel sp = new StackPanel();
            DockPanel hd = new DockPanel { Margin = new Thickness(0, 0, 0, 8) };
            hd.Children.Add(new TextBlock { Text = label, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text2 });
            TextBlock cnt = new TextBlock { Text = items.Count.ToString(), FontSize = 11, FontFamily = Theme.Mono, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Right };
            DockPanel.SetDock(cnt, Dock.Right);
            hd.Children.Add(cnt);
            sp.Children.Add(hd);

            if (items.Count == 0)
            {
                sp.Children.Add(new TextBlock { Text = emptyMsg, FontSize = 12, Foreground = Theme.Text3 });
            }
            else
            {
                foreach (InsightItem it in items)
                {
                    StackPanel row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 9) };
                    row.Children.Add(new Ellipse { Width = 6, Height = 6, Fill = dotColor, Margin = new Thickness(0, 5, 10, 0), VerticalAlignment = VerticalAlignment.Top });
                    StackPanel body = new StackPanel();
                    TextBlock t = new TextBlock { Text = it.Title, FontSize = 12.5, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 };
                    body.Children.Add(t);
                    body.Children.Add(new TextBlock { Text = it.Detail, FontSize = 11.5, Foreground = Theme.Text3, TextWrapping = TextWrapping.Wrap, MaxWidth = 370, Margin = new Thickness(0, 1, 0, 0) });
                    row.Children.Add(body);
                    sp.Children.Add(row);
                }
            }
            wrap.Child = sp;
            return wrap;
        }

        // ===== Tab: Items (NO item prices!) =====
        private void RenderItemsTab()
        {
            string side = viewSide;
            string opp = side == "radiant" ? "dire" : "radiant";
            List<HeroData> enemies = GetTeamHeroes(opp);
            string sideGen = side == "radiant" ? "Света" : "Тьмы";
            string oppGen = opp == "radiant" ? "Света" : "Тьмы";

            if (enemies.Count == 0)
            {
                Border empty = new Border { BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(10), Padding = new Thickness(32) };
                empty.Child = new TextBlock { Text = "Добавьте героев в команду " + oppGen + ", чтобы получить советы по предметам для " + sideGen + ".", FontSize = 13, Foreground = Theme.Text3, TextAlignment = TextAlignment.Center };
                tabContent.Children.Add(empty);
                return;
            }

            ItemAdvice advice = engine.GetItemAdvice(enemies);

            // Team items card
            Border tCard = MakeCard();
            tCard.Margin = new Thickness(0, 0, 0, 14);
            StackPanel tSp = new StackPanel();
            tSp.Children.Add(new TextBlock { Text = "Приоритетные командные предметы для " + sideGen, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 12) });
            if (advice.TeamItems.Count == 0)
            {
                tSp.Children.Add(new TextBlock { Text = "Добавьте больше героев противника для сводных рекомендаций на команду.", FontSize = 12, Foreground = Theme.Text3 });
            }
            else
            {
                WrapPanel wp = new WrapPanel();
                foreach (TeamItemEntry ti in advice.TeamItems)
                {
                    Border ic = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 10, 10), Width = 228 };
                    StackPanel row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                    row.Children.Add(MakeItemIcon(ti.Item, 48, 35));
                    StackPanel info = new StackPanel { Margin = new Thickness(10, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                    info.Children.Add(new TextBlock { Text = ti.Item.name, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 148 });
                    info.Children.Add(new TextBlock { Text = "Против: " + string.Join(", ", ti.Against.ToArray()), FontSize = 11, Foreground = Theme.Text3, TextTrimming = TextTrimming.CharacterEllipsis, MaxWidth = 148, Margin = new Thickness(0, 2, 0, 0) });
                    row.Children.Add(info);
                    ic.Child = row;
                    wp.Children.Add(ic);
                }
                tSp.Children.Add(wp);
            }
            tCard.Child = tSp;
            tabContent.Children.Add(tCard);

            // Per-enemy counter items
            foreach (EnemyItemBlock blk in advice.PerHero)
            {
                Border eCard = MakeCard();
                eCard.Margin = new Thickness(0, 0, 0, 12);
                StackPanel eSp = new StackPanel();

                DockPanel eh = new DockPanel { Margin = new Thickness(0, 0, 0, 12) };
                StackPanel eLeft = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                Border ep = new Border { Width = 68, Height = 38, CornerRadius = new CornerRadius(6), ClipToBounds = true, BorderBrush = Theme.Border, BorderThickness = new Thickness(1) };
                System.Windows.Controls.Image im = new System.Windows.Controls.Image { Stretch = Stretch.UniformToFill };
                RenderOptions.SetBitmapScalingMode(im, BitmapScalingMode.HighQuality);
                BindHeroImage(im, blk.Enemy, false);
                ep.Child = im;
                eLeft.Children.Add(ep);
                StackPanel eNameSp = new StackPanel { Margin = new Thickness(12, 0, 0, 0), VerticalAlignment = VerticalAlignment.Center };
                eNameSp.Children.Add(new TextBlock { Text = "Против " + blk.Enemy.name, FontSize = 14, FontWeight = FontWeights.Medium, Foreground = Theme.Text1 });
                eNameSp.Children.Add(new TextBlock { Text = "Рекомендуемые контр-предметы", FontSize = 11.5, Foreground = Theme.Text3 });
                eLeft.Children.Add(eNameSp);
                eh.Children.Add(eLeft);

                StackPanel tTags = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
                foreach (string th in blk.Threats)
                {
                    Border tb = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(6), Padding = new Thickness(8, 3, 8, 3), Margin = new Thickness(6, 0, 0, 0) };
                    tb.Child = new TextBlock { Text = th, FontSize = 11, Foreground = Theme.Text2 };
                    tTags.Children.Add(tb);
                }
                DockPanel.SetDock(tTags, Dock.Right);
                eh.Children.Add(tTags);
                eSp.Children.Add(eh);

                WrapPanel iwp = new WrapPanel();
                foreach (CounterItemEntry ci in blk.Items)
                {
                    Border rCard = new Border { Background = Theme.Bg, BorderBrush = Theme.Border, BorderThickness = new Thickness(1), CornerRadius = new CornerRadius(8), Padding = new Thickness(10), Margin = new Thickness(0, 0, 8, 8), Width = 285 };
                    StackPanel row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                    row.Children.Add(MakeItemIcon(ci.Item, 44, 32));
                    StackPanel body = new StackPanel { Margin = new Thickness(10, 0, 0, 0) };
                    StackPanel topL = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                    topL.Children.Add(new TextBlock { Text = ci.Item.name, FontSize = 12, FontWeight = FontWeights.Medium, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 6, 0) });
                    string pLbl = ci.Prio == "must" ? "Обязательно" : (ci.Prio == "team" ? "На команду" : "Ситуативно");
                    Border pBadge = new Border
                    {
                        Background = ci.Prio == "must" ? Theme.AccentDim : (ci.Prio == "team" ? Theme.RadiantDim : Theme.Surface2),
                        BorderBrush = ci.Prio == "must" ? Theme.AccentBorder : (ci.Prio == "team" ? Theme.RadiantBorder : Theme.Border),
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(4),
                        Padding = new Thickness(5, 1, 5, 1)
                    };
                    pBadge.Child = new TextBlock { Text = pLbl, FontSize = 9.5, Foreground = ci.Prio == "must" ? Theme.Accent : (ci.Prio == "team" ? Theme.Radiant : Theme.Text2) };
                    topL.Children.Add(pBadge);
                    body.Children.Add(topL);
                    body.Children.Add(new TextBlock { Text = ci.Why, FontSize = 11, Foreground = Theme.Text2, TextWrapping = TextWrapping.Wrap, MaxWidth = 205, Margin = new Thickness(0, 3, 0, 0) });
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
            return new Border
            {
                Background = Theme.Surface2,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(10),
                Padding = new Thickness(15)
            };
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

    static class Program
    {
        [DllImport("user32.dll")]
        private static extern bool SetProcessDPIAware();

        private static MainWindow activeWindow;
        private static bool handlingCrash = false;

        private static void LogCrash(string source, object errorObj)
        {
            try
            {
                string appDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaDrafter");
                if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir);
                string logPath = System.IO.Path.Combine(appDir, "crash.log");
                string text = string.Format("[{0:o}] {1}: {2}{3}{3}",
                    DateTime.UtcNow,
                    source,
                    errorObj != null ? errorObj.ToString() : "unknown",
                    Environment.NewLine);
                FileInfo fi = new FileInfo(logPath);
                if (fi.Exists && fi.Length > 1048576) File.WriteAllText(logPath, text, new UTF8Encoding(false));
                else File.AppendAllText(logPath, text, new UTF8Encoding(false));
            }
            catch { }
        }

        [STAThread]
        static int Main(string[] args)
        {
            AppDomain.CurrentDomain.UnhandledException += delegate(object sender, UnhandledExceptionEventArgs e)
            {
                LogCrash("AppDomain", e.ExceptionObject);
                if (e.IsTerminating)
                {
                    try { if (activeWindow != null) activeWindow.Cleanup(); } catch { }
                }
            };

            try { SetProcessDPIAware(); } catch { }
            try { ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072 | (SecurityProtocolType)768 | SecurityProtocolType.Tls; } catch { }

            string baseDir = AppDomain.CurrentDomain.BaseDirectory;
            if (!File.Exists(System.IO.Path.Combine(baseDir, "data", "native_data.json")))
            {
                try
                {
                    DirectoryInfo p = Directory.GetParent(baseDir.TrimEnd(System.IO.Path.DirectorySeparatorChar, System.IO.Path.AltDirectorySeparatorChar));
                    if (p != null && File.Exists(System.IO.Path.Combine(p.FullName, "data", "native_data.json"))) baseDir = p.FullName;
                }
                catch { }
            }

            foreach (string a in args)
            {
                if (string.Equals(a, "--selftest", StringComparison.OrdinalIgnoreCase))
                {
                    DraftEngine eng = new DraftEngine(baseDir);
                    HeroMatcher m = new HeroMatcher();
                    m.LoadTemplates(eng.Heroes, System.IO.Path.Combine(baseDir, "templates"));
                    Console.WriteLine(string.Format("Native selftest: heroes={0} items={1} templates={2} alt={3}", eng.Heroes.Count, eng.Items.Count, m.Count, m.AltCount));
                    return (eng.Heroes.Count >= 120 && m.Count >= 170) ? 0 : 1;
                }
            }

            // One-time seamless migration of settings from old folder name (kiruyhadraft -> DotaDrafter)
            try
            {
                string lad = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                string oldDir = System.IO.Path.Combine(lad, "kiruyhadraft");
                string newDir = System.IO.Path.Combine(lad, "DotaDrafter");
                if (Directory.Exists(oldDir))
                {
                    if (!Directory.Exists(newDir)) Directory.CreateDirectory(newDir);
                    foreach (string fn in new string[] { "calibration.json", "state.json", "hero_wr_cache.json", "matchups.json" })
                    {
                        string sp = System.IO.Path.Combine(oldDir, fn);
                        string dp = System.IO.Path.Combine(newDir, fn);
                        if (File.Exists(sp) && !File.Exists(dp)) File.Copy(sp, dp);
                    }
                }
            }
            catch { }

            bool createdNew;
            using (Mutex mx = new Mutex(true, "DotaDrafter_Native_Mutex", out createdNew))
            {
                if (!createdNew) return 0;
                System.Windows.Application app = new System.Windows.Application();
                app.DispatcherUnhandledException += delegate(object sender, DispatcherUnhandledExceptionEventArgs e)
                {
                    LogCrash("Dispatcher", e.Exception);
                    e.Handled = true;
                    if (!handlingCrash)
                    {
                        handlingCrash = true;
                        try { if (activeWindow != null) activeWindow.Cleanup(); } catch { }
                        try
                        {
                            string msg = e.Exception != null ? e.Exception.Message : "Неизвестная ошибка";
                            System.Windows.MessageBox.Show(
                                "Произошла непредвиденная ошибка. Подробности записаны в %LOCALAPPDATA%\\DotaDrafter\\crash.log.\n\n" + msg,
                                "DotaDrafter",
                                MessageBoxButton.OK,
                                MessageBoxImage.Error);
                        }
                        catch { }
                        Environment.Exit(1);
                    }
                };
                app.Resources.Add(typeof(System.Windows.Controls.ToolTip), Theme.CreateDarkToolTipStyle());
                try
                {
                    activeWindow = new MainWindow(baseDir);
                    app.Run(activeWindow);
                }
                catch (Exception ex)
                {
                    LogCrash("Startup", ex);
                    try { if (activeWindow != null) activeWindow.Cleanup(); } catch { }
                    try
                    {
                        System.Windows.MessageBox.Show(
                            "Не удалось запустить DotaDrafter. Подробности записаны в %LOCALAPPDATA%\\DotaDrafter\\crash.log.\n\n" + ex.Message,
                            "DotaDrafter",
                            MessageBoxButton.OK,
                            MessageBoxImage.Error);
                    }
                    catch { }
                    return 1;
                }
            }
            return 0;
        }
    }
}
