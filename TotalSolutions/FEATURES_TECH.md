# TotalSolutions Suite v1.2 — Technical Feature & QA Specification

> **Purpose:** Developer / QA technical reference covering the unified suite shell, all 3 embedded modules, exact parity/drift vs standalone tools, and prioritized bug suspects.  
> **Source Files Audited:** `Program.cs` (183 lines), `MainForm.cs` (327 lines), `ModuleSystemToolkit.cs` (558 lines), `ModuleRemoteViewers.cs` (496 lines), `ModuleNetworkPrinters.cs` (292 lines), `build.ps1` (88 lines), `app.manifest` (16 lines).

---

## 1. Overview, Build & Runtime Specs

| Property | Value / Detail | Source |
| :--- | :--- | :--- |
| **Product / Title** | `TotalSolutions` — `Total Solutions Suite v1.2` | `Program.cs:12-15`, `MainForm.cs:58` |
| **Assembly / File Version** | `1.2.0.0` (`app.manifest` identity declares `1.0.0.0`) | `Program.cs:16-17`, `app.manifest:3` |
| **Target / Compiler (`build.ps1`)** | `.NET Framework 4.x` via `Framework64\v4.0.30319\csc.exe` (fallback `Framework\...`), `/target:winexe /platform:anycpu /optimize+` compiling `*.cs` in `TotalSolutions\` | `build.ps1:66-81` |
| **Build Outputs (`build.ps1`)** | Generates 4-frame `app.ico` (`16, 32, 48, 256`), compiles `TotalSolutions.exe`, copies to `..\TotalSolutions.exe` | `build.ps1:6-64, 87` |
| **UAC / DPI / Crash Handling** | `requireAdministrator` + `dpiAware = true`. `Program.Main()` relaunches via `runas` (swallows cancel exception). **No global `ThreadException` / `UnhandledException` handlers registered.** | `app.manifest:7,13`, `Program.cs:26-58` |
| **Shared Crypto Helper** | `CryptoHelper.ComputeVncDesHex(password)`: VNC DES-ECB (`0xE8, 0x4A, 0xD6, 0x60, 0xC4, 0x72, 0x1A, 0xE0`), 8-byte null-padded ASCII, 16-char uppercase hex | `Program.cs:158-182` |
| **Auto-Export Log Path** | `<exeDir>\Logs\TotalSolutions_{opTag}_{yyyy-MM-dd_HH-mm-ss}.log` (UTF-8, enabled by `chkAutoExport`, default `true`) | `MainForm.cs:99, 244-271` |

---

## 2. Suite Shell Architecture (`MainForm.cs`) & `ISuiteHost`

- **Window (`56-163`):** `1240x840` (`MinimumSize 1020x700`), title `"Total Solutions Suite v1.2 ({64|32}-bit Mode)"`.
- **3 Themes (`ThemePalette`, `Program.cs:61-142`, `MainForm.cs:71-75, 188-216`):**
  1. `0` — **Warm Paper & Sage** (`IsDark = false`, default)
  2. `1` — **Nord Frost Dark** (`IsDark = true`)
  3. `2` — **Soft Slate Mist** (`IsDark = false`)
- **3-Tab Navigation (`88-92, 165-186`):** `1. System Toolkit & Queue` (`ModuleSystemToolkit`), `2. Remote Viewers Pro` (`ModuleRemoteViewers`), `3. Shared Printers & Network` (`ModuleNetworkPrinters`).
- **Docked Bottom Console (`95-133`):** `lblStatus`, `chkAutoExport`, `btnExportLog` (`ManualExport`), `btnAbortRestart` (`shutdown.exe /a`), `btnClearLog`, `progressBar`, `txtLog` (`RichTextBox`, `Consolas 9.25pt`).
- **`ISuiteHost` Shared Services (`MainForm.cs:46-47, 219-325`):**
  - `IsBusy` (shared bool across all 3 tabs)
  - `RunProcessAsync(file, args, silent = false, timeoutMs = 300000)` — streams stdout/stderr via async events, `WaitForExit(timeoutMs)`.
  - `RunProcessCaptureAsync(file, args, timeoutMs = 30000)` — synchronous `StandardOutput.ReadToEnd()` then `StandardError.ReadToEnd()`.
  - `SetRegDword(root, subKeyPath, name, value)` — `CreateSubKey` + `DWord`.

---

## 3. Complete Module Inventory

### A. Module 1 — `ModuleSystemToolkit.cs` (19 Actions, `81-104`)
- **UI (`97-225, 264-400`):** 6 category buttons (`All`, `System & Users`, `Power & Sleep`, `Network & Firewall`, `Maintenance & Repair`, `Region & Language`), live `txtSearch` (Title/Description), `Select Visible`, `Clear`, right-hand Drag-and-Drop `lstJobQueue` (`320px`) with `Up`/`Down`/`Remove`/`Clear`/`Run Queue in Order`.
- **Actions:**
  - `[1]` *System Info (OS, Network, Adapters)* (non-selectable, `403-416`): Logs `MachineName`, `UserName`, `OSVersion`, active IPv4 adapters.
  - `[2]` *Add Known Exclusions (Windows Security & Symantec SEP)* (`418-491`): Excludes `%USERPROFILE%\Downloads` + `B.Connect` / `Bconnect` / `B-connect` across `PF`, `PFx86`, and ready `Fixed` drives via `Add-MpPreference` + SEP `HKLM\SOFTWARE\{WOW6432Node\,}Symantec\Symantec Endpoint Protection\AV\Exclusions\ScanningEngines\Directory\Admin`.
  - `[3]` *Create 'backup' Folders on Drives (D: - H:)* (`493-506`).
  - `[4]` *Disable UAC* (`72`): `EnableLUA = 0`.
  - `[5]` *Disable Windows Update Service* (`73`): `sc stop wuauserv` + `sc config wuauserv start= disabled`.
  - `[6]` *Enable Windows Update Service* (`74`): `sc config wuauserv start= auto` + `sc start wuauserv`.
  - `[7]` *Disable Hibernation & Set AC Sleep to Never* (`76`): `powercfg /h off` + `/change standby-timeout-ac 0`.
  - `[8]` *High Performance Power Plan + Disable USB Suspend* (`77`): `powercfg /setactive 8c5e7fda-...`, `setacvalueindex ... 0`, `setactive SCHEME_CURRENT`.
  - `[9]` *Disable Windows Fast Startup* (`78`): `HiberbootEnabled = 0`.
  - `[10]` *Enable Firewall + Open SQL Ports 1433-1434 (TCP/UDP)* (`80, 508-513`).
  - `[11]` *Disable Windows Firewall (All Profiles)* (`81`).
  - `[12]` *Clear Temp, Recent & Prefetch Folders* (`83, 515-526`): Top-level `Directory.GetFiles` delete on `%TEMP%`, `C:\Windows\Temp`, `C:\Windows\Prefetch` *(skips `Recent`!)*.
  - `[13]` *Make System Restore Point Now* (`84`): PS `Enable-ComputerRestore` + `Checkpoint-Computer -Description 'TotalSolutions_RestorePoint'`.
  - `[14]` *SFC Scan* (`85`): `sfc.exe /scannow`.
  - `[15]` *DISM Scan* (`86`): `dism.exe /Online /Cleanup-Image /RestoreHealth`.
  - `[16]` *Set Regional Settings (dd/MM/yyyy, en-US)* (`88, 528-541`): Sets `sShortDate`, `sTimeFormat`, `LocaleName` in `HKCU\Control Panel\International`.
  - `[17]` *Set Keyboard Layout to EN (US) & AR (Egypt)* (`89, 543-556`): Clears `HKCU\Keyboard Layout\Preload`, writes `"1"="00000409"`, `"2"="00000c01"`.
  - `[18]` *Enable / Restore Microsoft Store (Win 10 & 11)*: Clears `RemoveWindowsStore`/`DisableStoreApps` policies (`HKLM`/`HKCU`), starts `InstallService`/`ClipSVC`/`AppXSvc`/`LicenseManager`/`BITS`/`wuauserv`, re-registers `Microsoft.WindowsStore` & `Microsoft.StorePurchaseApp`, and runs `wsreset.exe -i` if Store is missing.
  - `[19]` *Enable / Restore Microsoft Defender & Security UI (Win 10 & 11)*: Clears Defender disable policies (`DisableAntiSpyware`, `DisableRealtimeMonitoring`, etc.), checks `MsMpEng.exe` and attempts `DISM /Enable-Feature /FeatureName:Windows-Defender` if missing, configures/starts `SecurityHealthService`/`wscsvc`/`mpssvc`/`WinDefend`/`WdNisSvc`, enables Real-Time Protection, repairs/re-registers `Microsoft.SecHealthUI`, and logs `Get-MpComputerStatus`.

### B. Module 2 — `ModuleRemoteViewers.cs` (8 Tools)
- **Tools (`61-189`):** `AnyDesk` (default), `RustDesk` (default), `TeamViewer`, `UltraViewer`, `TightVNC`, `UltraVNC`, `RealVNC Viewer` (winget only), `Chrome Remote Desktop` (winget only).
- **Controls & Flows (`191-494`):** `Uninstall All & Install Chosen`, `Uninstall All Only`, `Install Chosen Only`, `Clear AnyDesk Config`, `Refresh`, `chkDeepClean` (`true`), `chkSetVncPassword` + `btnSetVncPassword` (1–8 chars).
- **Uninstall (`397-413`):** `sc stop`, `taskkill /F /IM`, `winget uninstall`, plus Deep Clean (`sc delete` + `Directory.Delete`).
- **Install (`415-443`):** `winget install` → PowerShell fallback (`FallbackInstallPs`) → VNC password (`TightVNC` MSI properties / `UltraVNC` `setpasswd.exe` or `ultravnc.ini` DES hex + `uvnc_service` restart).
- **AnyDesk Config Cleanup (`467-494`):** Stops `AnyDesk`, kills `AnyDesk.exe`, deletes `%ProgramData%\AnyDesk`, `%AppData%\AnyDesk`, and `<UsersRoot>\*\AppData\Roaming\AnyDesk`, starts `AnyDesk`.

### C. Module 3 — `ModuleNetworkPrinters.cs`
- **Discovery / Connect / Default (`51-89, 156-204`):** `txtHost` (`"192.168.1."`), optional `txtUser`/`txtPass`, `chkSaveCreds` → `cmdkey` + `net use IPC$` + `net view \\host /all` (`" Print "` filter) → `rundll32 printui.dll,PrintUIEntry /in /n` (+ `/y /n` for Set Default) + `control printers`.
- **Fixes (`90-108, 206-275`):** Client & SMB fix (9 registry keys? Actually 8 registry writes: omits `EnableSecuritySignature=0`, plus PS `Set-SmbClientConfiguration`/`Set-SmbServerConfiguration`, firewall groups, 6 services, spooler restart); Host fix (3 registry keys, PS `Set-SmbServerConfiguration`, 6 services, spooler restart — omits firewall groups); Restart Spooler + Clear Queue (`SpecialFolder.System\spool\PRINTERS`).
- **Network Reset (`110-124, 277-290`):** `chkWinsock`, `chkTcpIp`, `chkDns` → `netsh winsock reset`, `netsh int ip reset`, `ipconfig /flushdns`.

---

## 4. Parity & Drift vs Standalone Tools

| Area | Present in Standalone, Missing / Reduced in `TotalSolutions` | Added / Changed in `TotalSolutions` |
| :--- | :--- | :--- |
| **SystemToolkit** (`SystemToolkit.cs` v2.1 vs `ModuleSystemToolkit.cs`) | Missing: `[1]` Interactive Hibernation modal, `[2]` Create Admin User (`admin-eplus`), `[7]` Sleep Timer modal, `[13]` CHKDSK modal, `[15]`/`[16]` Sharing Password ON/OFF, `[19]` System Language PS, `[29]` Reset AnyDesk ID, `[30]` Failure tracking (`SystemToolkit_Failures.log`).<br>Reduced: `[1]` Info prints IPv4 only to log (no modal/AnyDesk ID/TeamViewer ID); `[8]` omits `/duplicatescheme` & DC USB suspend; `[12]` omits `Recent` & subdirectories; `[16]` sets 3 keys vs 10; `[4]` UAC has no confirmation prompt; search skips Category & ID. | Added: `[2]` expands to `B.Connect`/`Bconnect`/`B-connect` + Symantec SEP registry exclusions; unified 3-theme shell + auto-exported `.log`. |
| **RemoteViewersTool** (`RemoteViewersTool.cs` v2.1 vs `ModuleRemoteViewers.cs`) | Missing: 9th entry `Supremo / AeroAdmin (Cleanup)`, **registry-based uninstaller pass** (`FindUninstallStrings` — only `winget uninstall` runs!), confirmation dialogs, `Recommended` / `Select All` / `Clear` buttons, `SetButtonsEnabled(false)` / `"Busy"` popup, extra process/dir cleanup (`tv_w32`, `tv_x64`, `LocalAppData\TeamViewer`, `PFx86\UltraVNC`, `vncserverui`, `remoting_desktop`). | Fallback PS drops `WebClient` backup if `curl.exe` fails and drops fallback failure logging; `ApplyUltraVncPasswordAsync` appends `passwd=` at EOF in UTF-8 rather than ASCII under `[ultravnc]`. |
| **NetworkResetTool** (`NetworkResetTool.cs` v2.3 vs `ModuleNetworkPrinters.cs`) | Missing: Individual `Run Step 1/2/3` buttons, Auto-Restart checkbox + delay + countdown timer, invalid-input popups, `EnableSecuritySignature=0` in Client Fix, Firewall enable commands in Host Fix, verbose `Discover`/`Connect` exit-code/raw-output logging. | Added: Auto-exported timestamped `.log` via `ISuiteHost`. |

---

## 5. Static Code Audit — Prioritized Suspect Bugs

### P1 (High Impact)
1. **Unhandled `async void` Exceptions Crash Entire Suite (`ModuleRemoteViewers.cs:385-443, 467-494`, `ModuleNetworkPrinters.cs:156-290`, `Program.cs`):**
   - Workflow methods in Modules 2 & 3 have `try/finally` with **no `catch`**, and `Program.cs` has no `Application.ThreadException` handler. Any `IOException` (e.g., locked `ultravnc.ini`) or `UnauthorizedAccessException` crashes the app immediately.
2. **PowerShell Quoting & UltraVNC `$arch_Setup` Bug (`ModuleRemoteViewers.cs:142, 144, 159, 433`):**
   - `$arch_Setup` produces `UltraVNC_1_4_3_6_.exe` (404). Literal `\"` inside TightVNC/UltraVNC scripts prematurely closes `-Command "..."`.
