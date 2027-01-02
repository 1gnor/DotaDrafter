using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Net;
using System.Text;
using System.Threading;
using System.Web.Script.Serialization;

namespace KiruyhaDraft
{
    public class ReleaseInfo
    {
        public string TagName = "";
        public string DisplayVersion = "";
        public string DownloadUrl = "";
        public string ReleasePageUrl = "";
        public string Notes = "";
        public long AssetSize = 0;
    }

    public static class AppUpdater
    {
        public const string RepoOwner = "1gnor";
        public const string RepoName = "DotaDrafter";
        public const string ReleasesApiUrl = "https://api.github.com/repos/1gnor/DotaDrafter/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/1gnor/DotaDrafter/releases/latest";

        // Parses strings like "0.9 beta", "v0.9-beta", "v1.0.2", "1.2"
        private static bool TryParseVersion(string raw, out int[] parts, out bool isPreRelease)
        {
            parts = new int[3];
            isPreRelease = false;
            if (string.IsNullOrEmpty(raw)) return false;

            string s = raw.Trim().ToLowerInvariant();
            if (s.StartsWith("v")) s = s.Substring(1);
            if (s.Contains("alpha") || s.Contains("beta") || s.Contains("rc") || s.Contains("pre"))
                isPreRelease = true;

            // Keep only leading numeric/dot version token
            StringBuilder num = new StringBuilder();
            for (int i = 0; i < s.Length; i++)
            {
                char c = s[i];
                if (char.IsDigit(c) || c == '.') num.Append(c);
                else break;
            }
            string numStr = num.ToString().Trim('.');
            if (numStr.Length == 0) return false;

            string[] segs = numStr.Split('.');
            for (int i = 0; i < segs.Length && i < 3; i++)
            {
                int val;
                if (!int.TryParse(segs[i], out val)) return false;
                parts[i] = val;
            }
            return true;
        }

        public static bool IsNewerVersion(string remoteTag, string currentVersion)
        {
            int[] rem, cur;
            bool remPre, curPre;
            if (!TryParseVersion(remoteTag, out rem, out remPre)) return false;
            if (!TryParseVersion(currentVersion, out cur, out curPre)) return false;

            for (int i = 0; i < 3; i++)
            {
                if (rem[i] > cur[i]) return true;
                if (rem[i] < cur[i]) return false;
            }
            // Same numeric version: stable beats pre-release (e.g. v0.9 beats 0.9 beta)
            if (curPre && !remPre) return true;
            return false;
        }

        public static void CheckForUpdatesAsync(string currentVersion, Action<ReleaseInfo, string> callback)
        {
            ThreadPool.QueueUserWorkItem(delegate
            {
                try
                {
                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(ReleasesApiUrl);
                    req.Proxy = null;
                    req.Timeout = 7000;
                    req.ReadWriteTimeout = 7000;
                    req.UserAgent = "DotaDrafter/" + currentVersion.Replace(" ", "-");
                    req.Accept = "application/vnd.github+json";

                    string body;
                    try
                    {
                        using (WebResponse resp = req.GetResponse())
                        using (Stream rs = resp.GetResponseStream())
                        using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                        {
                            body = sr.ReadToEnd();
                        }
                    }
                    catch (WebException wex)
                    {
                        if (wex.Response != null) { try { wex.Response.Close(); } catch { } }
                        throw;
                    }

                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(body);
                    if (root == null || !root.ContainsKey("tag_name"))
                    {
                        if (callback != null) { try { callback(null, "Нет опубликованных релизов"); } catch { } }
                        return;
                    }

                    string tag = Convert.ToString(root["tag_name"]);
                    if (!IsNewerVersion(tag, currentVersion))
                    {
                        if (callback != null) { try { callback(null, ""); } catch { } }
                        return;
                    }

                    string htmlUrl = root.ContainsKey("html_url") ? Convert.ToString(root["html_url"]) : ReleasesPageUrl;
                    string notes = root.ContainsKey("body") && root["body"] != null ? Convert.ToString(root["body"]) : "";
                    string exeUrl = "";
                    long exeSize = 0;

                    System.Collections.ArrayList assets = root.ContainsKey("assets") ? root["assets"] as System.Collections.ArrayList : null;
                    if (assets != null)
                    {
                        foreach (object o in assets)
                        {
                            Dictionary<string, object> a = o as Dictionary<string, object>;
                            if (a == null) continue;
                            string name = a.ContainsKey("name") ? Convert.ToString(a["name"]) : "";
                            if (name.EndsWith(".exe", StringComparison.OrdinalIgnoreCase))
                            {
                                exeUrl = a.ContainsKey("browser_download_url") ? Convert.ToString(a["browser_download_url"]) : "";
                                if (a.ContainsKey("size")) exeSize = Convert.ToInt64(a["size"]);
                                if (string.Equals(name, "DotaDrafter.exe", StringComparison.OrdinalIgnoreCase)) break;
                            }
                        }
                    }

                    ReleaseInfo info = new ReleaseInfo();
                    info.TagName = tag;
                    info.DisplayVersion = tag.StartsWith("v", StringComparison.OrdinalIgnoreCase) ? tag.Substring(1) : tag;
                    info.DownloadUrl = exeUrl;
                    info.ReleasePageUrl = htmlUrl;
                    info.Notes = notes.Length > 500 ? notes.Substring(0, 500) + "..." : notes;
                    info.AssetSize = exeSize;
                    if (callback != null) { try { callback(info, ""); } catch { } }
                }
                catch (Exception ex)
                {
                    if (callback != null) { try { callback(null, ex.Message); } catch { } }
                }
            });
        }

