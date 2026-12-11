# SystemToolkit v2.1 — Technical Feature & QA Specification

> **Purpose:** Developer / QA technical reference for testing all 30 operations, the ordered Drag-and-Drop queue, failure logging, and hunting bugs prior to drafting end-user documentation.  
> **Source Files Audited:** `SystemToolkit.cs` (3,552 lines), `build.ps1` (117 lines), `app.manifest` (16 lines), `SystemToolkit.csproj` (41 lines).

---

## 1. Overview, Build & Runtime Specs

| Property | Value / Detail | Source |
| :--- | :--- | :--- |
| **Product / Title** | `SystemToolkit` — `ePlus System Administration & Maintenance Toolkit v2.1` | `SystemToolkit.cs:19-22` |
| **Assembly / File Version** | `2.1.0.0` (`app.manifest` declares `1.0.0.0`; header subtitle says `"All 31 Batch Menu Operations"` while 30 items are registered) | `SystemToolkit.cs:23-24, 448`, `app.manifest:3` |
| **Target / Compiler (`build.ps1`, `.csproj`)** | `.NET Framework 4.7.2`, `WinExe`, `AnyCPU`, `Prefer32Bit = false`, `Deterministic = true`, `/optimize+` via `Framework64\v4.0.30319\csc.exe` (fallback `Framework\...`) | `SystemToolkit.csproj:7-22`, `build.ps1:95-110` |
| **Dependencies** | Pure BCL (`System`, `System.Core`, `System.Drawing`, `System.Windows.Forms`, `System.Net.NetworkInformation`, `System.Security.Cryptography`, `Microsoft.Win32`) + Win32 `kernel32.dll!GetTickCount64` + Windows CLI (`reg`, `net`, `netsh`, `sc`, `powercfg`, `wmic`, `sfc`, `dism`, `chkdsk`, `powershell`, `winget`, `taskkill`, `shutdown`, `cmd`) | `SystemToolkit.cs:1-17, 1950` |
| **UAC / DPI** | `requireAdministrator` + `dpiAware = true`. `Program.Main()` relaunches via `runas`; declined UAC runs unelevated with red warning | `app.manifest:7,13`, `SystemToolkit.cs:31-71, 441-450` |
| **Automatic Failure Log** | Auto-appends any `AppendLog(..., Color.FromArgb(248, 113, 113))` message to `<BaseDirectory>\SystemToolkit_Failures.log` (fallback `%TEMP%\SystemToolkit_Failures.log`). Manual save writes Desktop `SystemToolkit_Failures_{yyyy-MM-dd_HHmmss}.log` | `SystemToolkit.cs:3343-3475` |

---

## 2. Architecture, UI Surface & Concurrency

- **Window (`MainForm`, `379-888`):** `1280x840` (`MinimumSize 1060x720`), light theme (`#F1F5F9` bg, `#2563EB` blue accent, `#DC2626` red accent).
- **Regions:**
  - `headerPanel` (`401-481`): 48×48 badge, title, bitness/admin subtitle, live `txtSearch` box (matches `Title`, `Description`, `Category`, or exact `Id`, `1068-1090`).
  - `categoryBar` (`484-528`): 7 filter buttons (`All`, `Power & Sleep`, `System & Users`, `Network & Firewall`, `Maintenance & Repair`, `Sharing & Printers`, `Region & Language`).
  - `batchBar` (`531-607`): `btnRunSelected`, `btnSelectAll` (`Select Visible`), `btnUnselectAll` (`Clear Selection`).
  - `queuePanel` (`Dock.Right`, `Width = 325`, `733-870`): Owner-drawn `lstJobQueue` (`AllowDrop = true`, `DragDropEffects.Move` reorder), `Up` / `Down` / `Remove` / `Clear` toolbar, and `btnQueueRun`.
  - `cardsContainer` (`Dock.Fill`, `873-880`): Dynamic `78px` action cards; checkbox syncs with `selectedQueue` (`1108-1227`).
  - `bottomPanel` (`610-730`): `lblStatus`, `btnAbortShutdown` (`shutdown /a`), `btnExportFailures`, `btnClearLog`, `btnExit`, `progressBar`, and `txtLog` (`#0F172A` bg, `Consolas 9.5pt`).
