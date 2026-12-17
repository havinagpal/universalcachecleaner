using System;
using System.Collections.Generic;
using System.IO;

namespace UniversalCacheCleaner
{
    public static class Safety
    {
        private static readonly HashSet<string> ProtectedExactDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            @"c:\windows",
            @"c:\windows\system32",
            @"c:\windows\syswow64",
            @"c:\windows\winsxs",
            @"c:\windows\installer",
            @"c:\windows\softwaredistribution",
            @"c:\windows\softwaredistribution\datastore",
            @"c:\programdata",
            @"c:\programdata\package cache",
            @"c:\program files",
            @"c:\program files (x86)",
            @"c:\system volume information",
            @"c:\$recycle.bin",
            @"c:\users"
        };

        private static readonly HashSet<string> ProtectedFolderNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "downloads",
            "desktop",
            "documents",
            "pictures",
            "videos",
            "music",
            "appdata",
            "roaming",
            "locallow",
            "packages",
            "cookies",
            "local storage",
            "session storage",
            "indexeddb",
            "extensions",
            "auto-save",
            "adobe premiere pro auto-save",
            "adobe after effects auto-save",
            "autorecover",
            "motion graphics templates",
            "smart previews.lrdata",
            "datastore",
            "installer",
            "winsxs",
            "system32",
            "syswow64",
            "package cache"
        };

        private static readonly HashSet<string> ProtectedFileNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "cookies",
            "login data",
            "login data for account",
            "bookmarks",
            "bookmarks.bak",
            "history",
            "web data",
            "preferences",
            "secure preferences",
            "cookies.sqlite",
            "logins.json",
            "key4.db",
            "key3.db",
            "places.sqlite",
            "prefs.js",
            "datastore.edb",
            "windows.edb",
            "hiberfil.sys",
            "pagefile.sys",
            "swapfile.sys"
        };

        private static readonly HashSet<string> ProtectedExtensions = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            ".prproj",
            ".aep",
            ".aet",
            ".lrcat",
            ".psd",
            ".psb",
            ".ai",
            ".indd"
        };

        public static string NormalizePath(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return "";
            string expanded = Environment.ExpandEnvironmentVariables(path.Trim());
            string full = Path.GetFullPath(expanded);
            return full.TrimEnd('\\', '/').ToLowerInvariant();
        }

        private static HashSet<string> GetProtectedUserRoots()
        {
            var roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (!string.IsNullOrEmpty(userProfile))
            {
                string up = NormalizePath(userProfile);
                roots.Add(up);
                string[] subs = new string[]
                {
                    "Desktop", "Documents", "Downloads", "Pictures", "Videos", "Music",
                    "AppData", @"AppData\Local", @"AppData\Roaming", @"AppData\LocalLow",
                    @"AppData\Local\Packages"
                };
                foreach (string sub in subs)
                {
                    roots.Add(NormalizePath(Path.Combine(up, sub)));
                }
            }
            return roots;
        }

        public static bool IsSafeTargetRoot(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;

            string normed = NormalizePath(path);
            if (normed.Length <= 3 && normed.EndsWith(":")) return false;

            if (ProtectedExactDirs.Contains(normed) || GetProtectedUserRoots().Contains(normed))
            {
                return false;
            }

            string leaf = Path.GetFileName(normed);
            if (ProtectedFolderNames.Contains(leaf)) return false;

            if (leaf == "adobe" || leaf == "chrome" || leaf == "edge" || leaf == "firefox"
                || leaf == "nvidia" || leaf == "nvidia corporation" || leaf == "user data")
            {
                if (!string.Equals(normed, @"c:\nvidia", StringComparison.OrdinalIgnoreCase))
                {
                    return false;
                }
            }

            return true;
        }

        public static bool IsSafeRootFileGlob(string path, string globPattern)
        {
            string normed = NormalizePath(path);
            if (normed.Length == 2 && normed.EndsWith(":"))
            {
                return string.Equals((globPattern ?? "").Trim(), "photoshop temp*", StringComparison.OrdinalIgnoreCase);
            }
            return IsSafeTargetRoot(path);
        }

        public static bool IsSafeFileToDelete(string filePath, string allowedRoot)
        {
            string normFile = NormalizePath(filePath);
            string normRoot = NormalizePath(allowedRoot);

            if (string.IsNullOrEmpty(normFile) || string.IsNullOrEmpty(normRoot)) return false;
            if (!string.Equals(normFile, normRoot, StringComparison.OrdinalIgnoreCase)
                && !normFile.StartsWith(normRoot + "\\", StringComparison.OrdinalIgnoreCase))
            {
                return false;
            }

            string fileName = Path.GetFileName(normFile);
            string ext = Path.GetExtension(normFile);

            if (ProtectedFileNames.Contains(fileName)) return false;
            if (ProtectedExtensions.Contains(ext)) return false;

            string rel = normFile.Length > normRoot.Length + 1
                ? normFile.Substring(normRoot.Length + 1)
                : "";
            if (!string.IsNullOrEmpty(rel))
            {
                string[] parts = rel.Split('\\');
                for (int i = 0; i < parts.Length - 1; i++)
                {
                    if (ProtectedFolderNames.Contains(parts[i]))
                    {
                        return false;
                    }
                }
            }

            return true;
        }
    }
}
