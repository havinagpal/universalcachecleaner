using System;
using System.Collections.Generic;

namespace UniversalCacheCleaner
{
    public enum TargetKind
    {
        DirectoryContents,
        FileGlob,
        RecycleBin,
        ServiceDirectory,
        DismComponentCleanup
    }

    public sealed class TargetSpec
    {
        public string Path { get; set; }
        public TargetKind Kind { get; set; }
        public string GlobPattern { get; set; }
        public bool PreserveRoot { get; set; }
        public bool RequiresAdmin { get; set; }
        public string[] ServicesToStop { get; set; }
        public string Description { get; set; }

        public TargetSpec(string path)
        {
            Path = path;
            Kind = TargetKind.DirectoryContents;
            GlobPattern = "*";
            PreserveRoot = true;
            RequiresAdmin = false;
            ServicesToStop = new string[0];
            Description = "";
        }
    }

    public sealed class CleanCategory
    {
        public string Id { get; set; }
        public string Name { get; set; }
        public string Description { get; set; }
        public string Warning { get; set; }
        public bool RequiresAdmin { get; set; }
        public bool SelectedByDefault { get; set; }
        public List<TargetSpec> Targets { get; set; }

        public CleanCategory(string id, string name, string description)
        {
            Id = id;
            Name = name;
            Description = description;
            Warning = "";
            RequiresAdmin = false;
            SelectedByDefault = true;
            Targets = new List<TargetSpec>();
        }
    }

    public sealed class TargetScanStats
    {
        public TargetSpec Spec { get; set; }
        public bool Exists { get; set; }
        public long BytesReclaimable { get; set; }
        public int FileCount { get; set; }
        public int InaccessibleCount { get; set; }
        public string Error { get; set; }
    }

    public sealed class CategoryScanResult
    {
        public CleanCategory Category { get; set; }
        public long TotalBytes { get; set; }
        public int TotalFiles { get; set; }
        public int InaccessibleItems { get; set; }
        public bool NeedsAdminForSome { get; set; }
        public List<TargetScanStats> TargetStats { get; set; }

        public CategoryScanResult(CleanCategory category)
        {
            Category = category;
            TargetStats = new List<TargetScanStats>();
        }
    }

    public sealed class CleanCategoryResult
    {
        public string CategoryId { get; set; }
        public string CategoryName { get; set; }
        public long BytesFreed { get; set; }
        public int FilesDeleted { get; set; }
        public int SkippedLocked { get; set; }
        public int SkippedProtected { get; set; }
        public List<string> Errors { get; set; }

        public CleanCategoryResult(string id, string name)
        {
            CategoryId = id;
            CategoryName = name;
            Errors = new List<string>();
        }
    }

    public sealed class CleanRunSummary
    {
        public long TotalBytesFreed { get; set; }
        public int TotalFilesDeleted { get; set; }
        public int TotalSkippedLocked { get; set; }
        public int TotalSkippedProtected { get; set; }
        public double ElapsedSeconds { get; set; }
        public List<string> BlockedByRunningApps { get; set; }
        public List<CleanCategoryResult> CategoryResults { get; set; }
        public List<string> Errors { get; set; }

        public CleanRunSummary()
        {
            BlockedByRunningApps = new List<string>();
            CategoryResults = new List<CleanCategoryResult>();
            Errors = new List<string>();
        }
    }

    public sealed class RunningAppInfo
    {
        public string ExeName { get; set; }
        public string DisplayName { get; set; }
        public int InstanceCount { get; set; }
    }

    public sealed class DismAnalyzeResult
    {
        public long BackupsBytes { get; set; }
        public long CacheBytes { get; set; }
        public int ReclaimablePackages { get; set; }
        public bool CleanupRecommended { get; set; }
        public string Error { get; set; }

        public long EstimatedReclaimableBytes
        {
            get
            {
                if (CleanupRecommended || ReclaimablePackages > 0)
                {
                    return BackupsBytes + CacheBytes;
                }
                return CacheBytes;
            }
        }
    }
}
