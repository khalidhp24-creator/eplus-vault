# RemoteViewersTool Pro v2.1 — Technical Feature & QA Specification

> **Purpose:** Developer / QA technical reference for testing, verifying system side effects, and hunting bugs prior to drafting end-user documentation.  
> **Source Files Audited:** `RemoteViewersTool.cs` (1,548 lines), `build.ps1` (115 lines), `app.manifest` (16 lines).  
> **Workspace Artifacts Observed:** `Logs\` directory, `service.conf.lock` (0 bytes), `system.conf.lock` (0 bytes).

---

## 1. Overview, Build & Runtime Specs

| Property | Value / Detail | Source |
| :--- | :--- | :--- |
| **Product / Title** | `RemoteViewersTool Pro` — `ePlus Remote Viewers Manager Pro v2.1` | `RemoteViewersTool.cs:15-18` |
| **Assembly / File Version** | `2.1.0.0` (Note: exported log header still prints `v2.0`; `app.manifest` says `1.0.0.0`) | `RemoteViewersTool.cs:19-20, 1522`, `app.manifest:3` |
| **Target / Compiler (`build.ps1`)** | `.NET Framework 4.x` via `Framework64\v4.0.30319\csc.exe` (fallback `Framework\...`), `/target:winexe /platform:anycpu /optimize+` | `build.ps1:88-103` |
| **Build Outputs (`build.ps1`)** | Generates 4-frame `app.ico` (`16, 32, 48, 256`), compiles `RemoteViewersTool.exe`, copies to `..\RemoteViewersToolPro.exe` and `..\RemoteViewersTool.exe` | `build.ps1:4-86, 109-114` |
| **Dependencies** | Pure .NET BCL (`System`, `System.Core`, `System.Drawing`, `System.Windows.Forms`, `System.Security.Cryptography`, `Microsoft.Win32`) + runtime CLI `sc.exe`, `taskkill.exe`, `cmd.exe`, `winget`, `powershell.exe`, `curl.exe`, `msiexec.exe`, `setpasswd.exe` | `RemoteViewersTool.cs:1-13` |
| **UAC / DPI** | `requireAdministrator` + `dpiAware = true`. `Program.Main()` relaunches via `runas`; cancelled UAC swallows error and runs standard user with red warning label | `app.manifest:7,13`, `RemoteViewersTool.cs:27-67, 335-340` |
| **Auto-Export Log Path** | `<exeDir>\Logs\RemoteViewersPro_{OpName}_{yyyy-MM-dd_HH-mm-ss}.log` (`ManualExport`, `UninstallAndInstall`, `UninstallAll`, `InstallChosen`, `ClearAnyDeskConfig`) | `RemoteViewersTool.cs:603, 895, 1002, 1507-1546` |

---

## 2. Architecture, UI Surface & Concurrency

- **Window (`RemoteViewersForm`, `300-662`):** `950x770` (`MinimumSize 840x640`), `CenterScreen`, `Segoe UI 9.25pt`.
- **Layout:**
  - `headerPanel` (`Dock.Top`, `72px`): Title + Admin/Standard User status (`317-346`).
  - `actionBar` (`Dock.Top`, `52px`): 5 primary buttons (`Uninstall All & Install Chosen`, `Uninstall All Only`, `Install Chosen Only`, `Clear AnyDesk Config`, `Refresh`, `349-432`).
  - `optionsBar` (`Dock.Top`, `68px`): `chkDeepClean` (default `true`), `chkAutoExportLog` (default `true`), `chkSetVncPassword` (default `false`), `btnSetVncPassword`, and selection presets (`Recommended`, `Select All`, `Clear`, `435-568`).
  - `toolsContainer` (`Dock.Fill`, `AutoScroll`): 9 `RemoteToolDef` cards (`56px` height, `62px` stride, `647-748`).
  - `bottomPanel` (`Dock.Bottom`, `205px`): `lblStatus`, `btnExportLog`, `btnClearLog`, `progressBar`, `txtLog` (`#0F172A` bg, `Consolas 9.25pt`, `571-644`).
- **Busy Guard (`isBusy`, `115`, `SetButtonsEnabled()`, `905-912`):**
  - `ExecuteWorkflowAsync` and `ClearAnyDeskConfigOnlyAsync` guard `if (isBusy) return;`, set `isBusy = true` inside `try/finally`, and disable the 5 `actionBar` buttons.
  - Note: `optionsBar` checkboxes, `btnSetVncPassword`, tool checkboxes, `btnClearLog`, `btnExportLog`, and window `FormClosing` remain active during `isBusy`.

