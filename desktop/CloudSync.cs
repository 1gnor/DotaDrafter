using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Shapes;

namespace KiruyhaDraft
{
    public class DiscordUserInfo
    {
        public string id = "";
        public string username = "";
        public string global_name = "";
        public string avatar = "";

        public string DisplayName
        {
            get
            {
                if (!string.IsNullOrEmpty(global_name)) return global_name;
                if (!string.IsNullOrEmpty(username)) return username;
                return "Discord User";
            }
        }

        public string GetAvatarUrl()
        {
            if (string.IsNullOrEmpty(id) || string.IsNullOrEmpty(avatar)) return "";
            return "https://cdn.discordapp.com/avatars/" + id + "/" + avatar + ".png?size=64";
        }
    }

    public class DiscordSession
    {
        public string AccessToken = "";
        public string RefreshToken = "";
        public long ExpiresAtUnix = 0;
        public DiscordUserInfo User = new DiscordUserInfo();
        public string LastSyncUtc = "";
    }

    public class CloudCalibrationData
    {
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
    }

    public class CloudOverlayData
    {
        public double left = -1;
        public double top = -1;
        public double width = 680;
    }

    public class SyncedSettings
    {
        public int hotkeyMods = 0x0002;
        public int hotkeyVk = 0x4C;
        public string hotkeyLabel = "Ctrl+L";
        public List<int> myPool = new List<int>();
        public string mySide = "radiant";
        public bool poolOnly = false;
        public CloudCalibrationData calibration = new CloudCalibrationData();
        public CloudOverlayData overlay = new CloudOverlayData();
        public string appVersion = "";
        public string updatedAt = "";
    }

    public class CloudLocalConfig
    {
        public string apiBaseUrl = "";
    }

    public static class CloudSyncService
    {
        public const string DiscordClientId = "1588704362782269557";
        public const int RedirectPort = 43821;
        public const string RedirectUri = "http://127.0.0.1:43821/callback";
        public const string DiscordAuthorizeUrl = "https://discord.com/oauth2/authorize";
        public const string DiscordTokenUrl = "https://discord.com/api/oauth2/token";
        public const string DiscordMeUrl = "https://discord.com/api/v10/users/@me";
        public const string DefaultSyncApiBaseUrl = "https://dotadrafter-sync.konokeenkokirill08.workers.dev";
        public const string GitHubIssuesNewUrl = "https://github.com/1gnor/DotaDrafter/issues/new";

        private const int MaxHttpResponseBytes = 2 * 1024 * 1024;
        private static readonly byte[] DpapiEntropy = Encoding.UTF8.GetBytes("DotaDrafter.DiscordSession.v1");
        private static readonly object SessionLock = new object();
        private static readonly object refreshLock = new object();
        private static readonly object pushLock = new object();
        private static int sessionGeneration = 0;
        private static long pushSequence = 0;

        public static int GetSessionGeneration()
        {
            return Thread.VolatileRead(ref sessionGeneration);
        }

        public static string GetAppDir()
        {
            string appDir = System.IO.Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "DotaDrafter");
            try { if (!Directory.Exists(appDir)) Directory.CreateDirectory(appDir); } catch { }
            return appDir;
        }

        private static string GetSessionPath()
        {
            return System.IO.Path.Combine(GetAppDir(), "discord_session.dat");
        }

        public static string GetApiBaseUrl()
        {
            try
            {
                string cfgPath = System.IO.Path.Combine(GetAppDir(), "cloud.json");
                if (File.Exists(cfgPath))
                {
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    CloudLocalConfig cfg = js.Deserialize<CloudLocalConfig>(File.ReadAllText(cfgPath, Encoding.UTF8));
                    if (cfg != null && !string.IsNullOrEmpty(cfg.apiBaseUrl))
                    {
                        string u = cfg.apiBaseUrl.Trim().TrimEnd('/');
                        if (u.StartsWith("https://", StringComparison.OrdinalIgnoreCase)) return u;
                    }
                }
            }
            catch { }
            return DefaultSyncApiBaseUrl.Trim().TrimEnd('/');
        }

        public static bool IsCloudApiConfigured()
        {
            return !string.IsNullOrEmpty(GetApiBaseUrl());
        }

        public static void EnsureTls12()
        {
            try
            {
                // SecurityProtocolType.Tls12 = 3072 (explicit cast for .NET 4.0 compatibility)
                ServicePointManager.SecurityProtocol |= (SecurityProtocolType)3072;
            }
            catch { }
        }

