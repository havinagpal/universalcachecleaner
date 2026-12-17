using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Security.Principal;
using System.Text.RegularExpressions;
using System.Threading;

namespace UniversalCacheCleaner
{
    public static class Win32Helpers
    {
        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI = 0x00000002;
        private const uint SHERB_NOSOUND = 0x00000004;

        [StructLayout(LayoutKind.Sequential, Pack = 8)]
        private struct SHQUERYRBINFO
        {
            public int cbSize;
            public long i64Size;
            public long i64NumItems;
        }

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHQueryRecycleBinW(string pszRootPath, ref SHQUERYRBINFO pSHQueryRBInfo);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBinW(IntPtr hwnd, string pszRootPath, uint dwFlags);

        [DllImport("kernel32.dll", SetLastError = true)]
        public static extern bool AttachConsole(int dwProcessId);

        public static bool IsAdmin()
        {
            try
            {
                using (WindowsIdentity id = WindowsIdentity.GetCurrent())
                {
                    var principal = new WindowsPrincipal(id);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool SupportsDismComponentCleanup()
        {
            // DISM /AnalyzeComponentStore & /StartComponentCleanup require Windows 8+ (NT 6.2+)
            Version v = Environment.OSVersion.Version;
            return v.Major > 6 || (v.Major == 6 && v.Minor >= 2);
        }

        public static string GetWindowsVersionLabel()
        {
            Version v = Environment.OSVersion.Version;
            if (v.Major == 10 && v.Build >= 22000) return "Windows 11";
            if (v.Major == 10) return "Windows 10";
            if (v.Major == 6 && v.Minor >= 2) return "Windows 8/8.1";
            if (v.Major == 6 && v.Minor == 1) return "Windows 7";
            return "Windows";
        }

        public static bool RelaunchAsAdmin()
        {
            try
            {
                string exe = Process.GetCurrentProcess().MainModule.FileName;
                var psi = new ProcessStartInfo(exe)
                {
                    UseShellExecute = true,
                    Verb = "runas"
                };
                Process.Start(psi);
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static List<string> ListFixedDrives()
        {
            var list = new List<string>();
            try
            {
                foreach (DriveInfo d in DriveInfo.GetDrives())
                {
                    if (d.DriveType == DriveType.Fixed && d.IsReady)
                    {
                        list.Add(d.Name.ToUpperInvariant());
                    }
                }
            }
            catch
            {
            }
            if (list.Count == 0 && Directory.Exists(@"C:\"))
            {
                list.Add(@"C:\");
            }
            list.Sort(StringComparer.OrdinalIgnoreCase);
            return list;
        }

        public static void QueryRecycleBin(string rootPath, out long bytes, out int items)
        {
            bytes = 0;
            items = 0;
            try
            {
                var info = new SHQUERYRBINFO();
                info.cbSize = Marshal.SizeOf(typeof(SHQUERYRBINFO));
                int hr = SHQueryRecycleBinW(rootPath, ref info);
                if (hr == 0)
                {
                    bytes = Math.Max(0L, info.i64Size);
                    items = (int)Math.Max(0L, Math.Min(int.MaxValue, info.i64NumItems));
                }
            }
            catch
            {
            }
        }

        public static bool EmptyRecycleBin(string rootPath, out string error)
        {
            error = "";
            try
            {
                uint flags = SHERB_NOCONFIRMATION | SHERB_NOPROGRESSUI | SHERB_NOSOUND;
                int hr = SHEmptyRecycleBinW(IntPtr.Zero, rootPath, flags);
                if (hr == 0) return true;

                long b;
                int c;
                QueryRecycleBin(rootPath, out b, out c);
                if (b == 0 && c == 0) return true;

                error = string.Format("SHEmptyRecycleBinW returned 0x{0:X8}", hr);
                return false;
            }
            catch (Exception ex)
            {
                error = ex.Message;
                return false;
            }
        }

        public static bool IsServiceRunning(string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo("sc", "query \"" + serviceName + "\"")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    string outText = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(8000);
                    return outText.ToUpperInvariant().Contains("RUNNING");
                }
            }
            catch
            {
                return false;
            }
        }

        public static bool StopService(string serviceName, int waitMs)
        {
            if (!IsServiceRunning(serviceName)) return true;
            try
            {
                var psi = new ProcessStartInfo("sc", "stop \"" + serviceName + "\"")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p != null) p.WaitForExit(10000);
                }
                int elapsed = 0;
                while (elapsed < waitMs)
                {
                    if (!IsServiceRunning(serviceName)) return true;
                    Thread.Sleep(350);
                    elapsed += 350;
                }
            }
            catch
            {
                return false;
            }
            return !IsServiceRunning(serviceName);
        }

        public static bool StartService(string serviceName)
        {
            try
            {
                var psi = new ProcessStartInfo("sc", "start \"" + serviceName + "\"")
                {
                    RedirectStandardOutput = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return false;
                    string outText = p.StandardOutput.ReadToEnd();
                    p.WaitForExit(10000);
                    return p.ExitCode == 0 || outText.ToUpperInvariant().Contains("RUNNING");
                }
            }
            catch
            {
                return false;
            }
        }

        private static readonly Regex SizeRegex = new Regex(@"([\d.,]+)\s*(GB|MB|KB|bytes?)", RegexOptions.IgnoreCase);

        public static long ParseDismSizeToBytes(string text)
        {
            if (string.IsNullOrEmpty(text)) return 0;
            Match m = SizeRegex.Match(text);
            if (!m.Success) return 0;

            double val;
            if (!double.TryParse(m.Groups[1].Value.Replace(",", ""), System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out val))
            {
                return 0;
            }
            string unit = m.Groups[2].Value.ToLowerInvariant();
            if (unit == "gb") return (long)(val * 1024.0 * 1024.0 * 1024.0);
            if (unit == "mb") return (long)(val * 1024.0 * 1024.0);
            if (unit == "kb") return (long)(val * 1024.0);
            return (long)val;
        }

        public static DismAnalyzeResult ParseDismAnalyzeOutput(string stdout)
        {
            var res = new DismAnalyzeResult();
            if (string.IsNullOrEmpty(stdout)) return res;

            string[] lines = stdout.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
            foreach (string line in lines)
            {
                int idx = line.IndexOf(':');
                if (idx < 0) continue;
                string key = line.Substring(0, idx).Trim().ToLowerInvariant();
                string val = line.Substring(idx + 1).Trim();

                if (key.Contains("backups and disabled features"))
                {
                    res.BackupsBytes = ParseDismSizeToBytes(val);
                }
                else if (key.Contains("cache and temporary data"))
                {
                    res.CacheBytes = ParseDismSizeToBytes(val);
                }
                else if (key.Contains("number of reclaimable packages"))
                {
                    int pkg;
                    if (int.TryParse(val, out pkg)) res.ReclaimablePackages = pkg;
                }
                else if (key.Contains("component store cleanup recommended"))
                {
                    res.CleanupRecommended = val.ToLowerInvariant().StartsWith("yes");
                }
            }
            return res;
        }

        public static DismAnalyzeResult AnalyzeComponentStore()
        {
            if (!SupportsDismComponentCleanup())
            {
                return new DismAnalyzeResult { Error = "DISM WinSxS cleanup requires Windows 8/10/11" };
            }
            if (!IsAdmin())
            {
                return new DismAnalyzeResult { Error = "Administrator privileges required to analyze WinSxS" };
            }
            try
            {
                var psi = new ProcessStartInfo("Dism.exe", "/Online /Cleanup-Image /AnalyzeComponentStore")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p == null) return new DismAnalyzeResult { Error = "Could not launch Dism.exe" };
                    string stdout = p.StandardOutput.ReadToEnd();
                    string stderr = p.StandardError.ReadToEnd();
                    p.WaitForExit(120000);
                    if (p.ExitCode != 0)
                    {
                        string msg = string.IsNullOrWhiteSpace(stdout) ? stderr : stdout;
                        return new DismAnalyzeResult { Error = string.IsNullOrWhiteSpace(msg) ? "DISM failed" : msg.Trim() };
                    }
                    return ParseDismAnalyzeOutput(stdout);
                }
            }
            catch (Exception ex)
            {
                return new DismAnalyzeResult { Error = ex.Message };
            }
        }

        public static bool RunDismComponentCleanup(Action<string> logCb, out long freedBytes, out bool rebootRequired, out string note)
        {
            freedBytes = 0;
            rebootRequired = false;
            note = "";

            if (!SupportsDismComponentCleanup())
            {
                note = "DISM WinSxS cleanup is only supported on Windows 8/10/11.";
                return false;
            }
            if (!IsAdmin())
            {
                note = "Administrator privileges required for Windows Update Cleanup.";
                return false;
            }

            long freeBefore = new DriveInfo("C").AvailableFreeSpace;
            if (logCb != null) logCb("Running Windows Update Cleanup (DISM /StartComponentCleanup)...");

            var outputLines = new List<string>();
            string lastPct = "";
            try
            {
                var psi = new ProcessStartInfo("Dism.exe", "/Online /Cleanup-Image /StartComponentCleanup")
                {
                    RedirectStandardOutput = true,
                    RedirectStandardError = true,
                    UseShellExecute = false,
                    CreateNoWindow = true
                };
                using (Process p = Process.Start(psi))
                {
                    if (p == null)
                    {
                        note = "Failed to start Dism.exe";
                        return false;
                    }
                    string buf = "";
                    int ch;
                    while ((ch = p.StandardOutput.Read()) != -1)
                    {
                        char c = (char)ch;
                        if (c == '\r' || c == '\n')
                        {
                            string line = buf.Trim();
                            buf = "";
                            if (line.Length == 0) continue;
                            Match pm = Regex.Match(line, @"(\d+(?:\.\d+)?)\s*%");
                            if (pm.Success)
                            {
                                double pct;
                                if (double.TryParse(pm.Groups[1].Value, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out pct))
                                {
                                    string pctStr = string.Format("{0:0}%", pct);
                                    if (pctStr != lastPct)
                                    {
                                        lastPct = pctStr;
                                        if (logCb != null) logCb("  DISM progress: " + pctStr);
                                    }
                                }
                            }
                            else
                            {
                                outputLines.Add(line);
                            }
                        }
                        else
                        {
                            buf += c;
                        }
                    }
                    p.WaitForExit(600000);
                    rebootRequired = (p.ExitCode == 3010);
                    if (p.ExitCode != 0 && p.ExitCode != 3010)
                    {
                        string errOut = p.StandardError.ReadToEnd();
                        note = outputLines.Count > 0 ? string.Join(" ", outputLines.ToArray()) : errOut;
                        if (string.IsNullOrWhiteSpace(note)) note = "DISM exited with code " + p.ExitCode;
                        return false;
                    }
                }
            }
            catch (Exception ex)
            {
                note = "DISM cleanup failed: " + ex.Message;
                return false;
            }

            long freeAfter = new DriveInfo("C").AvailableFreeSpace;
            freedBytes = Math.Max(0L, freeAfter - freeBefore);
            if (rebootRequired)
            {
                note = "Restart your PC to finish removing locked update files.";
            }
            return true;
        }
    }

    public static class UserConfig
    {
        public static string GetDefaultConfigPath()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            if (!string.IsNullOrEmpty(local))
            {
                return Path.Combine(local, "UniversalCacheCleaner", "settings.ini");
            }
            return Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "settings.ini");
        }