---

## 3. Complete Technical Feature Specification

### A. Supported Remote Viewers (`InitializeTools`, `125-298`)

| # | Tool Name | Winget ID | Registry Keywords | Processes (`taskkill /IM`) | Services (`sc`) | Leftover Dirs (Deep Clean) | Fallback Installer (`FallbackInstallPs`) | Default |
| :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- | :--- |
| 1 | **AnyDesk** (`133-152`) | `AnyDesk.AnyDesk` | `AnyDesk` | `AnyDesk` | `AnyDesk` | `PFx86\AnyDesk`, `PF\AnyDesk`, `PD\AnyDesk`, `AppData\AnyDesk` | `https://download.anydesk.com/AnyDesk.exe` → `--install $dir --start-with-win --create-shortcuts --create-desktop-icon --silent` | `true` |
| 2 | **RustDesk** (`154-176`) | `RustDesk.RustDesk` | `RustDesk` | `rustdesk` | `RustDesk` | `PF\RustDesk`, `PFx86\RustDesk`, `AppData\RustDesk` | GitHub API `rustdesk/rustdesk/releases/latest` (`x86_64\.exe$` non-sciter) via `curl.exe` / `WebClient` → `--silent-install` | `true` |
| 3 | **TeamViewer** (`178-194`) | `TeamViewer.TeamViewer` | `TeamViewer` | `TeamViewer`, `TeamViewer_Service`, `tv_w32`, `tv_x64` | `TeamViewer` | `PF\TeamViewer`, `PFx86\TeamViewer`, `AppData\TeamViewer`, `LocalAppData\TeamViewer` | `https://download.teamviewer.com/download/TeamViewer_Setup_x64.exe` → `/S` | `false` |
| 4 | **UltraViewer** (`196-217`) | `UltraViewer.UltraViewer` | `UltraViewer` | `UltraViewer_Desktop`, `UltraViewer_Service` | `UltraViewerService` | `PFx86\UltraViewer`, `PF\UltraViewer`, `AppData\UltraViewer` | Scrapes `ultraviewer.net/en/download.html` (fallback `6.6_en.exe`) via `curl.exe` / `WebClient` → `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` | `false` |
| 5 | **TightVNC** (`219-236`) | `GlavSoft.TightVNC` | `TightVNC` | `tvnserver`, `tvnviewer` | `tvnserver` | `PF\TightVNC`, `PFx86\TightVNC` | `tightvnc.com/download/2.8.84/tightvnc-2.8.84-gpl-setup-$arch.msi` (`64bit`/`32bit`) → `msiexec.exe /i ... /quiet /norestart` | `false` |
| 6 | **UltraVNC** (`238-258`) | `uvncbvba.UltraVNC` | `UltraVNC` | `winvnc`, `vncviewer` | `uvnc_service` | `PF\uvnc bvba`, `PFx86\uvnc bvba`, `PF\UltraVNC`, `PFx86\UltraVNC` | `uvnc.com/.../UltraVNC_1_4_3_6_$arch_Setup.exe` (`X64`/`X86`) via `curl.exe` / `WebClient` → `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` | `false` |
| 7 | **RealVNC Viewer** (`260-271`) | `RealVNC.VNCViewer` | `VNC Viewer`, `VNC Server`, `RealVNC` | `vncviewer`, `vncserver`, `vncserverui` | `vncserver` | `PF\RealVNC`, `PFx86\RealVNC` | *(None — winget only)* | `false` |
| 8 | **Chrome Remote Desktop** (`273-284`) | `Google.ChromeRemoteDesktopHost` | `Chrome Remote Desktop` | `remoting_host`, `remoting_desktop` | `chromoting` | `PFx86\Google\Chrome Remote Desktop` | *(None — winget only)* | `false` |
| 9 | **Supremo / AeroAdmin (Cleanup)** (`286-297`) | `""` | `Supremo`, `AeroAdmin` | `Supremo`, `SupremoService`, `AeroAdmin` | `SupremoService`, `AeroAdminService` | `PFx86\Supremo`, `PD\Supremo`, `PD\AeroAdmin` | *(Cleanup-only; checkbox disabled)* | `false` |

### B. Core Functional Flows

