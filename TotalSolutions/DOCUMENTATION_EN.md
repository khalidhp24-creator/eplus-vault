# Total Solutions Suite v1.7.0 — Complete Documentation (English)

> **Version:** `v1.7.0` (`AssemblyVersion` / `AssemblyFileVersion`: `1.7.0.0`)  
> **Release Date:** 2026-12-24  
> **Platform:** Windows 10 / 11 (`.NET Framework 4.x`, `AnyCPU` — runs in 64-bit or 32-bit mode)  
> **Repository:** `MediaFireSite` (`TotalSolutions/`)  
> **Arabic Edition:** [DOCUMENTATION_AR.md](./DOCUMENTATION_AR.md)

---

## 1. Overview

**Total Solutions Suite v1.7.0** is an all-in-one, portable Windows administration desktop utility built in **C# WinForms** (`csc.exe`, zero external NuGet dependencies). It unifies three operational modules inside one themed shell with a shared execution console and automatic timestamped `.log` export:

1. **System Toolkit & Queue** — 21 Windows administration, security, power, firewall, repair, region, user-creation, and Radmin VPN tools with a **drag-and-drop batch Execution Queue**.
2. **Remote Viewers Pro** — Detection, clean uninstall (winget + registry silent uninstall sweep + deep leftover cleanup), direct fallback install, and pre-set VNC password configuration across **8 remote desktop tools**.
3. **Shared Printers & Network** — Shared printer discovery (`net view` + WMI/CIM fallback), credential caching, one-click SMB/SMB2 & printer error fixes (`0x0000011b` / `0x00000709` / `0x00000bcb` + `upnphost`), spooler cleanup, and full **Network Reset** (Winsock, TCP/IP, DNS, and optional auto-restart countdown).

---

## 2. Requirements, Launch & Package Files

| Item | Details |
| :--- | :--- |
| **Operating System** | Windows 10 or Windows 11 (64-bit recommended; `AnyCPU` binary) |
| **Runtime** | `.NET Framework 4.x` (built into Windows 10/11) |
| **Privileges** | **Administrator required** (`app.manifest` specifies `requireAdministrator`; `Program.Main()` automatically relaunches via UAC `runas` if started un-elevated) |
| **Internet** | Needed only for `winget`/fallback remote viewer downloads, `wsreset.exe -i` (Microsoft Store reinstall), or `DISM` if local sources are missing |
| **Binaries** | `TotalSolutions/TotalSolutions_v1.7.0.exe` (~186.5 KB), copied to `TotalSolutions/TotalSolutions.exe` and `TotalSolutions.exe` |
| **Distribution Archive** | `downloads/TotalSolutions_v1.7.0.7z` (~59.5 KB, password-protected package) |
| **Log Output Path** | `<exeDir>\Logs\TotalSolutions_{OperationTag}_{yyyy-MM-dd_HH-mm-ss}.log` (UTF-8) |

> **Safety Note:** The suite registers global `Application.ThreadException` and `AppDomain.UnhandledException` handlers, disables cross-tab controls while an operation is running (`IsBusy`), and blocks window close until active tasks finish.

---

## 3. Unified Shell Interface (`MainForm.cs`)

### Header Bar
- **Title & Mode Indicator:** Displays `Total Solutions Suite v1.7.0 (64/32-bit Mode)` and whether the app is running in **Administrator Mode** or **Standard User**.
- **Fixed-Size Resolution Presets (`Size:`):**
  - `1024 (Compact)` → `1024 × 700` (log panel height `160 px`)
  - `1366 (Standard)` → `1340 × 728` (log panel height `200 px`)
  - `1900 (Large)` → `1860 × 960` (log panel height `250 px`)
  - Automatically selects the best preset from the primary screen's working area and clamps to monitor bounds. The window uses `FixedSingle` with `MaximizeBox = false` to keep button anchoring predictable.