- **Busy Guard (`isBusy`, `116, 1231-1323`):** Blocks concurrent `RunSingleToolActionAsync` and `RunSelectedActionsBatchAsync` via `"Busy"` popup. Does **not** lock checkboxes, queue buttons, drag-and-drop, `btnAbortShutdown`, or `btnClearLog` mid-run.

---

## 3. Complete Technical Feature Specification (All 30 `ToolActionItem`s)

*(IDs registered in `InitializeActions()` `134-377`: `0`–`22` and `25`–`31`; IDs `23` and `24` do not exist.)*

### System & Users (9 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **0** | **System Info (Windows, Network, AnyDesk / TeamViewer ID)** *(non-selectable)* | `137-143, 1954-2278` | Reads 64-bit `HKLM\SOFTWARE\Microsoft\Windows NT\CurrentVersion` (`DisplayVersion`, `CurrentBuild`, `UBR`, `InstallDate`, maps build `>=22000` to Windows 11); `GetTickCount64` uptime; `NetworkInterface` IPv4/DHCP/MAC/Gateway/DNS; parses `ad.anynet.id=` from `%ProgramData%\AnyDesk`, `%AppData%\AnyDesk`, `Users\*\AppData\Roaming\AnyDesk`; reads TeamViewer `ClientID` from 64-bit & `WOW6432Node` HKLM; opens modal with Copy button. |
| **2** | **Create Admin User (admin-eplus)** | `154-159, 1365-1390, 3117-3202` | Modal inputs (default `admin-eplus` / `#2026#`) → `net user "<user>" "<pass>" /add` & `net localgroup administrators "<user>" /add`. Overwrites password if user exists; logs command with plaintext password. |
| **3** | **Create 'backup' Folders on Drives (D: - H:)** | `162-167, 1393-1429` | Checks `Directory.Exists("D:\\".."H:\\")`, creates `<drive>:\backup\`. |
| **6** | **Enable / Disable Windows Update Service** | `186-191, 1466-1494` | Dialog: Disable (`sc config wuauserv start= disabled` + `net stop wuauserv`) or Enable (`sc config wuauserv start= auto` + `net start wuauserv`). |
| **14** | **Disable UAC (User Account Control) Completely** | `250-255, 1770-1788` | Confirmation prompt → `reg.exe add "HKLM\SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System" /v EnableLUA /t REG_DWORD /d 0 /f` (requires reboot). |
| **22** | **Add Scan Exclusions (%USERPROFILE%\Downloads & Bconnect)** | `314-319, 1902-1944` | Adds `%USERPROFILE%\Downloads`, `PFx86\Bconnect`, and existing `<FixedDrive>\Bconnect` via `powershell.exe ... "Add-MpPreference -ExclusionPath '<folder>'"`. |
| **28** | **Remote Viewers Manager (Uninstall All & Install Chosen Set)** | `346-351, 2346-2909` | Modal with 8 installable tools + Supremo/AeroAdmin cleanup, `chkUninstallFirst` (`true`), `chkDeepClean` (`true`), VNC pre-password (1–8 chars, TightVNC MSI + UltraVNC `setpasswd.exe`/DES hex `ultravnc.ini`). Uninstalls via `sc stop`, `taskkill /F`, `winget uninstall`, registry uninstall strings, and `sc delete` + `Directory.Delete`. Installs via `winget install` with PowerShell download fallbacks (`AnyDesk`, `RustDesk`, `UltraViewer`, `TeamViewer`, `UltraVNC`, `TightVNC`). |
| **29** | **Reset AnyDesk ID (Generate Brand New Client ID)** | `354-359, 2912-3115` | Writes `%TEMP%\anydesk_reset_<guid>.ps1`: stops `AnyDesk` service, kills `AnyDesk*`, deletes `C:\ProgramData\AnyDesk\*.conf*`/`cache`, deletes `C:\Users\*\AppData\{Roaming,Local}\AnyDesk\*`, removes `ID` from `HKLM\SOFTWARE\{WOW6432Node\,}AnyDesk` and `HKCU\SOFTWARE\AnyDesk`, restarts service & GUI, polls `GetAnyDeskId()` up to 15s. |
| **31** | **Clear AnyDesk Configurations & Saved Profiles (Keep Installed)** | `371-376, 2654-2704` | `sc stop AnyDesk`, `taskkill /F /IM AnyDesk.exe`, deletes `%ProgramData%\AnyDesk`, `%AppData%\AnyDesk`, and `<UsersRoot>\*\AppData\Roaming\AnyDesk`, runs `sc start AnyDesk`. |

### Power & Sleep (4 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **1** | **Enable / Disable Hibernation** | `146-151, 1332-1362` | Queries `powercfg /a \| find "Hibernation"`. Disable (`powercfg /hibernate off` + `powercfg /change standby-timeout-ac 0`) or Enable (`powercfg /hibernate on`). |
| **7** | **Configure Sleep Timer (Never / 10m / 1h / 3h)** | `194-199, 1497-1529` | Sets `powercfg /change standby-timeout-ac <0\|10\|60\|180>` and `standby-timeout-dc <0\|10\|60\|180>`. |
| **26** | **High Performance Power Plan + Disable USB Selective Suspend** | `330-335, 2309-2332` | Activates `8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c` (duplicates if missing), sets USB selective suspend `0` on AC & DC (`2a737441-...` / `48e6b7a6-...`), re-applies `SCHEME_CURRENT`. |
| **27** | **Disable Windows Fast Startup** | `338-343, 2335-2343` | `reg.exe add "HKLM\SYSTEM\CurrentControlSet\Control\Session Manager\Power" /v HiberbootEnabled /t REG_DWORD /d 0 /f`. |

### Network & Firewall (3 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **4** | **Enable Firewall + Open Ports 1433-1434 (TCP/UDP)** | `170-175, 1432-1453` | `netsh advfirewall set allprofiles state on` + inbound allow rules `"SQL TCP 1433-1434"` & `"SQL UDP 1433-1434"` (`remoteip=any`). |
| **5** | **Disable Windows Firewall** | `178-183, 1456-1463` | `netsh advfirewall set allprofiles state off`. |
| **21** | **Reset Network Configuration (Winsock, TCP/IP, DNS)** | `306-311, 1873-1899` | `netsh winsock reset`, `netsh int ip reset`, `ipconfig /flushdns`; optional `shutdown /r /t 15` on Yes prompt. |

### Maintenance & Repair (6 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **8** | **Make System Restore Point Now** | `202-207, 1532-1558` | `wmic /Namespace:\\root\default Path SystemRestore Call Enable C:` + `CreateRestorePoint "<stamp>", 100, 7` (PS `Enable-ComputerRestore` / `Checkpoint-Computer` fallback). |
| **9** | **System Maintenance: SFC Scan (sfc /scannow)** | `210-215, 1561-1566` | `sfc.exe /scannow`. |
| **11** | **Clear Temp, Recent & Prefetch Folders** | `226-231, 1595-1607` | `cmd /c del` + `rd /s /q` + `md` on `C:\Windows\Temp` and `Path.GetTempPath()`, `del` on `<UserProfile>\RECENT\*.*` and `C:\Windows\Prefetch\*.*`. |
| **12** | **System Maintenance: DISM Scan (/RestoreHealth)** | `234-239, 1610-1615` | `dism.exe /online /cleanup-image /restorehealth`. |
| **13** | **System Maintenance: CHKDSK (Select Drive & /f or /f /r)** | `242-247, 1618-1767` | Modal selects ready drive + `/f` or `/f /r` → `cmd.exe /c echo y \| chkdsk <drive> <flags>`. |
| **30** | **Export Failed Operations Log (.log)** *(non-selectable)* | `362-368, 3404-3475` | Saves `failureRecords` via `SaveFileDialog` or opens existing `SystemToolkit_Failures.log` in Notepad. |

### Sharing & Printers (5 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **15** | **Enable Printer & Network Sharing (Password ON)** | `258-263, 1791-1800` | Enables Firewall groups `"File and Printer Sharing"` & `"Network Discovery"`; sets `everyoneincludesanonymous=0`, `restrictnullsessaccess=1`, `LimitBlankPasswordUse=1`, `net user guest /active:no`. |
| **16** | **Enable Printer & Network Sharing (Password OFF)** | `266-271, 1803-1812` | Enables Firewall groups; sets `everyoneincludesanonymous=1`, `restrictnullsessaccess=0`, `LimitBlankPasswordUse=0`, `net user guest /active:yes`. |
| **17** | **Fix Printer Sharing (Host / Server PC)** | `274-279, 1815-1830` | Sets `HKLM\System\CurrentControlSet\Control\Print\RpcAuthnLevelPrivacyEnabled=0` + restarts `spooler`. |
| **18** | **Fix Printer Sharing (Client PC)** | `282-287, 1833-1848` | Sets `HKLM\Software\Policies\Microsoft\Windows NT\Printers\PointAndPrint\RestrictDriverInstallationToAdministrators=0` + restarts `spooler`. |
| **25** | **Restart Print Spooler + Clear Stuck Print Queue** | `322-327, 2281-2306` | Prompts Yes/No → `net stop spooler` → `cmd /c del /q /f "%SystemRoot%\System32\spool\PRINTERS\*.*"` → `net start spooler`. |

### Region & Language (3 items)
| ID | Title | Lines | Exact Commands / APIs / Side Effects |
| :--- | :--- | :--- | :--- |
| **10** | **Set Regional Settings to ePlus** | `218-223, 1569-1592` | Writes 10 values in `HKCU\Control Panel\International` (`sShortDate=dd/MM/yyyy`, `sLongDate=dd/MM/yyyy`, `sShortTime=hh:mm:ss tt`, `sTimeFormat=hh:mm:ss tt`, `s2359=PM`, `s1159=AM`, `LocaleName=en-US`, `sNativeDigits=0123456789`, `NumShape=1`, `iNegNumber=1`). |
| **19** | **Set System Language to EN (US) & AR (Egypt)** | `290-295, 1851-1860` | `powershell.exe -NoProfile -Command "$LanguageList = New-WinUserLanguageList en-US; $LanguageList.Add('ar-EG'); Set-WinUserLanguageList $LanguageList -Force"`. |
| **20** | **Set Keyboard Layout to EN (US) & AR (Egypt)** | `298-303, 1863-1870` | Deletes `HKCU\Keyboard Layout\Preload`, re-adds `"1"="00000409"`, `"2"="00000c01"`. |

---

## 4. QA Testing & Bug-Hunting Checklist

1. **Failure Tracking Audit:** Run an operation that fails via **stdout** (e.g., `sc config` unelevated, `reg` error, `dism` error) vs `[28]`/`[31]` when AnyDesk isn't running → verify false positives/false negatives in `SystemToolkit_Failures.log`.
2. **Batch Queue Race & Drag-Drop:** Queue 4 tasks, click `Run Queue in Order`, and during step 1 drag-drop items, click `Clear`, or uncheck cards; also drag an item *downward* (`index 0` → `index 2`) vs *upward* (`index 2` → `index 0`) to check off-by-one placement.
3. **Operation `[11]` (Clear Temp) ACL & Path Test:** Run `[11]` and check `icacls C:\Windows\Temp` before/after + verify whether actual `%APPDATA%\Microsoft\Windows\Recent` was cleared or untouched.
4. **Operation `[28]` Fallbacks & Plaintext Passwords:** Force `winget` failure for UltraVNC, RealVNC, and TightVNC (with VNC password containing spaces/`&`), and inspect `txtLog` for leaked `[2]` admin / `[28]` VNC passwords.
5. **Operation `[2]` Partial Failure:** Run `[2]` with a password violating local complexity policy on an already-existing `admin-eplus` account → check whether it falsely reports success (`code1 == 0 || code2 == 0`).
6. **Heavy Search GDI Stress:** Rapidly type/backspace in `txtSearch` and scroll `lstJobQueue` while watching GDI Objects count in Task Manager.

---

## 5. Static Code Audit — Prioritized Suspect Bugs

### P1 (High Impact)
1. **Broken UltraVNC Fallback URL & PowerShell Quoting (`SystemToolkit.cs:2842, 2897`):**
   - `$arch_Setup` in `...UltraVNC_1_4_3_6_$arch_Setup.exe` resolves as undefined PowerShell variable (`UltraVNC_1_4_3_6_.exe` 404). `fallbackPsScript` embedded inside `-Command "..."` breaks on unescaped `"` in TightVNC/UltraVNC scripts.