- **Detection (`RefreshDetection`, `750-825`):** Queries `DisplayName` under `HKLM` & `HKCU` (`SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall` and `WOW6432Node\...\Uninstall`) for case-insensitive substring match against `RegistryKeywords`, OR checks `LeftoverDirs` for top-level `*.exe` files.
- **Uninstall (`UninstallAllRemoteToolsAsync`, `1011-1166`):**
  1. `sc.exe stop "<svc>"` & `taskkill.exe /F /IM "<proc>.exe"` across all 9 tools.
  2. `cmd.exe /c winget uninstall --id <WingetId> -e --silent --accept-source-agreements` for tools 1–8.
  3. Registry uninstall pass (`QuietUninstallString` preferred, else `UninstallString`): rewrites `/I`/`/i` to `/X` + `/qn /norestart` for `msiexec`, adds `--silent --remove` for `anydesk`, `/VERYSILENT /SUPPRESSMSGBOXES /NORESTART` for `unins`, or `/S` fallback, executed via `cmd.exe /c`.
  4. If `chkDeepClean.Checked`: `sc.exe delete "<svc>"` and `Directory.Delete(dir, true)` on all `LeftoverDirs`.
- **Install (`InstallToolAsync`, `1377-1426`):**
  1. Runs `cmd.exe /c winget install --id <WingetId> -e --silent --accept-source-agreements --accept-package-agreements`.
  2. If exit code `!= 0` and `FallbackInstallPs` non-empty, executes `powershell.exe -NoProfile -ExecutionPolicy Bypass -Command "<psScript>"`.
- **VNC Password (`1177-1375`):**
  - `ShowVncPasswordDialog`: 1–8 chars (`MaxLength = 8`).
  - **TightVNC:** Injects `SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=...` into winget `--override` (`1388`) or fallback MSI `ArgumentList` (`1408-1410`).
  - **UltraVNC (`ApplyUltraVncPasswordAsync`):** Checks `PF`/`PFx86` `uvnc bvba\UltraVNC` & `UltraVNC`. Runs `setpasswd.exe <password>` if present; otherwise writes `passwd=<encHex>` under `[ultravnc]` in `ultravnc.ini` using VNC RFB DES key `{0xE8, 0x4A, 0xD6, 0x60, 0xC4, 0x72, 0x1A, 0xE0}` (`DESCryptoServiceProvider`, ECB, no padding), then restarts `uvnc_service`.
- **Clear AnyDesk Config (`ClearAnyDeskConfigOnlyAsync`, `914-1009`):** Stops `AnyDesk` service, kills `AnyDesk.exe`, deletes `%ProgramData%\AnyDesk`, `%AppData%\AnyDesk`, and `<UsersRoot>\*\AppData\Roaming\AnyDesk`, then starts `AnyDesk` service.

---

## 4. QA Testing & Bug-Hunting Checklist

1. **UltraVNC Fallback Install Test:** Force `winget` failure (e.g., offline or blocked `winget`) and install UltraVNC → inspect exact URL resolved in PowerShell (`$arch_Setup` bug).
2. **VNC Password Special-Char Fuzzing:** Set VNC password containing spaces, `&`, `$`, `^`, or `!` (up to 8 chars) and test both TightVNC (`winget` + MSI fallback) and UltraVNC (`setpasswd.exe` + `ultravnc.ini` DES fallback).
3. **False-Match Uninstall Risk:** Have an unrelated VNC product (e.g., TigerVNC or TightVNC) or an app whose `DisplayName` contains `"VNC Server"` / `"VNC Viewer"` installed, run `Uninstall All Only`, and inspect which registry uninstall strings execute.
4. **AnyDesk Multi-User & Lock File Test:** Create AnyDesk config under a second Windows user profile (`C:\Users\OtherUser\AppData\Roaming\AnyDesk`), run `Uninstall All` (Deep Clean ON) vs `Clear AnyDesk Config` → verify whether `OtherUser`'s config and `.lock` files are removed.
5. **Winget Unavailable / Non-Zero Exit Test:** Test on a machine without `winget` (or with `winget` returning `3010` reboot-required) and observe RealVNC / Chrome Remote Desktop fallback behavior.
6. **Mid-Run UI Mutation & Window Close:** Click `Clear Log`, change `chkSetVncPassword`, or close the window while `ExecuteWorkflowAsync` is running → check `Logs\*.log` completeness and crash/disposal safety.
7. **ACL-Protected Folder Detection:** Create an inaccessible `C:\ProgramData\AnyDesk` or `PF\TeamViewer` folder (`icacls` deny) and launch `RemoteViewersTool.exe` to verify `RefreshDetection` startup crash (`Directory.GetFiles`).

---

## 5. Static Code Audit — Prioritized Suspect Bugs