        private static long NowUnix()
        {
            return (long)(DateTime.UtcNow - new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)).TotalSeconds;
        }

        private static string Base64Url(byte[] bytes)
        {
            return Convert.ToBase64String(bytes).Replace('+', '-').Replace('/', '_').TrimEnd('=');
        }

        private static bool FixedTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length) return false;
            int diff = 0;
            for (int i = 0; i < a.Length; i++) diff |= a[i] ^ b[i];
            return diff == 0;
        }

        public static DiscordSession LoadSession()
        {
            lock (SessionLock)
            {
                try
                {
                    string path = GetSessionPath();
                    if (!File.Exists(path)) return null;
                    byte[] enc = File.ReadAllBytes(path);
                    byte[] raw = ProtectedData.Unprotect(enc, DpapiEntropy, DataProtectionScope.CurrentUser);
                    string json = Encoding.UTF8.GetString(raw);
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    DiscordSession s = js.Deserialize<DiscordSession>(json);
                    if (s == null || string.IsNullOrEmpty(s.AccessToken) || s.User == null) return null;
                    return s;
                }
                catch { return null; }
            }
        }

        private static void SaveSessionCore(DiscordSession session)
        {
            string path = GetSessionPath();
            string dir = System.IO.Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir)) Directory.CreateDirectory(dir);
            JavaScriptSerializer js = new JavaScriptSerializer();
            byte[] raw = Encoding.UTF8.GetBytes(js.Serialize(session));
            byte[] enc = ProtectedData.Protect(raw, DpapiEntropy, DataProtectionScope.CurrentUser);
            string tmpPath = path + ".tmp";
            File.WriteAllBytes(tmpPath, enc);
            try
            {
                if (File.Exists(path))
                {
                    try
                    {
                        File.Replace(tmpPath, path, null);
                    }
                    catch
                    {
                        File.Copy(tmpPath, path, true);
                        try { File.Delete(tmpPath); } catch { }
                    }
                }
                else
                {
                    try
                    {
                        File.Move(tmpPath, path);
                    }
                    catch
                    {
                        File.Copy(tmpPath, path, true);
                        try { File.Delete(tmpPath); } catch { }
                    }
                }
            }
            catch
            {
                try { if (File.Exists(tmpPath)) File.Delete(tmpPath); } catch { }
                throw;
            }
        }

        private static bool SaveSessionIfGeneration(DiscordSession session, int expectedGen)
        {
            lock (SessionLock)
            {
                if (expectedGen != Thread.VolatileRead(ref sessionGeneration)) return false;
                try
                {
                    if (session == null) return false;
                    SaveSessionCore(session);
                    return true;
                }
                catch { return false; }
            }
        }

        public static void SaveSession(DiscordSession session)
        {
            lock (SessionLock)
            {
                try
                {
                    if (session == null)
                    {
                        ClearSession();
                        return;
                    }
                    SaveSessionCore(session);
                }
                catch { }
            }
        }

        public static void ClearSession()
        {
            lock (SessionLock)
            {
                Interlocked.Increment(ref sessionGeneration);
                try
                {
                    string path = GetSessionPath();
                    if (File.Exists(path)) File.Delete(path);
                    string tmpPath = path + ".tmp";
                    if (File.Exists(tmpPath)) File.Delete(tmpPath);
                }
                catch { }
            }
        }

        private static bool IsCancelled(ManualResetEvent cancelEvent)
        {
            if (cancelEvent == null) return false;
            try { return cancelEvent.WaitOne(0); }
            catch (ObjectDisposedException) { return true; }
        }

        private static long ParseExpiresIn(Dictionary<string, object> tok, long defaultSec)
        {
            if (tok == null || !tok.ContainsKey("expires_in") || tok["expires_in"] == null) return defaultSec;
            object raw = tok["expires_in"];
            if (raw is bool) return defaultSec;
            string s = Convert.ToString(raw, System.Globalization.CultureInfo.InvariantCulture);
            long val;
            if (long.TryParse(s, System.Globalization.NumberStyles.Integer, System.Globalization.CultureInfo.InvariantCulture, out val))
            {
                if (val > 0 && val <= 31536000L) return val;
                return defaultSec;
            }
            double dval;
            if (double.TryParse(s, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out dval))
            {
                if (!double.IsNaN(dval) && !double.IsInfinity(dval) && dval > 0 && dval <= 31536000.0) return (long)dval;
            }
            return defaultSec;
        }

        private static string GetAccessTokenSnapshot(DiscordSession session)
        {
            lock (refreshLock)
            {
                return session != null ? (session.AccessToken ?? "") : "";
            }
        }

        private static string ReadStreamLimited(Stream rs, int maxBytes, out bool truncated)
        {
            truncated = false;
            if (rs == null) return "";
            byte[] buf = new byte[8192];
            using (MemoryStream ms = new MemoryStream())
            {
                int total = 0;
                while (true)
                {
                    int remaining = maxBytes - total;
                    int toRead = Math.Min(buf.Length, remaining + 1);
                    if (toRead <= 0)
                    {
                        truncated = true;
                        break;
                    }
                    int n = rs.Read(buf, 0, toRead);
                    if (n <= 0) break;
                    if (total + n > maxBytes)
                    {
                        if (remaining > 0) ms.Write(buf, 0, remaining);
                        truncated = true;
                        break;
                    }
                    ms.Write(buf, 0, n);
                    total += n;
                }
                string text = Encoding.UTF8.GetString(ms.ToArray());
                if (text.Length > 0 && text[0] == '\uFEFF') text = text.Substring(1);
                return text;
            }
        }

        private static string HttpRequest(string url, string method, string body, string contentType, string bearerToken, int timeoutMs, out int statusCode)
        {
            EnsureTls12();
            statusCode = 0;
            HttpWebRequest req = (HttpWebRequest)WebRequest.Create(url);
            req.Method = method;
            req.Timeout = timeoutMs;
            req.ReadWriteTimeout = timeoutMs;
            req.UserAgent = "DotaDrafter-Desktop/1.0";
            req.Accept = "application/json";
            if (!string.IsNullOrEmpty(bearerToken))
            {
                req.Headers["Authorization"] = "Bearer " + bearerToken;
            }
            if (!string.IsNullOrEmpty(body))
            {
                byte[] bytes = Encoding.UTF8.GetBytes(body);
                req.ContentType = contentType;
                req.ContentLength = bytes.Length;
                using (Stream st = req.GetRequestStream()) st.Write(bytes, 0, bytes.Length);
            }
            try
            {
                using (HttpWebResponse resp = (HttpWebResponse)req.GetResponse())
                {
                    statusCode = (int)resp.StatusCode;
                    using (Stream rs = resp.GetResponseStream())
                    {
                        if (rs == null) return "";
                        bool truncated;
                        string text = ReadStreamLimited(rs, MaxHttpResponseBytes, out truncated);
                        if (truncated)
                        {
                            try { req.Abort(); } catch { }
                            throw new IOException("Ответ сервера превышает допустимый размер.");
                        }
                        return text;
                    }
                }
            }
            catch (WebException wex)
            {
                using (WebResponse rawResp = wex.Response)
                {
                    HttpWebResponse errResp = rawResp as HttpWebResponse;
                    if (errResp != null)
                    {
                        statusCode = (int)errResp.StatusCode;
                        using (Stream rs = errResp.GetResponseStream())
                        {
                            if (rs == null) return "";
                            bool truncated;
                            string text = ReadStreamLimited(rs, MaxHttpResponseBytes, out truncated);
                            if (truncated)
                            {
                                try { req.Abort(); } catch { }
                            }
                            return text;
                        }
                    }
                }
                throw;
            }
        }

        private static Dictionary<string, string> ParseQuery(string query)
        {
            Dictionary<string, string> map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (string.IsNullOrEmpty(query)) return map;
            string q = query.StartsWith("?") ? query.Substring(1) : query;
            string[] pairs = q.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                if (string.IsNullOrEmpty(pairs[i])) continue;
                int eq = pairs[i].IndexOf('=');
                if (eq < 0) continue;
                string k;
                string v;
                try
                {
                    k = Uri.UnescapeDataString(pairs[i].Substring(0, eq).Replace('+', ' '));
                    v = Uri.UnescapeDataString(pairs[i].Substring(eq + 1).Replace('+', ' '));
                }
                catch { continue; }
                map[k] = v;
            }
            return map;
        }

        private static void WriteHttpHtml(NetworkStream stream, string statusLine, string html)
        {
            byte[] body = Encoding.UTF8.GetBytes(html);
            string hdr =
                "HTTP/1.1 " + statusLine + "\r\n" +
                "Content-Type: text/html; charset=utf-8\r\n" +
                "Content-Length: " + body.Length + "\r\n" +
                "Connection: close\r\n\r\n";
            byte[] hdrBytes = Encoding.ASCII.GetBytes(hdr);
            stream.Write(hdrBytes, 0, hdrBytes.Length);
            stream.Write(body, 0, body.Length);
            stream.Flush();
        }

        private static string BuildBrowserHtml(string title, string text, bool ok)
        {
            string accent = ok ? "#3BA55D" : "#E05252";
            return "<!doctype html><html lang='ru'><head><meta charset='utf-8'><title>DotaDrafter</title>" +
                   "<style>body{margin:0;height:100vh;display:flex;align-items:center;justify-content:center;" +
                   "background:#0B0E14;color:#EEF1F6;font-family:'Segoe UI',sans-serif}" +
                   ".card{background:#121722;border:1px solid #262E3D;border-radius:12px;padding:28px 34px;max-width:420px;text-align:center}" +
                   ".dot{width:10px;height:10px;border-radius:50%;background:" + accent + ";display:inline-block;margin-right:8px}" +
                   "h1{font-size:18px;margin:0 0 10px;font-weight:600}p{font-size:13px;color:#9BA4B5;margin:0;line-height:1.5}</style></head>" +
                   "<body><div class='card'><h1><span class='dot'></span>" + title + "</h1><p>" + text + "</p></div></body></html>";
        }

        public static void SignInWithDiscordAsync(ManualResetEvent cancelEvent, Action<DiscordSession, string> callback)
        {
            int gen = Thread.VolatileRead(ref sessionGeneration);
            ThreadPool.QueueUserWorkItem(delegate
            {
                TcpListener listener = null;
                try
                {
                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }

                    byte[] vBytes = new byte[32];
                    byte[] sBytes = new byte[18];
                    using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
                    {
                        rng.GetBytes(vBytes);
                        rng.GetBytes(sBytes);
                    }
                    string verifier = Base64Url(vBytes);
                    string state = Base64Url(sBytes);
                    string challenge;
                    using (SHA256 sha = SHA256.Create())
                    {
                        challenge = Base64Url(sha.ComputeHash(Encoding.ASCII.GetBytes(verifier)));
                    }

                    listener = new TcpListener(IPAddress.Loopback, RedirectPort);
                    try
                    {
                        listener.Start(4);
                    }
                    catch (Exception ex)
                    {
                        if (callback != null) callback(null, "Порт " + RedirectPort + " занят другой программой: " + ex.Message);
                        return;
                    }

                    string authUrl = DiscordAuthorizeUrl +
                                     "?response_type=code" +
                                     "&client_id=" + Uri.EscapeDataString(DiscordClientId) +
                                     "&scope=" + Uri.EscapeDataString("identify") +
                                     "&redirect_uri=" + Uri.EscapeDataString(RedirectUri) +
                                     "&state=" + Uri.EscapeDataString(state) +
                                     "&code_challenge_method=S256" +
                                     "&code_challenge=" + Uri.EscapeDataString(challenge);

                    Process.Start(new ProcessStartInfo(authUrl) { UseShellExecute = true });

                    string code = null;
                    string oauthError = null;
                    DateTime deadline = DateTime.UtcNow.AddSeconds(180);

                    while (DateTime.UtcNow < deadline)
                    {
                        if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                        {
                            if (callback != null) callback(null, "Вход отменён.");
                            return;
                        }
                        if (!listener.Pending())
                        {
                            Thread.Sleep(80);
                            continue;
                        }
                        try
                        {
                            using (TcpClient client = listener.AcceptTcpClient())
                            {
                                client.ReceiveTimeout = 5000;
                                client.SendTimeout = 5000;
                                using (NetworkStream ns = client.GetStream())
                                {
                                    byte[] buf = new byte[4096];
                                    int totalRead = 0;
                                    int lineEnd = -1;
                                    while (totalRead < buf.Length)
                                    {
                                        int n = ns.Read(buf, totalRead, buf.Length - totalRead);
                                        if (n <= 0) break;
                                        totalRead += n;
                                        for (int i = 0; i < totalRead - 1; i++)
                                        {
                                            if (buf[i] == '\r' && buf[i + 1] == '\n')
                                            {
                                                lineEnd = i;
                                                break;
                                            }
                                        }
                                        if (lineEnd >= 0) break;
                                    }
                                    if (totalRead <= 0) continue;
                                    if (lineEnd < 0)
                                    {
                                        try { WriteHttpHtml(ns, "400 Bad Request", BuildBrowserHtml("Ошибка", "Некорректный или слишком длинный запрос.", false)); } catch { }
                                        continue;
                                    }
                                    string firstLine = Encoding.ASCII.GetString(buf, 0, lineEnd).Trim();
                                    string[] parts = firstLine.Split(' ');
                                    if (parts.Length < 2)
                                    {
                                        WriteHttpHtml(ns, "400 Bad Request", BuildBrowserHtml("Ошибка", "Некорректный запрос.", false));
                                        continue;
                                    }
                                    string target = parts[1];
                                    int qIdx = target.IndexOf('?');
                                    string reqPath = qIdx >= 0 ? target.Substring(0, qIdx) : target;
                                    if (!string.Equals(reqPath, "/callback", StringComparison.OrdinalIgnoreCase))
                                    {
                                        byte[] nf = Encoding.UTF8.GetBytes("Not Found");
                                        string h = "HTTP/1.1 404 Not Found\r\nContent-Length: " + nf.Length + "\r\nConnection: close\r\n\r\n";
                                        byte[] hb = Encoding.ASCII.GetBytes(h);
                                        ns.Write(hb, 0, hb.Length);
                                        ns.Write(nf, 0, nf.Length);
                                        ns.Flush();
                                        continue;
                                    }

                                    Dictionary<string, string> q = ParseQuery(qIdx >= 0 ? target.Substring(qIdx) : "");
                                    string retState = q.ContainsKey("state") ? q["state"] : "";
                                    if (!FixedTimeEquals(retState, state))
                                    {
                                        WriteHttpHtml(ns, "400 Bad Request", BuildBrowserHtml("Ошибка безопасности", "Ошибка проверки безопасности (state). Повторите вход.", false));
                                        continue;
                                    }
                                    if (q.ContainsKey("error"))
                                    {
                                        oauthError = q.ContainsKey("error_description") ? q["error_description"] : q["error"];
                                        try { WriteHttpHtml(ns, "200 OK", BuildBrowserHtml("Вход отменён", "Вы отменили авторизацию в Discord. Вернитесь в DotaDrafter.", false)); } catch { }
                                        break;
                                    }
                                    if (q.ContainsKey("code") && !string.IsNullOrEmpty(q["code"]))
                                    {
                                        code = q["code"];
                                        try { WriteHttpHtml(ns, "200 OK", BuildBrowserHtml("Вход выполнен", "Аккаунт Discord подключён к DotaDrafter. Эту вкладку можно закрыть.", true)); } catch { }
                                        break;
                                    }
                                    WriteHttpHtml(ns, "400 Bad Request", BuildBrowserHtml("Ошибка", "Discord не вернул код авторизации.", false));
                                }
                            }
                        }
                        catch
                        {
                            continue;
                        }
                    }

                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }
                    if (!string.IsNullOrEmpty(oauthError))
                    {
                        if (callback != null) callback(null, oauthError);
                        return;
                    }
                    if (string.IsNullOrEmpty(code))
                    {
                        if (callback != null) callback(null, "Время ожидания входа истекло (3 мин).");
                        return;
                    }

                    string form =
                        "client_id=" + Uri.EscapeDataString(DiscordClientId) +
                        "&grant_type=authorization_code" +
                        "&code=" + Uri.EscapeDataString(code) +
                        "&redirect_uri=" + Uri.EscapeDataString(RedirectUri) +
                        "&code_verifier=" + Uri.EscapeDataString(verifier);

                    int stCode;
                    string tokBody = HttpRequest(DiscordTokenUrl, "POST", form, "application/x-www-form-urlencoded", null, 15000, out stCode);
                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }
                    if (stCode < 200 || stCode >= 300)
                    {
                        string msg = "Не удалось получить токен Discord (HTTP " + stCode + "). Убедитесь, что в Discord OAuth2 включён Public Client и добавлен Redirect URI " + RedirectUri;
                        if (callback != null) callback(null, msg);
                        return;
                    }
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> tok = null;
                    try { tok = js.Deserialize<Dictionary<string, object>>(tokBody); } catch { tok = null; }
                    string accessToken = (tok != null && tok.ContainsKey("access_token") && tok["access_token"] != null) ? Convert.ToString(tok["access_token"]) : "";
                    if (string.IsNullOrEmpty(accessToken))
                    {
                        string msg = "Не удалось получить токен Discord (HTTP " + stCode + "). Убедитесь, что в Discord OAuth2 включён Public Client и добавлен Redirect URI " + RedirectUri;
                        if (callback != null) callback(null, msg);
                        return;
                    }

                    string refreshToken = (tok.ContainsKey("refresh_token") && tok["refresh_token"] != null) ? Convert.ToString(tok["refresh_token"]) : "";
                    long expiresIn = ParseExpiresIn(tok, 604800);

                    int meCode;
                    string meBody = HttpRequest(DiscordMeUrl, "GET", null, null, accessToken, 12000, out meCode);
                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }
                    if (meCode < 200 || meCode >= 300)
                    {
                        if (callback != null) callback(null, "Не удалось получить профиль Discord (HTTP " + meCode + ").");
                        return;
                    }
                    DiscordUserInfo user = null;
                    try { user = js.Deserialize<DiscordUserInfo>(meBody); } catch { user = null; }
                    if (user == null || string.IsNullOrEmpty(user.id))
                    {
                        if (callback != null) callback(null, "Пустой профиль Discord.");
                        return;
                    }

                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }

                    DiscordSession session = new DiscordSession();
                    session.AccessToken = accessToken;
                    session.RefreshToken = refreshToken;
                    session.ExpiresAtUnix = NowUnix() + expiresIn;
                    session.User = user;
                    if (!SaveSessionIfGeneration(session, gen))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }
                    if (IsCancelled(cancelEvent) || gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, "Вход отменён.");
                        return;
                    }
                    if (callback != null) callback(session, "");
                }
                catch (Exception ex)
                {
                    if (callback != null) callback(null, ex.Message);
                }
                finally
                {
                    try { if (listener != null) listener.Stop(); } catch { }
                }
            });
        }

        private static bool EnsureValidAccessToken(DiscordSession session, int expectedGen, string failedAccessToken, out string err)
        {
            err = "";
            if (session == null || string.IsNullOrEmpty(session.AccessToken))
            {
                err = "Не выполнен вход в Discord.";
                return false;
            }
            if (expectedGen != Thread.VolatileRead(ref sessionGeneration))
            {
                err = "Сессия Discord завершена.";
                return false;
            }

            lock (refreshLock)
            {
                if (expectedGen != Thread.VolatileRead(ref sessionGeneration))
                {
                    err = "Сессия Discord завершена.";
                    return false;
                }
                if (string.IsNullOrEmpty(session.AccessToken))
                {
                    err = "Не выполнен вход в Discord.";
                    return false;
                }

                long now = NowUnix();
                if (failedAccessToken != null)
                {
                    if (session.AccessToken != failedAccessToken && session.ExpiresAtUnix > now + 60)
                    {
                        return true;
                    }
                }
                else
                {
                    if (session.ExpiresAtUnix > now + 300) return true;
                }

                if (string.IsNullOrEmpty(session.RefreshToken))
                {
                    if (failedAccessToken != null)
                    {
                        err = "Сессия Discord недействительна. Войдите заново.";
                        return false;
                    }
                    if (session.ExpiresAtUnix <= now)
                    {
                        err = "Сессия Discord истекла. Войдите заново.";
                        return false;
                    }
                    return true;
                }

                try
                {
                    string form =
                        "client_id=" + Uri.EscapeDataString(DiscordClientId) +
                        "&grant_type=refresh_token" +
                        "&refresh_token=" + Uri.EscapeDataString(session.RefreshToken);
                    int code;
                    string body = HttpRequest(DiscordTokenUrl, "POST", form, "application/x-www-form-urlencoded", null, 12000, out code);
                    if (expectedGen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        err = "Сессия Discord завершена.";
                        return false;
                    }
                    if (code >= 200 && code < 300)
                    {
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        Dictionary<string, object> tok = null;
                        try { tok = js.Deserialize<Dictionary<string, object>>(body); } catch { tok = null; }
                        string newAccess = (tok != null && tok.ContainsKey("access_token") && tok["access_token"] != null) ? Convert.ToString(tok["access_token"]) : "";
                        if (!string.IsNullOrEmpty(newAccess))
                        {
                            string newRefresh = (tok.ContainsKey("refresh_token") && tok["refresh_token"] != null) ? Convert.ToString(tok["refresh_token"]) : "";
                            long expiresIn = ParseExpiresIn(tok, 604800);
                            if (expectedGen != Thread.VolatileRead(ref sessionGeneration))
                            {
                                err = "Сессия Discord завершена.";
                                return false;
                            }
                            session.AccessToken = newAccess;
                            if (!string.IsNullOrEmpty(newRefresh)) session.RefreshToken = newRefresh;
                            session.ExpiresAtUnix = NowUnix() + expiresIn;
                            if (!SaveSessionIfGeneration(session, expectedGen))
                            {
                                err = "Сессия Discord завершена.";
                                return false;
                            }
                            return true;
                        }
                    }
                    err = "Сессия Discord истекла. Войдите заново.";
                    return false;
                }
                catch (Exception ex)
                {
                    err = "Не удалось обновить токен Discord: " + ex.Message;
                    return false;
                }
            }
        }

        public static void PullSettingsAsync(DiscordSession session, Action<SyncedSettings, DiscordUserInfo, string> callback)
        {
            int gen = Thread.VolatileRead(ref sessionGeneration);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string api = GetApiBaseUrl();
                if (string.IsNullOrEmpty(api))
                {
                    if (callback != null) callback(null, null, "Облачный сервер Cloudflare ещё не подключён.");
                    return;
                }
                string err;
                if (!EnsureValidAccessToken(session, gen, null, out err))
                {
                    if (callback != null) callback(null, null, err);
                    return;
                }
                try
                {
                    string usedToken = GetAccessTokenSnapshot(session);
                    int code;
                    string body = HttpRequest(api + "/v1/settings", "GET", null, null, usedToken, 10000, out code);
                    if (gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, null, "Сессия Discord завершена.");
                        return;
                    }
                    if (code == 401 && session != null && !string.IsNullOrEmpty(session.RefreshToken))
                    {
                        string rErr;
                        if (EnsureValidAccessToken(session, gen, usedToken, out rErr))
                        {
                            usedToken = GetAccessTokenSnapshot(session);
                            body = HttpRequest(api + "/v1/settings", "GET", null, null, usedToken, 10000, out code);
                            if (gen != Thread.VolatileRead(ref sessionGeneration))
                            {
                                if (callback != null) callback(null, null, "Сессия Discord завершена.");
                                return;
                            }
                        }
                        else
                        {
                            if (callback != null) callback(null, null, rErr);
                            return;
                        }
                    }
                    if (code == 401)
                    {
                        if (callback != null) callback(null, null, "Сессия Discord недействительна. Войдите заново.");
                        return;
                    }
                    if (code < 200 || code >= 300)
                    {
                        if (callback != null) callback(null, null, "Ошибка сервера облака (HTTP " + code + ").");
                        return;
                    }
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> root = null;
                    SyncedSettings settings = null;
                    DiscordUserInfo u = null;
                    try
                    {
                        root = js.Deserialize<Dictionary<string, object>>(body);
                        if (root != null && root.ContainsKey("user") && root["user"] != null)
                            u = js.Deserialize<DiscordUserInfo>(js.Serialize(root["user"]));
                        if (root != null && root.ContainsKey("settings") && root["settings"] != null)
                            settings = js.Deserialize<SyncedSettings>(js.Serialize(root["settings"]));
                    }
                    catch
                    {
                        if (callback != null) callback(null, null, "Некорректный ответ сервера облака.");
                        return;
                    }
                    if (gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback(null, null, "Сессия Discord завершена.");
                        return;
                    }
                    if (callback != null) callback(settings, u, "");
                }
                catch (Exception ex)
                {
                    if (callback != null) callback(null, null, ex.Message);
                }
            });
        }

        public static void PushSettingsAsync(DiscordSession session, SyncedSettings settings, Action<string, string> callback)
        {
            int gen = Thread.VolatileRead(ref sessionGeneration);
            long seq = Interlocked.Increment(ref pushSequence);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string api = GetApiBaseUrl();
                if (string.IsNullOrEmpty(api))
                {
                    if (callback != null) callback("", "Облачный сервер Cloudflare ещё не подключён.");
                    return;
                }
                if (settings == null)
                {
                    if (callback != null) callback("", "Пустые настройки.");
                    return;
                }
                lock (pushLock)
                {
                    if (gen != Thread.VolatileRead(ref sessionGeneration))
                    {
                        if (callback != null) callback("", "Сессия Discord завершена.");
                        return;
                    }
                    if (seq < Interlocked.Read(ref pushSequence))
                    {
                        if (callback != null) callback("", "Устаревшее сохранение пропущено.");
                        return;
                    }
                    string err;
                    if (!EnsureValidAccessToken(session, gen, null, out err))
                    {
                        if (callback != null) callback("", err);
                        return;
                    }
                    try
                    {
                        JavaScriptSerializer js = new JavaScriptSerializer();
                        string json = js.Serialize(settings);
                        string usedToken = GetAccessTokenSnapshot(session);
                        int code;
                        string body = HttpRequest(api + "/v1/settings", "PUT", json, "application/json", usedToken, 10000, out code);
                        if (gen != Thread.VolatileRead(ref sessionGeneration))
                        {
                            if (callback != null) callback("", "Сессия Discord завершена.");
                            return;
                        }
                        if (code == 401 && session != null && !string.IsNullOrEmpty(session.RefreshToken))
                        {
                            string rErr;
                            if (EnsureValidAccessToken(session, gen, usedToken, out rErr))
                            {
                                usedToken = GetAccessTokenSnapshot(session);
                                body = HttpRequest(api + "/v1/settings", "PUT", json, "application/json", usedToken, 10000, out code);
                                if (gen != Thread.VolatileRead(ref sessionGeneration))
                                {
                                    if (callback != null) callback("", "Сессия Discord завершена.");
                                    return;
                                }
                            }
                            else
                            {
                                if (callback != null) callback("", rErr);
                                return;
                            }
                        }
                        if (code == 401)
                        {
                            if (callback != null) callback("", "Сессия Discord недействительна. Войдите заново.");
                            return;
                        }
                        if (code < 200 || code >= 300)
                        {
                            if (callback != null) callback("", "Ошибка сохранения (HTTP " + code + ").");
                            return;
                        }
                        string updatedAt = DateTime.UtcNow.ToString("o");
                        try
                        {
                            Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(body);
                            if (root != null && root.ContainsKey("updatedAt") && root["updatedAt"] != null)
                                updatedAt = Convert.ToString(root["updatedAt"]);
                        }
                        catch { }
                        if (gen != Thread.VolatileRead(ref sessionGeneration))
                        {
                            if (callback != null) callback("", "Сессия Discord завершена.");
                            return;
                        }
                        if (seq == Interlocked.Read(ref pushSequence))
                        {
                            session.LastSyncUtc = updatedAt;
                            SaveSessionIfGeneration(session, gen);
                        }
                        if (callback != null) callback(updatedAt, "");
                    }
                    catch (Exception ex)
                    {
                        if (callback != null) callback("", ex.Message);
                    }
                }
            });
        }

        public static void SendFeedbackAsync(DiscordSession session, string category, string message, string contact, string appVersion, string mode, string screenshotBase64, Action<bool, string> callback)
        {
            int gen = Thread.VolatileRead(ref sessionGeneration);
            ThreadPool.QueueUserWorkItem(delegate
            {
                string api = GetApiBaseUrl();
                if (string.IsNullOrEmpty(api))
                {
                    if (callback != null) callback(false, "Сервер обратной связи ещё не подключён. Можно открыть GitHub Issues ниже.");
                    return;
                }
                try
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["category"] = category;
                    payload["message"] = message;
                    payload["contact"] = contact ?? "";
                    payload["appVersion"] = appVersion ?? "";
                    payload["mode"] = mode ?? "";
                    if (!string.IsNullOrEmpty(screenshotBase64)) payload["screenshotBase64"] = screenshotBase64;
                    JavaScriptSerializer js = new JavaScriptSerializer();
                    string json = js.Serialize(payload);
                    string token = null;
                    if (session != null && !string.IsNullOrEmpty(session.AccessToken) && gen == Thread.VolatileRead(ref sessionGeneration))
                    {
                        string tErr;
                        if (EnsureValidAccessToken(session, gen, null, out tErr) && gen == Thread.VolatileRead(ref sessionGeneration))
                        {
                            token = GetAccessTokenSnapshot(session);
                        }
                    }
                    int code;
                    string body = HttpRequest(api + "/v1/feedback", "POST", json, "application/json", token, 12000, out code);
                    if (code == 401 && !string.IsNullOrEmpty(token))
                    {
                        body = HttpRequest(api + "/v1/feedback", "POST", json, "application/json", null, 12000, out code);
                    }
                    if (code >= 200 && code < 300)
                    {
                        if (callback != null) callback(true, "");
                    }
                    else if (code == 429)
                    {
                        if (callback != null) callback(false, "Слишком много отправок. Попробуйте позже.");
                    }
                    else
                    {
                        if (callback != null) callback(false, "Не удалось отправить сообщение (HTTP " + code + ").");
                    }
                }
                catch (Exception ex)
                {
                    if (callback != null) callback(false, ex.Message);
                }
            });
        }
    }

    // ===== Native WPF Discord Account & Cloud Sync Dialog =====
    public class DiscordAccountDialog : Window
    {
        private readonly SolidColorBrush discordBrush = new SolidColorBrush(Color.FromRgb(0x58, 0x65, 0xF2));
        private readonly Func<DiscordSession> getSession;
        private readonly Func<DiscordUserInfo, ImageSource> getAvatar;
        private readonly Action<DiscordSession> onSignedIn;
        private readonly Action onSignedOut;

        private StackPanel body;
        private TextBlock statusTb;
        private ManualResetEvent loginCancel;
        private int loginAttemptId = 0;
        private bool isClosed = false;

        private void CancelAndDisposeLogin()
        {
            ManualResetEvent ev = loginCancel;
            loginCancel = null;
            if (ev != null)
            {
                try { ev.Set(); } catch { }
                try { ev.Dispose(); } catch { }
            }
        }

        public DiscordAccountDialog(
            Window owner,
            Func<DiscordSession> getSessionFn,
            Func<DiscordUserInfo, ImageSource> getAvatarFn,
            Action<DiscordSession> onSignedInFn,
            Action onSignedOutFn)
        {
            Owner = owner;
            getSession = getSessionFn;
            getAvatar = getAvatarFn;
            onSignedIn = onSignedInFn;
            onSignedOut = onSignedOutFn;

            Title = "Аккаунт Discord — DotaDrafter";
            Width = 456;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Theme.Bg;
            Foreground = Theme.Text1;
            FontFamily = Theme.Sans;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            Closing += delegate
            {
                loginAttemptId++;
                CancelAndDisposeLogin();
            };

            Closed += delegate
            {
                isClosed = true;
                loginAttemptId++;
                CancelAndDisposeLogin();
            };

            Border shell = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(12),
                Padding = new Thickness(20)
            };
            body = new StackPanel();
            shell.Child = body;
            Content = shell;

            Rebuild();
        }

        private System.Windows.Controls.Button MakeBtn(string text, Brush bg, Brush fg, Brush border, Action onClick)
        {
            System.Windows.Controls.Button btn = new System.Windows.Controls.Button
            {
                Content = text,
                Foreground = fg,
                FontSize = 12,
                FontWeight = FontWeights.Medium,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            FrameworkElementFactory bd = new FrameworkElementFactory(typeof(Border));
            bd.SetValue(Border.BackgroundProperty, bg);
            if (!object.ReferenceEquals(bg, border))
            {
                bd.SetValue(Border.BorderBrushProperty, border);
                bd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            }
            bd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            bd.SetValue(Border.PaddingProperty, new Thickness(14, 8, 14, 8));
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

        private void SetStatus(string msg, Brush color)
        {
            if (statusTb == null) return;
            statusTb.Text = msg;
            statusTb.Foreground = color;
            statusTb.Visibility = string.IsNullOrEmpty(msg) ? Visibility.Collapsed : Visibility.Visible;
        }

        private void Rebuild()
        {
            body.Children.Clear();

            StackPanel hdr = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, Margin = new Thickness(0, 0, 0, 12) };
            hdr.Children.Add(new Ellipse { Width = 9, Height = 9, Fill = discordBrush, Margin = new Thickness(0, 0, 8, 0), VerticalAlignment = VerticalAlignment.Center });
            hdr.Children.Add(new TextBlock { Text = "Аккаунт Discord", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
            body.Children.Add(hdr);

            bool cloudReady = CloudSyncService.IsCloudApiConfigured();
            DiscordSession sess = getSession != null ? getSession() : null;

            if (sess == null)
            {
                body.Children.Add(new TextBlock
                {
                    Text = "Войдите через Discord, чтобы сохранять мой пул, горячую клавишу, команду и калибровку в облаке и восстанавливать их после удаления приложения или на другом ПК.",
                    TextWrapping = TextWrapping.Wrap,
                    Foreground = Theme.Text2,
                    FontSize = 12.5,
                    LineHeight = 18,
                    Margin = new Thickness(0, 0, 0, 12)
                });

                if (!cloudReady)
                {
                    Border note = new Border
                    {
                        Background = Theme.Surface2,
                        BorderBrush = Theme.Border,
                        BorderThickness = new Thickness(1),
                        CornerRadius = new CornerRadius(8),
                        Padding = new Thickness(10, 8, 10, 8),
                        Margin = new Thickness(0, 0, 0, 12)
                    };
                    note.Child = new TextBlock
                    {
                        Text = "Вход через Discord работает уже сейчас. Облачное хранилище включится сразу после подключения Cloudflare Worker.",
                        TextWrapping = TextWrapping.Wrap,
                        Foreground = Theme.Text3,
                        FontSize = 11.5,
                        LineHeight = 16
                    };
                    body.Children.Add(note);
                }

                statusTb = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 11.5,
                    Margin = new Thickness(0, 0, 0, 10),
                    Visibility = Visibility.Collapsed
                };
                body.Children.Add(statusTb);

                StackPanel actions = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal };
                System.Windows.Controls.Button loginBtn = null;
                System.Windows.Controls.Button cancelBtn = null;

                loginBtn = MakeBtn("Войти через Discord", discordBrush, Brushes.White, discordBrush, delegate
                {
                    CancelAndDisposeLogin();
                    loginCancel = new ManualResetEvent(false);
                    ManualResetEvent myCancel = loginCancel;
                    int myAttempt = ++loginAttemptId;
                    loginBtn.IsEnabled = false;
                    cancelBtn.Visibility = Visibility.Visible;
                    SetStatus("Открыт браузер. Подтвердите вход в Discord...", Theme.Text2);

                    CloudSyncService.SignInWithDiscordAsync(myCancel, delegate(DiscordSession s, string err)
                    {
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            if (isClosed || myAttempt != loginAttemptId) return;
                            CancelAndDisposeLogin();
                            loginBtn.IsEnabled = true;
                            cancelBtn.Visibility = Visibility.Collapsed;
                            if (s != null)
                            {
                                if (onSignedIn != null) onSignedIn(s);
                                Rebuild();
                            }
                            else
                            {
                                SetStatus(err, Theme.Dire);
                            }
                        });
                    });
                });
                actions.Children.Add(loginBtn);

                cancelBtn = MakeBtn("Отмена", Theme.Transparent, Theme.Text2, Theme.Border, delegate
                {
                    try { if (loginCancel != null) loginCancel.Set(); } catch { }
                });
                cancelBtn.Margin = new Thickness(8, 0, 0, 0);
                cancelBtn.Visibility = Visibility.Collapsed;
                actions.Children.Add(cancelBtn);

                body.Children.Add(actions);
            }
            else
            {
                Border card = new Border
                {
                    Background = Theme.Surface2,
                    BorderBrush = Theme.Border,
                    BorderThickness = new Thickness(1),
                    CornerRadius = new CornerRadius(10),
                    Padding = new Thickness(12),
                    Margin = new Thickness(0, 0, 0, 12)
                };
                StackPanel row = new StackPanel { Orientation = System.Windows.Controls.Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                ImageSource avSrc = getAvatar != null ? getAvatar(sess.User) : null;
                Ellipse av = new Ellipse
                {
                    Width = 40,
                    Height = 40,
                    Margin = new Thickness(0, 0, 12, 0),
                    VerticalAlignment = VerticalAlignment.Center,
                    Fill = avSrc != null ? (Brush)new ImageBrush(avSrc) { Stretch = Stretch.UniformToFill } : (Brush)discordBrush
                };
                row.Children.Add(av);

                StackPanel cSp = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                cSp.Children.Add(new TextBlock { Text = sess.User.DisplayName, FontSize = 14, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1 });
                cSp.Children.Add(new TextBlock { Text = "@" + sess.User.username, FontSize = 11.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, Margin = new Thickness(0, 1, 0, 4) });
                string syncLine = cloudReady
                    ? (!string.IsNullOrEmpty(sess.LastSyncUtc) ? ("Последняя синхронизация: " + FormatLocalTime(sess.LastSyncUtc)) : "Автосинхронизация включена")
                    : "Ожидание деплоя Cloudflare Worker";
                cSp.Children.Add(new TextBlock { Text = syncLine, FontSize = 11.5, Foreground = cloudReady ? Theme.Radiant : Theme.Text3, TextWrapping = TextWrapping.Wrap });
                row.Children.Add(cSp);
                card.Child = row;
                body.Children.Add(card);

                statusTb = new TextBlock
                {
                    TextWrapping = TextWrapping.Wrap,
                    FontSize = 11.5,
                    Margin = new Thickness(0, 0, 0, 10),
                    Visibility = Visibility.Collapsed
                };
                body.Children.Add(statusTb);

                System.Windows.Controls.Button logoutBtn = MakeBtn("Выйти", Theme.Transparent, Theme.Text2, Theme.Border, delegate
                {
                    CloudSyncService.ClearSession();
                    if (onSignedOut != null) onSignedOut();
                    Rebuild();
                });
                body.Children.Add(logoutBtn);
            }
        }

        private static string FormatLocalTime(string iso)
        {
            DateTime dt;
            if (DateTime.TryParse(iso, out dt)) return dt.ToLocalTime().ToString("dd.MM.yyyy HH:mm");
            return iso;
        }
    }

    // ===== Native WPF Feedback Dialog =====
    public class FeedbackDialog : Window
    {
        private string selectedCategory = "bug";
        private readonly Dictionary<string, Border> catChips = new Dictionary<string, Border>();
        private System.Windows.Controls.TextBox messageBox;
        private System.Windows.Controls.TextBox contactBox;
        private TextBlock countTb;
        private TextBlock statusTb;
        private System.Windows.Controls.Button sendBtn;
        private System.Windows.Controls.Button pickImgBtn;
        private TextBlock imgLabelTb;
        private System.Windows.Controls.Button clearImgBtn;
        private string attachedBase64 = "";
        private string attachedFileName = "";
        private int imgLoadSeq = 0;
        private bool isClosed = false;

        public FeedbackDialog(
            Window owner,
            Func<DiscordSession> getSessionFn,
            string appVersion,
            string currentMode)
        {
            Owner = owner;
            Title = "Обратная связь — DotaDrafter";
            Width = 480;
            SizeToContent = SizeToContent.Height;
            ResizeMode = ResizeMode.NoResize;
            WindowStartupLocation = WindowStartupLocation.CenterOwner;
            Background = Theme.Bg;
            Foreground = Theme.Text1;
            FontFamily = Theme.Sans;
            UseLayoutRounding = true;
            SnapsToDevicePixels = true;

            Closed += delegate
            {
                isClosed = true;
                imgLoadSeq++;
            };

            Border shell = new Border
            {
                Background = Theme.Surface1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(12),
                Margin = new Thickness(12),
                Padding = new Thickness(20)
            };
            StackPanel sp = new StackPanel();
            shell.Child = sp;

            sp.Children.Add(new TextBlock { Text = "Обратная связь", FontSize = 16, FontWeight = FontWeights.SemiBold, Foreground = Theme.Text1, Margin = new Thickness(0, 0, 0, 4) });
            sp.Children.Add(new TextBlock { Text = "Напишите о баге, проблеме распознавания или идее для улучшения.", FontSize = 12, Foreground = Theme.Text2, Margin = new Thickness(0, 0, 0, 12) });

            WrapPanel cats = new WrapPanel { Margin = new Thickness(0, 0, 0, 12) };
            string[][] items = new string[][]
            {
                new string[] { "bug", "Ошибка" },
                new string[] { "recognition", "Распознавание" },
                new string[] { "idea", "Идея" },
                new string[] { "other", "Другое" }
            };
            for (int i = 0; i < items.Length; i++)
            {
                string key = items[i][0];
                string lbl = items[i][1];
                Border chip = new Border
                {
                    CornerRadius = new CornerRadius(7),
                    Padding = new Thickness(10, 5, 10, 5),
                    Margin = new Thickness(0, 0, 6, 6),
                    BorderThickness = new Thickness(1),
                    Cursor = System.Windows.Input.Cursors.Hand
                };
                chip.Child = new TextBlock { Text = lbl, FontSize = 11.5 };
                chip.MouseLeftButtonUp += delegate { selectedCategory = key; UpdateCatChips(); };
                catChips[key] = chip;
                cats.Children.Add(chip);
            }
            sp.Children.Add(cats);
            UpdateCatChips();

            messageBox = new System.Windows.Controls.TextBox
            {
                AcceptsReturn = true,
                TextWrapping = TextWrapping.Wrap,
                VerticalScrollBarVisibility = ScrollBarVisibility.Auto,
                Height = 124,
                MaxLength = 2000,
                Background = Theme.Bg,
                Foreground = Theme.Text1,
                CaretBrush = Theme.Text1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 8, 10, 8),
                FontSize = 12.5,
                FontFamily = Theme.Sans
            };
            messageBox.TextChanged += delegate
            {
                if (countTb != null) countTb.Text = messageBox.Text.Length + " / 2000";
            };
            sp.Children.Add(messageBox);

            countTb = new TextBlock { Text = "0 / 2000", FontSize = 10.5, FontFamily = Theme.Mono, Foreground = Theme.Text3, HorizontalAlignment = System.Windows.HorizontalAlignment.Right, Margin = new Thickness(0, 3, 0, 8) };
            sp.Children.Add(countTb);

            sp.Children.Add(new TextBlock { Text = "Контакт (необязательно: Discord, Telegram)", FontSize = 11.5, Foreground = Theme.Text3, Margin = new Thickness(0, 0, 0, 4) });
            DiscordSession sess = getSessionFn != null ? getSessionFn() : null;
            contactBox = new System.Windows.Controls.TextBox
            {
                Text = (sess != null && sess.User != null && !string.IsNullOrEmpty(sess.User.username)) ? ("@" + sess.User.username) : "",
                MaxLength = 120,
                Background = Theme.Bg,
                Foreground = Theme.Text1,
                CaretBrush = Theme.Text1,
                BorderBrush = Theme.Border,
                BorderThickness = new Thickness(1),
                Padding = new Thickness(10, 6, 10, 6),
                FontSize = 12,
                Margin = new Thickness(0, 0, 0, 10)
            };
            sp.Children.Add(contactBox);

            // Manual screenshot attachment row
            WrapPanel imgRow = new WrapPanel
            {
                Margin = new Thickness(0, 0, 0, 12),
                VerticalAlignment = VerticalAlignment.Center
            };
            pickImgBtn = new System.Windows.Controls.Button
            {
                Content = "Прикрепить скриншот",
                Foreground = Theme.Text2,
                FontSize = 11.5,
                Cursor = System.Windows.Input.Cursors.Hand
            };
            FrameworkElementFactory pbd = new FrameworkElementFactory(typeof(Border));
            pbd.SetValue(Border.BackgroundProperty, Theme.Transparent);
            pbd.SetValue(Border.BorderBrushProperty, Theme.Border);
            pbd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            pbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            pbd.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 5));
            FrameworkElementFactory pcp = new FrameworkElementFactory(typeof(ContentPresenter));
            pbd.AppendChild(pcp);
            ControlTemplate pTpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            pTpl.VisualTree = pbd;
            pickImgBtn.Template = pTpl;
            pickImgBtn.Click += delegate { PickScreenshotFile(); };
            imgRow.Children.Add(pickImgBtn);

            System.Windows.Controls.Button pasteImgBtn = new System.Windows.Controls.Button
            {
                Content = "Из буфера (Ctrl+V)",
                Foreground = Theme.Text2,
                FontSize = 11.5,
                Margin = new Thickness(6, 0, 0, 0),
                Cursor = System.Windows.Input.Cursors.Hand,
                ToolTip = "Вставить скриншот из буфера обмена (Win+Shift+S → Ctrl+V)"
            };
            FrameworkElementFactory psbd = new FrameworkElementFactory(typeof(Border));
            psbd.SetValue(Border.BackgroundProperty, Theme.Transparent);
            psbd.SetValue(Border.BorderBrushProperty, Theme.Border);
            psbd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            psbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(7));
            psbd.SetValue(Border.PaddingProperty, new Thickness(10, 5, 10, 5));
            FrameworkElementFactory pscp = new FrameworkElementFactory(typeof(ContentPresenter));
            psbd.AppendChild(pscp);
            ControlTemplate psTpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            psTpl.VisualTree = psbd;
            pasteImgBtn.Template = psTpl;
            pasteImgBtn.Click += delegate { PasteScreenshotFromClipboard(); };
            imgRow.Children.Add(pasteImgBtn);

            imgLabelTb = new TextBlock
            {
                FontSize = 11.5,
                Foreground = Theme.Text3,
                Margin = new Thickness(10, 0, 6, 0),
                VerticalAlignment = VerticalAlignment.Center,
                MaxWidth = 240,
                TextTrimming = TextTrimming.CharacterEllipsis,
                Visibility = Visibility.Collapsed
            };
            imgRow.Children.Add(imgLabelTb);

            clearImgBtn = new System.Windows.Controls.Button
            {
                Content = "×",
                Foreground = Theme.Dire,
                FontSize = 14,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center,
                Visibility = Visibility.Collapsed,
                ToolTip = "Убрать скриншот"
            };
            FrameworkElementFactory ccp = new FrameworkElementFactory(typeof(ContentPresenter));
            ControlTemplate cTpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            cTpl.VisualTree = ccp;
            clearImgBtn.Template = cTpl;
            clearImgBtn.Click += delegate
            {
                imgLoadSeq++;
                attachedBase64 = "";
                attachedFileName = "";
                if (pickImgBtn != null) pickImgBtn.IsEnabled = true;
                UpdateAttachmentUI();
            };
            imgRow.Children.Add(clearImgBtn);
            sp.Children.Add(imgRow);

            // Allow Ctrl+V image paste anywhere inside FeedbackDialog (keeps normal text paste intact)
            PreviewKeyDown += delegate(object s, System.Windows.Input.KeyEventArgs e)
            {
                if (e.Key == Key.V && (Keyboard.Modifiers & ModifierKeys.Control) != 0 && (Keyboard.Modifiers & ModifierKeys.Alt) == 0)
                {
                    try
                    {
                        bool textBoxFocused = (messageBox != null && messageBox.IsKeyboardFocusWithin) ||
                                              (contactBox != null && contactBox.IsKeyboardFocusWithin) ||
                                              (Keyboard.FocusedElement is System.Windows.Controls.TextBox);
                        if (textBoxFocused && System.Windows.Clipboard.ContainsText())
                        {
                            return;
                        }
                        if (System.Windows.Clipboard.ContainsImage())
                        {
                            e.Handled = true;
                            PasteScreenshotFromClipboard();
                        }
                    }
                    catch { }
                }
            };

            statusTb = new TextBlock { TextWrapping = TextWrapping.Wrap, FontSize = 11.5, Margin = new Thickness(0, 0, 0, 10), Visibility = Visibility.Collapsed };
            sp.Children.Add(statusTb);

            DockPanel footer = new DockPanel();
            System.Windows.Controls.Button ghBtn = new System.Windows.Controls.Button
            {
                Content = "Открыть GitHub Issues",
                Foreground = Theme.Text3,
                FontSize = 11.5,
                Cursor = System.Windows.Input.Cursors.Hand,
                VerticalAlignment = VerticalAlignment.Center
            };
            FrameworkElementFactory ghCp = new FrameworkElementFactory(typeof(ContentPresenter));
            ControlTemplate ghTpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            ghTpl.VisualTree = ghCp;
            ghBtn.Template = ghTpl;
            ghBtn.Click += delegate
            {
                try
                {
                    string rawMsg = (messageBox.Text ?? "").Trim();
                    string footerInfo = "\n\nВерсия: " + (appVersion ?? "") + "\nРежим: " + (currentMode ?? "");
                    int maxMsgLen = Math.Max(0, 400 - footerInfo.Length);
                    if (rawMsg.Length > maxMsgLen)
                    {
                        if (maxMsgLen > 3) rawMsg = rawMsg.Substring(0, maxMsgLen - 3) + "...";
                        else rawMsg = rawMsg.Substring(0, maxMsgLen);
                    }
                    if (rawMsg.Length > 0 && char.IsHighSurrogate(rawMsg[rawMsg.Length - 1]))
                        rawMsg = rawMsg.Substring(0, rawMsg.Length - 1);

                    string prefix = CloudSyncService.GitHubIssuesNewUrl + "?title=" + Uri.EscapeDataString("[Feedback] ") + "&body=";
                    string rawBody = rawMsg + footerInfo;
                    string body = Uri.EscapeDataString(rawBody);
                    int maxEncodedBody = Math.Max(100, 1950 - prefix.Length);
                    while (body.Length > maxEncodedBody && rawMsg.Length > 0)
                    {
                        int cut = Math.Max(0, rawMsg.Length - Math.Max(10, rawMsg.Length / 4));
                        rawMsg = rawMsg.Substring(0, cut);
                        if (rawMsg.Length > 0 && char.IsHighSurrogate(rawMsg[rawMsg.Length - 1]))
                            rawMsg = rawMsg.Substring(0, rawMsg.Length - 1);
                        string trimmed = rawMsg.Length > 0 ? (rawMsg + "...") : "";
                        body = Uri.EscapeDataString(trimmed + footerInfo);
                    }
                    string url = prefix + body;
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch { }
            };
            DockPanel.SetDock(ghBtn, Dock.Left);
            footer.Children.Add(ghBtn);

            sendBtn = new System.Windows.Controls.Button
            {
                Content = "Отправить",
                Foreground = Theme.Accent,
                FontSize = 12,
                FontWeight = FontWeights.SemiBold,
                Cursor = System.Windows.Input.Cursors.Hand,
                HorizontalAlignment = System.Windows.HorizontalAlignment.Right
            };
            FrameworkElementFactory sbd = new FrameworkElementFactory(typeof(Border));
            sbd.SetValue(Border.BackgroundProperty, Theme.AccentDim);
            sbd.SetValue(Border.BorderBrushProperty, Theme.AccentBorder);
            sbd.SetValue(Border.BorderThicknessProperty, new Thickness(1));
            sbd.SetValue(Border.CornerRadiusProperty, new CornerRadius(8));
            sbd.SetValue(Border.PaddingProperty, new Thickness(14, 7, 14, 7));
            FrameworkElementFactory scp = new FrameworkElementFactory(typeof(ContentPresenter));
            sbd.AppendChild(scp);
            ControlTemplate sTpl = new ControlTemplate(typeof(System.Windows.Controls.Button));
            sTpl.VisualTree = sbd;
            sendBtn.Template = sTpl;
            sendBtn.Click += delegate
            {
                string msg = (messageBox.Text ?? "").Trim();
                if (msg.Length < 3)
                {
                    statusTb.Text = "Напишите хотя бы несколько символов.";
                    statusTb.Foreground = Theme.Dire;
                    statusTb.Visibility = Visibility.Visible;
                    return;
                }
                sendBtn.IsEnabled = false;
                statusTb.Text = "Отправка...";
                statusTb.Foreground = Theme.Text2;
                statusTb.Visibility = Visibility.Visible;

                DiscordSession curSess = getSessionFn != null ? getSessionFn() : null;
                CloudSyncService.SendFeedbackAsync(
                    curSess,
                    selectedCategory,
                    msg,
                    (contactBox.Text ?? "").Trim(),
                    appVersion,
                    currentMode,
                    attachedBase64,
                    delegate(bool ok, string err)
                    {
                        Dispatcher.BeginInvoke((Action)delegate
                        {
                            sendBtn.IsEnabled = true;
                            if (ok)
                            {
                                messageBox.Text = "";
                                attachedBase64 = "";
                                attachedFileName = "";
                                UpdateAttachmentUI();
                                statusTb.Text = "Спасибо! Сообщение отправлено.";
                                statusTb.Foreground = Theme.Radiant;
                            }
                            else
                            {
                                statusTb.Text = err;
                                statusTb.Foreground = Theme.Dire;
                            }
                        });
                    });
            };
            DockPanel.SetDock(sendBtn, Dock.Right);
            footer.Children.Add(sendBtn);
            sp.Children.Add(footer);

            Content = shell;
        }

        private void PasteScreenshotFromClipboard()
        {
            try
            {
                if (!System.Windows.Clipboard.ContainsImage())
                {
                    statusTb.Text = "В буфере обмена нет изображения.";
                    statusTb.Foreground = Theme.Dire;
                    statusTb.Visibility = Visibility.Visible;
                    return;
                }
                System.Windows.Media.Imaging.BitmapSource bsrc = System.Windows.Clipboard.GetImage();
                if (bsrc == null) return;
                byte[] jpgBytes;
                using (MemoryStream pngMs = new MemoryStream())
                {
                    System.Windows.Media.Imaging.PngBitmapEncoder enc = new System.Windows.Media.Imaging.PngBitmapEncoder();
                    enc.Frames.Add(System.Windows.Media.Imaging.BitmapFrame.Create(bsrc));
                    enc.Save(pngMs);
                    pngMs.Position = 0;
                    using (System.Drawing.Image src = System.Drawing.Image.FromStream(pngMs))
                    {
                        jpgBytes = CompressImageObjToJpeg(src, 240000);
                    }
                }
                if (jpgBytes == null || jpgBytes.Length == 0)
                {
                    statusTb.Text = "Не удалось сжать скриншот из буфера.";
                    statusTb.Foreground = Theme.Dire;
                    statusTb.Visibility = Visibility.Visible;
                    return;
                }
                imgLoadSeq++;
                if (pickImgBtn != null) pickImgBtn.IsEnabled = true;
                attachedBase64 = Convert.ToBase64String(jpgBytes);
                attachedFileName = "screenshot.jpg (" + Math.Max(1, jpgBytes.Length / 1024) + " КБ)";
                statusTb.Visibility = Visibility.Collapsed;
                UpdateAttachmentUI();
            }
            catch (Exception ex)
            {
                statusTb.Text = "Ошибка вставки из буфера: " + ex.Message;
                statusTb.Foreground = Theme.Dire;
                statusTb.Visibility = Visibility.Visible;
            }
        }

        private void PickScreenshotFile()
        {
            Microsoft.Win32.OpenFileDialog ofd = new Microsoft.Win32.OpenFileDialog();
            ofd.Title = "Выберите скриншот";
            ofd.Filter = "Изображения (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp|Все файлы (*.*)|*.*";
            if (ofd.ShowDialog(this) != true) return;

            string filePath = ofd.FileName;
            string fileName = System.IO.Path.GetFileName(filePath);
            int mySeq = ++imgLoadSeq;
            if (pickImgBtn != null)
            {
                pickImgBtn.IsEnabled = false;
                pickImgBtn.Content = "Сжатие...";
            }
            statusTb.Text = "Обработка изображения...";
            statusTb.Foreground = Theme.Text2;
            statusTb.Visibility = Visibility.Visible;

            ThreadPool.QueueUserWorkItem(delegate
            {
                byte[] jpgBytes = null;
                string errMsg = "";
                try
                {
                    jpgBytes = CompressImageToJpeg(filePath, 240000);
                    if (jpgBytes == null || jpgBytes.Length == 0)
                    {
                        errMsg = "Не удалось сжать изображение (попробуйте файл поменьше).";
                    }
                }
                catch (InvalidDataException ex)
                {
                    errMsg = ex.Message;
                }
                catch (Exception ex)
                {
                    errMsg = "Ошибка чтения файла: " + ex.Message;
                }

                Dispatcher.BeginInvoke((Action)delegate
                {
                    if (isClosed || mySeq != imgLoadSeq) return;
                    if (pickImgBtn != null) pickImgBtn.IsEnabled = true;
                    if (!string.IsNullOrEmpty(errMsg))
                    {
                        statusTb.Text = errMsg;
                        statusTb.Foreground = Theme.Dire;
                        statusTb.Visibility = Visibility.Visible;
                        UpdateAttachmentUI();
                        return;
                    }
                    attachedBase64 = Convert.ToBase64String(jpgBytes);
                    attachedFileName = fileName + " (" + Math.Max(1, jpgBytes.Length / 1024) + " КБ)";
                    statusTb.Visibility = Visibility.Collapsed;
                    UpdateAttachmentUI();
                });
            });
        }

        private static byte[] CompressImageToJpeg(string path, int maxBytes)
        {
            System.Drawing.Image src;
            try
            {
                src = System.Drawing.Image.FromFile(path);
            }
            catch (OutOfMemoryException)
            {
                throw new InvalidDataException("Выбранный файл не является изображением.");
            }
            catch (ArgumentException)
            {
                throw new InvalidDataException("Выбранный файл не является изображением.");
            }
            using (src)
            {
                return CompressImageObjToJpeg(src, maxBytes);
            }
        }

        private static byte[] CompressImageObjToJpeg(System.Drawing.Image src, int maxBytes)
        {
            if (src == null || src.Width <= 0 || src.Height <= 0) return null;
            System.Drawing.Imaging.ImageCodecInfo jpgCodec = null;
            foreach (System.Drawing.Imaging.ImageCodecInfo c in System.Drawing.Imaging.ImageCodecInfo.GetImageEncoders())
            {
                if (c.MimeType == "image/jpeg") { jpgCodec = c; break; }
            }
            int[] maxDims = new int[] { 1600, 1280, 1024, 800 };
            long[] qualities = new long[] { 80L, 68L, 55L };
            for (int wi = 0; wi < maxDims.Length; wi++)
            {
                int maxDim = maxDims[wi];
                double scale = Math.Min(1.0, Math.Min((double)maxDim / src.Width, (double)maxDim / src.Height));
                int outW = Math.Max(1, (int)Math.Round(src.Width * scale));
                int outH = Math.Max(1, (int)Math.Round(src.Height * scale));
                using (System.Drawing.Bitmap bmp = new System.Drawing.Bitmap(outW, outH, System.Drawing.Imaging.PixelFormat.Format24bppRgb))
                {
                    using (System.Drawing.Graphics g = System.Drawing.Graphics.FromImage(bmp))
                    {
                        g.Clear(System.Drawing.Color.Black);
                        g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                        g.DrawImage(src, 0, 0, outW, outH);
                    }
                    for (int qi = 0; qi < qualities.Length; qi++)
                    {
                        using (MemoryStream ms = new MemoryStream())
                        {
                            if (jpgCodec != null)
                            {
                                using (System.Drawing.Imaging.EncoderParameters ep = new System.Drawing.Imaging.EncoderParameters(1))
                                using (System.Drawing.Imaging.EncoderParameter qp = new System.Drawing.Imaging.EncoderParameter(System.Drawing.Imaging.Encoder.Quality, qualities[qi]))
                                {
                                    ep.Param[0] = qp;
                                    bmp.Save(ms, jpgCodec, ep);
                                }
                            }
                            else
                            {
                                bmp.Save(ms, System.Drawing.Imaging.ImageFormat.Jpeg);
                            }
                            byte[] data = ms.ToArray();
                            if (data.Length <= maxBytes) return data;
                        }
                    }
                }
            }
            return null;
        }

        private void UpdateAttachmentUI()
        {
            bool has = !string.IsNullOrEmpty(attachedBase64);
            if (imgLabelTb != null)
            {
                imgLabelTb.Text = attachedFileName;
                imgLabelTb.Foreground = has ? Theme.Radiant : Theme.Text3;
                imgLabelTb.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            }
            if (clearImgBtn != null)
            {
                clearImgBtn.Visibility = has ? Visibility.Visible : Visibility.Collapsed;
            }
            if (pickImgBtn != null)
            {
                pickImgBtn.Content = has ? "Заменить скриншот" : "Прикрепить скриншот";
            }
        }

        private void UpdateCatChips()
        {
            foreach (var kv in catChips)
            {
                bool active = kv.Key == selectedCategory;
                kv.Value.Background = active ? Theme.AccentDim : Theme.Transparent;
                kv.Value.BorderBrush = active ? Theme.AccentBorder : Theme.Border;
                TextBlock tb = kv.Value.Child as TextBlock;
                if (tb != null) tb.Foreground = active ? Theme.Accent : Theme.Text2;
            }
        }
    }
}