2. **`RealVNC` / `Chrome Remote Desktop` Empty Fallback Reports False Success (`2849-2856, 2897-2904`):**
   - When `winget` fails, `powershell.exe -Command ""` exits `0` and logs `"installed successfully via direct silent installer."`
3. **`curl.exe` + `$ErrorActionPreference = 'Stop'` Skips `WebClient` Fallback (`2797, 2804-2805, 2812, 2819-2820, 2839, 2845-2846`):**
   - On older Windows lacking `curl.exe`, a terminating `CommandNotFoundException` aborts before reaching `WebClient.DownloadFile`.
4. **Destructive `C:\Windows\Temp` Recreate & Wrong `RECENT` Path (`1598-1604`):**
   - `[11]` runs `rd /s /q "C:\Windows\Temp" & md "C:\Windows\Temp"`, wiping Windows' special NTFS ACLs and breaking concurrent temp files (including `[29]` temp `.ps1` if queued nearby). Also targets `<UserProfile>\RECENT` junction instead of `SpecialFolder.Recent`.
5. **Plaintext Passwords Logged to `txtLog` (`1378, 2749, 2876, 2894, 2897, 3265`):**
   - `RunProcessAsync` prints `> {fileName} {arguments}` verbatim, exposing `[2]` admin passwords and `[28]` TightVNC/UltraVNC passwords despite masking them elsewhere.