        private static Dictionary<string, string> ReadAll(string path)
        {
            var dict = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            try
            {
                if (!File.Exists(path)) return dict;
                foreach (string line in File.ReadAllLines(path))
                {
                    int idx = line.IndexOf('=');
                    if (idx <= 0) continue;
                    string k = line.Substring(0, idx).Trim();
                    string v = line.Substring(idx + 1).Trim();
                    dict[k] = v;
                }
            }
            catch
            {
            }
            return dict;
        }

        private static bool ReadFlag(string key, string customPath)
        {
            string path = string.IsNullOrEmpty(customPath) ? GetDefaultConfigPath() : customPath;
            Dictionary<string, string> dict = ReadAll(path);
            string val;
            return dict.TryGetValue(key, out val) && string.Equals(val, "true", StringComparison.OrdinalIgnoreCase);
        }

        private static bool WriteFlag(string key, bool value, string customPath)
        {
            string path = string.IsNullOrEmpty(customPath) ? GetDefaultConfigPath() : customPath;
            try
            {
                Dictionary<string, string> dict = ReadAll(path);
                dict[key] = value ? "true" : "false";
                string dir = Path.GetDirectoryName(path);
                if (!string.IsNullOrEmpty(dir)) Directory.CreateDirectory(dir);
                var lines = new List<string>();
                foreach (KeyValuePair<string, string> kv in dict)
                {
                    lines.Add(kv.Key + "=" + kv.Value);
                }
                File.WriteAllLines(path, lines.ToArray());
                return true;
            }
            catch
            {
                return false;
            }
        }

