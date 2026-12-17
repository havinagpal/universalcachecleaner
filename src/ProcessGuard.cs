using System;
using System.Collections.Generic;
using System.Diagnostics;

namespace UniversalCacheCleaner
{
    public static class ProcessGuard
    {
        public static readonly Dictionary<string, string> BrowserApps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "chrome", "Google Chrome" },
            { "msedge", "Microsoft Edge" },
            { "brave", "Brave Browser" },
            { "opera", "Opera Browser" },
            { "firefox", "Mozilla Firefox" }
        };

        public static readonly Dictionary<string, string> AdobeApps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "adobe premiere pro", "Adobe Premiere Pro" },
            { "afterfx", "Adobe After Effects" },
            { "adobe media encoder", "Adobe Media Encoder" },
            { "photoshop", "Adobe Photoshop" },
            { "lightroom", "Adobe Lightroom" },
            { "bridge", "Adobe Bridge" }
        };

        public static readonly Dictionary<string, string> MonitoredApps = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            { "chrome", "Google Chrome" },
            { "msedge", "Microsoft Edge" },
            { "brave", "Brave Browser" },
            { "opera", "Opera Browser" },
            { "firefox", "Mozilla Firefox" },
            { "adobe premiere pro", "Adobe Premiere Pro" },
            { "afterfx", "Adobe After Effects" },
            { "adobe media encoder", "Adobe Media Encoder" },
            { "photoshop", "Adobe Photoshop" },
            { "lightroom", "Adobe Lightroom" },
            { "bridge", "Adobe Bridge" }
        };

        public static List<string> ListRunningProcessNames()
        {
            var names = new List<string>();
            try
            {
                Process[] procs = Process.GetProcesses();
                for (int i = 0; i < procs.Length; i++)
                {
                    try
                    {
                        names.Add(procs[i].ProcessName.ToLowerInvariant());
                    }
                    catch
                    {
                    }
                    finally
                    {
                        procs[i].Dispose();
                    }
                }
            }
            catch
            {
            }
            return names;
        }

        public static List<RunningAppInfo> DetectRunningMonitoredApps(IEnumerable<string> processNamesOverride)
        {
            return DetectFromMap(MonitoredApps, processNamesOverride);
        }

        public static List<RunningAppInfo> DetectRelevantRunningApps(IEnumerable<CleanCategory> selectedCategories, IEnumerable<string> processNamesOverride)
        {
            bool checkBrowsers = false;
            bool checkAdobe = false;
            if (selectedCategories != null)
            {
                foreach (CleanCategory c in selectedCategories)
                {
                    if (c.Id == "browser_caches") checkBrowsers = true;
                    else if (c.Id == "adobe_previews" || c.Id == "other_drives") checkAdobe = true;
                }
            }
            if (!checkBrowsers && !checkAdobe) return new List<RunningAppInfo>();

            var targetMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            if (checkBrowsers)
            {
                foreach (KeyValuePair<string, string> kv in BrowserApps) targetMap[kv.Key] = kv.Value;
            }
            if (checkAdobe)
            {
                foreach (KeyValuePair<string, string> kv in AdobeApps) targetMap[kv.Key] = kv.Value;
            }
            return DetectFromMap(targetMap, processNamesOverride);
        }

        private static List<RunningAppInfo> DetectFromMap(Dictionary<string, string> map, IEnumerable<string> processNamesOverride)
        {
            IEnumerable<string> names = processNamesOverride != null ? processNamesOverride : ListRunningProcessNames();
            var counts = new Dictionary<string, int>(StringComparer.OrdinalIgnoreCase);

            foreach (string raw in names)
            {
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string key = raw.Trim().ToLowerInvariant();
                if (key.EndsWith(".exe"))
                {
                    key = key.Substring(0, key.Length - 4);
                }
                if (map.ContainsKey(key))
                {
                    int current;
                    counts.TryGetValue(key, out current);
                    counts[key] = current + 1;
                }
            }

            var result = new List<RunningAppInfo>();
            foreach (KeyValuePair<string, int> kv in counts)
            {
                result.Add(new RunningAppInfo
                {
                    ExeName = kv.Key,
                    DisplayName = map[kv.Key],
                    InstanceCount = kv.Value
                });
            }

            result.Sort(delegate(RunningAppInfo a, RunningAppInfo b)
            {
                return string.Compare(a.DisplayName, b.DisplayName, StringComparison.OrdinalIgnoreCase);
            });
            return result;
        }

        public static List<string> CloseMonitoredAppsGracefully(List<RunningAppInfo> apps)
        {
            var errors = new List<string>();
            if (apps == null) return errors;

            foreach (RunningAppInfo app in apps)
            {
                try
                {
                    Process[] procs = Process.GetProcessesByName(app.ExeName);
                    bool closedAny = false;
                    foreach (Process p in procs)
                    {
                        try
                        {
                            if (p.CloseMainWindow())
                            {
                                closedAny = true;
                            }
                        }
                        catch
                        {
                        }
                        finally
                        {
                            p.Dispose();
                        }
                    }

                    if (!closedAny && procs.Length > 0)
                    {
                        var psi = new ProcessStartInfo("taskkill", "/IM \"" + app.ExeName + ".exe\"")
                        {
                            CreateNoWindow = true,
                            UseShellExecute = false
                        };
                        using (Process tk = Process.Start(psi))
                        {
                            if (tk != null) tk.WaitForExit(5000);
                        }
                    }
                }
                catch (Exception ex)
                {
                    errors.Add(app.DisplayName + ": " + ex.Message);
                }
            }
            return errors;
        }
    }
}
