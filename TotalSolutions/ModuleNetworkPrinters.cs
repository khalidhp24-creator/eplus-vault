using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TotalSolutionsSuite
{
    public sealed class ModuleNetworkPrinters : UserControl
    {
        private readonly ISuiteHost host;
        private Panel grpConnect;
        private Panel grpConnectBar;
        private Panel grpFixes;
        private Panel grpFixesBar;
        private Panel grpReset;
        private Panel grpResetBar;

        private TextBox txtHost;
        private TextBox txtUser;
        private TextBox txtPass;
        private CheckBox chkSaveCreds;
        private ListBox lstPrinters;
        private TextBox txtUnc;
        private Button btnDiscover;
        private Button btnConnect;
        private Button btnSetDefault;
        private Button btnOpenPrinters;
        private Button btnFixClient;
        private Button btnFixHost;
        private Button btnRestartSpooler;

        private CheckBox chkWinsock;
        private CheckBox chkTcpIp;
        private CheckBox chkDns;
        private CheckBox chkRestart;
        private NumericUpDown numRestartSeconds;
        private Button btnOnlyWinsock;
        private Button btnOnlyTcpIp;
        private Button btnOnlyDns;
        private Button btnRunNetReset;
        private Button btnAbortCountdown;
        private Timer countdownTimer;
        private int remainingRestartSeconds;

        public ModuleNetworkPrinters(ISuiteHost suiteHost)
        {
            host = suiteHost;
            Size = new Size(948, 560); // Match initial card width (14 + 920 + 14) so right-anchored buttons don't shift off-screen on Dock.Fill
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(14, 10, 14, 10);
            InitializeUi();
        }

        protected override void Dispose(bool disposing)
        {
            if (disposing && countdownTimer != null)
            {
                countdownTimer.Stop();
                countdownTimer.Dispose();
                countdownTimer = null;
            }
            base.Dispose(disposing);
        }

        private void InitializeUi()
        {
            // Card 1: Connect Network Shared Printer
            grpConnect = new Panel { Location = new Point(14, 10), Size = new Size(920, 210), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            grpConnectBar = new Panel { Dock = DockStyle.Left, Width = 5 };
            grpConnect.Controls.Add(grpConnectBar);

            Label lHost = new Label { Text = "Host PC / IP:", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 18), AutoSize = true };
            txtHost = new TextBox { Location = new Point(122, 15), Size = new Size(165, 24), BorderStyle = BorderStyle.FixedSingle, Text = "192.168.1." };

            Label lUser = new Label { Text = "User (opt):", Location = new Point(300, 18), AutoSize = true };
            txtUser = new TextBox { Location = new Point(394, 15), Size = new Size(120, 24), BorderStyle = BorderStyle.FixedSingle };

            Label lPass = new Label { Text = "Pass:", Location = new Point(526, 18), AutoSize = true };
            txtPass = new TextBox { Location = new Point(578, 15), Size = new Size(125, 24), BorderStyle = BorderStyle.FixedSingle, UseSystemPasswordChar = true };

            btnDiscover = new Button { Text = "Discover", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(792, 13), Size = new Size(110, 28), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            btnDiscover.FlatAppearance.BorderSize = 0;
            btnDiscover.Click += async (s, e) => await DiscoverPrintersAsync();

            chkSaveCreds = new CheckBox { Text = "Save host credentials in Windows Credential Manager (persists after reboot)", Checked = true, AutoSize = true, Font = new Font("Segoe UI", 8.5f), Location = new Point(18, 46) };

            lstPrinters = new ListBox { Location = new Point(18, 70), Size = new Size(636, 92), BorderStyle = BorderStyle.FixedSingle, Font = new Font("Consolas", 9.5f), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
            lstPrinters.SelectedIndexChanged += (s, e) => { if (lstPrinters.SelectedItem != null) txtUnc.Text = lstPrinters.SelectedItem.ToString(); };

            btnConnect = new Button { Text = "Connect Selected Printer", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(668, 70), Size = new Size(234, 32), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            btnConnect.FlatAppearance.BorderSize = 0;
            btnConnect.Click += async (s, e) => await ConnectPrinterAsync(false);

            btnSetDefault = new Button { Text = "Connect && Set as Default", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(668, 106), Size = new Size(234, 30), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            btnSetDefault.FlatAppearance.BorderSize = 0;
            btnSetDefault.Click += async (s, e) => await ConnectPrinterAsync(true);

            btnOpenPrinters = new Button { Text = "Open Devices && Printers", Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold), FlatStyle = FlatStyle.Flat, Location = new Point(668, 140), Size = new Size(234, 26), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
            btnOpenPrinters.Click += (s, e) => { try { Process.Start("control", "printers"); } catch { } };

            Label lUnc = new Label { Text = "UNC Path:", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), Location = new Point(18, 174), AutoSize = true };
            txtUnc = new TextBox { Location = new Point(102, 171), Size = new Size(552, 24), BorderStyle = BorderStyle.FixedSingle, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Text = @"\\192.168.1.10\PrinterShareName" };

            grpConnect.Controls.AddRange(new Control[] { lHost, txtHost, lUser, txtUser, lPass, txtPass, btnDiscover, chkSaveCreds, lstPrinters, btnConnect, btnSetDefault, btnOpenPrinters, lUnc, txtUnc });

            // Card 2: One-Click SMB / SMB2 & Shared Printer Fixes
            grpFixes = new Panel { Location = new Point(14, 230), Size = new Size(920, 86), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            grpFixesBar = new Panel { Dock = DockStyle.Left, Width = 5 };
            grpFixes.Controls.Add(grpFixesBar);

            Label lFixTitle = new Label { Text = "One-Click SMB / SMB2 & Shared Printer Fixes (Win 10/11 0x0000011b / 0x00000709 / 0x00000bcb + upnphost)", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 8), AutoSize = true };
            btnFixClient = new Button { Text = "Fix Client PC + SMB/SMB2 Sharing", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(18, 34), Size = new Size(270, 38), Cursor = Cursors.Hand };
            btnFixClient.FlatAppearance.BorderSize = 0;
            btnFixClient.Click += async (s, e) => await FixClientAndSmbAsync();

            btnFixHost = new Button { Text = "Fix Host / Server PC + SMB2", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(302, 34), Size = new Size(250, 38), Cursor = Cursors.Hand };
            btnFixHost.FlatAppearance.BorderSize = 0;
            btnFixHost.Click += async (s, e) => await FixHostAndSmbAsync();

            btnRestartSpooler = new Button { Text = "Restart Spooler && Clear Queue", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(566, 34), Size = new Size(260, 38), Cursor = Cursors.Hand };
            btnRestartSpooler.FlatAppearance.BorderSize = 0;
            btnRestartSpooler.Click += async (s, e) => await RestartSpoolerAsync();

            grpFixes.Controls.AddRange(new Control[] { lFixTitle, btnFixClient, btnFixHost, btnRestartSpooler });

            // Card 3: Quick Network Reset (Winsock / TCP-IP / DNS / Auto-Restart)
            grpReset = new Panel { Location = new Point(14, 326), Size = new Size(920, 198), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            grpResetBar = new Panel { Dock = DockStyle.Left, Width = 5 };
            grpReset.Controls.Add(grpResetBar);

            Label lNetTitle = new Label { Text = "Network Reset Operations (Winsock / TCP-IP / DNS / Auto-Restart):", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 10), AutoSize = true };

            chkWinsock = new CheckBox { Text = "1. Reset Winsock Catalog  (netsh winsock reset)", Checked = true, AutoSize = true, Location = new Point(18, 36) };
            btnOnlyWinsock = CreateSmallStepButton("Run Step 1", new Point(776, 33));
            btnOnlyWinsock.Click += async (s, e) => await RunSingleResetStepAsync("Resetting Winsock Catalog", "netsh.exe", "winsock reset");

            chkTcpIp = new CheckBox { Text = "2. Reset TCP/IP Stack  (netsh int ip reset)", Checked = true, AutoSize = true, Location = new Point(18, 66) };
            btnOnlyTcpIp = CreateSmallStepButton("Run Step 2", new Point(776, 63));
            btnOnlyTcpIp.Click += async (s, e) => await RunSingleResetStepAsync("Resetting TCP/IP Stack", "netsh.exe", "int ip reset");

            chkDns = new CheckBox { Text = "3. Flush DNS Resolver Cache  (ipconfig /flushdns)", Checked = true, AutoSize = true, Location = new Point(18, 96) };
            btnOnlyDns = CreateSmallStepButton("Run Step 3", new Point(776, 93));
            btnOnlyDns.Click += async (s, e) => await RunSingleResetStepAsync("Flushing DNS Cache", "ipconfig.exe", "/flushdns");

            chkRestart = new CheckBox { Text = "4. Automatically restart computer after full reset", Checked = false, AutoSize = true, Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 126) };

            Label lDelay = new Label { Text = "Delay (sec):", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), AutoSize = true, Location = new Point(410, 128) };
            numRestartSeconds = new NumericUpDown { Minimum = 5, Maximum = 3600, Value = 15, Location = new Point(498, 125), Size = new Size(72, 24) };

            chkWinsock.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkTcpIp.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkDns.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkRestart.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();

            btnRunNetReset = new Button { Text = "\u25B6 Start Selected Reset Steps (3)", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(18, 154), Size = new Size(290, 34), Cursor = Cursors.Hand };
            btnRunNetReset.FlatAppearance.BorderSize = 0;
            btnRunNetReset.Click += async (s, e) => await RunNetworkResetAsync();

            btnAbortCountdown = new Button { Text = "Abort Pending Restart (shutdown /a)", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), BackColor = Color.FromArgb(185, 28, 28), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(320, 154), Size = new Size(250, 34), Enabled = false, Cursor = Cursors.Hand };
            btnAbortCountdown.FlatAppearance.BorderSize = 0;
            btnAbortCountdown.Click += async (s, e) => await AbortCountdownAsync();

            countdownTimer = new Timer { Interval = 1000 };
            countdownTimer.Tick += CountdownTimer_Tick;

            grpReset.Controls.AddRange(new Control[] { lNetTitle, chkWinsock, btnOnlyWinsock, chkTcpIp, btnOnlyTcpIp, chkDns, btnOnlyDns, chkRestart, lDelay, numRestartSeconds, btnRunNetReset, btnAbortCountdown });

            Controls.Add(grpConnect);
            Controls.Add(grpFixes);
            Controls.Add(grpReset);
            UpdateResetStartButtonLabel();
        }

        private static Button CreateSmallStepButton(string text, Point location)
        {
            Button btn = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(126, 26),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                ForeColor = Color.White,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void UpdateResetStartButtonLabel()
        {
            int count = 0;
            if (chkWinsock != null && chkWinsock.Checked) count++;
            if (chkTcpIp != null && chkTcpIp.Checked) count++;
            if (chkDns != null && chkDns.Checked) count++;
            if (chkRestart != null && chkRestart.Checked) count++;
            if (btnRunNetReset != null)
                btnRunNetReset.Text = string.Format("\u25B6 Start Selected Reset Steps ({0})", count);
        }

        public void SetControlsEnabled(bool enabled)
        {
            if (txtHost != null) txtHost.Enabled = enabled;
            if (txtUser != null) txtUser.Enabled = enabled;
            if (txtPass != null) txtPass.Enabled = enabled;
            if (chkSaveCreds != null) chkSaveCreds.Enabled = enabled;
            if (lstPrinters != null) lstPrinters.Enabled = enabled;
            if (txtUnc != null) txtUnc.Enabled = enabled;
            if (btnDiscover != null) btnDiscover.Enabled = enabled;
            if (btnConnect != null) btnConnect.Enabled = enabled;
            if (btnSetDefault != null) btnSetDefault.Enabled = enabled;
            if (btnOpenPrinters != null) btnOpenPrinters.Enabled = enabled;
            if (btnFixClient != null) btnFixClient.Enabled = enabled;
            if (btnFixHost != null) btnFixHost.Enabled = enabled;
            if (btnRestartSpooler != null) btnRestartSpooler.Enabled = enabled;
            if (chkWinsock != null) chkWinsock.Enabled = enabled;
            if (chkTcpIp != null) chkTcpIp.Enabled = enabled;
            if (chkDns != null) chkDns.Enabled = enabled;
            if (chkRestart != null) chkRestart.Enabled = enabled;
            if (numRestartSeconds != null) numRestartSeconds.Enabled = enabled;
            if (btnOnlyWinsock != null) btnOnlyWinsock.Enabled = enabled;
            if (btnOnlyTcpIp != null) btnOnlyTcpIp.Enabled = enabled;
            if (btnOnlyDns != null) btnOnlyDns.Enabled = enabled;
            if (btnRunNetReset != null) btnRunNetReset.Enabled = enabled;
        }

        private static string QuoteCliArg(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";
            return "\"" + value.Replace("\"", "\\\"") + "\"";
        }

        private static string EncodePsCommand(string script)
        {
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script ?? ""));
        }

        private async Task<bool> ApplyHostCredentialsAsync(string targetHost)
        {
            string u = (txtUser.Text ?? "").Trim();
            string p = txtPass.Text ?? "";
            if (string.IsNullOrEmpty(targetHost) || string.IsNullOrEmpty(u)) return false;
            if (chkSaveCreds.Checked)
            {
                host.AppendLog(string.Format("Saving credentials for {0} (user: {1}) in Windows Credential Manager...\n", targetHost, u), Color.FromArgb(148, 163, 184));
                int cmdCode = await host.RunProcessAsync("cmdkey.exe", string.Format("/add:{0} /user:{1} /pass:{2}", QuoteCliArg(targetHost), QuoteCliArg(u), QuoteCliArg(p)), true);
                if (cmdCode != 0)
                    host.AppendLog(string.Format("[WARN] cmdkey exited with code {0}.\n", cmdCode), Color.FromArgb(251, 191, 36));
            }
            int netCode = await host.RunProcessAsync("net.exe", string.Format("use {0} {1} /user:{2}", QuoteCliArg("\\\\" + targetHost + "\\IPC$"), QuoteCliArg(p), QuoteCliArg(u)), true);
            if (netCode != 0)
                host.AppendLog(string.Format("[WARN] net use IPC$ returned exit code {0}.\n", netCode), Color.FromArgb(251, 191, 36));
            return !chkSaveCreds.Checked;
        }

        private async Task CleanupTempIpcAsync(string targetHost, bool shouldClean)
        {
            if (shouldClean && !string.IsNullOrEmpty(targetHost))
                await host.RunProcessAsync("net.exe", string.Format("use {0} /delete /y", QuoteCliArg("\\\\" + targetHost + "\\IPC$")), true);
        }

        public void ApplyTheme(ThemePalette t)
        {
            BackColor = t.Bg;
            foreach (Panel p in new[] { grpConnect, grpFixes, grpReset })
            {
                p.BackColor = t.Card;
                foreach (Control c in p.Controls)
                {
                    if (c is Label || c is CheckBox) c.ForeColor = t.Text;
                    else if (c is TextBox || c is ListBox || c is NumericUpDown) { c.BackColor = t.Input; c.ForeColor = t.Text; }
                }
            }
            grpConnectBar.BackColor = t.Btn1;
            grpFixesBar.BackColor = t.Btn3;
            grpResetBar.BackColor = t.Btn2;
            btnDiscover.BackColor = t.Btn1;
            btnConnect.BackColor = t.Btn2;
            btnSetDefault.BackColor = t.Btn1;
            btnOpenPrinters.BackColor = t.Bg; btnOpenPrinters.ForeColor = t.Text; btnOpenPrinters.FlatAppearance.BorderColor = t.Border;
            btnFixClient.BackColor = t.Btn3;
            btnFixHost.BackColor = t.Btn2;
            btnRestartSpooler.BackColor = t.Btn1;
            if (btnOnlyWinsock != null) btnOnlyWinsock.BackColor = Color.FromArgb(51, 65, 85);
            if (btnOnlyTcpIp != null) btnOnlyTcpIp.BackColor = Color.FromArgb(51, 65, 85);
            if (btnOnlyDns != null) btnOnlyDns.BackColor = Color.FromArgb(51, 65, 85);
            btnRunNetReset.BackColor = t.Btn2;
            if (chkRestart != null) chkRestart.ForeColor = t.IsDark ? Color.FromArgb(235, 203, 139) : Color.FromArgb(156, 107, 59);
        }

        private async Task DiscoverPrintersAsync()
        {
            if (host.IsBusy) return;
            string h = (txtHost.Text ?? "").Trim().TrimStart('\\');
            if (string.IsNullOrEmpty(h))
            {
                MessageBox.Show("Please enter the Host / Server IP or computer name first.", "Host Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            bool cleanIpc = false;
            try
            {
                try
                {
                    host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                    lstPrinters.Items.Clear();
                    host.SetStatus("Discovering shared printers on \\\\" + h + "...");
                    host.AppendLog("\n=== Discovering Shared Printers on \\\\" + h + " ===\n", Color.FromArgb(125, 211, 252));

                    cleanIpc = await ApplyHostCredentialsAsync(h);

                    List<string> discovered = new List<string>();
                    string output = await host.RunProcessCaptureAsync("net.exe", "view " + QuoteCliArg("\\\\" + h) + " /all");
                    foreach (string line in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        int idx = line.LastIndexOf(" Print ", StringComparison.OrdinalIgnoreCase);
                        if (idx > 0)
                        {
                            string shareName = line.Substring(0, idx).Trim();
                            if (!string.IsNullOrEmpty(shareName))
                            {
                                string uncPath = "\\\\" + h + "\\" + shareName;
                                if (!discovered.Contains(uncPath)) discovered.Add(uncPath);
                            }
                        }
                    }

                    if (discovered.Count == 0)
                    {
                        string psScript = "$h = '" + h.Replace("'", "''") + "'; " +
                            "try { Get-CimInstance -ClassName Win32_Share -ComputerName $h -Filter 'Type=1' -ErrorAction Stop | Select-Object -ExpandProperty Name } " +
                            "catch { Get-WmiObject -Class Win32_Share -ComputerName $h -Filter 'Type=1' -ErrorAction SilentlyContinue | Select-Object -ExpandProperty Name }";
                        string wmiOut = await host.RunProcessCaptureAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(psScript));
                        foreach (string line in wmiOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                        {
                            string t = line.Trim();
                            if (string.IsNullOrEmpty(t) || t.StartsWith("[") || t.StartsWith("Get-", StringComparison.OrdinalIgnoreCase)) continue;
                            string uncPath = "\\\\" + h + "\\" + t;
                            if (!discovered.Contains(uncPath)) discovered.Add(uncPath);
                        }
                    }

                    foreach (string unc in discovered) lstPrinters.Items.Add(unc);
                    if (discovered.Count > 0)
                    {
                        lstPrinters.SelectedIndex = 0;
                        host.AppendLog("Found " + discovered.Count + " shared printer(s).\n", Color.FromArgb(134, 239, 172));
                        host.SetStatus("Found " + discovered.Count + " shared printer(s).");
                    }
                    else
                    {
                        host.AppendLog("No shared printers returned by 'net view' or WMI. Raw output:\n" + output + "\n", Color.FromArgb(253, 224, 71));
                        host.AppendLog("Tip: If you see Access Denied / System Error 5 or 53, click 'Fix Client PC + SMB/SMB2 Sharing' first.\n", Color.FromArgb(125, 211, 252));
                        host.SetStatus("No shared printers found (check SMB/SMB2 fixes or credentials).");
                    }
                }
                catch (Exception ex)
                {
                    host.AppendLog("[Discovery Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                    host.SetStatus("Discovery error.");
                }
                await CleanupTempIpcAsync(h, cleanIpc);
            }
            finally
            {
                host.SetProgress(100, false); host.FinishRunLog("DiscoverPrinters"); host.IsBusy = false;
            }
        }

        private async Task ConnectPrinterAsync(bool setDefault)
        {
            if (host.IsBusy) return;
            string unc = (txtUnc.Text ?? "").Trim();
            if (string.IsNullOrEmpty(unc) || !unc.StartsWith(@"\\"))
            {
                MessageBox.Show("Please enter or select a valid UNC printer path (e.g. \\\\SERVER\\PrinterName).", "Invalid Printer Path", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string hostFromUnc = unc.TrimStart('\\').Split('\\')[0];
            bool cleanIpc = false;
            try
            {
                try
                {
                    host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                    host.SetStatus("Connecting to " + unc + "...");
                    cleanIpc = await ApplyHostCredentialsAsync(hostFromUnc);
                    int code = await host.RunProcessAsync("rundll32.exe", string.Format("printui.dll,PrintUIEntry /in /n {0}", QuoteCliArg(unc)));
                    if (code == 0 && setDefault)
                    {
                        int defCode = await host.RunProcessAsync("rundll32.exe", string.Format("printui.dll,PrintUIEntry /y /n {0}", QuoteCliArg(unc)));
                        if (defCode != 0)
                            host.AppendLog("[Warning] Connected printer, but setting default returned code " + defCode + ".\n", Color.FromArgb(253, 224, 71));
                    }
                    host.SetStatus(code == 0 ? "Connected: " + unc : "Printer connection returned code " + code);
                }
                catch (Exception ex)
                {
                    host.AppendLog("[Connect Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                    host.SetStatus("Printer connection error.");
                }
                await CleanupTempIpcAsync(hostFromUnc, cleanIpc);
            }
            finally
            {
                host.SetProgress(100, false); host.FinishRunLog("ConnectPrinter"); host.IsBusy = false;
            }
        }

        private async Task FixClientAndSmbAsync()
        {
            if (host.IsBusy) return;
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                host.SetStatus("Applying Client Printer & SMB/SMB2 fixes...");
                host.SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\PointAndPrint", "RestrictDriverInstallationToAdministrators", 0);
                host.SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC", "RpcUseNamedPipeProtocol", 1);
                host.SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC", "RpcProtocols", 7);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Print", "RpcAuthnLevelPrivacyEnabled", 0);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Policies\Microsoft\Windows\LanmanWorkstation", "AllowInsecureGuestAuth", 1);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "AllowInsecureGuestAuth", 1);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "RequireSecuritySignature", 0);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "EnableSecuritySignature", 0);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2", 1);
                await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(
                    "Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue; " +
                    "Set-SmbServerConfiguration -EnableSMB2Protocol $true -Force -ErrorAction SilentlyContinue; " +
                    "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-28502' -ErrorAction SilentlyContinue; " +
                    "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-32752' -ErrorAction SilentlyContinue"));
                await host.RunProcessAsync("netsh.exe", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes", true);
                await host.RunProcessAsync("netsh.exe", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes", true);
                foreach (string svc in new[] { "FDResPub", "fdPHost", "SSDPSRV", "upnphost", "LanmanWorkstation", "LanmanServer" })
                {
                    await host.RunProcessAsync("sc.exe", "config " + svc + " start= auto", true);
                    await host.RunProcessAsync("sc.exe", "start " + svc, true);
                }
                int stopCode = await host.RunProcessAsync("net.exe", "stop spooler", true);
                int startCode = await host.RunProcessAsync("net.exe", "start spooler", true);
                if (startCode != 0 && stopCode == 0)
                    host.AppendLog("[Warning] Spooler stopped but failed to start (code " + startCode + ").\n", Color.FromArgb(253, 224, 71));
                host.AppendLog("[OK] Client Printer & SMB/SMB2 fixes complete.\n", Color.FromArgb(134, 239, 172));
                host.SetStatus("Client Printer & SMB/SMB2 fixes complete.");
            }
            catch (Exception ex)
            {
                host.AppendLog("[Client Fix Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Client fix encountered an error.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog("FixClientSmb"); host.IsBusy = false; }
        }

        private async Task FixHostAndSmbAsync()
        {
            if (host.IsBusy) return;
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                host.SetStatus("Applying Host / Server Printer & SMB2 fixes...");
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Print", "RpcAuthnLevelPrivacyEnabled", 0);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2", 1);
                host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "RequireSecuritySignature", 0);
                await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(
                    "Set-SmbServerConfiguration -EnableSMB2Protocol $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue; " +
                    "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-28502' -ErrorAction SilentlyContinue; " +
                    "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-32752' -ErrorAction SilentlyContinue"));
                await host.RunProcessAsync("netsh.exe", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes", true);
                await host.RunProcessAsync("netsh.exe", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes", true);
                foreach (string svc in new[] { "FDResPub", "fdPHost", "SSDPSRV", "upnphost", "LanmanWorkstation", "LanmanServer" })
                {
                    await host.RunProcessAsync("sc.exe", "config " + svc + " start= auto", true);
                    await host.RunProcessAsync("sc.exe", "start " + svc, true);
                }
                int stopCode = await host.RunProcessAsync("net.exe", "stop spooler", true);
                int startCode = await host.RunProcessAsync("net.exe", "start spooler", true);
                if (startCode != 0 && stopCode == 0)
                    host.AppendLog("[Warning] Spooler stopped but failed to start (code " + startCode + ").\n", Color.FromArgb(253, 224, 71));
                host.AppendLog("[OK] Host / Server Printer & SMB2 fixes complete.\n", Color.FromArgb(134, 239, 172));
                host.SetStatus("Host / Server Printer & SMB2 fixes complete.");
            }
            catch (Exception ex)
            {
                host.AppendLog("[Host Fix Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Host fix encountered an error.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog("FixHostSmb"); host.IsBusy = false; }
        }

        private async Task RestartSpoolerAsync()
        {
            if (host.IsBusy) return;
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                await host.RunProcessAsync("net.exe", "stop spooler", true);
                string spool = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"spool\PRINTERS");
                int deleted = 0, failed = 0;
                if (Directory.Exists(spool))
                    foreach (string f in Directory.GetFiles(spool)) { try { File.Delete(f); deleted++; } catch { failed++; } }
                int startCode = await host.RunProcessAsync("net.exe", "start spooler", true);
                if (startCode == 0)
                {
                    host.AppendLog(string.Format("[OK] Print Spooler restarted. Removed {0} file(s){1}.\n", deleted, failed > 0 ? ", " + failed + " locked" : ""), Color.FromArgb(134, 239, 172));
                    host.SetStatus("Print Spooler restarted.");
                }
                else
                {
                    host.AppendLog("[Warning] Print Spooler start returned code " + startCode + ".\n", Color.FromArgb(253, 224, 71));
                    host.SetStatus("Spooler start returned code " + startCode);
                }
            }
            catch (Exception ex)
            {
                host.AppendLog("[Spooler Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Spooler restart error.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog("RestartSpooler"); host.IsBusy = false; }
        }

        private async Task RunSingleResetStepAsync(string title, string fileName, string arguments)
        {
            if (host.IsBusy) return;
            if (countdownTimer != null) countdownTimer.Stop();
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(25, false);
                host.SetStatus(title + "...");
                host.AppendLog(string.Format("\n>>> {0} ({1} {2})\n", title, fileName, arguments), Color.FromArgb(125, 211, 252));
                int code = await host.RunProcessAsync(fileName, arguments);
                host.AppendLog(string.Format("[Exit Code: {0}]\n", code), code == 0 ? Color.FromArgb(134, 239, 172) : Color.FromArgb(253, 224, 71));
                host.SetProgress(100, false);
                host.SetStatus(string.Format("{0} completed (Exit Code: {1}).", title, code));
            }
            catch (Exception ex)
            {
                host.AppendLog("[Reset Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus(title + " failed.");
            }
            finally { host.FinishRunLog("NetworkResetStep"); host.IsBusy = false; }
        }

        private async Task RunNetworkResetAsync()
        {
            if (host.IsBusy) return;
            var steps = new List<Tuple<string, string, string>>();
            if (chkWinsock.Checked) steps.Add(Tuple.Create("1. Resetting Winsock...", "netsh.exe", "winsock reset"));
            if (chkTcpIp.Checked) steps.Add(Tuple.Create("2. Resetting TCP/IP Stack...", "netsh.exe", "int ip reset"));
            if (chkDns.Checked) steps.Add(Tuple.Create("3. Flushing DNS Cache...", "ipconfig.exe", "/flushdns"));

            if (steps.Count == 0 && !chkRestart.Checked)
            {
                MessageBox.Show("Please check at least one Network Reset step before starting.", "No Steps Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            if (countdownTimer != null) countdownTimer.Stop();
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, false);
                host.AppendLog("\n=== Resetting Network Configuration ===\n", Color.FromArgb(125, 211, 252));
                int stepFail = 0;
                for (int i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    host.SetStatus(step.Item1);
                    host.AppendLog(step.Item1 + "\n", Color.FromArgb(253, 224, 71));
                    int code = await host.RunProcessAsync(step.Item2, step.Item3);
                    if (code != 0) stepFail++;
                    host.SetProgress((int)(((i + 1) / (double)Math.Max(1, steps.Count)) * 100), false);
                }
                if (steps.Count == 0) host.SetProgress(100, false);

                if (stepFail == 0)
                    host.AppendLog(string.Format("[OK] Completed {0} Network Reset step(s).\n", steps.Count), Color.FromArgb(134, 239, 172));
                else
                    host.AppendLog(string.Format("[Warning] {0} of {1} Network Reset step(s) returned non-zero.\n", stepFail, steps.Count), Color.FromArgb(253, 224, 71));

                if (chkRestart.Checked)
                {
                    int delaySeconds = (int)numRestartSeconds.Value;
                    DialogResult confirm = MessageBox.Show(
                        string.Format("Network reset steps finished.\n\nSchedule computer restart in {0} seconds?", delaySeconds),
                        "Confirm System Restart", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                    if (confirm == DialogResult.Yes)
                    {
                        string shutdownArgs = string.Format("/r /t {0} /c \"Restarting to complete network reset...\"", delaySeconds);
                        int shutCode = await host.RunProcessAsync("shutdown.exe", shutdownArgs);
                        if (shutCode == 0)
                        {
                            remainingRestartSeconds = delaySeconds;
                            if (btnAbortCountdown != null) btnAbortCountdown.Enabled = true;
                            if (countdownTimer != null) countdownTimer.Start();
                            host.SetStatus(string.Format("Restart scheduled! Rebooting in {0} seconds...", remainingRestartSeconds));
                            return;
                        }
                    }
                    else
                    {
                        host.AppendLog("[Info] System restart skipped by user. Please restart manually later.\n", Color.FromArgb(251, 191, 36));
                    }
                }
                host.SetStatus(stepFail == 0 ? "Network Reset completed." : "Network Reset completed with warnings.");
            }
            catch (Exception ex)
            {
                host.AppendLog("[Reset Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Network Reset error.");
            }
            finally { host.FinishRunLog("NetworkReset"); host.IsBusy = false; }
        }

        private async Task AbortCountdownAsync()
        {
            if (btnAbortCountdown == null || !btnAbortCountdown.Enabled) return;
            btnAbortCountdown.Enabled = false;
            if (countdownTimer != null) countdownTimer.Stop();
            await host.RunProcessAsync("shutdown.exe", "/a");
            host.SetStatus("Scheduled system restart aborted.");
            host.AppendLog("[Aborted] Scheduled system restart was cancelled (shutdown /a).\n", Color.FromArgb(251, 191, 36));
        }

        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            remainingRestartSeconds--;
            if (remainingRestartSeconds <= 0)
            {
                countdownTimer.Stop();
                if (btnAbortCountdown != null) btnAbortCountdown.Enabled = false;
                host.SetStatus("Restarting computer now...");
            }
            else
            {
                host.SetStatus(string.Format("Restarting computer in {0} seconds... (Click 'Abort Pending Restart' to cancel)", remainingRestartSeconds));
            }
        }
    }
}