3. **Unescaped `cmd.exe` / CLI Arguments (`ModuleRemoteViewers.cs:425, 432, 453`, `ModuleNetworkPrinters.cs:173-174`):**
   - `cmdkey /add:{0} /user:{1} /pass:{2}` is unquoted; `winget --override` / `VALUE_OF_PASSWORD=` / `setpasswd.exe` / `net use` break on spaces, `"`, or cmd metacharacters (`& | > < ^ %`).
4. **Synchronous Pipe Deadlock in `RunProcessCaptureAsync` (`MainForm.cs:297-315`):**
   - `StandardOutput.ReadToEnd()` before `StandardError.ReadToEnd()` and before `WaitForExit` deadlocks if stderr exceeds ~4 KB.
5. **Live Mutation Race on `selectedQueue` During `RunQueueAsync` (`ModuleSystemToolkit.cs:154-162, 284-291, 381-400`):**
   - `RunQueueAsync` iterates `selectedQueue` live without cloning or disabling UI controls; clicking `Clear`, `Remove`, `Up`, `Down`, or checkboxes mid-run causes `ArgumentOutOfRangeException` or skipped tasks.

### P2 (Medium Impact)
6. **Silent `IsBusy` Lockout Across Tabs & Unguarded Console Actions (`MainForm.cs:46, 106, 109`):**
   - Switching tabs while busy makes buttons silently ignore clicks with no toast/popup; `Abort Restart` and `Clear Log` ignore `IsBusy` (clearing `currentRunLog` mid-run corrupts auto-exported logs).