### P1 (High Impact)
1. **UltraVNC Fallback URL Variable Bug (`RemoteViewersTool.cs:251-252`):**
   - `"https://uvnc.com/component/jdownloads/send/0-/UltraVNC_1_4_3_6_$arch_Setup.exe"` parses `$arch_Setup` as an undefined PowerShell variable (`_` is valid in var names), resolving to `...UltraVNC_1_4_3_6_.exe` (404).
2. **Stream Pipe Deadlock in `RunProcessSilentAsync` (`1428-1455`):**
   - Redirects both stdout and stderr (`:1439-1440`) without reading either stream before `p.WaitForExit(120000)`. Any uninstaller/tool emitting >4 KB blocks for 120s and times out (`-1`).
3. **Orphaned Processes on Timeout & Output Flush Race (`1446-1447, 1479-1480`):**
   - `WaitForExit(120000)` / `WaitForExit(300000)` timeouts never call `p.Kill()`; `WaitForExit(int)` returns before async `OutputDataReceived` lines finish flushing.
4. **PowerShell & `cmd.exe` Quoting / Injection in VNC Passwords & `setpasswd.exe` (`235, 1350-1354, 1388, 1408-1412`):**
   - `activeVncPwd` with spaces/`$`/`&`/`|`/`^` breaks `cmd.exe /c winget --override`, unquoted `VALUE_OF_PASSWORD=`, and unquoted `setpasswd.exe <password>` (which also lacks `WorkingDirectory = installDir`). Inner `\"` inside TightVNC/UltraVNC fallback scripts collides with `-Command "..."`.
5. **Unhandled `UnauthorizedAccessException` in `RefreshDetection` (`768`):**
   - `Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly)` has no `try/catch`, crashing the constructor (`:121`) or workflow (`:882`) if a leftover directory denies read access.

### P2 (Medium Impact)
6. **Aggressive Keyword Substring Uninstall (`758, 1117`):**
   - `IndexOf("VNC Viewer")`, `IndexOf("VNC Server")`, etc., can match third-party apps (e.g., TigerVNC) and trigger `RunRegistryUninstallerAsync`.
7. **Destructive `/i` → `/X` Replacement & Forced `/S` (`1142, 1160-1163`):**
   - `trimmed.Replace("/I", "/X").Replace("/i", "/X")` corrupts uninstall paths containing `/i`; unknown EXE uninstallers get `/S` appended and can hang waiting for GUI input for 120s.
8. **AnyDesk Deep Clean Scope Mismatch & Workspace `.lock` Artifacts (`141, 1068-1082` vs `952-966`):**
   - `ClearAnyDeskConfigOnlyAsync` cleans all `C:\Users\*\AppData\Roaming\AnyDesk`, whereas `UninstallAllRemoteToolsAsync` only cleans the elevated user's `AppData\Roaming\AnyDesk`. Also note 0-byte `service.conf.lock` / `system.conf.lock` artifacts left in `RemoteViewersTool\`.
9. **Service Stop Race (`942, 989, 1020, 1064, 1373-1374`):**
   - `sc stop` returns while the service is `STOP_PENDING`; immediate `Directory.Delete` or `sc start` can fail with locked files or service-busy errors.
10. **UI Busy Guard Gaps (`893-912, 1491-1505`):**
    - Options checkboxes, VNC password controls, tool checkboxes, `Clear Log`, and `FormClosing` stay enabled while `isBusy == true`. Clearing log mid-run wipes auto-exported `.log` content; closing mid-run risks `BeginInvoke` disposal race.

### P3 (Low Impact / Hygiene)
11. **Hardcoded / Brittle URLs & 32-bit OS Edge Cases (`167-170, 189, 209-211, 230-231, 251-252`):** TeamViewer (`x64` hardcoded), RustDesk (`x86_64` + unauthenticated GitHub API rate limit), TightVNC (`2.8.84`), UltraVNC (`1_4_3_6`), UltraViewer regex scrape + `6.6` fallback; `[IntPtr]::Size` checks PowerShell bitness rather than OS bitness.
12. **`winget` Exit Codes & Encoding (`1384-1398, 1463-1476`):** Only `wg == 0` counts as success (`3010` triggers redundant fallback); no `StandardOutputEncoding = Encoding.UTF8`.
13. **Stale Log Version & Unchecked Build Copy (`build.ps1:109`, `RemoteViewersTool.cs:1522`):** Log header prints `v2.0` instead of `v2.1`; `build.ps1` catches copy errors for `RemoteViewersTool.exe` but not `RemoteViewersToolPro.exe`; 9 exceptions are swallowed silently across `Program.cs` / registry / process helpers.
