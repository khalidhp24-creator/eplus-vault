# NetworkResetTool v2.3 — Technical Feature & QA Specification

> **Purpose:** Developer / QA technical reference for testing, verifying system side effects, and hunting bugs prior to drafting end-user documentation.  
> **Source Files Audited:** `NetworkResetTool.cs` (1,506 lines), `build.ps1` (119 lines), `app.manifest` (16 lines), `NetworkResetTool.csproj` (41 lines).

---

## 1. Overview, Build & Runtime Specs

| Property | Value / Detail | Source |
| :--- | :--- | :--- |
| **Product / Title** | `NetworkResetTool` — `Windows Network & Shared Printer Quick-Connect Utility v2.3` | `NetworkResetTool.cs:15-18` |
| **Assembly / File Version** | `2.3.0.0` (`app.manifest` identity declares `1.0.0.0`) | `NetworkResetTool.cs:19-20`, `app.manifest:3` |
| **Target Framework** | `.NET Framework 4.7.2` (`WinExe`, `AnyCPU`, `Prefer32Bit = false`, `Deterministic = true`) | `NetworkResetTool.csproj:7-22` |
| **Dependencies** | `System`, `System.Core`, `System.Drawing`, `System.Windows.Forms`, `Microsoft.Win32` | `NetworkResetTool.csproj:27-32`, `NetworkResetTool.cs:1-13` |
| **External CLI Tools Used** | `cmdkey.exe`, `net.exe`, `rundll32.exe` (`printui.dll`), `powershell.exe`, `netsh.exe`, `sc.exe`, `ipconfig.exe`, `shutdown.exe`, `control.exe` | `NetworkResetTool.cs` |
| **Build Pipeline (`build.ps1`)** | Generates 4-frame PNG-in-ICO `app.ico` (`16, 32, 48, 256`), compiles via `Framework64\v4.0.30319\csc.exe` (fallback `Framework\...`) with `/platform:anycpu /optimize+`, outputs `NetworkResetTool.exe`, copies to `..\NetworkResetTool.exe` | `build.ps1:6-118` |
| **UAC / DPI** | `requireAdministrator` + `dpiAware = true`. `Program.Main()` checks `IsAdministrator()`; if false, self-elevates via `Verb = "runas"`. Cancelled UAC swallows exception and runs unelevated with red warning subtitle | `app.manifest:7,13`, `NetworkResetTool.cs:27-67` |

---

## 2. Architecture, UI Surface & Concurrency

- **Window (`MainForm`, `135-756`):** `860x760` (`MinimumSize 800x680`), `CenterScreen`, `Segoe UI 9.25pt`. Title appends `(64-bit Mode)` or `(32-bit Mode)` via `IntPtr.Size == 8`.
- **Layout:**
  - `headerPanel` (`Dock.Top`, `76px`): 48×48 badge, title, OS bitness + admin status subtitle, and `cmbTheme` dropdown (`70-237`).
  - `navBar` (`Dock.Top`, `46px`): Pill tabs `btnNavPrinters` (`pnlTabPrinters`, default visible) and `btnNavReset` (`pnlTabReset`) (`240-277, 734-745`).
  - `bodyPanel` (`Dock.Fill`): Hosts `pnlTabPrinters` and `pnlTabReset` (`812x336`, `280-748`).
  - `bottomLogPanel` (`Dock.Bottom`, `232px`): `lblStatus`, `btnClearLog`, `progressBar` (`Continuous`), and `txtLog` (`RichTextBox`, `Consolas 9.5f`, `ReadOnly`, `662-725`).
- **Themes (`cmbTheme`, `ApplyTheme()`, `758-871`):**
  1. `0` — **Warm Paper & Sage** (default): `#EFECE6` bg, `#F8F6F2` card, `#4A6B62` / `#5C6F82` / `#9C6B3B` buttons, `#34383D` log.
  2. `1` — **Nord Frost Dark**: `#353B45` bg, `#3F4754` card, `#5E81AC` / `#6B9080` / `#8B6D8A` buttons, `#2A2F37` log.
  3. `2` — **Soft Slate Mist**: `#CFD8E1` bg, `#EEF2F6` card, `#2F5E6D` / `#426B59` / `#614F72` buttons, `#2E3642` log.
