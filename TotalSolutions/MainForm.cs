using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TotalSolutionsSuite
{
    public sealed class MainForm : Form, ISuiteHost
    {
        private ThemePalette currentTheme = ThemePalette.Get(0);
        private readonly StringBuilder currentRunLog = new StringBuilder();
        private int activeTabIndex = 0;

        private Panel headerPanel;
        private Panel headerAccent;
        private Label lblTitle;
        private Label lblSubtitle;
        private Label lblTheme;
        private ComboBox cmbTheme;
        private Label lblResolution;
        private ComboBox cmbResolution;
        private bool isApplyingResolution;

        private Panel navBar;
        private Button btnTabSystem;
        private Button btnTabRemote;
        private Button btnTabNetwork;

        private Panel contentHost;
        private ModuleSystemToolkit modSystem;
        private ModuleRemoteViewers modRemote;
        private ModuleNetworkPrinters modNetwork;

        private Panel bottomLogPanel;
        private Panel logHeaderRow;
        private Panel logSpacer;
        private Label lblStatus;
        private CheckBox chkAutoExport;
        private Button btnExportLog;
        private Button btnAbortRestart;
        private Button btnClearLog;
        private ProgressBar progressBar;
        private RichTextBox txtLog;

        private bool isBusy;
        public bool IsBusy
        {
            get { return isBusy; }
            set
            {
                isBusy = value;
                SetShellBusyState(value);
            }
        }
        public ThemePalette CurrentTheme { get { return currentTheme; } }

        public MainForm()
        {
            InitializeUi();
            ApplyTheme(0);
            this.FormClosing += (s, e) =>
            {
                if (isBusy)
                {
                    e.Cancel = true;
                    MessageBox.Show("An operation is currently running. Please wait for it to finish before closing.", "Operation In Progress", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            AppendLog("Total Solutions Suite v1.7.0 ready. Auto-export timestamped .log is enabled.\n", Color.FromArgb(125, 211, 252));
        }

        private void SetShellBusyState(bool busy)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                try { BeginInvoke(new Action<bool>(SetShellBusyState), busy); } catch { }
                return;
            }
            if (cmbTheme != null) cmbTheme.Enabled = !busy;
            if (cmbResolution != null) cmbResolution.Enabled = !busy;
            if (chkAutoExport != null) chkAutoExport.Enabled = !busy;
            if (btnClearLog != null) btnClearLog.Enabled = !busy;
            if (btnExportLog != null) btnExportLog.Enabled = !busy;
            if (btnAbortRestart != null) btnAbortRestart.Enabled = !busy;
            if (modSystem != null) modSystem.SetControlsEnabled(!busy);
            if (modRemote != null) modRemote.SetControlsEnabled(!busy);
            if (modNetwork != null) modNetwork.SetControlsEnabled(!busy);
        }

        private void InitializeUi()
        {
            Text = string.Format("Total Solutions Suite v1.7.0 ({0}-bit Mode)", IntPtr.Size == 8 ? "64" : "32");
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            Size = new Size(1340, 728);
            StartPosition = FormStartPosition.CenterScreen;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);
            try { Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath); } catch { }

            // 1. Header
            headerPanel = new Panel { Dock = DockStyle.Top, Height = 72, Padding = new Padding(16, 10, 16, 10) };
            headerAccent = new Panel { Dock = DockStyle.Top, Height = 4 };
            headerPanel.Controls.Add(headerAccent);

            Panel themeBox = new Panel { Dock = DockStyle.Right, Width = 408, BackColor = Color.Transparent };
            lblResolution = new Label { Text = "Size:", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), Location = new Point(2, 24), AutoSize = true };
            cmbResolution = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.75f), Location = new Point(40, 20), Size = new Size(134, 24) };
            cmbResolution.Items.AddRange(new object[] { "1024 (Compact)", "1366 (Standard)", "1900 (Large)" });
            int workW = Screen.PrimaryScreen != null ? Screen.PrimaryScreen.WorkingArea.Width : 1366;
            cmbResolution.SelectedIndex = workW < 1280 ? 0 : (workW < 1700 ? 1 : 2);
            cmbResolution.SelectedIndexChanged += (s, e) => ApplyResolutionPreset(cmbResolution.SelectedIndex, true);

            lblTheme = new Label { Text = "Theme:", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), Location = new Point(186, 24), AutoSize = true };
            cmbTheme = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 8.75f), Location = new Point(242, 20), Size = new Size(156, 24) };
            cmbTheme.Items.AddRange(new object[] { "Warm Paper & Sage", "Nord Frost Dark", "Soft Slate Mist" });
            cmbTheme.SelectedIndex = 0;
            cmbTheme.SelectedIndexChanged += (s, e) => ApplyTheme(cmbTheme.SelectedIndex);
            themeBox.Controls.Add(lblResolution);
            themeBox.Controls.Add(cmbResolution);
            themeBox.Controls.Add(lblTheme);
            themeBox.Controls.Add(cmbTheme);

            lblTitle = new Label { Text = "Total Solutions Suite v1.7.0", Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold), Location = new Point(18, 12), AutoSize = true };
            string admin = Program.IsAdministrator() ? "Administrator Mode" : "Standard User (Run as Admin Recommended)";
            lblSubtitle = new Label { Text = "System Toolkit & Queue  |  Remote Viewers Pro  |  Shared Printers & SMB/SMB2   •   " + admin, Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), Location = new Point(20, 42), AutoSize = true };

            headerPanel.Controls.Add(themeBox);
            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // 2. Pill Navigation Bar
            navBar = new Panel { Dock = DockStyle.Top, Height = 46, Padding = new Padding(16, 7, 16, 7) };
            btnTabSystem = CreateNavButton("1. System Toolkit && Queue", new Point(16, 7), 220, 0);
            btnTabRemote = CreateNavButton("2. Remote Viewers Pro", new Point(246, 7), 200, 1);
            btnTabNetwork = CreateNavButton("3. Shared Printers && Network", new Point(456, 7), 235, 2);
            navBar.Controls.AddRange(new Control[] { btnTabSystem, btnTabRemote, btnTabNetwork });

            // 3. Bottom Docked Console Log
            bottomLogPanel = new Panel { Dock = DockStyle.Bottom, Height = 215, Padding = new Padding(16, 8, 16, 12) };
            logHeaderRow = new Panel { Dock = DockStyle.Top, Height = 30 };

            lblStatus = new Label { Text = "Ready.", Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            chkAutoExport = new CheckBox { Text = "Auto-export .log", Checked = true, Dock = DockStyle.Right, Width = 130, Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };

            btnExportLog = new Button { Text = "Export Log", Dock = DockStyle.Right, Width = 92, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold), Cursor = Cursors.Hand };
            btnExportLog.Click += (s, e) => ExportLogFile("ManualExport", true);

            btnAbortRestart = new Button { Text = "Abort Restart", Dock = DockStyle.Right, Width = 104, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold), ForeColor = Color.White, Cursor = Cursors.Hand };
            btnAbortRestart.FlatAppearance.BorderSize = 0;
            btnAbortRestart.Click += async (s, e) =>
            {
                if (IsBusy) return;
                try
                {
                    IsBusy = true;
                    BeginRunLog();
                    SetStatus("Aborting any pending Windows restart...");
                    AppendLog("\n=== Abort Pending Restart (shutdown /a) ===\n", Color.FromArgb(125, 211, 252));
                    int code = await RunProcessAsync("shutdown.exe", "/a");
                    SetStatus(code == 0 ? "Pending Windows restart aborted." : "No pending Windows restart found (code " + code + ").");
                }
                finally { IsBusy = false; }
            };

            btnClearLog = new Button { Text = "Clear Log", Dock = DockStyle.Right, Width = 86, FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.25f), Cursor = Cursors.Hand };
            btnClearLog.Click += (s, e) => { txtLog.Clear(); currentRunLog.Clear(); };

            logHeaderRow.Controls.Add(lblStatus);
            logHeaderRow.Controls.Add(chkAutoExport);
            logHeaderRow.Controls.Add(btnExportLog);
            logHeaderRow.Controls.Add(btnAbortRestart);
            logHeaderRow.Controls.Add(btnClearLog);

            progressBar = new ProgressBar { Dock = DockStyle.Top, Height = 10, Style = ProgressBarStyle.Continuous };
            logSpacer = new Panel { Dock = DockStyle.Top, Height = 6 };
            txtLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Consolas", 9.25f),
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                ScrollBars = RichTextBoxScrollBars.Vertical,
                WordWrap = true,
                HideSelection = false
            };

            bottomLogPanel.Controls.Add(txtLog);
            bottomLogPanel.Controls.Add(logSpacer);
            bottomLogPanel.Controls.Add(progressBar);
            bottomLogPanel.Controls.Add(logHeaderRow);

            // 4. Center Module Host
            contentHost = new Panel { Dock = DockStyle.Fill };
            modSystem = new ModuleSystemToolkit(this);
            modRemote = new ModuleRemoteViewers(this) { Visible = false };
            modNetwork = new ModuleNetworkPrinters(this) { Visible = false };
            contentHost.Controls.Add(modSystem);
            contentHost.Controls.Add(modRemote);
            contentHost.Controls.Add(modNetwork);

            Controls.Add(contentHost);
            Controls.Add(bottomLogPanel);
            Controls.Add(navBar);
            Controls.Add(headerPanel);
            ApplyResolutionPreset(cmbResolution.SelectedIndex, true);
        }

        private void ApplyResolutionPreset(int index, bool center)
        {
            if (isApplyingResolution) return;
            isApplyingResolution = true;
            try
            {
                Rectangle wa = Screen.FromControl(this).WorkingArea;
                int targetW, targetH, logH;
                if (index == 0)
                {
                    targetW = 1024;
                    targetH = 700;
                    logH = 160;
                }
                else if (index == 2)
                {
                    targetW = 1860;
                    targetH = 960;
                    logH = 250;
                }
                else
                {
                    targetW = 1340;
                    targetH = 728;
                    logH = 200;
                }

                targetW = Math.Min(targetW, Math.Max(980, wa.Width - 16));
                targetH = Math.Min(targetH, Math.Max(660, wa.Height - 16));

                SuspendLayout();
                if (bottomLogPanel != null) bottomLogPanel.Height = logH;
                Size = new Size(targetW, targetH);
                if (center)
                {
                    Location = new Point(
                        wa.Left + Math.Max(0, (wa.Width - Width) / 2),
                        wa.Top + Math.Max(0, (wa.Height - Height) / 2));
                }
                ResumeLayout(true);
                if (modNetwork != null) modNetwork.PerformLayout();
                if (modRemote != null) modRemote.PerformLayout();
                if (modSystem != null) modSystem.PerformLayout();
            }
            finally { isApplyingResolution = false; }
        }

        private Button CreateNavButton(string text, Point loc, int width, int tabIndex)
        {
            Button b = new Button
            {
                Text = text,
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                Location = loc,
                Size = new Size(width, 32),
                Cursor = Cursors.Hand
            };
            b.Click += (s, e) => SwitchTab(tabIndex);
            return b;
        }

        private void SwitchTab(int index)
        {
            activeTabIndex = index;
            modSystem.Visible = (index == 0);
            modRemote.Visible = (index == 1);
            modNetwork.Visible = (index == 2);
            StyleNavButtons();
        }

        private void StyleNavButtons()
        {
            ThemePalette t = currentTheme;
            Button[] btns = new[] { btnTabSystem, btnTabRemote, btnTabNetwork };
            for (int i = 0; i < btns.Length; i++)
            {
                bool active = (i == activeTabIndex);
                btns[i].BackColor = active ? t.Btn1 : t.Bg;
                btns[i].ForeColor = active ? Color.White : t.SubText;
                btns[i].FlatAppearance.BorderSize = active ? 0 : 1;
                btns[i].FlatAppearance.BorderColor = t.Border;
            }
        }

        private void ApplyTheme(int index)
        {
            currentTheme = ThemePalette.Get(index);
            ThemePalette t = currentTheme;

            BackColor = t.Bg; ForeColor = t.Text;
            headerPanel.BackColor = t.Card;
            headerAccent.BackColor = t.Btn1;
            lblTitle.ForeColor = t.Text;
            lblSubtitle.ForeColor = Program.IsAdministrator() ? t.Btn1 : t.Danger;
            lblResolution.ForeColor = t.SubText;
            cmbResolution.BackColor = t.Input;
            cmbResolution.ForeColor = t.Text;
            lblTheme.ForeColor = t.SubText;
            cmbTheme.BackColor = t.Input;
            cmbTheme.ForeColor = t.Text;
            navBar.BackColor = t.Card;
            contentHost.BackColor = t.Bg;

            bottomLogPanel.BackColor = t.Card;
            logHeaderRow.BackColor = t.Card;
            logSpacer.BackColor = t.Card;
            lblStatus.ForeColor = t.Text;
            chkAutoExport.ForeColor = t.Text;
            btnExportLog.BackColor = t.Bg; btnExportLog.ForeColor = t.Text; btnExportLog.FlatAppearance.BorderColor = t.Border;
            btnAbortRestart.BackColor = t.Danger;
            btnClearLog.BackColor = t.Bg; btnClearLog.ForeColor = t.Text; btnClearLog.FlatAppearance.BorderColor = t.Border;
            txtLog.BackColor = t.LogBg; txtLog.ForeColor = t.LogText;

            StyleNavButtons();
            modSystem.ApplyTheme(t);
            modRemote.ApplyTheme(t);
            modNetwork.ApplyTheme(t);
        }

        // --- ISuiteHost Implementation ---
        public void SetStatus(string text)
        {
            if (IsDisposed || lblStatus == null || lblStatus.IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<string>(SetStatus), text); } catch { } return; }
            lblStatus.Text = text;
        }

        public void SetProgress(int value, bool marquee)
        {
            if (IsDisposed || progressBar == null || progressBar.IsDisposed) return;
            if (InvokeRequired) { try { BeginInvoke(new Action<int, bool>(SetProgress), value, marquee); } catch { } return; }
            progressBar.Style = marquee ? ProgressBarStyle.Marquee : ProgressBarStyle.Continuous;
            if (!marquee) progressBar.Value = Math.Max(0, Math.Min(100, value));
        }

        public void AppendLog(string text, Color color)
        {
            if (IsDisposed || txtLog == null || txtLog.IsDisposed) return;
            if (txtLog.InvokeRequired) { try { txtLog.BeginInvoke(new Action<string, Color>(AppendLog), text, color); } catch { } return; }
            currentRunLog.Append(text);
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.SelectionLength = 0;
            txtLog.SelectionColor = color;
            txtLog.AppendText(text);
            txtLog.ScrollToCaret();
        }

        public void BeginRunLog() { currentRunLog.Clear(); }

        public void FinishRunLog(string operationTag)
        {
            if (chkAutoExport != null && chkAutoExport.Checked)
                ExportLogFile(operationTag, false);
        }

        private void ExportLogFile(string opTag, bool showPopup)
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                string dir = Path.Combine(!string.IsNullOrEmpty(exeDir) ? exeDir : Environment.CurrentDirectory, "Logs");
                if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                string file = Path.Combine(dir, string.Format("TotalSolutions_{0}_{1}.log", opTag, DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss")));
                StringBuilder sb = new StringBuilder();
                sb.AppendLine("Total Solutions Suite v1.7.0 — Run Log");
                sb.AppendLine("Timestamp : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("Operation : " + opTag);
                sb.AppendLine("Computer  : " + Environment.MachineName + " | User: " + Environment.UserName);
                sb.AppendLine("================================================================================");
                sb.Append(currentRunLog.Length > 0 ? currentRunLog.ToString() : txtLog.Text);
                File.WriteAllText(file, sb.ToString(), Encoding.UTF8);
                AppendLog("[Log Exported] " + file + "\n", Color.FromArgb(125, 211, 252));
                if (showPopup) MessageBox.Show("Log exported to:\n" + file, "Log Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                AppendLog("[Log Export Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                if (showPopup) MessageBox.Show("Failed to export log:\n" + ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        public Task<int> RunProcessAsync(string fileName, string arguments, bool silent = false, int timeoutMs = 300000)
        {
            return Task.Run(() =>
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.Default,
                        StandardErrorEncoding = Encoding.Default,
                        CreateNoWindow = true
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return -1;
                        p.OutputDataReceived += (s, e) => { if (!silent && !string.IsNullOrEmpty(e.Data)) AppendLog(e.Data + "\n", currentTheme.LogText); };
                        p.ErrorDataReceived += (s, e) => { if (!silent && !string.IsNullOrEmpty(e.Data)) AppendLog(e.Data + "\n", Color.FromArgb(252, 165, 165)); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(timeoutMs))
                        {
                            try { p.Kill(); } catch { }
                            if (!silent) AppendLog("[Process Timeout] Command timed out and was terminated.\n", Color.FromArgb(248, 113, 113));
                            return -1;
                        }
                        p.WaitForExit();
                        return p.ExitCode;
                    }
                }
                catch (Exception ex) { if (!silent) AppendLog("[Process Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113)); return -1; }
            });
        }

        public Task<string> RunProcessCaptureAsync(string fileName, string arguments, int timeoutMs = 30000)
        {
            return Task.Run(() =>
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = fileName,
                        Arguments = arguments,
                        UseShellExecute = false,
                        RedirectStandardOutput = true,
                        RedirectStandardError = true,
                        StandardOutputEncoding = Encoding.Default,
                        StandardErrorEncoding = Encoding.Default,
                        CreateNoWindow = true
                    };
                    StringBuilder outSb = new StringBuilder();
                    StringBuilder errSb = new StringBuilder();
                    object sync = new object();
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return "";
                        p.OutputDataReceived += (s, e) => { if (e.Data != null) lock (sync) { outSb.AppendLine(e.Data); } };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) lock (sync) { errSb.AppendLine(e.Data); } };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(timeoutMs))
                        {
                            try { p.Kill(); } catch { }
                            return outSb.ToString() + "\n" + errSb.ToString() + "\n[Timed Out]";
                        }
                        p.WaitForExit();
                        return outSb.ToString() + "\n" + errSb.ToString();
                    }
                }
                catch (Exception ex) { return ex.Message; }
            });
        }

        public void SetRegDword(RegistryKey root, string subKeyPath, string name, int value)
        {
            try
            {
                using (RegistryKey key = root.CreateSubKey(subKeyPath))
                    if (key != null) { key.SetValue(name, value, RegistryValueKind.DWord); AppendLog(string.Format("Registry: {0}\\{1} = {2}\n", subKeyPath, name, value), Color.FromArgb(182, 193, 209)); }
            }
            catch (Exception ex) { AppendLog("[Reg Warning] " + ex.Message + "\n", Color.FromArgb(253, 224, 71)); }
        }
    }
}
