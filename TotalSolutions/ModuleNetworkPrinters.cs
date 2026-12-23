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
        private Button btnRunNetReset;

        public ModuleNetworkPrinters(ISuiteHost suiteHost)
        {
            host = suiteHost;
            Dock = DockStyle.Fill;
            AutoScroll = true;
            Padding = new Padding(14, 10, 14, 10);
            InitializeUi();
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

            // Card 3: Quick Network Reset (Winsock / TCP-IP / DNS)
            grpReset = new Panel { Location = new Point(14, 326), Size = new Size(920, 74), Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, BorderStyle = BorderStyle.FixedSingle };
            grpResetBar = new Panel { Dock = DockStyle.Left, Width = 5 };
            grpReset.Controls.Add(grpResetBar);

            Label lNetTitle = new Label { Text = "Quick Network Stack Reset:", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 10), AutoSize = true };
            chkWinsock = new CheckBox { Text = "Winsock Reset", Checked = true, AutoSize = true, Location = new Point(18, 38) };
            chkTcpIp = new CheckBox { Text = "TCP/IP Reset", Checked = true, AutoSize = true, Location = new Point(150, 38) };
            chkDns = new CheckBox { Text = "Flush DNS", Checked = true, AutoSize = true, Location = new Point(275, 38) };
            chkWinsock.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkTcpIp.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkDns.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();

            btnRunNetReset = new Button { Text = "\u25B6 Start Selected Reset (3)", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(566, 20), Size = new Size(260, 36), Cursor = Cursors.Hand };
            btnRunNetReset.FlatAppearance.BorderSize = 0;
            btnRunNetReset.Click += async (s, e) => await RunNetworkResetAsync();

            grpReset.Controls.AddRange(new Control[] { lNetTitle, chkWinsock, chkTcpIp, chkDns, btnRunNetReset });

            Controls.Add(grpConnect);
            Controls.Add(grpFixes);
            Controls.Add(grpReset);
            UpdateResetStartButtonLabel();
        }

        private void UpdateResetStartButtonLabel()
        {
            int count = 0;
            if (chkWinsock != null && chkWinsock.Checked) count++;
            if (chkTcpIp != null && chkTcpIp.Checked) count++;
            if (chkDns != null && chkDns.Checked) count++;
            if (btnRunNetReset != null)
                btnRunNetReset.Text = string.Format("\u25B6 Start Selected Reset ({0})", count);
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
                await host.RunProcessAsync("cmdkey.exe", string.Format("/add:{0} /user:{1} /pass:{2}", QuoteCliArg(targetHost), QuoteCliArg(u), QuoteCliArg(p)), true);
            await host.RunProcessAsync("net.exe", string.Format("use \"\\\\{0}\\IPC$\" {1} /user:{2}", targetHost, QuoteCliArg(p), QuoteCliArg(u)), true);
            return !chkSaveCreds.Checked;
        }

        private async Task CleanupTempIpcAsync(string targetHost, bool shouldClean)
        {
            if (shouldClean && !string.IsNullOrEmpty(targetHost))
                await host.RunProcessAsync("net.exe", string.Format("use \"\\\\{0}\\IPC$\" /delete /y", targetHost), true);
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
                    else if (c is TextBox || c is ListBox) { c.BackColor = t.Input; c.ForeColor = t.Text; }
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
            btnRunNetReset.BackColor = t.Btn2;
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
                            if (string.IsNullOrEmpty(t) || t.StartsWith("[")) continue;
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
                        host.AppendLog("No shared printers found. Try 'Fix Client PC + SMB/SMB2 Sharing' first.\n", Color.FromArgb(253, 224, 71));
                        host.SetStatus("No shared printers found.");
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

        private async Task RunNetworkResetAsync()
        {
            if (host.IsBusy) return;
            if (!chkWinsock.Checked && !chkTcpIp.Checked && !chkDns.Checked)
            {
                MessageBox.Show("Please check at least one Network Reset step before starting.", "No Steps Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                int stepsRun = 0, stepFail = 0;
                if (chkWinsock.Checked) { stepsRun++; if (await host.RunProcessAsync("netsh.exe", "winsock reset") != 0) stepFail++; }
                if (chkTcpIp.Checked) { stepsRun++; if (await host.RunProcessAsync("netsh.exe", "int ip reset") != 0) stepFail++; }
                if (chkDns.Checked) { stepsRun++; if (await host.RunProcessAsync("ipconfig.exe", "/flushdns") != 0) stepFail++; }
                if (stepFail == 0)
                {
                    host.AppendLog(string.Format("[OK] Completed {0} Network Reset step(s).\n", stepsRun), Color.FromArgb(134, 239, 172));
                    host.SetStatus("Network Reset completed.");
                }
                else
                {
                    host.AppendLog(string.Format("[Warning] {0} of {1} Network Reset step(s) returned non-zero.\n", stepFail, stepsRun), Color.FromArgb(253, 224, 71));
                    host.SetStatus("Network Reset completed with warnings.");
                }
            }
            catch (Exception ex)
            {
                host.AppendLog("[Reset Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Network Reset error.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog("NetworkReset"); host.IsBusy = false; }
        }
    }
}
