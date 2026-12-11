using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TotalSolutionsSuite
{
    public sealed class RemoteViewerItem
    {
        public string Name;
        public string Description;
        public string WingetId;
        public string[] RegistryKeywords;
        public string[] ProcessNames;
        public string[] ServiceNames;
        public string[] LeftoverDirs;
        public string FallbackInstallPs;
        public bool DefaultInstall;
        public CheckBox CheckControl;
        public Label StatusBadge;
    }

    public sealed class ModuleRemoteViewers : UserControl
    {
        private readonly ISuiteHost host;
        private readonly List<RemoteViewerItem> tools = new List<RemoteViewerItem>();

        private Panel actionBar;
        private Panel optionsBar;
        private Panel toolsContainer;
        private Button btnUninstallAndInstall;
        private Button btnUninstallAll;
        private Button btnInstallChosen;
        private Button btnClearAnyDesk;
        private Button btnRefresh;
        private Button btnSelRecommended;
        private Button btnSelAll;
        private Button btnSelNone;
        private CheckBox chkDeepClean;
        private CheckBox chkSetVncPass;
        private Button btnSetVncPass;
        private string vncPrePassword = "";

        public ModuleRemoteViewers(ISuiteHost suiteHost)
        {
            host = suiteHost;
            Dock = DockStyle.Fill;
            InitializeTools();
            InitializeUi();
            RefreshDetection();
        }

        private void InitializeTools()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            tools.Add(new RemoteViewerItem
            {
                Name = "AnyDesk",
                Description = "Fast, lightweight remote desktop tool (winget + direct silent setup).",
                WingetId = "AnyDesk.AnyDesk",
                RegistryKeywords = new[] { "AnyDesk" },
                ProcessNames = new[] { "AnyDesk" },
                ServiceNames = new[] { "AnyDesk" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "AnyDesk"), Path.Combine(pf, "AnyDesk"), Path.Combine(pd, "AnyDesk"), Path.Combine(ad, "AnyDesk") },
                DefaultInstall = true,
                FallbackInstallPs =
                    "$u='https://download.anydesk.com/AnyDesk.exe'; $dest=Join-Path $env:TEMP 'AnyDeskSetup.exe'; " +
                    "$pfBase=if(${env:ProgramFiles(x86)}){${env:ProgramFiles(x86)}}elseif($env:ProgramFiles){$env:ProgramFiles}else{'C:\\Program Files (x86)'}; " +
                    "$dir=Join-Path $pfBase 'AnyDesk'; " +
                    "New-Item -ItemType Directory -Force -Path $dir | Out-Null; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u,$dest); Start-Process -FilePath $dest -ArgumentList @('--install',$dir,'--start-with-win','--create-shortcuts','--create-desktop-icon','--silent') -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "RustDesk",
                Description = "Open-source remote desktop client (winget + GitHub latest release).",
                WingetId = "RustDesk.RustDesk",
                RegistryKeywords = new[] { "RustDesk" },
                ProcessNames = new[] { "rustdesk" },
                ServiceNames = new[] { "RustDesk" },
                LeftoverDirs = new[] { Path.Combine(pf, "RustDesk"), Path.Combine(pfx86, "RustDesk"), Path.Combine(ad, "RustDesk") },
                DefaultInstall = true,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                    "$rel=Invoke-RestMethod -Uri 'https://api.github.com/repos/rustdesk/rustdesk/releases/latest' -Headers @{'User-Agent'='TotalSolutions'}; " +
                    "$asset=$rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' -and $_.name -notmatch 'sciter' } | Select-Object -First 1; " +
                    "if (-not $asset) { $asset=$rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' } | Select-Object -First 1 }; " +
                    "if (-not $asset) { throw 'RustDesk release asset not found.' }; " +
                    "$dest=Join-Path $env:TEMP $asset.name; if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL $asset.browser_download_url -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { (New-Object System.Net.WebClient).DownloadFile($asset.browser_download_url, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '--silent-install' -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "TeamViewer",
                Description = "Remote support & unattended access (winget + silent setup).",
                WingetId = "TeamViewer.TeamViewer",
                RegistryKeywords = new[] { "TeamViewer" },
                ProcessNames = new[] { "TeamViewer", "TeamViewer_Service" },
                ServiceNames = new[] { "TeamViewer" },
                LeftoverDirs = new[] { Path.Combine(pf, "TeamViewer"), Path.Combine(pfx86, "TeamViewer"), Path.Combine(ad, "TeamViewer") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$u='https://download.teamviewer.com/download/TeamViewer_Setup_x64.exe'; $dest=Join-Path $env:TEMP 'TeamViewer_Setup.exe'; " +
                    "[Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; (New-Object System.Net.WebClient).DownloadFile($u,$dest); " +
                    "Start-Process $dest -ArgumentList '/S' -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "UltraViewer",
                Description = "Lightweight remote support tool (winget + Inno silent setup).",
                WingetId = "UltraViewer.UltraViewer",
                RegistryKeywords = new[] { "UltraViewer" },
                ProcessNames = new[] { "UltraViewer_Desktop", "UltraViewer_Service" },
                ServiceNames = new[] { "UltraViewerService" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "UltraViewer"), Path.Combine(pf, "UltraViewer"), Path.Combine(ad, "UltraViewer") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                    "$u='https://www.ultraviewer.net/en/UltraViewer_setup_6.6_en.exe'; " +
                    "try { $html=(Invoke-WebRequest -Uri 'https://www.ultraviewer.net/en/download.html' -UseBasicParsing -Headers @{'User-Agent'='Mozilla/5.0'}).Content; " +
                    "if ($html -match 'UltraViewer_setup_[0-9\\.]+_en\\.exe') { $u='https://www.ultraviewer.net/en/'+$Matches[0] } } catch {}; " +
                    "$dest=Join-Path $env:TEMP 'UltraViewer_setup.exe'; if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc=New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u,$dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "TightVNC",
                Description = "Classic VNC server & viewer (supports pre-set VNC password via MSI).",
                WingetId = "GlavSoft.TightVNC",
                RegistryKeywords = new[] { "TightVNC" },
                ProcessNames = new[] { "tvnserver", "tvnviewer" },
                ServiceNames = new[] { "tvnserver" },
                LeftoverDirs = new[] { Path.Combine(pf, "TightVNC"), Path.Combine(pfx86, "TightVNC") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$arch=if([Environment]::Is64BitOperatingSystem){'64bit'}else{'32bit'}; $u=\"https://www.tightvnc.com/download/2.8.84/tightvnc-2.8.84-gpl-setup-$arch.msi\"; " +
                    "$dest=Join-Path $env:TEMP 'tightvnc_setup.msi'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u,$dest); Start-Process 'msiexec.exe' -ArgumentList \"/i `\"$dest`\" /quiet /norestart\" -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "UltraVNC",
                Description = "Open-source VNC server & viewer (supports encrypted pre-set VNC password).",
                WingetId = "uvncbvba.UltraVNC",
                RegistryKeywords = new[] { "UltraVNC" },
                ProcessNames = new[] { "winvnc", "vncviewer" },
                ServiceNames = new[] { "uvnc_service" },
                LeftoverDirs = new[] { Path.Combine(pf, "uvnc bvba"), Path.Combine(pfx86, "uvnc bvba"), Path.Combine(pf, "UltraVNC"), Path.Combine(pfx86, "UltraVNC") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; [Net.ServicePointManager]::SecurityProtocol=[Net.SecurityProtocolType]::Tls12; " +
                    "$arch=if([Environment]::Is64BitOperatingSystem){'X64'}else{'X86'}; $u=\"https://uvnc.com/component/jdownloads/send/0-/UltraVNC_1_4_3_6_${arch}_Setup.exe\"; " +
                    "$dest=Join-Path $env:TEMP 'UltraVNC_Setup.exe'; if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc=New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u,$dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait"
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "RealVNC Viewer",
                Description = "RealVNC Viewer & Server client (winget install/uninstall).",
                WingetId = "RealVNC.VNCViewer",
                RegistryKeywords = new[] { "VNC Viewer", "VNC Server", "RealVNC" },
                ProcessNames = new[] { "vncviewer", "vncserver" },
                ServiceNames = new[] { "vncserver" },
                LeftoverDirs = new[] { Path.Combine(pf, "RealVNC"), Path.Combine(pfx86, "RealVNC") },
                DefaultInstall = false,
                FallbackInstallPs = ""
            });

            tools.Add(new RemoteViewerItem
            {
                Name = "Chrome Remote Desktop",
                Description = "Google Chrome Remote Desktop Host.",
                WingetId = "Google.ChromeRemoteDesktopHost",
                RegistryKeywords = new[] { "Chrome Remote Desktop" },
                ProcessNames = new[] { "remoting_host" },
                ServiceNames = new[] { "chromoting" },
                LeftoverDirs = new[] { Path.Combine(pfx86, @"Google\Chrome Remote Desktop") },
                DefaultInstall = false,
                FallbackInstallPs = ""
            });
        }

        private void InitializeUi()
        {
            actionBar = new Panel { Dock = DockStyle.Top, Height = 50, Padding = new Padding(14, 8, 14, 8) };
            btnUninstallAndInstall = new Button { Text = "\u25B6 Start Uninstall && Install (0)", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(14, 8), Size = new Size(252, 34), Cursor = Cursors.Hand };
            btnUninstallAndInstall.FlatAppearance.BorderSize = 0;
            btnUninstallAndInstall.Click += async (s, e) => await ExecuteWorkflowAsync(true, true);

            btnUninstallAll = new Button { Text = "Uninstall All Only", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(274, 8), Size = new Size(132, 34), Cursor = Cursors.Hand };
            btnUninstallAll.FlatAppearance.BorderSize = 0;
            btnUninstallAll.Click += async (s, e) => await ExecuteWorkflowAsync(true, false);

            btnInstallChosen = new Button { Text = "\u25B6 Start Install Chosen (0)", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(414, 8), Size = new Size(192, 34), Cursor = Cursors.Hand };
            btnInstallChosen.FlatAppearance.BorderSize = 0;
            btnInstallChosen.Click += async (s, e) => await ExecuteWorkflowAsync(false, true);

            btnClearAnyDesk = new Button { Text = "Clear AnyDesk Config", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(614, 8), Size = new Size(152, 34), Cursor = Cursors.Hand };
            btnClearAnyDesk.FlatAppearance.BorderSize = 0;
            btnClearAnyDesk.Click += async (s, e) => await ClearAnyDeskConfigOnlyAsync();

            btnRefresh = new Button { Text = "Refresh", Font = new Font("Segoe UI", 8.75f), FlatStyle = FlatStyle.Flat, Location = new Point(774, 8), Size = new Size(78, 34), Cursor = Cursors.Hand };
            btnRefresh.Click += (s, e) => RefreshDetection();

            actionBar.Controls.Add(btnUninstallAndInstall);
            actionBar.Controls.Add(btnUninstallAll);
            actionBar.Controls.Add(btnInstallChosen);
            actionBar.Controls.Add(btnClearAnyDesk);
            actionBar.Controls.Add(btnRefresh);

            optionsBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 40,
                Padding = new Padding(14, 6, 14, 4),
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            chkDeepClean = new CheckBox
            {
                Text = "Deep clean leftover folders",
                Checked = true,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Margin = new Padding(2, 5, 24, 0),
                Cursor = Cursors.Hand
            };
            chkSetVncPass = new CheckBox
            {
                Text = "Pre-set VNC password (TightVNC / UltraVNC)",
                Checked = false,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Margin = new Padding(0, 5, 14, 0),
                Cursor = Cursors.Hand
            };
            chkSetVncPass.CheckedChanged += (s, e) =>
            {
                if (chkSetVncPass.Checked && string.IsNullOrEmpty(vncPrePassword))
                    if (!ShowVncPasswordDialog()) chkSetVncPass.Checked = false;
                UpdateVncPassButton();
            };
            btnSetVncPass = new Button
            {
                Text = "Set VNC Password... (Not Set)",
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                FlatStyle = FlatStyle.Flat,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                Padding = new Padding(8, 2, 8, 2),
                Margin = new Padding(0, 1, 16, 0),
                Cursor = Cursors.Hand
            };
            btnSetVncPass.Click += (s, e) => { if (ShowVncPasswordDialog()) chkSetVncPass.Checked = true; UpdateVncPassButton(); };

            btnSelRecommended = new Button { Text = "Recommended", Font = new Font("Segoe UI", 8.0f), FlatStyle = FlatStyle.Flat, AutoSize = true, Padding = new Padding(6, 1, 6, 1), Margin = new Padding(0, 1, 6, 0), Cursor = Cursors.Hand };
            btnSelRecommended.Click += (s, e) =>
            {
                foreach (RemoteViewerItem t in tools)
                    if (t.CheckControl != null) t.CheckControl.Checked = (t.Name == "AnyDesk" || t.Name == "RustDesk");
                UpdateSelectionStartButtons();
            };
            btnSelAll = new Button { Text = "Select All", Font = new Font("Segoe UI", 8.0f), FlatStyle = FlatStyle.Flat, AutoSize = true, Padding = new Padding(6, 1, 6, 1), Margin = new Padding(0, 1, 6, 0), Cursor = Cursors.Hand };
            btnSelAll.Click += (s, e) =>
            {
                foreach (RemoteViewerItem t in tools)
                    if (t.CheckControl != null) t.CheckControl.Checked = true;
                UpdateSelectionStartButtons();
            };
            btnSelNone = new Button { Text = "Clear", Font = new Font("Segoe UI", 8.0f), FlatStyle = FlatStyle.Flat, AutoSize = true, Padding = new Padding(6, 1, 6, 1), Margin = new Padding(0, 1, 0, 0), Cursor = Cursors.Hand };
            btnSelNone.Click += (s, e) =>
            {
                foreach (RemoteViewerItem t in tools)
                    if (t.CheckControl != null) t.CheckControl.Checked = false;
                UpdateSelectionStartButtons();
            };

            optionsBar.Controls.Add(chkDeepClean);
            optionsBar.Controls.Add(chkSetVncPass);
            optionsBar.Controls.Add(btnSetVncPass);
            optionsBar.Controls.Add(btnSelRecommended);
            optionsBar.Controls.Add(btnSelAll);
            optionsBar.Controls.Add(btnSelNone);

            toolsContainer = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(14, 4, 14, 10) };
            BuildCards();
            toolsContainer.Resize += (s, e) => LayoutCards();

            Controls.Add(toolsContainer);
            Controls.Add(optionsBar);
            Controls.Add(actionBar);
        }

        private void BuildCards()
        {
            while (toolsContainer.Controls.Count > 0)
            {
                Control old = toolsContainer.Controls[0];
                toolsContainer.Controls.RemoveAt(0);
                old.Dispose();
            }
            ThemePalette t = host.CurrentTheme;
            foreach (RemoteViewerItem item in tools)
            {
                Panel card = new Panel { Size = new Size(860, 52), BackColor = t.Card, BorderStyle = BorderStyle.FixedSingle };
                card.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = t.Btn1, Tag = "accentBar" });
                CheckBox chk = new CheckBox { Checked = item.DefaultInstall, Location = new Point(16, 16), Size = new Size(20, 20), Cursor = Cursors.Hand };
                chk.CheckedChanged += (s, e) => UpdateSelectionStartButtons();
                item.CheckControl = chk;
                Label lblN = new Label { Text = item.Name, Font = new Font("Segoe UI Semibold", 9.75f, FontStyle.Bold), ForeColor = t.Text, Location = new Point(42, 6), AutoSize = true, Cursor = Cursors.Hand };
                lblN.Click += (s, e) => chk.Checked = !chk.Checked;
                Label lblD = new Label { Text = item.Description, Font = new Font("Segoe UI", 8.5f), ForeColor = t.SubText, Location = new Point(42, 27), Size = new Size(650, 18), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right };
                Label badge = new Label { Text = "Checking...", Font = new Font("Segoe UI Semibold", 8.0f, FontStyle.Bold), TextAlign = ContentAlignment.MiddleCenter, Size = new Size(106, 24), Location = new Point(736, 14), Anchor = AnchorStyles.Top | AnchorStyles.Right };
                item.StatusBadge = badge;
                card.Controls.Add(badge); card.Controls.Add(lblD); card.Controls.Add(lblN); card.Controls.Add(chk);
                toolsContainer.Controls.Add(card);
            }
            LayoutCards();
            UpdateSelectionStartButtons();
        }

        private void UpdateSelectionStartButtons()
        {
            int count = 0;
            foreach (RemoteViewerItem item in tools)
                if (item.CheckControl != null && item.CheckControl.Checked) count++;
            if (btnUninstallAndInstall != null)
                btnUninstallAndInstall.Text = string.Format("\u25B6 Start Uninstall && Install ({0})", count);
            if (btnInstallChosen != null)
                btnInstallChosen.Text = string.Format("\u25B6 Start Install Chosen ({0})", count);
        }

        public void SetControlsEnabled(bool enabled)
        {
            if (btnUninstallAndInstall != null) btnUninstallAndInstall.Enabled = enabled;
            if (btnUninstallAll != null) btnUninstallAll.Enabled = enabled;
            if (btnInstallChosen != null) btnInstallChosen.Enabled = enabled;
            if (btnClearAnyDesk != null) btnClearAnyDesk.Enabled = enabled;
            if (btnRefresh != null) btnRefresh.Enabled = enabled;
            if (btnSelRecommended != null) btnSelRecommended.Enabled = enabled;
            if (btnSelAll != null) btnSelAll.Enabled = enabled;
            if (btnSelNone != null) btnSelNone.Enabled = enabled;
            if (chkDeepClean != null) chkDeepClean.Enabled = enabled;
            if (chkSetVncPass != null) chkSetVncPass.Enabled = enabled;
            if (btnSetVncPass != null) btnSetVncPass.Enabled = enabled;
            foreach (RemoteViewerItem t in tools)
                if (t.CheckControl != null) t.CheckControl.Enabled = enabled;
        }

        private void LayoutCards()
        {
            int w = Math.Max(480, toolsContainer.ClientSize.Width - 32);
            int sy = toolsContainer.AutoScrollPosition.Y;
            for (int i = 0; i < toolsContainer.Controls.Count; i++)
                toolsContainer.Controls[i].Bounds = new Rectangle(14, 6 + sy + i * 58, w, 52);
        }

        public void ApplyTheme(ThemePalette t)
        {
            BackColor = t.Bg;
            actionBar.BackColor = t.Card;
            optionsBar.BackColor = t.Bg;
            toolsContainer.BackColor = t.Bg;
            chkDeepClean.ForeColor = t.Text;
            chkSetVncPass.ForeColor = t.Text;
            btnSetVncPass.BackColor = t.Card; btnSetVncPass.ForeColor = t.Text; btnSetVncPass.FlatAppearance.BorderColor = t.Border;
            if (btnSelRecommended != null) { btnSelRecommended.BackColor = t.Card; btnSelRecommended.ForeColor = t.Btn1; btnSelRecommended.FlatAppearance.BorderColor = t.Border; }
            if (btnSelAll != null) { btnSelAll.BackColor = t.Card; btnSelAll.ForeColor = t.Text; btnSelAll.FlatAppearance.BorderColor = t.Border; }
            if (btnSelNone != null) { btnSelNone.BackColor = t.Card; btnSelNone.ForeColor = t.Text; btnSelNone.FlatAppearance.BorderColor = t.Border; }
            btnUninstallAndInstall.BackColor = t.Danger;
            btnUninstallAll.BackColor = t.Btn3;
            btnInstallChosen.BackColor = t.Btn1;
            btnClearAnyDesk.BackColor = t.Btn2;
            btnRefresh.BackColor = t.Bg; btnRefresh.ForeColor = t.Text; btnRefresh.FlatAppearance.BorderColor = t.Border;
            foreach (Control card in toolsContainer.Controls)
            {
                card.BackColor = t.Card;
                foreach (Control c in card.Controls)
                {
                    if (c is Panel && Equals(c.Tag, "accentBar")) c.BackColor = t.Btn1;
                    else if (c is Label && c.Text != "INSTALLED" && c.Text != "Not Installed")
                        c.ForeColor = c.Font.Bold ? t.Text : t.SubText;
                }
            }
        }

        private void UpdateVncPassButton()
        {
            btnSetVncPass.Text = (!string.IsNullOrEmpty(vncPrePassword) && chkSetVncPass.Checked)
                ? string.Format("VNC Password Set ({0})", new string('•', vncPrePassword.Length))
                : "Set VNC Password... (Not Set)";
        }

        private bool ShowVncPasswordDialog()
        {
            bool saved = false;
            using (Form dlg = new Form { Text = "Set VNC Pre-Password (TightVNC / UltraVNC)", Size = new Size(430, 240), FormBorderStyle = FormBorderStyle.FixedDialog, MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterParent, BackColor = host.CurrentTheme.Card, ForeColor = host.CurrentTheme.Text })
            {
                Label lInfo = new Label { Text = "Enter VNC password (max 8 chars, hidden input):", Location = new Point(16, 16), Size = new Size(380, 22) };
                Label l1 = new Label { Text = "Password:", Location = new Point(16, 52), Size = new Size(105, 22) };
                TextBox t1 = new TextBox { Location = new Point(130, 49), Size = new Size(260, 24), MaxLength = 8, UseSystemPasswordChar = true, Text = vncPrePassword };
                Label l2 = new Label { Text = "Confirm:", Location = new Point(16, 86), Size = new Size(105, 22) };
                TextBox t2 = new TextBox { Location = new Point(130, 83), Size = new Size(260, 24), MaxLength = 8, UseSystemPasswordChar = true, Text = vncPrePassword };
                CheckBox cShow = new CheckBox { Text = "Show password characters", Location = new Point(130, 114), AutoSize = true };
                cShow.CheckedChanged += (s, e) => { t1.UseSystemPasswordChar = !cShow.Checked; t2.UseSystemPasswordChar = !cShow.Checked; };
                Button bOk = new Button { Text = "Apply Password", BackColor = host.CurrentTheme.Btn1, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Location = new Point(130, 150), Size = new Size(135, 32) };
                bOk.FlatAppearance.BorderSize = 0;
                bOk.Click += (s, e) =>
                {
                    if (string.IsNullOrEmpty(t1.Text) || t1.Text != t2.Text) { MessageBox.Show("Passwords must be non-empty and match.", "VNC Password", MessageBoxButtons.OK, MessageBoxIcon.Warning); return; }
                    vncPrePassword = t1.Text; saved = true; dlg.DialogResult = DialogResult.OK; dlg.Close();
                };
                Button bCan = new Button { Text = "Cancel", BackColor = host.CurrentTheme.Bg, ForeColor = host.CurrentTheme.Text, FlatStyle = FlatStyle.Flat, Location = new Point(280, 150), Size = new Size(95, 32) };
                bCan.FlatAppearance.BorderColor = host.CurrentTheme.Border;
                bCan.Click += (s, e) => { dlg.DialogResult = DialogResult.Cancel; dlg.Close(); };
                dlg.Controls.AddRange(new Control[] { lInfo, l1, t1, l2, t2, cShow, bOk, bCan });
                dlg.AcceptButton = bOk;
                dlg.ShowDialog(this);
            }
            return saved;
        }

        private void RefreshDetection()
        {
            List<string> installed = new List<string>();
            string[] regPaths = new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
            foreach (RegistryKey root in new[] { Registry.LocalMachine, Registry.CurrentUser })
                foreach (string p in regPaths)
                    try { using (RegistryKey k = root.OpenSubKey(p)) { if (k == null) continue; foreach (string s in k.GetSubKeyNames()) try { using (RegistryKey sk = k.OpenSubKey(s)) { string dn = sk != null ? sk.GetValue("DisplayName") as string : null; if (!string.IsNullOrEmpty(dn)) installed.Add(dn); } } catch { } } } catch { }

            foreach (RemoteViewerItem tool in tools)
            {
                bool found = tool.RegistryKeywords.Any(kw => installed.Any(n => n.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0));
                if (!found && tool.LeftoverDirs != null)
                {
                    foreach (string d in tool.LeftoverDirs)
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(d) && Directory.Exists(d) && Directory.GetFiles(d, "*.exe", SearchOption.TopDirectoryOnly).Length > 0)
                            {
                                found = true;
                                break;
                            }
                        }
                        catch { }
                    }
                }
                tool.StatusBadge.Text = found ? "INSTALLED" : "Not Installed";
                tool.StatusBadge.BackColor = found ? Color.FromArgb(220, 252, 231) : Color.FromArgb(226, 232, 240);
                tool.StatusBadge.ForeColor = found ? Color.FromArgb(21, 128, 61) : Color.FromArgb(71, 85, 105);
            }
        }

        private async Task ExecuteWorkflowAsync(bool doUninstall, bool doInstall)
        {
            if (host.IsBusy) return;
            List<RemoteViewerItem> chosen = tools.Where(t => t.CheckControl != null && t.CheckControl.Checked).ToList();
            if (doInstall && !doUninstall && chosen.Count == 0)
            {
                MessageBox.Show("Please check at least one tool to install.", "No Tools Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            string confirmMsg = doUninstall && doInstall
                ? string.Format("This will uninstall ALL detected remote viewers and install {0} chosen tool(s).\n\nContinue?", chosen.Count)
                : (doUninstall ? "This will stop and uninstall ALL detected remote viewer tools.\n\nContinue?"
                               : string.Format("Install {0} chosen remote viewer tool(s)?", chosen.Count));
            if (MessageBox.Show(confirmMsg, "Confirm Remote Viewers Operation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                if (doUninstall)
                {
                    host.SetStatus("Uninstalling all remote viewer tools...");
                    host.AppendLog("\n=== Uninstalling All Remote Viewer Tools ===\n", Color.FromArgb(248, 113, 113));
                    foreach (RemoteViewerItem t in tools)
                    {
                        foreach (string s in t.ServiceNames) await host.RunProcessAsync("sc.exe", "stop \"" + s + "\"", true);
                        foreach (string p in t.ProcessNames) await host.RunProcessAsync("taskkill.exe", "/F /IM \"" + p + ".exe\"", true);
                    }
                    await Task.Delay(1200);
                    foreach (RemoteViewerItem t in tools)
                    {
                        if (!string.IsNullOrEmpty(t.WingetId))
                            await host.RunProcessAsync("cmd.exe", "/c winget uninstall --id " + t.WingetId + " -e --silent --accept-source-agreements", true);
                    }
                    // Registry silent uninstaller sweep
                    List<string> allKeywords = tools.SelectMany(t => t.RegistryKeywords).Distinct().ToList();
                    string[] regPaths = new[] { @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall", @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall" };
                    foreach (RegistryKey root in new[] { Registry.LocalMachine, Registry.CurrentUser })
                    {
                        foreach (string rp in regPaths)
                        {
                            try
                            {
                                using (RegistryKey k = root.OpenSubKey(rp))
                                {
                                    if (k == null) continue;
                                    foreach (string s in k.GetSubKeyNames())
                                    {
                                        string dn = null, cmdStr = null;
                                        try
                                        {
                                            using (RegistryKey sk = k.OpenSubKey(s))
                                            {
                                                if (sk == null) continue;
                                                dn = sk.GetValue("DisplayName") as string;
                                                if (string.IsNullOrEmpty(dn) || !allKeywords.Any(kw => dn.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)) continue;
                                                string quiet = sk.GetValue("QuietUninstallString") as string;
                                                string uninst = sk.GetValue("UninstallString") as string;
                                                cmdStr = !string.IsNullOrEmpty(quiet) ? quiet : uninst;
                                            }
                                        }
                                        catch { }
                                        if (string.IsNullOrEmpty(cmdStr)) continue;
                                        string trimmed = cmdStr.Trim();
                                        if (trimmed.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0)
                                        {
                                            trimmed = Regex.Replace(trimmed, @"(?i)(^|\s)/i(\s|$)", "$1/X$2");
                                            if (trimmed.IndexOf("/q", StringComparison.OrdinalIgnoreCase) < 0) trimmed += " /qn /norestart";
                                        }
                                        else if (trimmed.IndexOf("anydesk", StringComparison.OrdinalIgnoreCase) >= 0 && trimmed.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) < 0)
                                            trimmed += " --silent --remove";
                                        else if (trimmed.IndexOf("unins", StringComparison.OrdinalIgnoreCase) >= 0 && trimmed.IndexOf("SILENT", StringComparison.OrdinalIgnoreCase) < 0)
                                            trimmed += " /VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
                                        else if (trimmed.IndexOf("/S", StringComparison.Ordinal) < 0 && trimmed.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) < 0)
                                            trimmed += " /S";
                                        host.AppendLog(string.Format("Removing '{0}' via registry uninstaller...\n", dn), Color.FromArgb(253, 224, 71));
                                        await host.RunProcessAsync("cmd.exe", "/c " + trimmed, true);
                                    }
                                }
                            }
                            catch { }
                        }
                    }

                    if (chkDeepClean.Checked)
                    {
                        foreach (RemoteViewerItem t in tools)
                        {
                            foreach (string s in t.ServiceNames) await host.RunProcessAsync("sc.exe", "delete \"" + s + "\"", true);
                            List<string> dirsToClean = new List<string>(t.LeftoverDirs);
                            if (t.Name == "AnyDesk")
                            {
                                try
                                {
                                    string usersRoot = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                                    if (!string.IsNullOrEmpty(usersRoot) && Directory.Exists(usersRoot))
                                        foreach (string u in Directory.GetDirectories(usersRoot)) dirsToClean.Add(Path.Combine(u, @"AppData\Roaming\AnyDesk"));
                                }
                                catch { }
                            }
                            foreach (string d in dirsToClean.Distinct(StringComparer.OrdinalIgnoreCase))
                                try { if (Directory.Exists(d)) Directory.Delete(d, true); } catch { }
                        }
                    }
                }
                if (doInstall)
                {
                    string activePwd = (chkSetVncPass.Checked && !string.IsNullOrEmpty(vncPrePassword)) ? vncPrePassword : "";
                    foreach (RemoteViewerItem t in chosen)
                    {
                        host.SetStatus("Installing " + t.Name + "...");
                        host.AppendLog("\n--- Installing " + t.Name + " ---\n", Color.FromArgb(125, 211, 252));
                        string wgArgs = "/c winget install --id " + t.WingetId + " -e --silent --accept-source-agreements --accept-package-agreements";
                        if (t.Name == "TightVNC" && !string.IsNullOrEmpty(activePwd))
                        {
                            host.AppendLog("Applying TightVNC pre-set password (********)...\n", Color.FromArgb(196, 181, 253));
                            wgArgs += " --override \"/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=\\\"" + activePwd.Replace("\"", "") + "\\\"\"";
                        }
                        int wg = !string.IsNullOrEmpty(t.WingetId) ? await host.RunProcessAsync("cmd.exe", wgArgs) : -1;
                        if (wg == 0 || wg == 3010)
                        {
                            host.AppendLog(string.Format("{0} installed via winget (exit code {1}).\n", t.Name, wg), Color.FromArgb(134, 239, 172));
                            if (t.Name == "UltraVNC" && !string.IsNullOrEmpty(activePwd))
                                await ApplyUltraVncPasswordAsync(activePwd);
                        }
                        else if (!string.IsNullOrEmpty(t.FallbackInstallPs))
                        {
                            string ps = t.FallbackInstallPs;
                            if (t.Name == "TightVNC" && !string.IsNullOrEmpty(activePwd))
                            {
                                host.AppendLog("Applying TightVNC pre-set password (********) via MSI...\n", Color.FromArgb(196, 181, 253));
                                string safePwdPs = activePwd.Replace("\"", "").Replace("'", "''");
                                ps = "$vncPwd='" + safePwdPs + "'; " +
                                    ps.Replace("/quiet /norestart", "/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=$vncPwd");
                            }
                            string encodedPs = Convert.ToBase64String(Encoding.Unicode.GetBytes(ps));
                            int psCode = await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encodedPs);
                            if (psCode == 0 || psCode == 3010)
                            {
                                host.AppendLog(string.Format("{0} installed via fallback installer (exit code {1}).\n", t.Name, psCode), Color.FromArgb(134, 239, 172));
                                if (t.Name == "UltraVNC" && !string.IsNullOrEmpty(activePwd))
                                    await ApplyUltraVncPasswordAsync(activePwd);
                            }
                            else
                            {
                                host.AppendLog(string.Format("Failed to install {0} (exit code {1}).\n", t.Name, psCode), Color.FromArgb(248, 113, 113));
                            }
                        }
                        else
                        {
                            host.AppendLog(string.Format("Failed to install {0}: winget failed and no fallback installer exists.\n", t.Name), Color.FromArgb(248, 113, 113));
                        }
                    }
                }
                RefreshDetection();
                host.SetStatus("Remote Viewers operation completed.");
            }
            catch (Exception ex)
            {
                host.AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Remote Viewers operation completed with errors.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog(doUninstall && doInstall ? "RemoteUninstallInstall" : (doUninstall ? "RemoteUninstallAll" : "RemoteInstallChosen")); host.IsBusy = false; }
        }

        private async Task ApplyUltraVncPasswordAsync(string pwd)
        {
            host.AppendLog("Applying encrypted pre-set VNC password (********) to UltraVNC...\n", Color.FromArgb(196, 181, 253));
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string dir = new[] { Path.Combine(pf, @"uvnc bvba\UltraVNC"), Path.Combine(pfx86, @"uvnc bvba\UltraVNC"), Path.Combine(pf, "UltraVNC"), Path.Combine(pfx86, "UltraVNC") }.FirstOrDefault(d => Directory.Exists(d));
            if (string.IsNullOrEmpty(dir)) return;
            string setPwd = Path.Combine(dir, "setpasswd.exe");
            bool appliedWithExe = false;
            if (File.Exists(setPwd))
            {
                appliedWithExe = await Task.Run(() =>
                {
                    try
                    {
                        var psi = new System.Diagnostics.ProcessStartInfo
                        {
                            FileName = setPwd,
                            Arguments = "\"" + pwd.Replace("\"", "\\\"") + "\"",
                            WorkingDirectory = dir,
                            UseShellExecute = false,
                            CreateNoWindow = true
                        };
                        using (var proc = System.Diagnostics.Process.Start(psi))
                        {
                            if (proc == null) return false;
                            if (!proc.WaitForExit(15000)) { try { proc.Kill(); } catch { } return false; }
                            return proc.ExitCode == 0;
                        }
                    }
                    catch { return false; }
                });
            }
            if (!appliedWithExe)
            {
                string ini = Path.Combine(dir, "ultravnc.ini");
                string hex = CryptoHelper.ComputeVncDesHex(pwd);
                List<string> lines = File.Exists(ini) ? File.ReadAllLines(ini).ToList() : new List<string> { "[ultravnc]" };
                int idx = lines.FindIndex(l => l.TrimStart().StartsWith("passwd=", StringComparison.OrdinalIgnoreCase));
                if (idx >= 0) lines[idx] = "passwd=" + hex; else lines.Add("passwd=" + hex);
                File.WriteAllLines(ini, lines.ToArray(), Encoding.ASCII);
            }
            await host.RunProcessAsync("sc.exe", "stop uvnc_service", true);
            await host.RunProcessAsync("sc.exe", "start uvnc_service", true);
        }

        private async Task ClearAnyDeskConfigOnlyAsync()
        {
            if (host.IsBusy) return;
            if (MessageBox.Show("Clear AnyDesk configuration & saved profiles without uninstalling AnyDesk?", "Clear AnyDesk Config", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                host.SetStatus("Clearing AnyDesk configurations & saved profiles...");
                host.AppendLog("\n=== Clearing AnyDesk Configs & Profiles (Keep Installed) ===\n", Color.FromArgb(196, 181, 253));
                await host.RunProcessAsync("sc.exe", "stop AnyDesk", true);
                await host.RunProcessAsync("taskkill.exe", "/F /IM AnyDesk.exe", true);
                await Task.Delay(1000);
                List<string> dirs = new List<string>
                {
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData), "AnyDesk"),
                    Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "AnyDesk")
                };
                try
                {
                    string usersRoot = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    if (!string.IsNullOrEmpty(usersRoot) && Directory.Exists(usersRoot))
                        foreach (string u in Directory.GetDirectories(usersRoot)) dirs.Add(Path.Combine(u, @"AppData\Roaming\AnyDesk"));
                }
                catch { }
                foreach (string d in dirs.Distinct(StringComparer.OrdinalIgnoreCase))
                    try { if (Directory.Exists(d)) { Directory.Delete(d, true); host.AppendLog("Removed: " + d + "\n", Color.FromArgb(134, 239, 172)); } } catch { }
                await host.RunProcessAsync("sc.exe", "start AnyDesk", true);
                host.SetStatus("AnyDesk config & profiles cleared.");
            }
            catch (Exception ex)
            {
                host.AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                host.SetStatus("Error clearing AnyDesk config.");
            }
            finally { host.SetProgress(100, false); host.FinishRunLog("ClearAnyDeskConfig"); host.IsBusy = false; }
        }
    }
}