7. **Orphaned Processes & Lost Output on `RunProcessAsync` (`MainForm.cs:273-295`):**
   - Timeout never calls `p.Kill()`; `WaitForExit(timeoutMs)` can return before async `OutputDataReceived` events flush.
8. **Missing Registry Uninstaller in Module 2 (`ModuleRemoteViewers.cs:397-413`):**
   - Only `winget uninstall` runs, so MSI/EXE installs not tracked by `winget` are skipped before Deep Clean deletes their folders (leaving orphaned Programs & Features entries).
9. **GDI / Control Leaks & Double Rendering (`ModuleSystemToolkit.cs:113, 235-262, 273-308, 351-364`):**
   - `LstJobQueue_DrawItem` leaks 4 `Font`s per item per paint; `RenderActionCards` doesn't dispose cleared cards/fonts and renders twice per category click.
10. **Theme Glitches (`MainForm.cs:72`, `ModuleRemoteViewers.cs:284, 320-328`):**
    - `ModuleRemoteViewers` card left accent bars stay stuck on initial `"Warm Paper & Sage"` color after switching themes; `cmbTheme` never updates colors.

### P3 (Low Impact / Hygiene)
11. **Misleading Action `[12]` & `[2]` (`ModuleSystemToolkit.cs:83, 427-448, 515-526`):** `[12]` claims `"Clear Temp, Recent & Prefetch"` but never touches `Recent` or subdirectories; `[2]` adds non-existent `B.Connect` paths and always logs `[OK]` regardless of `Add-MpPreference` exit code.
12. **Swallowed Exceptions (`Program.cs:39`, `MainForm.cs:270`, `ModuleRemoteViewers.cs:410, 487-489`, `ModuleNetworkPrinters.cs:83, 269`):** Even manual `"Export Log"` failures are silently swallowed.
13. **Minor UI / Thread / Manifest Issues (`MainForm.cs:221, 227, 285`, `ModuleRemoteViewers.cs:352-356`, `ModuleNetworkPrinters.cs:57-66, 160, 193`, `app.manifest:3`):** `SetStatus`/`SetProgress` skip `IsDisposed` checks; `AppendLog` reads `currentTheme` from background thread; `ShowVncPasswordDialog` omits `DialogResult.OK` / `CancelButton`; Printer inputs lack right-anchor & validation popups; `app.manifest` says `1.0.0.0` vs `1.2.0.0`.
