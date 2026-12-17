using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace UniversalCacheCleaner
{
    public static class Program
    {
        [STAThread]
        public static int Main(string[] args)
        {
            bool dryRun = false;
            bool allDrives = false;
            bool deep = false;
            bool resetGuide = false;
            var extraDrives = new List<string>();
            var customAdobeRoots = new List<string>();

            for (int i = 0; i < args.Length; i++)
            {
                string a = args[i];
                if (string.Equals(a, "--dry-run", StringComparison.OrdinalIgnoreCase)) dryRun = true;
                else if (string.Equals(a, "--all-drives", StringComparison.OrdinalIgnoreCase)) allDrives = true;
                else if (string.Equals(a, "--deep", StringComparison.OrdinalIgnoreCase)) deep = true;
                else if (string.Equals(a, "--reset-guide", StringComparison.OrdinalIgnoreCase)) resetGuide = true;
                else if (string.Equals(a, "--drive", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) extraDrives.Add(args[++i]);
                else if (string.Equals(a, "--adobe-root", StringComparison.OrdinalIgnoreCase) && i + 1 < args.Length) customAdobeRoots.Add(args[++i]);
            }

            if (resetGuide || dryRun)
            {
                Win32Helpers.AttachConsole(-1);
            }

            if (resetGuide)
            {
                UserConfig.SetOnboardingCompleted(false, null);
                Console.WriteLine("First-run guide reset.");
                if (!dryRun) return 0;
            }

            if (allDrives)
            {
                foreach (string d in Win32Helpers.ListFixedDrives())
                {
                    if (!d.StartsWith("C:", StringComparison.OrdinalIgnoreCase)) extraDrives.Add(d);
                }
            }

            if (dryRun)
            {
                return RunCliDryRun(customAdobeRoots, extraDrives, deep);
            }

            if (!Win32Helpers.IsAdmin())
            {
                if (Win32Helpers.RelaunchAsAdmin())
                {
                    return 0;
                }
                MessageBox.Show(
                    "Universal Cache Cleaner requires Administrator privileges to run.",
                    "Administrator Required",
                    MessageBoxButton.OK,
                    MessageBoxImage.Warning);
                return 1;
            }

            var app = new Application();
            app.Run(new MainWindow());
            return 0;
        }

        private static int RunCliDryRun(List<string> customAdobeRoots, List<string> extraDrives, bool includeDism)
        {
            var sw = Stopwatch.StartNew();
            List<RunningAppInfo> running = ProcessGuard.DetectRunningMonitoredApps(null);
            List<string> allDrives = Win32Helpers.ListFixedDrives();

            Console.WriteLine("OS: " + Win32Helpers.GetWindowsVersionLabel());
            Console.WriteLine("Administrator: " + Win32Helpers.IsAdmin());
            Console.WriteLine("Fixed drives detected: " + string.Join(", ", allDrives.ToArray()));
            if (extraDrives.Count > 0)
            {
                Console.WriteLine("Scanning extra drives: " + string.Join(", ", extraDrives.ToArray()));
            }
            if (running.Count > 0)
            {
                var names = new List<string>();
                foreach (RunningAppInfo a in running) names.Add(a.DisplayName);
                Console.WriteLine("Running monitored background apps: " + string.Join(", ", names.ToArray()));
            }
            else
            {
                Console.WriteLine("Background App Guard: CLEAR (no monitored apps running)");
            }

            List<CleanCategory> cats = Targets.BuildEssentialCategories(customAdobeRoots, extraDrives);
            List<CategoryScanResult> results = ScannerAndEngine.ScanCategories(cats, includeDism, null);
            sw.Stop();

            long grandTotal = 0;
            foreach (CategoryScanResult res in results)
            {
                grandTotal += res.TotalBytes;
                string note = "";
                if (res.Category.Id == "windows_update_cleanup" && !includeDism)
                {
                    note = " [Skipped in Quick Mode; pass --deep for DISM]";
                }
                else if (res.Category.Id == "windows_update_cleanup" && res.NeedsAdminForSome && !Win32Helpers.IsAdmin())
                {
                    note = " [Admin required to analyze WinSxS]";
                }
                Console.WriteLine(string.Format("- {0}: {1} ({2} files, {3} inaccessible){4}",
                    res.Category.Name, GoogleTheme.FormatBytes(res.TotalBytes), res.TotalFiles, res.InaccessibleItems, note));
            }
            Console.WriteLine(string.Format("Total reclaimable (dry-run): {0} in {1:0.00}s",
                GoogleTheme.FormatBytes(grandTotal), sw.Elapsed.TotalSeconds));
            return 0;
        }
    }
}