- **3 Live Themes (`Theme:`):**
  - `Warm Paper & Sage` (light, default)
  - `Nord Frost Dark` (dark)
  - `Soft Slate Mist` (light-cool)

### Navigation Tabs
1. `1. System Toolkit & Queue`
2. `2. Remote Viewers Pro`
3. `3. Shared Printers & Network`

### Docked Bottom Console & Logging
- **Status Label** + **Progress Bar** (continuous or marquee)
- **`Auto-export .log`** (checked by default) — writes a timestamped UTF-8 log after every completed operation
- **`Export Log`** — manually saves the current console output with tag `ManualExport`
- **`Abort Restart`** — runs `shutdown.exe /a` to cancel any pending Windows restart
- **`Clear Log`** — clears the console and current run buffer
- **Log Viewer (`Consolas 9.25pt`)** — color-coded real-time stdout/stderr output with automatic scrolling

---

## 4. Module 1 — System Toolkit & Queue (`ModuleSystemToolkit.cs`)

### Controls & Batch Queue
- **6 Category Filters:** `All`, `System & Users`, `Power & Sleep`, `Network & Firewall`, `Maintenance & Repair`, `Region & Language`
- **Live Filter Box (`Filter:`):** Searches action titles and descriptions
- **Selection Controls:** `Select Visible`, `Clear`, `▶ Start Selected (N)`
- **Right-Hand Drag-and-Drop Execution Queue (`320 px`):**
  - Drag items to reorder execution sequence, or use `▲ Up`, `▼ Down`, `✕ Remove`, `Clear`
  - `▶ Start Queue (N)` executes a snapshot of queued selectable jobs strictly in order and exports a `SystemQueue` log
  - Non-queueable interactive/info tools (`[1]`, `[20]`, `[21]`) are run directly via their card **`Run`** button

### Complete Inventory (21 Actions)

