using System;
using System.Collections.Generic;
using System.IO;

namespace UniversalCacheCleaner
{
    public static class Targets
    {
        private static void AddIfSafe(List<TargetSpec> specs, HashSet<string> seen, string path, TargetSpec spec)
        {
            string key = Safety.NormalizePath(path);
            if (!seen.Contains(key) && Safety.IsSafeTargetRoot(path))
            {
                seen.Add(key);
                specs.Add(spec);
            }
        }

        public static List<TargetSpec> DiscoverChromiumCacheTargets()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var specs = new List<TargetSpec>();
            if (string.IsNullOrEmpty(local)) return specs;

            string[][] browsers = new string[][]
            {
                new string[] { "Google Chrome", Path.Combine(local, "Google", "Chrome", "User Data") },
                new string[] { "Microsoft Edge", Path.Combine(local, "Microsoft", "Edge", "User Data") },
                new string[] { "Brave", Path.Combine(local, "BraveSoftware", "Brave-Browser", "User Data") },
                new string[] { "Opera Stable", Path.Combine(local, "Opera Software", "Opera Stable") },
                new string[] { "Opera GX", Path.Combine(local, "Opera Software", "Opera GX Stable") }
            };

            string[] cacheSubpaths = new string[]
            {
                "Cache",
                "Code Cache",
                "GPUCache",
                "DawnCache",
                "GraphiteDawnCache",
                "GrShaderCache",
                "ShaderCache"
            };

            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (string[] entry in browsers)
            {
                string browserName = entry[0];
                string root = entry[1];
                if (!Directory.Exists(root)) continue;

                var profiles = new List<string>();
                try
                {
                    foreach (string dir in Directory.GetDirectories(root))
                    {
                        string name = Path.GetFileName(dir);
                        if (string.Equals(name, "Default", StringComparison.OrdinalIgnoreCase)
                            || name.StartsWith("Profile ", StringComparison.OrdinalIgnoreCase))
                        {
                            profiles.Add(dir);
                        }
                    }
                }
                catch
                {
                }
                if (profiles.Count == 0) profiles.Add(root);

                foreach (string profileDir in profiles)
                {
                    string profName = Path.GetFileName(profileDir);
                    foreach (string sub in cacheSubpaths)
                    {
                        string candidate = Path.Combine(profileDir, sub);
                        AddIfSafe(specs, seen, candidate, new TargetSpec(candidate)
                        {
                            PreserveRoot = true,
                            Description = browserName + " (" + profName + ") " + sub
                        });
                    }
                }
            }
            return specs;
        }

        public static List<TargetSpec> DiscoverFirefoxCacheTargets()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            var specs = new List<TargetSpec>();
            if (string.IsNullOrEmpty(local)) return specs;

            string profilesRoot = Path.Combine(local, "Mozilla", "Firefox", "Profiles");
            if (!Directory.Exists(profilesRoot)) return specs;