- **Busy Guard (`isBusy`, `126`, `SetBusyState()`, `1243-1256`):**
  - Reset-tab operations call `SetBusyState(true/false)` (disables Reset tab buttons/checkboxes/numeric only).
  - Printer-tab async methods check `if (isBusy) return;` and toggle `isBusy` inside `try/finally` without disabling UI controls.
  - `AbortScheduledRestartAsync()` has no `isBusy` check.

---

## 3. Complete Technical Feature Specification

### A. Tab 1 — Shared Printers & SMB/SMB2 Fixes (`pnlTabPrinters`)

| Feature / Control | Lines | Exact Operations, Commands & Registry Keys |
| :--- | :--- | :--- |
| **Discover Shared Printers** (`btnDiscoverPrinters` → `DiscoverSharedPrintersAsync`) | `343-355, 876-946` | Strips leading `\` from `txtPrinterHost` (default `"192.168.1."`). If `txtPrinterUser` non-empty:<br>1) If `chkSaveCreds.Checked`: `cmdkey.exe /add:{host} /user:{user} /pass:{pass}`<br>2) `net.exe use \\{host}\IPC$ "{pass}" /user:"{user}"`<br>Then runs `net.exe view \\{host} /all`, filters lines containing `" Print "` (case-insensitive), extracts share name before `" Print "`, populates `lstPrinters` with `\\{host}\{share}`. Selecting an item copies UNC to `txtManualShare`. |
| **Connect Printer / Set Default** (`btnConnectPrinter`, `btnSetDefaultPrinter` → `ConnectSelectedPrinterAsync`) | `382-408, 948-996` | Reads `txtManualShare` (default `@"\\192.168.1.10\PrinterShareName"`) or `lstPrinters.SelectedItem`; validates starts with `\\`.<br>• Connect: `rundll32.exe printui.dll,PrintUIEntry /in /n "{unc}"`<br>• If `setDefault && ExitCode == 0`: `rundll32.exe printui.dll,PrintUIEntry /y /n "{unc}"`. |
| **Open Devices & Printers** (`btnOpenPrinters`) | `410-423` | `Process.Start("control", "printers")` inside empty `try/catch`. |
| **Fix Client PC (0x0000011b / 0x0709 / 0x0bcb + SMB)** (`btnFixClientPrinter` → `FixClientPrinterAndSmbAsync`) | `474-486, 998-1049` | **HKLM Registry DWORDs (`SetRegDword`):**<br>• `SOFTWARE\Policies\Microsoft\Windows NT\Printers\PointAndPrint\RestrictDriverInstallationToAdministrators` = `0`<br>• `SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC\RpcUseNamedPipeProtocol` = `1`<br>• `SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC\RpcProtocols` = `7`<br>• `SYSTEM\CurrentControlSet\Control\Print\RpcAuthnLevelPrivacyEnabled` = `0`<br>• `SYSTEM\CurrentControlSet\Policies\Microsoft\Windows\LanmanWorkstation\AllowInsecureGuestAuth` = `1`<br>• `SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters\AllowInsecureGuestAuth` = `1`<br>• `SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters\RequireSecuritySignature` = `0`<br>• `SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters\EnableSecuritySignature` = `0`<br>• `SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters\SMB2` = `1`<br>**PowerShell:** `Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue; Set-SmbServerConfiguration -EnableSMB2Protocol $true -Force -ErrorAction SilentlyContinue`<br>**Firewall:** `netsh advfirewall firewall set rule group="File and Printer Sharing" new enable=Yes` & `group="Network Discovery" new enable=Yes`<br>**Services (`sc config <svc> start= auto` + `sc start <svc>`):** `FDResPub`, `fdPHost`, `SSDPSRV`, `upnphost`, `LanmanWorkstation`, `LanmanServer`<br>**Spooler:** `net.exe stop spooler` → `net.exe start spooler` |
| **Fix Host PC (Printer Server)** (`btnFixHostPrinter` → `FixHostPrinterSharingAsync`) | `488-500, 1051-1088` | **HKLM Registry DWORDs:**<br>• `SYSTEM\CurrentControlSet\Control\Print\RpcAuthnLevelPrivacyEnabled` = `0`<br>• `SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters\SMB2` = `1`<br>• `SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters\RequireSecuritySignature` = `0`<br>**PowerShell:** `Set-SmbServerConfiguration -EnableSMB2Protocol $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue`<br>**Firewall + Services + Spooler:** Same firewall groups, 6 services (`auto` + `start`), and `spooler` restart as Client Fix. |
| **Restart Spooler & Clear Queue** (`btnRestartSpooler` → `RestartSpoolerAndClearQueueAsync`) | `502-514, 1090-1124` | `net.exe stop spooler` → deletes all files in `Path.Combine(SpecialFolder.System, @"spool\PRINTERS")` (`try/catch` per file) → `net.exe start spooler`. |

### B. Tab 2 — Network Reset (`pnlTabReset`)

| Feature / Control | Lines | Exact Operations & Side Effects |
| :--- | :--- | :--- |
| **Step 1: Winsock** (`chkWinsock`, `btnOnlyWinsock`) | `548-555, 1258-1271` | `netsh winsock reset` |
| **Step 2: TCP/IP** (`chkTcpIp`, `btnOnlyTcpIp`) | `557-564, 1258-1271` | `netsh int ip reset` |
| **Step 3: DNS Cache** (`chkFlushDns`, `btnOnlyDns`) | `566-573, 1258-1271` | `ipconfig /flushdns` |
| **Run Selected Workflow + Reboot** (`btnRunSelected`, `chkRestart`, `numRestartSeconds` `5..3600`, default `15`) | `575-625, 1273-1355` | Runs checked steps sequentially, updates `progressBar` proportionally. If `chkRestart.Checked`, prompts `Yes/No`; on `Yes`, executes `shutdown /r /t {sec} /c "Restarting to complete network reset..."`, enables `btnAbortRestart`, and starts `countdownTimer` (`1000ms`). |
| **Abort Scheduled Restart** (`btnAbortRestart`) | `627-640, 1357-1365` | Stops `countdownTimer`, runs `shutdown /a`, disables `btnAbortRestart`. |

### C. Process Helpers (`1145-1197, 1410-1458`)
- `RunProcessSilentOutputAsync(file, args)`: `RedirectStandardOutput/Error = true` (never read), `WaitForExit(30000)`.
- `RunProcessCaptureAsync(file, args)`: `StandardOutput.ReadToEnd()` then `StandardError.ReadToEnd()`, `WaitForExit(30000)`.
- `RunCommandAsync(file, args)`: Async `BeginOutputReadLine`/`BeginErrorReadLine` (`StandardOutputEncoding = Encoding.Default`), `WaitForExit()` (no timeout).

---

## 4. QA Testing & Bug-Hunting Checklist

1. **Standard-User (Non-Admin) Behavior:** Decline UAC prompt → verify subtitle warning appears; run Fix Client / Network Reset → check whether `netsh`/`sc`/`reg` failures are honestly reported or falsely marked `[OK]`.
2. **Printer Credentials & Quoting:** Test `Discover` with:
   - Username/password containing spaces and double-quotes (`P@ss"word 123`)
   - Unchecked `chkSaveCreds` (verify `cmdkey /list` and `net use` afterwards for leaked `IPC$` connection)
   - Manual UNC entry + credentials directly via `Connect Selected Printer` without running `Discover` first.