6. **Inaccurate Failure Tracking & `BeginInvoke` Race (`1240-1250, 1299-1306, 3283-3298, 3343-3346`):**
   - Only `Color.FromArgb(248, 113, 113)` (stderr) is recorded in `failureRecords`; stdout errors (`sc`, `netsh`, `reg`, `dism`, `sfc`, `chkdsk`, `winget`) are missed, while benign `sc stop` / `taskkill` stderr on stopped services logs false failures. Async `BeginInvoke` can also deliver stderr after `currentRunningAction` advances to the next queued item.

### P2 (Medium Impact)
7. **Queue / Card Controls Mutable While `isBusy == true` (`561-593, 766-849, 1166-1182, 1273`):**
   - Users can mutate `selectedQueue`, clear logs, or click `Abort Restart` during a running batch.
8. **Drag-and-Drop Downward Index Shift (`1039-1066`):**
   - Removing `oldIndex` before inserting at `targetIndex` shifts targets by `-1` when dragging downward (`oldIndex < targetIndex`), and `DragOver` accepts non-queue drags.
9. **32-bit OS Edge Cases (`2784-2785, 2800, 2827, 2841, 2861, 2990`):**
   - AnyDesk fallback fails on 32-bit OS (`Join-Path $null 'AnyDesk'`); TeamViewer & RustDesk hardcode x64; `[29]` hardcodes `C:\Users` instead of resolving `UserProfile` root.