#### System & Users
| ID | Action | Queueable | Behavior / Technical Details |
| :---: | :--- | :---: | :--- |
| `[1]` | **System Info (OS, Network, Adapters)** | No | Logs `MachineName`, `UserName`, `OSVersion` (64/32-bit), and active non-loopback IPv4 adapters |
| `[2]` | **Add Known Exclusions (Windows Security & Symantec SEP)** | Yes | Scans `%USERPROFILE%\Downloads`, `Program Files`, `Program Files (x86)`, and all ready fixed drives for `B.Connect`, `Bconnect`, `B-connect`. Applies via `Add-MpPreference -ExclusionPath` and Symantec SEP `AV\Exclusions\ScanningEngines\Directory\Admin` registry keys (warns if SEP Tamper Protection blocks writes) |
| `[3]` | **Create 'backup' Folders on Drives (D: - H:)** | Yes | Creates `D:\backup\`, `E:\backup\`, …, `H:\backup\` on existing drives if missing |
| `[4]` | **Disable UAC (User Account Control)** | Yes | Sets `HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System\EnableLUA = 0` *(restart required)* |
| `[5]` | **Disable Windows Update Service** | Yes | Runs `sc stop wuauserv` and `sc config wuauserv start= disabled` |
| `[6]` | **Enable Windows Update Service** | Yes | Runs `sc config wuauserv start= auto` and `sc start wuauserv` |
| `[20]` | **Create Windows Local User** *(v1.6.0)* | No | Opens dialog for **Username**, **Full Name (opt)**, **Password** (with Show toggle), **Add to Administrators group** (default ON), and **Password never expires** (default ON). Uses `net user /add /y`, `net localgroup Administrators /add`, and `Set-LocalUser -PasswordNeverExpires $true` |

#### Power & Sleep
| ID | Action | Queueable | Behavior / Technical Details |
| :---: | :--- | :---: | :--- |
| `[7]` | **Disable Hibernation & Set AC Sleep to Never** | Yes | Runs `powercfg /h off` and `powercfg /change standby-timeout-ac 0` |
| `[8]` | **High Performance Power Plan + Disable USB Suspend** | Yes | Activates High Performance (`8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c`) and disables USB selective suspend on **both AC and DC** |
| `[9]` | **Disable Windows Fast Startup** | Yes | Sets `HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power\HiberbootEnabled = 0` |

#### Network & Firewall
| ID | Action | Queueable | Behavior / Technical Details |
| :---: | :--- | :---: | :--- |
| `[10]` | **Enable Firewall + Open SQL Ports 1433-1434 (TCP/UDP)** | Yes | Enables firewall on all profiles and adds inbound allow rules for TCP & UDP `1433-1434` |
| `[11]` | **Disable Windows Firewall (All Profiles)** | Yes | Runs `netsh advfirewall set allprofiles state off` |
| `[21]` | **Reset Radmin VPN ID** *(v1.6.0)* | No | Confirms first, stops `RvRvpnGui.exe` & `RvControlSvc`, logs backup of `Alias`, `RID`, `IPv4`, `IPv6` under `HKLM\SOFTWARE\WOW6432Node\Famatech\RadminVPN\1.0`, deletes `RID` / `IPv4` / `IPv6`, restarts `RvControlSvc`, and launches Radmin VPN GUI if present |

#### Maintenance & Repair
| ID | Action | Queueable | Behavior / Technical Details |
| :---: | :--- | :---: | :--- |
| `[12]` | **Clear Temp, Recent & Prefetch Folders** | Yes | Deletes files and subfolders inside `%TEMP%`, `C:\Windows\Temp`, `Recent`, and `C:\Windows\Prefetch` (skips locked files safely) |
| `[13]` | **Make System Restore Point Now** | Yes | Runs `Enable-ComputerRestore -Drive 'C:\'` and `Checkpoint-Computer -Description 'TotalSolutions_RestorePoint' -RestorePointType MODIFY_SETTINGS` |
| `[14]` | **SFC Scan (`sfc /scannow`)** | Yes | Scans and repairs protected Windows system files |
| `[15]` | **DISM Scan (`/RestoreHealth`)** | Yes | Runs `dism /Online /Cleanup-Image /RestoreHealth` |
| `[18]` | **Enable / Restore Microsoft Store (Win 10 & 11)** | Yes | Removes `RemoveWindowsStore` / `DisableStoreApps` policies (`HKLM` & `HKCU`), starts `InstallService`, `ClipSVC`, `AppXSvc`, `LicenseManager`, `BITS`, `wuauserv`, re-registers `Microsoft.WindowsStore` & `Microsoft.StorePurchaseApp`, and runs `wsreset.exe -i` if missing |
| `[19]` | **Enable / Restore Microsoft Defender & Security UI (Win 10 & 11)** | Yes | Clears Defender/RTP/Systray disable policies, checks `MsMpEng.exe` (attempts `DISM /Enable-Feature /FeatureName:Windows-Defender /All /NoRestart` if missing), enables `SecurityHealthService`, `wscsvc`, `mpssvc`, `WinDefend`, `WdNisSvc`, turns on Real-Time Protection, repairs `Microsoft.SecHealthUI`, and logs `Get-MpComputerStatus` |

#### Region & Language
| ID | Action | Queueable | Behavior / Technical Details |
| :---: | :--- | :---: | :--- |
| `[16]` | **Set Regional Settings (`dd/MM/yyyy`, `en-US`)** | Yes | Sets `sShortDate = dd/MM/yyyy`, `sTimeFormat = hh:mm:ss tt`, `LocaleName = en-US` in `HKCU\Control Panel\International` |
| `[17]` | **Set Keyboard Layout to EN (US) & AR (Egypt)** | Yes | Resets `HKCU\Keyboard Layout\Preload` to `"1" = "00000409"` (EN-US) and `"2" = "00000c01"` (AR-EG) |

---

## 5. Module 2 — Remote Viewers Pro (`ModuleRemoteViewers.cs`)

