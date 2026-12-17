# Universal Cache Cleaner

An ultra-lite (~149 KB), single-file portable cache & temporary file cleaner for **Windows 7, 8, 10, and 11** (Home, Pro, Enterprise/Office — 32-bit & 64-bit).

Designed with a clean Google-inspired **Light & Dark UI**, a live **360° storage donut**, parallel scanning & cleaning, and strict hardcoded safety guardrails so your personal files, passwords, and projects are never touched.

---

## Why Universal Cache Cleaner?

* **Single Portable `.exe` (~149 KB):** No installer, no Python/Electron bloat, no background telemetry. Built natively against Windows' built-in `.NET Framework 4.x`.
* **Fast Parallel Engine:** Scans and cleans thousands of small browser, shader, and temp files concurrently across SSD threads in seconds.
* **Quick Mode vs. Deep WinSxS:** Everyday scans finish in seconds; toggle **Deep WinSxS** anytime to run official `DISM /StartComponentCleanup` for Windows Update backups.
* **Multi-Drive Support:** Scan `C:\` plus any extra fixed drives (`D:\`, `E:\`, etc.) for Premiere Pro previews, Photoshop scratch files, and drive Recycle Bins.
* **Smart Background App Check:** If browsers or Adobe apps are closed, cleanup runs immediately. If they are still open, you can choose **Close Apps & Clean** for a full purge or **Skip & Continue** to safely skip locked files.
* **Google-Style Light & Dark Themes:** Switch themes anytime from the top-right corner.

---

## What It Cleans (and What It Never Touches)

| Category | Targets Cleaned | Protected & Never Touched |
| :--- | :--- | :--- |
| **Windows Temp** | `%TEMP%`, `C:\Windows\Temp` | Active/locked files (safely skipped) |
| **Windows Update & Delivery** | `SoftwareDistribution\Download`, `DeliveryOptimization\Cache` | `DataStore.edb` (preserves update history) |
| **Windows Update Cleanup (WinSxS)** | Official `Dism.exe /StartComponentCleanup` (Win 8/10/11 opt-in) | Manual `WinSxS` deletion (never touches hardlinks directly) |
| **GPU & NVIDIA Old Drivers** | `DirectX Shader Cache`, `D3DSCache`, NVIDIA `DXCache`/`GLCache`/`NV_Cache`/`LocalLow`/`OptixCache`/`C:\NVIDIA`/`Downloader`, AMD & Intel caches | Active driver binaries in `System32` |
| **Browser Caches** | Chrome, Edge, Brave, Opera (`Cache`, `Code Cache`, `GPUCache`, `DawnCache`), Firefox (`cache2`) | `Cookies`, `Login Data` (passwords), `Bookmarks`, `History`, `Local Storage`, `IndexedDB` |
| **Adobe Previews & Media** | Premiere `Video Previews` & `Audio Previews`, `Adobe\Common` Media/Peak caches, After Effects `Disk Cache`, Camera Raw & Bridge caches | `.prproj`, `.aep`, `.lrcat`, `Auto-Save`, `Smart Previews.lrdata`, raw footage |
| **Thumbnails & Crash Logs** | `thumbcache_*.db`, `CrashDumps`, `WER`, `Minidump`, `LiveKernelReports` | `iconcache_*.db`, system files |
| **Recycle Bin** | Empties selected drive Recycle Bins via Win32 `SHEmptyRecycleBinW` | Unchecked by default |

> **Hardcoded Safety Blocklist:** `C:\Windows\System32`, `SysWOW64`, `WinSxS` (direct file access), `Windows\Installer`, `ProgramData\Package Cache`, `Downloads`, `Documents`, `Desktop`, `AppData\Local\Packages`, and `System Volume Information` are permanently blocked in code (`src/Safety.cs`).

---

## Quick Start

1. Download **`UniversalCacheCleaner.exe`** from the [**Releases**](https://github.com/havinagpal/universalcachecleaner/releases) page.
2. Double-click to run (automatically opens with Administrator privileges so system caches and DISM are unlocked).
3. If Windows Defender SmartScreen shows **"Windows protected your PC"** on an unsigned release, click **More info → Run anyway** (or inspect `src/` and compile locally via `build_portable.bat`).
4. Click **Scan Now** to preview exact reclaimable GBs with zero risk.
5. Review categories (click **Paths** on any row to inspect folders) and click **Clean Now**.

---

## Build from Source

No Visual Studio or external SDK is required—Windows includes the C# compiler (`csc.exe`) in `.NET Framework 4.x`:

```bat
build_portable.bat
```

This compiles `src\*.cs` with `src\app.manifest` and `src\app.ico` into `dist\UniversalCacheCleaner.exe`.

### Run Automated Tests

```powershell
$fx = "C:\Windows\Microsoft.NET\Framework64\v4.0.30319"
& "$fx\csc.exe" /nologo /target:exe /platform:anycpu /out:dist\CSharpTests.exe /r:"$fx\System.dll" /r:"$fx\System.Core.dll" src\Models.cs src\Safety.cs src\ProcessGuard.cs src\Win32Helpers.cs src\Targets.cs src\ScannerAndEngine.cs tests\CSharpTests.cs
.\dist\CSharpTests.exe
```

---

## Code Signing & Privacy Policy

### Code Signing
Automated CI builds run on GitHub Actions (`.github/workflows/build.yml`). Free code signing for upcoming releases is provided via [SignPath.io](https://signpath.io/), using a certificate issued by the [SignPath Foundation](https://signpath.org/) (integration in progress; initial `v1.0.0` release is unsigned).

### Privacy Policy
> **This program will not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.**

Universal Cache Cleaner performs all scanning and deletion strictly offline on your local PC with zero telemetry, analytics, or background network connections. Your web browser is only opened when you explicitly click **Star** (GitHub repository) or **Share on X**.

---

## License

MIT License — see [LICENSE](LICENSE).