10. **`[2]` Admin User Checks `code1 == 0 || code2 == 0` (`1381`) & Unescaped Quotes (`1378, 1933, 2893-2894`):**
    - Reports success even if `net user /add` failed; quotes break on `"` in `[2]` password, `'` in `[22]` `%USERPROFILE%`, or spaces/`$` in TightVNC `VALUE_OF_PASSWORD`.
11. **Blind `/i` → `/X` Replacement (`2606`) & `echo y | chkdsk` Locale Break (`1631`):**
    - `UninstallAllRemoteToolsToolkitAsync` replaces `/i` across the entire uninstall string; `[13]` `echo y` fails on non-English Windows.

### P3 (Low Impact / Hygiene)
12. **GDI `Font` & Control Leaks (`1007, 1011, 1095, 1136-1187`):** `RenderActionCards` doesn't dispose cleared cards/fonts; `LstJobQueue_DrawItem` leaks `new Font(...)` on every repaint.
13. **Parent Width Before Right-Anchor (`401-481, 610-730`):** `headerPanel` & `bottomPanel` omit explicit initial `Width` before adding `AnchorStyles.Right` controls.
14. **OEM Encoding, Missing `WM_SETTINGCHANGE`, Count Mismatch (`448, 1328, 1571-1591, 3278`):** Console output uses `Encoding.Default`; `[10]` doesn't broadcast `WM_SETTINGCHANGE`; header says `"31"` vs 30 actual items.