### Supported Tools (8)
| Tool | Default Checked | `winget` ID | Fallback Direct Installer | VNC Pre-Password |
| :--- | :---: | :--- | :--- | :---: |
| **AnyDesk** | Yes | `AnyDesk.AnyDesk` | Yes (`download.anydesk.com/AnyDesk.exe`) | — |
| **RustDesk** | Yes | `RustDesk.RustDesk` | Yes (GitHub latest `x86_64.exe` release) | — |
| **TeamViewer** | No | `TeamViewer.TeamViewer` | Yes (`TeamViewer_Setup_x64.exe`) | — |
| **UltraViewer** | No | `UltraViewer.UltraViewer` | Yes (`ultraviewer.net` latest EN setup) | — |
| **TightVNC** | No | `GlavSoft.TightVNC` | Yes (TightVNC 2.8.84 MSI) | Yes (MSI props) |
| **UltraVNC** | No | `uvncbvba.UltraVNC` | Yes (UltraVNC 1.4.3.6 `X64`/`X86`) | Yes (`setpasswd.exe` or DES-ECB `ultravnc.ini`) |
| **RealVNC Viewer** | No | `RealVNC.VNCViewer` | `winget` only | — |
| **Chrome Remote Desktop** | No | `Google.ChromeRemoteDesktopHost` | `winget` only | — |

### Workflow Buttons & Options
- **`▶ Start Uninstall & Install (N)`** — Stops services/processes → runs `winget uninstall` → runs **registry silent uninstaller sweep** (supports MSI `/X`, AnyDesk `--silent --remove`, Inno `/VERYSILENT`, NSIS `/S`) → optionally deletes leftover services & folders (`Deep clean leftover folders`) → installs selected tools (winget first, then PowerShell encoded fallback).
- **`Uninstall All Only`** — Performs full uninstall/cleanup across all 8 tools without installing anything.
- **`▶ Start Install Chosen (N)`** — Installs only checked tools.
- **`Clear AnyDesk Config`** — Stops AnyDesk, deletes `%ProgramData%\AnyDesk`, `%AppData%\AnyDesk`, and all user profile `AnyDesk` folders (resets AnyDesk ID/profiles without uninstalling), then restarts the service.
- **`Refresh`** — Re-scans Registry uninstall keys and `*.exe` presence to update `INSTALLED` / `Not Installed` badges.
- **Quick Selection Buttons:** `Recommended` (AnyDesk + RustDesk), `Select All`, `Clear`.
- **Pre-set VNC Password:** Hidden input dialog (max 8 chars, confirm field, Show toggle). TightVNC uses MSI authentication properties; UltraVNC uses `setpasswd.exe` or VNC DES-ECB hex (`CryptoHelper.ComputeVncDesHex`) written as ASCII into `ultravnc.ini` and restarts `uvnc_service`.

---

## 6. Module 3 — Shared Printers & Network (`ModuleNetworkPrinters.cs`)

### Card 1: Connect Network Shared Printer
- Inputs: **Host PC / IP** (default `192.168.1.`), optional **User** & **Pass** (masked), **`Save host credentials in Windows Credential Manager`** (default ON), **UNC Path**.
- **`Discover`:** Saves credentials via quoted `cmdkey.exe` (if enabled), connects `IPC$`, parses `net view \\host /all` for `Print` shares, and automatically falls back to PowerShell `Win32_Share (Type=1)` via CIM/WMI if `net view` returns empty.
- **`Connect Selected Printer`** / **`Connect & Set as Default`:** Connects via `rundll32 printui.dll,PrintUIEntry /in /n` (and `/y /n` for default). Cleans up temporary `IPC$` if saving credentials is unchecked.
- **`Open Devices & Printers`:** Opens `control printers`.