        private static string EscapeBatchValue(string s)
        {
            if (string.IsNullOrEmpty(s)) return "";
            return s.Replace("%", "%%");
        }

        public static void DownloadAndApplyAsync(ReleaseInfo info, Action<string> onError, Action onReadyToExit)
        {
            if (info == null || string.IsNullOrEmpty(info.DownloadUrl))
            {
                try { Process.Start(info != null && !string.IsNullOrEmpty(info.ReleasePageUrl) ? info.ReleasePageUrl : ReleasesPageUrl); } catch { }
                return;
            }

            ThreadPool.QueueUserWorkItem(delegate
            {
                string tmpExe = null;
                string batPath = null;
                bool launched = false;
                try
                {
                    string currentExe = Process.GetCurrentProcess().MainModule.FileName;
                    tmpExe = Path.Combine(Path.GetTempPath(), "dotadrafter_update_" + Guid.NewGuid().ToString("N") + ".exe");
                    batPath = Path.Combine(Path.GetTempPath(), "dotadrafter_apply_" + Guid.NewGuid().ToString("N") + ".cmd");

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(info.DownloadUrl);
                    req.Proxy = null;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    req.AllowAutoRedirect = true;
                    req.UserAgent = "DotaDrafter-updater/1.0";

                    try
                    {
                        using (WebResponse resp = req.GetResponse())
                        using (Stream rs = resp.GetResponseStream())
                        using (FileStream fs = File.Create(tmpExe))
                        {
                            byte[] buf = new byte[65536];
                            int n;
                            while ((n = rs.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                        }
                    }
                    catch (WebException wex)
                    {
                        if (wex.Response != null) { try { wex.Response.Close(); } catch { } }
                        throw;
                    }

                    // Basic PE integrity check (MZ header & reasonable size)
                    FileInfo fi = new FileInfo(tmpExe);
                    if (!fi.Exists || fi.Length < 300000)
                        throw new Exception("Скачанный файл повреждён или слишком мал.");
                    byte[] hdr = new byte[2];
                    int readBytes;
                    using (FileStream fs = File.OpenRead(tmpExe)) readBytes = fs.Read(hdr, 0, 2);
                    if (readBytes < 2 || hdr[0] != (byte)'M' || hdr[1] != (byte)'Z')
                        throw new Exception("Скачанный файл не является корректным EXE.");

                    int pid = Process.GetCurrentProcess().Id;
                    string escTmp = EscapeBatchValue(tmpExe);
                    string escDst = EscapeBatchValue(currentExe);
                    string errText = "Не удалось автоматически обновить DotaDrafter (возможно, нет прав записи в папку приложения). Скачанная версия сохранена: " + escTmp;
                    string cmd =
                        "@echo off\r\n" +
                        "chcp 65001 >nul\r\n" +
                        "setlocal\r\n" +
                        "set \"DD_TMP=" + escTmp + "\"\r\n" +
                        "set \"DD_DST=" + escDst + "\"\r\n" +
                        "set \"DD_ERR=" + errText + "\"\r\n" +
                        "set /a tries=0\r\n" +
                        ":wait\r\n" +
                        "if %tries% geq 30 goto do_copy\r\n" +
                        "tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul\r\n" +
                        "if not errorlevel 1 (\r\n" +
                        "  set /a tries+=1\r\n" +
                        "  timeout /t 1 /nobreak >nul\r\n" +
                        "  goto wait\r\n" +
                        ")\r\n" +
                        ":do_copy\r\n" +
                        "set /a copytries=0\r\n" +
                        ":retry_copy\r\n" +
                        "copy /Y \"%DD_TMP%\" \"%DD_DST%\" >nul 2>&1\r\n" +
                        "if not errorlevel 1 goto copy_ok\r\n" +
                        "set /a copytries+=1\r\n" +
                        "if %copytries% lss 5 (\r\n" +
                        "  timeout /t 1 /nobreak >nul\r\n" +
                        "  goto retry_copy\r\n" +
                        ")\r\n" +
                        "start \"\" \"%DD_DST%\"\r\n" +
                        "powershell -NoProfile -WindowStyle Hidden -Command \"Add-Type -AssemblyName System.Windows.Forms; [void][System.Windows.Forms.MessageBox]::Show($env:DD_ERR, 'DotaDrafter', 'OK', 'Warning')\" >nul 2>&1\r\n" +
                        "del /f /q \"%~f0\" >nul 2>&1\r\n" +
                        "exit /b 1\r\n" +
                        ":copy_ok\r\n" +
                        "start \"\" \"%DD_DST%\"\r\n" +
                        "del /f /q \"%DD_TMP%\" >nul 2>&1\r\n" +
                        "del /f /q \"%~f0\" >nul 2>&1\r\n";
                    File.WriteAllText(batPath, cmd, new UTF8Encoding(false));

                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);
                    launched = true;

                    if (onReadyToExit != null) { try { onReadyToExit(); } catch { } }
                }
                catch (Exception ex)
                {
                    if (!launched)
                    {
                        if (!string.IsNullOrEmpty(tmpExe)) { try { if (File.Exists(tmpExe)) File.Delete(tmpExe); } catch { } }
                        if (!string.IsNullOrEmpty(batPath)) { try { if (File.Exists(batPath)) File.Delete(batPath); } catch { } }
                    }
                    if (onError != null) { try { onError(ex.Message); } catch { } }
                }
            });
        }
    }
}