            try
            {
                foreach (string profile in Directory.GetDirectories(profilesRoot))
                {
                    string cache2 = Path.Combine(profile, "cache2");
                    if (Safety.IsSafeTargetRoot(cache2))
                    {
                        specs.Add(new TargetSpec(cache2)
                        {
                            PreserveRoot = true,
                            Description = "Firefox (" + Path.GetFileName(profile) + ") cache2"
                        });
                    }
                }
            }
            catch
            {
            }
            return specs;
        }

        public static List<TargetSpec> DiscoverNvidiaTargets()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string localLow = string.IsNullOrEmpty(userProfile) ? "" : Path.Combine(userProfile, "AppData", "LocalLow");
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            if (string.IsNullOrEmpty(programData)) programData = @"C:\ProgramData";

            var specs = new List<TargetSpec>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(local))
            {
                string[][] localItems = new string[][]
                {
                    new string[] { Path.Combine(local, "NVIDIA", "DXCache"), "NVIDIA Local DXCache" },
                    new string[] { Path.Combine(local, "NVIDIA", "GLCache"), "NVIDIA Local GLCache" },
                    new string[] { Path.Combine(local, "NVIDIA Corporation", "NV_Cache"), "NVIDIA Local NV_Cache" }
                };
                foreach (string[] item in localItems)
                {
                    AddIfSafe(specs, seen, item[0], new TargetSpec(item[0]) { Description = item[1] });
                }
            }

            if (!string.IsNullOrEmpty(localLow))
            {
                string nvLow = Path.Combine(localLow, "NVIDIA");
                string[][] lowItems = new string[][]
                {
                    new string[] { Path.Combine(nvLow, "DXCache"), "NVIDIA LocalLow DXCache" },
                    new string[] { Path.Combine(nvLow, "GLCache"), "NVIDIA LocalLow GLCache" },
                    new string[] { Path.Combine(nvLow, "OptixCache"), "NVIDIA OptixCache" },
                    new string[] { Path.Combine(nvLow, "PerDriverVersion", "DXCache"), "NVIDIA PerDriverVersion DXCache" },
                    new string[] { Path.Combine(nvLow, "PerDriverVersion", "GLCache"), "NVIDIA PerDriverVersion GLCache" },
                    new string[] { Path.Combine(nvLow, "PerDriverVersion", "OptixCache"), "NVIDIA PerDriverVersion OptixCache" }
                };
                foreach (string[] item in lowItems)
                {
                    AddIfSafe(specs, seen, item[0], new TargetSpec(item[0]) { Description = item[1] });
                }

                if (Directory.Exists(nvLow))
                {
                    try
                    {
                        foreach (string child in Directory.GetDirectories(nvLow))
                        {
                            string cname = Path.GetFileName(child);
                            if (string.Equals(cname, "DXCache", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(cname, "GLCache", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(cname, "OptixCache", StringComparison.OrdinalIgnoreCase)
                                || string.Equals(cname, "PerDriverVersion", StringComparison.OrdinalIgnoreCase))
                            {
                                continue;
                            }
                            string[] subNames = new string[] { "DXCache", "GLCache", "NV_Cache" };
                            foreach (string subName in subNames)
                            {
                                string sub = Path.Combine(child, subName);
                                if (Directory.Exists(sub))
                                {
                                    AddIfSafe(specs, seen, sub, new TargetSpec(sub)
                                    {
                                        Description = "NVIDIA LocalLow (" + cname + ") " + subName
                                    });
                                }
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            string sysNvCache = Path.Combine(programData, "NVIDIA Corporation", "NV_Cache");
            AddIfSafe(specs, seen, sysNvCache, new TargetSpec(sysNvCache)
            {
                RequiresAdmin = true,
                PreserveRoot = true,
                Description = "NVIDIA System NV_Cache"
            });

            string sysDownloader = Path.Combine(programData, "NVIDIA Corporation", "Downloader");
            AddIfSafe(specs, seen, sysDownloader, new TargetSpec(sysDownloader)
            {
                RequiresAdmin = true,
                PreserveRoot = true,
                Description = "NVIDIA Old Downloaded Driver Installers"
            });

            string cNvidia = @"C:\NVIDIA";
            AddIfSafe(specs, seen, cNvidia, new TargetSpec(cNvidia)
            {
                RequiresAdmin = true,
                PreserveRoot = false,
                Description = @"NVIDIA Unpacked Driver Setup Folder (C:\NVIDIA)"
            });

            return specs;
        }

        private static void WalkForPremierePreviews(string root, List<TargetSpec> specs, HashSet<string> seen, string prefixLabel)
        {
            if (string.IsNullOrEmpty(root) || !Directory.Exists(root)) return;

            var skipDirs = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
            {
                "$recycle.bin", "system volume information", "windows", "program files",
                "program files (x86)", "programdata", "appdata", "adobe premiere pro auto-save",
                "auto-save", ".git", "node_modules", "__pycache__", ".venv", "venv"
            };

            var stack = new Stack<string>();
            stack.Push(root);

            while (stack.Count > 0)
            {
                string current = stack.Pop();
                string[] subdirs;
                try
                {
                    subdirs = Directory.GetDirectories(current);
                }
                catch
                {
                    continue;
                }

                foreach (string d in subdirs)
                {
                    try
                    {
                        var info = new DirectoryInfo(d);
                        if ((info.Attributes & FileAttributes.ReparsePoint) != 0) continue;

                        string name = info.Name;
                        if (string.Equals(name, "Adobe Premiere Pro Video Previews", StringComparison.OrdinalIgnoreCase)
                            || string.Equals(name, "Adobe Premiere Pro Audio Previews", StringComparison.OrdinalIgnoreCase))
                        {
                            string parentName = info.Parent != null ? info.Parent.Name : "";
                            AddIfSafe(specs, seen, d, new TargetSpec(d)
                            {
                                PreserveRoot = true,
                                Description = prefixLabel + "Premiere Preview (" + parentName + "\\" + name + ")"
                            });
                        }
                        else if (!skipDirs.Contains(name) && !name.StartsWith("$"))
                        {
                            stack.Push(d);
                        }
                    }
                    catch
                    {
                    }
                }
            }
        }

        public static List<TargetSpec> DiscoverAdobePreviewTargets(IEnumerable<string> customProjectRoots)
        {
            string roaming = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string docs = Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments);

            var specs = new List<TargetSpec>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            if (!string.IsNullOrEmpty(roaming))
            {
                string common = Path.Combine(roaming, "Adobe", "Common");
                AddIfSafe(specs, seen, Path.Combine(common, "Media Cache Files"), new TargetSpec(Path.Combine(common, "Media Cache Files"))
                {
                    Description = "Adobe Common Media Cache Files (.cfa/.pek)"
                });
                AddIfSafe(specs, seen, Path.Combine(common, "Media Cache"), new TargetSpec(Path.Combine(common, "Media Cache"))
                {
                    Description = "Adobe Common Media Cache DB"
                });
                AddIfSafe(specs, seen, Path.Combine(common, "Peak Files"), new TargetSpec(Path.Combine(common, "Peak Files"))
                {
                    Description = "Adobe Audio Peak Files"
                });

                string adobeRoaming = Path.Combine(roaming, "Adobe");
                if (Directory.Exists(adobeRoaming))
                {
                    try
                    {
                        foreach (string dir in Directory.GetDirectories(adobeRoaming))
                        {
                            string name = Path.GetFileName(dir);
                            if (name.StartsWith("Bridge", StringComparison.OrdinalIgnoreCase))
                            {
                                string cacheDir = Path.Combine(dir, "Cache");
                                AddIfSafe(specs, seen, cacheDir, new TargetSpec(cacheDir)
                                {
                                    Description = "Adobe " + name + " Cache"
                                });
                            }
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (!string.IsNullOrEmpty(local))
            {
                string acr = Path.Combine(local, "Adobe", "CameraRaw", "Cache");
                AddIfSafe(specs, seen, acr, new TargetSpec(acr) { Description = "Adobe Camera Raw Cache" });

                string aeRoot = Path.Combine(local, "Adobe", "After Effects");
                if (Directory.Exists(aeRoot))
                {
                    try
                    {
                        foreach (string ver in Directory.GetDirectories(aeRoot))
                        {
                            string dc = Path.Combine(ver, "Disk Cache");
                            AddIfSafe(specs, seen, dc, new TargetSpec(dc)
                            {
                                Description = "After Effects (" + Path.GetFileName(ver) + ") Disk Cache"
                            });
                        }
                    }
                    catch
                    {
                    }
                }
            }

            if (!string.IsNullOrEmpty(docs))
            {
                WalkForPremierePreviews(Path.Combine(docs, "Adobe"), specs, seen, "");
            }
            if (customProjectRoots != null)
            {
                foreach (string custom in customProjectRoots)
                {
                    WalkForPremierePreviews(custom, specs, seen, "");
                }
            }

            return specs;
        }

        public static List<TargetSpec> DiscoverOtherDriveTargets(IEnumerable<string> extraDrives)
        {
            var specs = new List<TargetSpec>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (extraDrives == null) return specs;

            foreach (string rawDrive in extraDrives)
            {
                if (string.IsNullOrWhiteSpace(rawDrive)) continue;
                string driveRoot = rawDrive.EndsWith("\\") ? rawDrive : rawDrive + "\\";
                if (!Directory.Exists(driveRoot)) continue;

                specs.Add(new TargetSpec(driveRoot)
                {
                    Kind = TargetKind.FileGlob,
                    GlobPattern = "Photoshop Temp*",
                    Description = driveRoot + " Photoshop Scratch Temp Files"
                });

                WalkForPremierePreviews(driveRoot, specs, seen, driveRoot + " ");
            }
            return specs;
        }

        public static List<CleanCategory> BuildEssentialCategories(IEnumerable<string> customAdobeRoots, IEnumerable<string> extraDrives)
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string localLow = string.IsNullOrEmpty(userProfile) ? "" : Path.Combine(userProfile, "AppData", "LocalLow");
            string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            if (string.IsNullOrEmpty(programData)) programData = @"C:\ProgramData";
            string winDir = Environment.GetEnvironmentVariable("WINDIR");
            if (string.IsNullOrEmpty(winDir)) winDir = @"C:\Windows";

            // 1. Windows Temp Files
            var tempTargets = new List<TargetSpec>();
            var tempSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            string envTemp = Path.GetTempPath().TrimEnd('\\');
            AddIfSafe(tempTargets, tempSeen, envTemp, new TargetSpec(envTemp) { Description = "User Temp (%TEMP%)" });
            string winTemp = Path.Combine(winDir, "Temp");
            AddIfSafe(tempTargets, tempSeen, winTemp, new TargetSpec(winTemp) { RequiresAdmin = true, Description = @"Windows Temp (C:\Windows\Temp)" });

            // 2. Windows Update & Delivery Optimization
            var wuTargets = new List<TargetSpec>
            {
                new TargetSpec(Path.Combine(winDir, "SoftwareDistribution", "Download"))
                {
                    Kind = TargetKind.ServiceDirectory,
                    RequiresAdmin = true,
                    ServicesToStop = new string[] { "wuauserv", "bits" },
                    Description = @"Windows Update Downloads (SoftwareDistribution\Download)"
                },
                new TargetSpec(Path.Combine(winDir, "ServiceProfiles", "NetworkService", "AppData", "Local", "Microsoft", "Windows", "DeliveryOptimization", "Cache"))
                {
                    Kind = TargetKind.ServiceDirectory,
                    RequiresAdmin = true,
                    ServicesToStop = new string[] { "DoSvc" },
                    Description = "Delivery Optimization P2P Update Cache"
                }
            };

            // 3. GPU Shader & NVIDIA Old Driver Caches
            var gpuTargets = new List<TargetSpec>();
            var gpuSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(local))
            {
                string[][] gpuItems = new string[][]
                {
                    new string[] { Path.Combine(local, "Microsoft", "DirectX Shader Cache"), "Windows DirectX Shader Cache" },
                    new string[] { Path.Combine(local, "D3DSCache"), "Windows D3DSCache" },
                    new string[] { Path.Combine(local, "AMD", "DxCache"), "AMD DxCache" },
                    new string[] { Path.Combine(local, "AMD", "DxcCache"), "AMD DxcCache" },
                    new string[] { Path.Combine(local, "AMD", "VkCache"), "AMD VkCache" },
                    new string[] { Path.Combine(local, "Intel", "ShaderCache"), "Intel Local ShaderCache" }
                };
                foreach (string[] item in gpuItems)
                {
                    AddIfSafe(gpuTargets, gpuSeen, item[0], new TargetSpec(item[0]) { Description = item[1] });
                }
            }
            if (!string.IsNullOrEmpty(localLow))
            {
                string intelLow = Path.Combine(localLow, "Intel", "ShaderCache");
                AddIfSafe(gpuTargets, gpuSeen, intelLow, new TargetSpec(intelLow) { Description = "Intel LocalLow ShaderCache" });
            }
            gpuTargets.AddRange(DiscoverNvidiaTargets());

            // 4. Browser Caches
            var browserTargets = DiscoverChromiumCacheTargets();
            browserTargets.AddRange(DiscoverFirefoxCacheTargets());

            // 5. Adobe Previews & Media Caches
            var adobeTargets = DiscoverAdobePreviewTargets(customAdobeRoots);

            // 6. Windows Thumbnails Cache
            var thumbTargets = new List<TargetSpec>();
            if (!string.IsNullOrEmpty(local))
            {
                string explorerDir = Path.Combine(local, "Microsoft", "Windows", "Explorer");
                if (Safety.IsSafeTargetRoot(explorerDir))
                {
                    thumbTargets.Add(new TargetSpec(explorerDir)
                    {
                        Kind = TargetKind.FileGlob,
                        GlobPattern = "thumbcache_*.db",
                        Description = "Explorer Thumbnail Databases (thumbcache_*.db)"
                    });
                }
            }

            // 7. Crash Dumps & Error Reports
            var crashTargets = new List<TargetSpec>();
            var crashSeen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (!string.IsNullOrEmpty(local))
            {
                AddIfSafe(crashTargets, crashSeen, Path.Combine(local, "CrashDumps"), new TargetSpec(Path.Combine(local, "CrashDumps")) { Description = "User App CrashDumps" });
                AddIfSafe(crashTargets, crashSeen, Path.Combine(local, "Microsoft", "Windows", "WER", "ReportArchive"), new TargetSpec(Path.Combine(local, "Microsoft", "Windows", "WER", "ReportArchive")) { Description = "User WER ReportArchive" });
                AddIfSafe(crashTargets, crashSeen, Path.Combine(local, "Microsoft", "Windows", "WER", "ReportQueue"), new TargetSpec(Path.Combine(local, "Microsoft", "Windows", "WER", "ReportQueue")) { Description = "User WER ReportQueue" });
            }
            AddIfSafe(crashTargets, crashSeen, Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive"), new TargetSpec(Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportArchive")) { RequiresAdmin = true, Description = "System WER ReportArchive" });
            AddIfSafe(crashTargets, crashSeen, Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue"), new TargetSpec(Path.Combine(programData, "Microsoft", "Windows", "WER", "ReportQueue")) { RequiresAdmin = true, Description = "System WER ReportQueue" });
            AddIfSafe(crashTargets, crashSeen, Path.Combine(winDir, "Minidump"), new TargetSpec(Path.Combine(winDir, "Minidump")) { RequiresAdmin = true, Description = "Windows Minidump Files" });
            AddIfSafe(crashTargets, crashSeen, Path.Combine(winDir, "LiveKernelReports"), new TargetSpec(Path.Combine(winDir, "LiveKernelReports")) { RequiresAdmin = true, Description = "Windows LiveKernelReports" });

            // 8. Other Selected Fixed Drives
            var normalizedExtra = new List<string>();
            if (extraDrives != null)
            {
                foreach (string d in extraDrives)
                {
                    if (string.IsNullOrWhiteSpace(d)) continue;
                    string norm = d.EndsWith("\\") ? d.ToUpperInvariant() : d.ToUpperInvariant() + "\\";
                    if (!norm.StartsWith("C:", StringComparison.OrdinalIgnoreCase) && !normalizedExtra.Contains(norm))
                    {
                        normalizedExtra.Add(norm);
                    }
                }
            }
            var otherDriveTargets = DiscoverOtherDriveTargets(normalizedExtra);

            // 9. Recycle Bin
            var recycleDrives = new List<string> { @"C:\" };
            recycleDrives.AddRange(normalizedExtra);
            var recycleTargets = new List<TargetSpec>();
            foreach (string drv in recycleDrives)
            {
                recycleTargets.Add(new TargetSpec(drv + "$Recycle.Bin")
                {
                    Kind = TargetKind.RecycleBin,
                    Description = "Empty " + drv + " Recycle Bin via Windows Shell API"
                });
            }

            string driveLabels = string.Join(", ", recycleDrives.ConvertAll(delegate(string s) { return s.TrimEnd('\\'); }).ToArray());

            var categories = new List<CleanCategory>
            {
                new CleanCategory("windows_temp", "Windows Temp Files", "Installer leftovers and scratch files in %TEMP% and C:\\Windows\\Temp.")
                {
                    RequiresAdmin = true,
                    SelectedByDefault = true,
                    Targets = tempTargets
                },
                new CleanCategory("windows_update", "Windows Update & Delivery Cache", "Downloaded update files (SoftwareDistribution\\Download) and Delivery Optimization cache.")
                {
                    Warning = "Temporarily stops Windows Update services during clean; preserves update history.",
                    RequiresAdmin = true,
                    SelectedByDefault = true,
                    Targets = wuTargets
                },
                new CleanCategory("windows_update_cleanup", "Windows Update Cleanup (WinSxS)", "Deep DISM /StartComponentCleanup of superseded update backups (Win 8/10/11).")
                {
                    Warning = "Requires Admin. Enable 'Deep WinSxS' mode to run; older updates cannot be rolled back afterward.",
                    RequiresAdmin = true,
                    SelectedByDefault = false,
                    Targets = new List<TargetSpec>
                    {
                        new TargetSpec(Path.Combine(winDir, "WinSxS"))
                        {
                            Kind = TargetKind.DismComponentCleanup,
                            RequiresAdmin = true,
                            Description = "Official DISM /Online /Cleanup-Image /StartComponentCleanup"
                        }
                    }
                },
                new CleanCategory("gpu_nvidia_caches", "GPU Shader & NVIDIA Old Driver Caches", "DirectX/D3DSCache, NVIDIA (DXCache, GLCache, NV_Cache, LocalLow, OptixCache, C:\\NVIDIA, Downloader), AMD & Intel.")
                {
                    Warning = "Games may briefly recompile shaders on next launch.",
                    RequiresAdmin = true,
                    SelectedByDefault = true,
                    Targets = gpuTargets
                },
                new CleanCategory("browser_caches", "Browser Web & GPU Caches", "Chrome, Edge, Brave, Opera, and Firefox caches. Passwords, cookies, bookmarks, and history stay untouched.")
                {
                    SelectedByDefault = true,
                    Targets = browserTargets
                },
                new CleanCategory("adobe_previews", "Adobe Preview & Media Caches", "Premiere Video/Audio Previews, Common Media/Peak caches, After Effects Disk Cache, Camera Raw & Bridge.")
                {
                    Warning = "Projects open normally; rendered timeline bars reset until re-rendered.",
                    SelectedByDefault = true,
                    Targets = adobeTargets
                },
                new CleanCategory("thumbnails", "Windows Thumbnail Cache", "Explorer thumbnail databases (thumbcache_*.db); recreated automatically.")
                {
                    SelectedByDefault = true,
                    Targets = thumbTargets
                },
                new CleanCategory("crash_wer", "Crash Dumps & Error Reports", "Old app CrashDumps, Minidumps, LiveKernelReports, and Windows Error Reporting archives.")
                {
                    RequiresAdmin = true,
                    SelectedByDefault = true,
                    Targets = crashTargets
                },
                new CleanCategory("other_drives", "Other Drives (Premiere Previews & Scratch)",
                    normalizedExtra.Count > 0
                        ? "Scanning " + string.Join(", ", normalizedExtra.ToArray()) + " for Premiere Previews & Photoshop scratch."
                        : "Select additional drives above to scan for Premiere Previews & Photoshop scratch.")
                {
                    Warning = "Personal files and projects (.prproj/.psd) on other drives are never touched.",
                    SelectedByDefault = normalizedExtra.Count > 0,
                    Targets = otherDriveTargets
                },
                new CleanCategory("recycle_bin", "Recycle Bin (" + driveLabels + ")", "Permanently empties deleted items on selected drives via the Windows Shell API.")
                {
                    Warning = "Items emptied from the Recycle Bin cannot be restored.",
                    SelectedByDefault = false,
                    Targets = recycleTargets
                }
            };

            return categories;
        }
    }
}