        public static bool IsOnboardingCompleted(string customPath)
        {
            return ReadFlag("onboarding_completed", customPath);
        }

        public static bool SetOnboardingCompleted(bool completed, string customPath)
        {
            return WriteFlag("onboarding_completed", completed, customPath);
        }

        public static bool IsDarkMode(string customPath)
        {
            return ReadFlag("dark_mode", customPath);
        }

        public static bool SetDarkMode(bool dark, string customPath)
        {
            return WriteFlag("dark_mode", dark, customPath);
        }
    }

    public static class ShareHelpers
    {
        public const string GitHubRepoUrl = "https://github.com/havinagpal/universalcachecleaner";

        public static string FormatBytesReadable(long bytes)
        {
            if (bytes <= 0) return "0 MB";
            double gb = bytes / (1024.0 * 1024.0 * 1024.0);
            if (gb >= 1.0) return string.Format("{0:0.00} GB", gb);
            double mb = bytes / (1024.0 * 1024.0);
            if (mb >= 0.1) return string.Format("{0:0.0} MB", mb);
            double kb = bytes / 1024.0;
            return string.Format("{0:0} KB", kb);
        }

        public static string BuildXShareText(long freedBytes, double elapsedSeconds, string repoUrl)
        {
            string url = string.IsNullOrWhiteSpace(repoUrl) ? GitHubRepoUrl : repoUrl;
            if (freedBytes > 0)
            {
                string amount = FormatBytesReadable(freedBytes);
                return string.Format(
                    "Just cleaned {0} of hidden Windows junk & cache in {1:0.0}s using Universal Cache Cleaner! Ultra-lite 145 KB portable & safe. Check it out on GitHub: {2}",
                    amount,
                    Math.Max(0.1, elapsedSeconds),
                    url);
            }
            return string.Format(
                "Just checked my Windows PC with Universal Cache Cleaner — ultra-lite portable & 100% safe cache cleaner! Check it out on GitHub: {0}",
                url);
        }

        public static string BuildXShareUrl(long freedBytes, double elapsedSeconds, string repoUrl)
        {
            string text = BuildXShareText(freedBytes, elapsedSeconds, repoUrl);
            return "https://twitter.com/intent/tweet?text=" + Uri.EscapeDataString(text);
        }

        public static bool OpenUrl(string url)
        {
            if (string.IsNullOrWhiteSpace(url)) return false;
            try
            {
                Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                return true;
            }
            catch
            {
                return false;
            }
        }
    }
}
