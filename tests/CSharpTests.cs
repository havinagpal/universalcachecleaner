using System;
using System.Collections.Generic;
using System.IO;

namespace UniversalCacheCleaner.Tests
{
    public static class TestRunner
    {
        private static int _passed;
        private static int _failed;

        private static void AssertTrue(bool cond, string name)
        {
            if (cond)
            {
                _passed++;
                Console.WriteLine("PASS: " + name);
            }
            else
            {
                _failed++;
                Console.WriteLine("FAIL: " + name);
            }
        }

        private static string CreateTempDir()
        {
            string p = Path.Combine(Path.GetTempPath(), "ucc_cs_test_" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(p);
            return p;
        }

        public static int Main()
        {
            // 1. Safety blocklist
            string[] unsafePaths = new string[]
            {
                @"C:\", @"C:\Windows", @"C:\Windows\System32", @"C:\Windows\SysWOW64",
                @"C:\Windows\WinSxS", @"C:\Windows\Installer", @"C:\Windows\SoftwareDistribution",
                @"C:\Windows\SoftwareDistribution\DataStore", @"C:\ProgramData\Package Cache",
                @"C:\System Volume Information", @"C:\$Recycle.Bin",
                Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Downloads"),
                Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\Documents"),
                Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Packages"),
                Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Google\Chrome\User Data"),
                Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Google\Chrome\User Data\Default\Local Storage")
            };
            bool allUnsafeBlocked = true;
            foreach (string u in unsafePaths)
            {
                if (Safety.IsSafeTargetRoot(u)) allUnsafeBlocked = false;
            }
            AssertTrue(allUnsafeBlocked, "Safety blocks critical system and user paths");

            string[] safePaths = new string[]
            {
                @"C:\Windows\Temp", @"C:\Windows\SoftwareDistribution\Download", @"C:\NVIDIA",
                @"C:\ProgramData\NVIDIA Corporation\Downloader",
                Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\Temp"),
                Environment.ExpandEnvironmentVariables(@"%LOCALAPPDATA%\NVIDIA\DXCache"),
                Environment.ExpandEnvironmentVariables(@"%USERPROFILE%\AppData\LocalLow\NVIDIA\PerDriverVersion\DXCache"),
                Environment.ExpandEnvironmentVariables(@"%APPDATA%\Adobe\Common\Media Cache Files")
            };
            bool allSafeAllowed = true;
            foreach (string s in safePaths)
            {
                if (!Safety.IsSafeTargetRoot(s)) allSafeAllowed = false;
            }
            AssertTrue(allSafeAllowed, "Safety allows legitimate cache roots");

            AssertTrue(Safety.IsSafeRootFileGlob(@"D:\", "Photoshop Temp*"), "Root glob allows Photoshop Temp*");
            AssertTrue(!Safety.IsSafeRootFileGlob(@"D:\", "*"), "Root glob blocks *");

            // 2. Process guard (smart per-category detection)
            List<RunningAppInfo> detected = ProcessGuard.DetectRunningMonitoredApps(new string[] { "svchost", "explorer", "chrome.exe", "chrome.exe", "Adobe Premiere Pro.exe", "discord.exe", "spotify.exe", "code.exe" });
            AssertTrue(detected.Count == 2 && detected[1].InstanceCount == 2, "ProcessGuard detects only relevant browser/Adobe apps");
            AssertTrue(ProcessGuard.DetectRunningMonitoredApps(new string[] { "System", "svchost", "explorer" }).Count == 0, "ProcessGuard clears on system processes");

            var tempCat = new CleanCategory("windows_temp", "Temp", "Temp");
            var browserCat = new CleanCategory("browser_caches", "Browsers", "Browsers");
            AssertTrue(ProcessGuard.DetectRelevantRunningApps(new List<CleanCategory> { tempCat }, new string[] { "chrome" }).Count == 0, "Chrome ignored when only Windows Temp selected");
            AssertTrue(ProcessGuard.DetectRelevantRunningApps(new List<CleanCategory> { browserCat }, new string[] { "chrome" }).Count == 1, "Chrome detected when Browser Caches selected");

            // 3. Scanner & Engine preservation + BG block/skip
            string tmp1 = CreateTempDir();
            try
            {
                string cacheDir = Path.Combine(tmp1, "MyCache");
                Directory.CreateDirectory(Path.Combine(cacheDir, "sub"));
                string f1 = Path.Combine(cacheDir, "a.tmp");
                string f2 = Path.Combine(cacheDir, "sub", "b.bin");
                string prot = Path.Combine(cacheDir, "Edit.prproj");
                File.WriteAllBytes(f1, new byte[1024]);
                File.WriteAllBytes(f2, new byte[2048]);
                File.WriteAllBytes(prot, new byte[512]);

                var cat = new CleanCategory("browser_caches", "Browser Caches", "Test");
                cat.Targets.Add(new TargetSpec(cacheDir) { PreserveRoot = true });

                List<CategoryScanResult> scanRes = ScannerAndEngine.ScanCategories(new List<CleanCategory> { cat }, false, null);
                AssertTrue(scanRes[0].TotalFiles == 2 && scanRes[0].TotalBytes == 3072, "Scanner calculates exact reclaimable bytes");

                CleanRunSummary blocked = ScannerAndEngine.CleanCategories(new List<CleanCategory> { cat }, true, null, null, new string[] { "chrome" });
                AssertTrue(blocked.BlockedByRunningApps.Count == 1 && File.Exists(f1), "Engine blocks cleaning while relevant browser runs");

                CleanRunSummary cleaned = ScannerAndEngine.CleanCategories(new List<CleanCategory> { cat }, true, null, null, new string[] { "explorer" });
                AssertTrue(cleaned.TotalFilesDeleted == 2 && cleaned.TotalBytesFreed == 3072 && cleaned.TotalSkippedProtected == 1 && File.Exists(prot) && Directory.Exists(cacheDir),
                    "Engine deletes only cache files and preserves root + protected .prproj");
            }
            finally
            {
                try { Directory.Delete(tmp1, true); } catch { }
            }

            // 4. Other drive discovery
            string tmpDrive = CreateTempDir();
            try
            {
                Directory.CreateDirectory(Path.Combine(tmpDrive, "Edits", "Adobe Premiere Pro Video Previews"));
                Directory.CreateDirectory(Path.Combine(tmpDrive, "Edits", "Adobe Premiere Pro Auto-Save"));
                Directory.CreateDirectory(Path.Combine(tmpDrive, "Windows", "Adobe Premiere Pro Video Previews"));
                List<TargetSpec> driveTargets = Targets.DiscoverOtherDriveTargets(new string[] { tmpDrive });
                bool hasPs = false, hasPreview = false, hasAutoSave = false, hasWin = false;
                foreach (TargetSpec t in driveTargets)
                {
                    if (t.Kind == TargetKind.FileGlob && t.GlobPattern == "Photoshop Temp*") hasPs = true;
                    if (t.Path.IndexOf("Edits\\Adobe Premiere Pro Video Previews", StringComparison.OrdinalIgnoreCase) >= 0) hasPreview = true;
                    if (t.Path.IndexOf("Auto-Save", StringComparison.OrdinalIgnoreCase) >= 0) hasAutoSave = true;
                    if (t.Path.IndexOf("\\Windows\\", StringComparison.OrdinalIgnoreCase) >= 0) hasWin = true;
                }
                AssertTrue(hasPs && hasPreview && !hasAutoSave && !hasWin, "Other-drive discovery finds previews + Photoshop Temp* and skips Auto-Save/Windows");
            }
            finally
            {
                try { Directory.Delete(tmpDrive, true); } catch { }
            }

            // 5. DISM parser & onboarding persistence
            DismAnalyzeResult parsed = Win32Helpers.ParseDismAnalyzeOutput(
                "Backups and Disabled Features : 2.58 GB\nCache and Temporary Data : 100.00 MB\nNumber of Reclaimable Packages : 3\nComponent Store Cleanup Recommended : Yes\n");
            AssertTrue(parsed.CleanupRecommended && parsed.ReclaimablePackages == 3 && parsed.EstimatedReclaimableBytes > 2600000000L, "DISM AnalyzeComponentStore parser works");

            string cfgPath = Path.Combine(Path.GetTempPath(), "ucc_cfg_" + Guid.NewGuid().ToString("N") + ".ini");
            try
            {
                AssertTrue(!UserConfig.IsOnboardingCompleted(cfgPath), "Onboarding starts incomplete");
                AssertTrue(!UserConfig.IsDarkMode(cfgPath), "DarkMode starts false (Light default)");
                UserConfig.SetOnboardingCompleted(true, cfgPath);
                UserConfig.SetDarkMode(true, cfgPath);
                AssertTrue(UserConfig.IsOnboardingCompleted(cfgPath) && UserConfig.IsDarkMode(cfgPath), "Config preserves both onboarding and dark_mode");
                UserConfig.SetOnboardingCompleted(false, cfgPath);
                AssertTrue(!UserConfig.IsOnboardingCompleted(cfgPath) && UserConfig.IsDarkMode(cfgPath), "Resetting onboarding preserves dark_mode");
            }
            finally
            {
                try { File.Delete(cfgPath); } catch { }
            }

            AssertTrue(Win32Helpers.ListFixedDrives().Contains(@"C:\"), "Fixed drives includes C:\\");

            string xText = ShareHelpers.BuildXShareText(8589934592L, 1.25, "https://github.com/test/ucc");
            string xUrl = ShareHelpers.BuildXShareUrl(8589934592L, 1.25, "https://github.com/test/ucc");
            AssertTrue(xText.Contains("8.00 GB") && xText.Contains("https://github.com/test/ucc"), "X share text formats cleaned GB and repo URL");
            AssertTrue(xUrl.StartsWith("https://twitter.com/intent/tweet?text=") && xUrl.Contains("8.00%20GB"), "X share URL properly encodes query text");

            Console.WriteLine(string.Format("Summary: {0} passed, {1} failed", _passed, _failed));
            return _failed == 0 ? 0 : 1;
        }
    }
}
