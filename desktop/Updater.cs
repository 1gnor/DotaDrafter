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
        public const string RepoName = "kiruyhadraft";
        public const string ReleasesApiUrl = "https://api.github.com/repos/1gnor/kiruyhadraft/releases/latest";
        public const string ReleasesPageUrl = "https://github.com/1gnor/kiruyhadraft/releases/latest";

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
                    req.UserAgent = "kiruyhadraft/" + currentVersion.Replace(" ", "-");
                    req.Accept = "application/vnd.github+json";

                    string body;
                    using (WebResponse resp = req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (StreamReader sr = new StreamReader(rs, Encoding.UTF8))
                    {
                        body = sr.ReadToEnd();
                    }

                    JavaScriptSerializer js = new JavaScriptSerializer();
                    Dictionary<string, object> root = js.Deserialize<Dictionary<string, object>>(body);
                    if (root == null || !root.ContainsKey("tag_name"))
                    {
                        if (callback != null) callback(null, "Нет опубликованных релизов");
                        return;
                    }

                    string tag = Convert.ToString(root["tag_name"]);
                    if (!IsNewerVersion(tag, currentVersion))
                    {
                        if (callback != null) callback(null, "");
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
                                if (string.Equals(name, "kiruyhadraft.exe", StringComparison.OrdinalIgnoreCase)) break;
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
                    if (callback != null) callback(info, "");
                }
                catch (Exception ex)
                {
                    if (callback != null) callback(null, ex.Message);
                }
            });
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
                try
                {
                    string currentExe = Process.GetCurrentProcess().MainModule.FileName;
                    string tmpExe = Path.Combine(Path.GetTempPath(), "kiruyhadraft_update_" + Guid.NewGuid().ToString("N") + ".exe");
                    string batPath = Path.Combine(Path.GetTempPath(), "kiruyhadraft_apply_" + Guid.NewGuid().ToString("N") + ".cmd");

                    HttpWebRequest req = (HttpWebRequest)WebRequest.Create(info.DownloadUrl);
                    req.Proxy = null;
                    req.Timeout = 30000;
                    req.ReadWriteTimeout = 30000;
                    req.AllowAutoRedirect = true;
                    req.UserAgent = "kiruyhadraft-updater/1.0";

                    using (WebResponse resp = req.GetResponse())
                    using (Stream rs = resp.GetResponseStream())
                    using (FileStream fs = File.Create(tmpExe))
                    {
                        byte[] buf = new byte[65536];
                        int n;
                        while ((n = rs.Read(buf, 0, buf.Length)) > 0) fs.Write(buf, 0, n);
                    }

                    // Basic PE integrity check (MZ header & reasonable size)
                    FileInfo fi = new FileInfo(tmpExe);
                    if (!fi.Exists || fi.Length < 300000)
                        throw new Exception("Скачанный файл повреждён или слишком мал.");
                    byte[] hdr = new byte[2];
                    using (FileStream fs = File.OpenRead(tmpExe)) fs.Read(hdr, 0, 2);
                    if (hdr[0] != (byte)'M' || hdr[1] != (byte)'Z')
                        throw new Exception("Скачанный файл не является корректным EXE.");

                    int pid = Process.GetCurrentProcess().Id;
                    string cmd =
                        "@echo off\r\n" +
                        "setlocal\r\n" +
                        ":wait\r\n" +
                        "tasklist /FI \"PID eq " + pid + "\" 2>nul | find \"" + pid + "\" >nul\r\n" +
                        "if not errorlevel 1 (\r\n" +
                        "  timeout /t 1 /nobreak >nul\r\n" +
                        "  goto wait\r\n" +
                        ")\r\n" +
                        "copy /Y \"" + tmpExe + "\" \"" + currentExe + "\" >nul\r\n" +
                        "if errorlevel 1 (\r\n" +
                        "  timeout /t 1 /nobreak >nul\r\n" +
                        "  copy /Y \"" + tmpExe + "\" \"" + currentExe + "\" >nul\r\n" +
                        ")\r\n" +
                        "start \"\" \"" + currentExe + "\"\r\n" +
                        "del /f /q \"" + tmpExe + "\" >nul 2>&1\r\n" +
                        "del /f /q \"%~f0\" >nul 2>&1\r\n";
                    File.WriteAllText(batPath, cmd, Encoding.Default);

                    ProcessStartInfo psi = new ProcessStartInfo("cmd.exe", "/c \"" + batPath + "\"");
                    psi.CreateNoWindow = true;
                    psi.UseShellExecute = false;
                    psi.WindowStyle = ProcessWindowStyle.Hidden;
                    Process.Start(psi);

                    if (onReadyToExit != null) onReadyToExit();
                }
                catch (Exception ex)
                {
                    if (onError != null) onError(ex.Message);
                }
            });
        }
    }
}