3. **Printer Share Parsing & Non-English Windows:** Test against a host sharing a printer named `"Office Print Queue"` (substring `" Print "`) and on non-English Windows (`net view` + `netsh advfirewall group` localization).
4. **Spooler Queue Lock Test:** Pause a printer, queue a job, lock a `.SPL` file in `System32\spool\PRINTERS`, click `Restart Print Spooler + Clear Stuck Queue`, and observe whether logs report false success.
5. **Network Reset + Reboot Timer Edges:**
   - Check ONLY `chkRestart` (uncheck Steps 1–3) → click `Run Selected` → observe `progressBar` value.
   - Start a reboot countdown, let it reach `0` or run Step 3 while counting down → observe `btnAbortRestart` state and `lblStatus` flicker.
   - Resize window down to `800x680` and inspect right-edge clipping on `pnlTabPrinters`.
   - Switch to `"Nord Frost Dark"` and check `lblTheme` / `lblSubtitle` contrast.

---

## 5. Static Code Audit — Prioritized Suspect Bugs

### P1 (High Impact)
1. **Unescaped CLI Argument Quoting (`NetworkResetTool.cs:901, 903, 906, 968, 975`):**
   - `cmdkey /add:{0} /user:{1} /pass:{2}` has zero quotes; `net use` and `rundll32 printui.dll` do not escape `"` in `pass`, `user`, or `unc`. Spaces or `"` break auth or alter CLI flags.
