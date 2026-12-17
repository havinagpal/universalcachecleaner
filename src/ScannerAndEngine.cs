using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace UniversalCacheCleaner
{
    public static class ScannerAndEngine
    {
        private static bool MatchesGlob(string fileName, string globPattern)
        {
            if (string.IsNullOrEmpty(globPattern) || globPattern == "*") return true;
            string regexPattern = "^" + Regex.Escape(globPattern).Replace("\\*", ".*").Replace("\\?", ".") + "$";
            return Regex.IsMatch(fileName, regexPattern, RegexOptions.IgnoreCase);
        }

        private static void ScanDirectoryTree(string root, string globPattern, out long totalBytes, out int fileCount, out int inaccessible)
        {
            totalBytes = 0;
            fileCount = 0;
            inaccessible = 0;
            bool isGlob = !string.IsNullOrEmpty(globPattern) && globPattern != "*";

            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                string current = stack.Pop();
                try
                {
                    var dirInfo = new DirectoryInfo(current);
                    if (!dirInfo.Exists) continue;

                    FileInfo[] files = dirInfo.GetFiles();
                    for (int i = 0; i < files.Length; i++)
                    {
                        FileInfo fi = files[i];
                        try
                        {
                            if ((fi.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                            if (isGlob && !MatchesGlob(fi.Name, globPattern)) continue;
                            if (!Safety.IsSafeFileToDelete(fi.FullName, root)) continue;

                            totalBytes += fi.Length;
                            fileCount++;
                        }
                        catch
                        {
                            inaccessible++;
                        }
                    }

                    if (!isGlob)
                    {
                        DirectoryInfo[] subdirs = dirInfo.GetDirectories();
                        for (int i = 0; i < subdirs.Length; i++)
                        {
                            DirectoryInfo sub = subdirs[i];
                            try
                            {
                                if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                                stack.Push(sub.FullName);
                            }
                            catch
                            {
                                inaccessible++;
                            }
                        }
                    }
                }
                catch
                {
                    inaccessible++;
                }
            }
        }

        public static TargetScanStats ScanTarget(TargetSpec spec, bool includeDism)
        {
            if (spec.Kind == TargetKind.RecycleBin)
            {
                string driveRoot = Path.GetPathRoot(spec.Path);
                if (string.IsNullOrEmpty(driveRoot)) driveRoot = @"C:\";
                long bytes;
                int count;
                Win32Helpers.QueryRecycleBin(driveRoot, out bytes, out count);
                return new TargetScanStats
                {
                    Spec = spec,
                    Exists = true,
                    BytesReclaimable = bytes,
                    FileCount = count
                };
            }

            if (spec.Kind == TargetKind.DismComponentCleanup)
            {
                if (!includeDism)
                {
                    return new TargetScanStats
                    {
                        Spec = spec,
                        Exists = true,
                        Error = "Skipped in Quick Mode (enable Deep WinSxS to analyze)"
                    };
                }
                if (!Win32Helpers.SupportsDismComponentCleanup())
                {
                    return new TargetScanStats
                    {
                        Spec = spec,
                        Exists = false,
                        Error = "DISM WinSxS cleanup requires Windows 8/10/11"
                    };
                }
                if (!Win32Helpers.IsAdmin())
                {
                    return new TargetScanStats
                    {
                        Spec = spec,
                        Exists = true,
                        InaccessibleCount = 1,
                        Error = "Administrator privileges required to analyze WinSxS"
                    };
                }
                DismAnalyzeResult dism = Win32Helpers.AnalyzeComponentStore();
                if (!string.IsNullOrEmpty(dism.Error))
                {
                    return new TargetScanStats
                    {
                        Spec = spec,
                        Exists = true,
                        InaccessibleCount = 1,
                        Error = dism.Error
                    };
                }
                return new TargetScanStats
                {
                    Spec = spec,
                    Exists = true,
                    BytesReclaimable = dism.EstimatedReclaimableBytes,
                    FileCount = dism.ReclaimablePackages
                };
            }

            bool allowed = spec.Kind == TargetKind.FileGlob
                ? Safety.IsSafeRootFileGlob(spec.Path, spec.GlobPattern)
                : Safety.IsSafeTargetRoot(spec.Path);

            if (!allowed)
            {
                return new TargetScanStats
                {
                    Spec = spec,
                    Exists = false,
                    Error = "Blocked by safety guardrail: " + spec.Path
                };
            }

            if (!Directory.Exists(spec.Path))
            {
                return new TargetScanStats { Spec = spec, Exists = false };
            }

            long totalBytes;
            int fileCount;
            int inaccessible;
            string glob = spec.Kind == TargetKind.FileGlob ? spec.GlobPattern : "*";
            ScanDirectoryTree(spec.Path, glob, out totalBytes, out fileCount, out inaccessible);

            return new TargetScanStats
            {
                Spec = spec,
                Exists = true,
                BytesReclaimable = totalBytes,
                FileCount = fileCount,
                InaccessibleCount = inaccessible
            };
        }

        private sealed class ScanTaskItem
        {
            public int CategoryIndex;
            public TargetSpec Spec;
        }

        public static List<CategoryScanResult> ScanCategories(
            List<CleanCategory> categories,
            bool includeDism,
            Action<string, int, int> progressCb)
        {
            return ScanCategories(categories, includeDism, progressCb, null, null);
        }

        public static List<CategoryScanResult> ScanCategories(
            List<CleanCategory> categories,
            bool includeDism,
            Action<string, int, int> progressCb,
            Action<long> liveBytesCb,
            Func<bool> isCancelled)
        {
            var tasks = new List<ScanTaskItem>();
            for (int i = 0; i < categories.Count; i++)
            {
                foreach (TargetSpec spec in categories[i].Targets)
                {
                    tasks.Add(new ScanTaskItem { CategoryIndex = i, Spec = spec });
                }
            }

            var perCategory = new ConcurrentBag<TargetScanStats>[categories.Count];
            for (int i = 0; i < categories.Count; i++)
            {
                perCategory[i] = new ConcurrentBag<TargetScanStats>();
            }

            int totalTasks = tasks.Count;
            int completed = 0;
            long liveBytes = 0;

            if (totalTasks > 0)
            {
                var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(8, Math.Max(1, totalTasks)) };
                Parallel.ForEach(tasks, options, delegate(ScanTaskItem item)
                {
                    if (isCancelled != null && isCancelled()) return;
                    TargetScanStats stats = ScanTarget(item.Spec, includeDism);
                    perCategory[item.CategoryIndex].Add(stats);
                    long currentTotal = Interlocked.Add(ref liveBytes, stats.BytesReclaimable);
                    if (liveBytesCb != null) liveBytesCb(currentTotal);
                    int done = Interlocked.Increment(ref completed);
                    if (progressCb != null)
                    {
                        progressCb("Scanning " + categories[item.CategoryIndex].Name + "...", done, totalTasks);
                    }
                });
            }

            var results = new List<CategoryScanResult>();
            for (int i = 0; i < categories.Count; i++)
            {
                var catRes = new CategoryScanResult(categories[i]);
                foreach (TargetScanStats stats in perCategory[i])
                {
                    catRes.TargetStats.Add(stats);
                    catRes.TotalBytes += stats.BytesReclaimable;
                    catRes.TotalFiles += stats.FileCount;
                    catRes.InaccessibleItems += stats.InaccessibleCount;
                    if (stats.Spec.RequiresAdmin && stats.InaccessibleCount > 0)
                    {
                        catRes.NeedsAdminForSome = true;
                    }
                }
                results.Add(catRes);
            }
            return results;
        }

        private static void DeleteFileSafe(FileInfo fi, string root, ref long bytesFreed, ref int filesDeleted, ref int skippedLocked, ref int skippedProtected)
        {
            try
            {
                if ((fi.Attributes & FileAttributes.ReparsePoint) != 0) return;
                if (!Safety.IsSafeFileToDelete(fi.FullName, root))
                {
                    skippedProtected++;
                    return;
                }

                long size = fi.Length;
                if ((fi.Attributes & FileAttributes.ReadOnly) != 0)
                {
                    fi.Attributes = fi.Attributes & ~FileAttributes.ReadOnly;
                }
                fi.Delete();
                bytesFreed += size;
                filesDeleted++;
            }
            catch
            {
                skippedLocked++;
            }
        }

        private static void CleanDirectoryRecursive(string dir, string root, ref long bytesFreed, ref int filesDeleted, ref int skippedLocked, ref int skippedProtected)
        {
            DirectoryInfo dirInfo;
            try
            {
                dirInfo = new DirectoryInfo(dir);
                if (!dirInfo.Exists) return;
                if ((dirInfo.Attributes & FileAttributes.ReparsePoint) != 0) return;
            }
            catch
            {
                return;
            }

            try
            {
                FileInfo[] files = dirInfo.GetFiles();
                for (int i = 0; i < files.Length; i++)
                {
                    DeleteFileSafe(files[i], root, ref bytesFreed, ref filesDeleted, ref skippedLocked, ref skippedProtected);
                }
            }
            catch
            {
                skippedLocked++;
            }

            try
            {
                DirectoryInfo[] subdirs = dirInfo.GetDirectories();
                for (int i = 0; i < subdirs.Length; i++)
                {
                    DirectoryInfo sub = subdirs[i];
                    try
                    {
                        if ((sub.Attributes & FileAttributes.ReparsePoint) != 0) continue;
                        CleanDirectoryRecursive(sub.FullName, root, ref bytesFreed, ref filesDeleted, ref skippedLocked, ref skippedProtected);
                        if (sub.GetFiles().Length == 0 && sub.GetDirectories().Length == 0)
                        {
                            sub.Delete(false);
                        }
                    }
                    catch
                    {
                    }
                }
            }
            catch
            {
            }
        }

        private static void CleanDirectoryTarget(
            TargetSpec spec,
            Action<string> logCb,
            out long bytesFreed,
            out int filesDeleted,
            out int skippedLocked,
            out int skippedProtected,
            out List<string> errors)
        {
            bytesFreed = 0;
            filesDeleted = 0;
            skippedLocked = 0;
            skippedProtected = 0;
            errors = new List<string>();

            bool isGlob = spec.Kind == TargetKind.FileGlob;
            bool allowed = isGlob
                ? Safety.IsSafeRootFileGlob(spec.Path, spec.GlobPattern)
                : Safety.IsSafeTargetRoot(spec.Path);

            if (!allowed)
            {
                errors.Add("Blocked unsafe root path: " + spec.Path);
                skippedProtected++;
                return;
            }

            if (!Directory.Exists(spec.Path)) return;

            var stoppedServices = new List<string>();
            if (spec.ServicesToStop != null)
            {
                foreach (string svc in spec.ServicesToStop)
                {
                    if (Win32Helpers.IsServiceRunning(svc))
                    {
                        if (logCb != null) logCb("Stopping Windows service " + svc + "...");
                        if (Win32Helpers.StopService(svc, 10000))
                        {
                            stoppedServices.Add(svc);
                        }
                        else
                        {
                            errors.Add("Could not stop service " + svc + "; some files may be locked.");
                        }
                    }
                }
            }

            try
            {
                if (isGlob)
                {
                    try
                    {
                        var dirInfo = new DirectoryInfo(spec.Path);
                        foreach (FileInfo fi in dirInfo.GetFiles())
                        {
                            if (!MatchesGlob(fi.Name, spec.GlobPattern)) continue;
                            DeleteFileSafe(fi, spec.Path, ref bytesFreed, ref filesDeleted, ref skippedLocked, ref skippedProtected);
                        }
                    }
                    catch
                    {
                        skippedLocked++;
                    }
                }
                else
                {
                    CleanDirectoryRecursive(spec.Path, spec.Path, ref bytesFreed, ref filesDeleted, ref skippedLocked, ref skippedProtected);
                    if (!spec.PreserveRoot)
                    {
                        try
                        {
                            var rootInfo = new DirectoryInfo(spec.Path);
                            if (rootInfo.Exists && rootInfo.GetFiles().Length == 0 && rootInfo.GetDirectories().Length == 0)
                            {
                                rootInfo.Delete(false);
                            }
                        }
                        catch
                        {
                        }
                    }
                }
            }
            finally
            {
                for (int i = stoppedServices.Count - 1; i >= 0; i--)
                {
                    string svc = stoppedServices[i];
                    if (logCb != null) logCb("Restarting Windows service " + svc + "...");
                    if (!Win32Helpers.StartService(svc))
                    {
                        errors.Add("Warning: failed to restart service " + svc + ".");
                    }
                }
            }
        }

        private sealed class CleanTaskItem
        {
            public CleanCategory Category;
            public TargetSpec Spec;
        }

        public static CleanRunSummary CleanCategories(
            IEnumerable<CleanCategory> categories,
            bool enforceNoBgApps,
            Action<string, int, int> progressCb,
            Action<string> logCb,
            IEnumerable<string> runningProcessesOverride)
        {
            return CleanCategories(categories, enforceNoBgApps, progressCb, logCb, runningProcessesOverride, null, null);
        }

        public static CleanRunSummary CleanCategories(
            IEnumerable<CleanCategory> categories,
            bool enforceNoBgApps,
            Action<string, int, int> progressCb,
            Action<string> logCb,
            IEnumerable<string> runningProcessesOverride,
            Action<long> liveBytesCb,
            Func<bool> isCancelled)
        {
            var sw = Stopwatch.StartNew();
            var selected = new List<CleanCategory>(categories);
            var summary = new CleanRunSummary();

            if (enforceNoBgApps)
            {
                List<RunningAppInfo> running = ProcessGuard.DetectRelevantRunningApps(selected, runningProcessesOverride);
                if (running.Count > 0)
                {
                    foreach (RunningAppInfo app in running)
                    {
                        summary.BlockedByRunningApps.Add(app.DisplayName);
                    }
                    summary.Errors.Add("Cleanup blocked: close running background apps first (" + string.Join(", ", summary.BlockedByRunningApps.ToArray()) + ").");
                    return summary;
                }
            }

            object cbLock = new object();
            Action<string> safeLog = delegate(string msg)
            {
                if (logCb != null)
                {
                    lock (cbLock) { logCb(msg); }
                }
            };
            Action<string, int, int> safeProgress = delegate(string msg, int done, int total)
            {
                if (progressCb != null)
                {
                    lock (cbLock) { progressCb(msg, done, total); }
                }
            };

            var catResults = new Dictionary<string, CleanCategoryResult>();
            var catLocks = new Dictionary<string, object>();
            foreach (CleanCategory cat in selected)
            {
                catResults[cat.Id] = new CleanCategoryResult(cat.Id, cat.Name);
                catLocks[cat.Id] = new object();
            }

            var parallelTasks = new List<CleanTaskItem>();
            var serialTasks = new List<CleanTaskItem>();
            foreach (CleanCategory cat in selected)
            {
                foreach (TargetSpec spec in cat.Targets)
                {
                    bool isPureFs = (spec.Kind == TargetKind.DirectoryContents || spec.Kind == TargetKind.FileGlob)
                        && (spec.ServicesToStop == null || spec.ServicesToStop.Length == 0);
                    if (isPureFs)
                    {
                        parallelTasks.Add(new CleanTaskItem { Category = cat, Spec = spec });
                    }
                    else
                    {
                        serialTasks.Add(new CleanTaskItem { Category = cat, Spec = spec });
                    }
                }
            }

            int totalTasks = parallelTasks.Count + serialTasks.Count;
            int completed = 0;
            long liveFreed = 0;

            if (parallelTasks.Count > 0)
            {
                var options = new ParallelOptions { MaxDegreeOfParallelism = Math.Min(6, Math.Max(1, parallelTasks.Count)) };
                Parallel.ForEach(parallelTasks, options, delegate(CleanTaskItem item)
                {
                    if (isCancelled != null && isCancelled()) return;
                    long freed;
                    int deleted;
                    int locked;
                    int prot;
                    List<string> errs;
                    CleanDirectoryTarget(item.Spec, safeLog, out freed, out deleted, out locked, out prot, out errs);

                    lock (catLocks[item.Category.Id])
                    {
                        CleanCategoryResult res = catResults[item.Category.Id];
                        res.BytesFreed += freed;
                        res.FilesDeleted += deleted;
                        res.SkippedLocked += locked;
                        res.SkippedProtected += prot;
                        res.Errors.AddRange(errs);
                    }

                    long currentFreed = Interlocked.Add(ref liveFreed, freed);
                    if (liveBytesCb != null) liveBytesCb(currentFreed);

                    if (deleted > 0 || locked > 0 || errs.Count > 0)
                    {
                        safeLog(string.Format("  [{0}] {1}: deleted {2} ({3:0.0} MB), {4} locked",
                            item.Category.Name,
                            string.IsNullOrEmpty(item.Spec.Description) ? item.Spec.Path : item.Spec.Description,
                            deleted,
                            freed / (1024.0 * 1024.0),
                            locked));
                    }
                    int done = Interlocked.Increment(ref completed);
                    safeProgress("Cleaning " + item.Category.Name + "...", done, totalTasks);
                });
            }

            foreach (CleanTaskItem item in serialTasks)
            {
                if (isCancelled != null && isCancelled()) break;
                CleanCategoryResult res = catResults[item.Category.Id];
                if (item.Spec.Kind == TargetKind.RecycleBin)
                {
                    string driveRoot = Path.GetPathRoot(item.Spec.Path);
                    if (string.IsNullOrEmpty(driveRoot)) driveRoot = @"C:\";
                    long beforeBytes;
                    int beforeCount;
                    Win32Helpers.QueryRecycleBin(driveRoot, out beforeBytes, out beforeCount);
                    string err;
                    if (Win32Helpers.EmptyRecycleBin(driveRoot, out err))
                    {
                        res.BytesFreed += beforeBytes;
                        res.FilesDeleted += beforeCount;
                        long currentFreed = Interlocked.Add(ref liveFreed, beforeBytes);
                        if (liveBytesCb != null) liveBytesCb(currentFreed);
                        safeLog("Emptied " + driveRoot + " Recycle Bin (" + beforeCount + " items).");
                    }
                    else if (!string.IsNullOrEmpty(err))
                    {
                        res.Errors.Add(err);
                    }
                }
                else if (item.Spec.Kind == TargetKind.DismComponentCleanup)
                {
                    safeProgress("Running Windows Update Cleanup (DISM)...", completed, totalTasks);
                    long freed;
                    bool rebootReq;
                    string note;
                    if (Win32Helpers.RunDismComponentCleanup(safeLog, out freed, out rebootReq, out note))
                    {
                        res.BytesFreed += freed;
                        long currentFreed = Interlocked.Add(ref liveFreed, freed);
                        if (liveBytesCb != null) liveBytesCb(currentFreed);
                        safeLog(string.Format("  Windows Update Cleanup (DISM): freed ~{0:0.0} MB. {1}", freed / (1024.0 * 1024.0), note));
                        if (rebootReq && !string.IsNullOrEmpty(note))
                        {
                            res.Errors.Add(note);
                        }
                    }
                    else if (!string.IsNullOrEmpty(note))
                    {
                        res.Errors.Add(note);
                    }
                }
                else
                {
                    long freed;
                    int deleted;
                    int locked;
                    int prot;
                    List<string> errs;
                    CleanDirectoryTarget(item.Spec, safeLog, out freed, out deleted, out locked, out prot, out errs);
                    res.BytesFreed += freed;
                    res.FilesDeleted += deleted;
                    res.SkippedLocked += locked;
                    res.SkippedProtected += prot;
                    res.Errors.AddRange(errs);
                    long currentFreed = Interlocked.Add(ref liveFreed, freed);
                    if (liveBytesCb != null) liveBytesCb(currentFreed);
                    if (deleted > 0 || locked > 0 || errs.Count > 0)
                    {
                        safeLog(string.Format("  [{0}] {1}: deleted {2} ({3:0.0} MB), {4} locked",
                            item.Category.Name,
                            string.IsNullOrEmpty(item.Spec.Description) ? item.Spec.Path : item.Spec.Description,
                            deleted,
                            freed / (1024.0 * 1024.0),
                            locked));
                    }
                }

                int done = Interlocked.Increment(ref completed);
                safeProgress("Cleaned " + item.Category.Name, done, totalTasks);
            }

            foreach (CleanCategory cat in selected)
            {
                CleanCategoryResult r = catResults[cat.Id];
                summary.CategoryResults.Add(r);
                summary.TotalBytesFreed += r.BytesFreed;
                summary.TotalFilesDeleted += r.FilesDeleted;
                summary.TotalSkippedLocked += r.SkippedLocked;
                summary.TotalSkippedProtected += r.SkippedProtected;
                summary.Errors.AddRange(r.Errors);
            }

            sw.Stop();
            summary.ElapsedSeconds = sw.Elapsed.TotalSeconds;
            return summary;
        }
    }
}