### Card 2: One-Click SMB / SMB2 & Shared Printer Fixes
- **`Fix Client PC + SMB/SMB2 Sharing`:** Sets 9 registry values fixing `0x0000011b`, `0x00000709`, `0x00000bcb`, Point & Print, RPC Named Pipes (`RpcProtocols = 7`), insecure guest auth, security signatures, and `SMB2 = 1`; runs `Set-SmbClientConfiguration` / `Set-SmbServerConfiguration`; enables firewall groups (`File and Printer Sharing`, `Network Discovery`); sets `FDResPub`, `fdPHost`, `SSDPSRV`, `upnphost`, `LanmanWorkstation`, `LanmanServer` to `auto` and starts them; restarts `spooler`.
- **`Fix Host / Server PC + SMB2`:** Sets `RpcAuthnLevelPrivacyEnabled = 0`, `SMB2 = 1`, `RequireSecuritySignature = 0`, configures SMB2 server, enables the same firewall groups, starts all 6 discovery/SMB services, and restarts `spooler`.
- **`Restart Spooler & Clear Queue`:** Stops `spooler`, deletes stuck files in `System32\spool\PRINTERS`, and restarts `spooler`.

### Card 3: Network Reset Operations *(Full Parity in v1.7.0)*
- Individual checkboxes **and** standalone **`Run Step 1` / `Run Step 2` / `Run Step 3`** buttons:
  1. Reset Winsock Catalog (`netsh.exe winsock reset`)
  2. Reset TCP/IP Stack (`netsh.exe int ip reset`)
  3. Flush DNS Resolver Cache (`ipconfig.exe /flushdns`)
  4. Optional **Automatically restart computer after full reset** with **Delay (sec)** (`5–3600`, default `15`)
- **`▶ Start Selected Reset Steps (N)`** — Runs checked steps with live progress and prompts for confirmation before scheduling `shutdown.exe /r /t <delay>`.
- **`Abort Pending Restart (shutdown /a)`** — Stops the active countdown timer and cancels the scheduled reboot.

---

## 7. Building from Source

```powershell
Set-Location ".\TotalSolutions"
.\build.ps1
```

`build.ps1` generates the 4-size `app.ico` (`16, 32, 48, 256`), reads `AssemblyVersion` from `Program.cs`, compiles `*.cs` using .NET Framework `csc.exe` (`/target:winexe /platform:anycpu /optimize+`), outputs `TotalSolutions_v1.7.0.exe`, and copies it to `TotalSolutions\TotalSolutions.exe` and `..\TotalSolutions.exe`.

> **Developer Note:** `app.manifest` still lists `assemblyIdentity version="1.0.0.0"`, while `Program.cs` sets `AssemblyVersion` / `AssemblyFileVersion` to `1.7.0.0`. `FEATURES_TECH.md` reflects the older `v1.2` audit and is superseded by this document.

---

## 8. Recent Release History

- **`v1.7.0` (2026-12-24):** Full **Network Reset** parity (`Run Step 1/2/3`, auto-restart delay, countdown timer, abort button), fixed right-anchored Connect Printer button layout, added fixed-size **Resolution Presets** (`1024 Compact` / `1366 Standard` / `1900 Large`), and published password-protected `downloads/TotalSolutions_v1.7.0.7z`.
- **`v1.6.0` (2026-12-23):** Added `[20] Create Windows Local User` and `[21] Reset Radmin VPN ID`; improved Connect Printer button layout.
- **`v1.5.0` (2026-12-14):** Added `[18] Enable / Restore Microsoft Store` and `[19] Enable / Restore Microsoft Defender & Security UI`.
- **Reliability Upgrades Since `v1.2`:** Global crash handlers, busy-state control lockout across all tabs, non-deadlocking async capture in `RunProcessCaptureAsync`, process kill on timeout, registry silent uninstaller sweep, `EncodedCommand` PowerShell calls, quoted `cmdkey`/`net use` args, UltraVNC `$arch` fix & ASCII `ultravnc.ini` write, `Recent`/subfolder cleanup in `[12]`, `DC` USB suspend fix in `[8]`, dynamic theme updates on Remote Viewers accent bars, and cached GDI fonts in `ModuleSystemToolkit`.