2. **Pipe-Buffer Deadlock Risk in `RunProcessCaptureAsync` & `RunProcessSilentOutputAsync` (`1156-1164, 1189-1191`):**
   - `RunProcessCaptureAsync` calls `StandardOutput.ReadToEnd()` synchronously before `StandardError.ReadToEnd()` and before `WaitForExit(30000)`. `RunProcessSilentOutputAsync` redirects stdout/stderr without ever reading them, and never calls `p.Kill()` on 30s timeout.
3. **False `[OK]` Logs & Ignored Exit Codes (`901, 903, 975-976, 1021-1034, 1064-1073, 1100-1111, 1167`):**
   - `FixClientPrinterAndSmbAsync`, `FixHostPrinterSharingAsync`, and `RestartSpoolerAndClearQueueAsync` ignore `CommandResult.ExitCode` and `File.Delete` exceptions, unconditionally logging `[OK]`. `ConnectSelectedPrinterAsync` ignores exit code of `/y` (Set Default).
4. **Locale-Dependent Parsing & Share Name Truncation (`910-913, 1024-1025, 1065-1066`):**
   - `net view` `" Print "` match fails on non-English Windows and truncates English shares like `"Office Print Queue"` to `"Office"`. Firewall group names `"File and Printer Sharing"` / `"Network Discovery"` fail on non-English OSes.

### P2 (Medium Impact)
5. **Inconsistent `isBusy` Guards & Missing `try/finally` in Reset Tab (`876-1123, 1243-1365`):**
   - Reset tab methods (`RunSingleOperationAsync`, `ExecuteSelectedWorkflowAsync`) lack `try/finally` around `SetBusyState`; Printer tab methods set `isBusy` without disabling UI buttons; `AbortScheduledRestartAsync` has no in-flight guard.
6. **Credentials Not Applied on Direct `Connect` & Leaked `IPC$` Session (`895-904, 948-996`):**
   - Entering credentials and clicking `Connect` directly via `txtManualShare` skips `cmdkey` / `net use`. Leaving `chkSaveCreds` unchecked still leaves `net use \\host\IPC$` connected after `Discover`.
7. **Layout Clipping at Minimum Size `800x680` (`141, 294, 304, 350-351, 389-390, 509-510`):**
   - Inner controls extend to `X=796` inside a `~784px` client area with no right-anchoring on inputs.
8. **Timer & Progress Edge Cases (`1296, 1370-1374`):**
   - Running only `chkRestart` leaves `progressBar.Value` at `0`; `countdownTimer` hitting `0` does not disable `btnAbortRestart`; starting another reset step while timer runs causes `lblStatus` text flicker.

### P3 (Low Impact / Hygiene)
9. **Theme & GDI Bugs (`194-201, 223, 642-653, 859-871, 1491-1497`):** `lblTheme` and `lblSubtitle` ignore theme colors; `procArch` unused; `btnClearLog` coordinates configured twice before `Dock.Right`; `CreateRuntimeIcon()` leaks `HICON` via `GetHicon()`.
10. **Default Host & Untrimmed Password (`319, 895`):** `txtPrinterHost` defaults to `"192.168.1."`; `pass` is not trimmed while `host` and `user` are.
11. **Encoding & Security Posture (`1009-1021, 1061-1064, 1424`):** `StandardOutputEncoding = Encoding.Default` (ANSI vs OEM console output); Fix routines relax PrintNightmare (`RestrictDriverInstallationToAdministrators=0`), `RpcAuthnLevelPrivacyEnabled=0`, `AllowInsecureGuestAuth=1`, and SMB signing system-wide with no backup/rollback.
