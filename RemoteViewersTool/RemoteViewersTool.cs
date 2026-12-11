using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ePlus Remote Viewers Manager Pro")]
[assembly: AssemblyDescription("Pro standalone utility to uninstall all remote viewer tools, clear AnyDesk configs/profiles, silently install a chosen set, and auto-export timestamped logs.")]
[assembly: AssemblyCompany("ePlus Utilities")]
[assembly: AssemblyProduct("RemoteViewersTool Pro")]
[assembly: AssemblyVersion("2.3.0.0")]
[assembly: AssemblyFileVersion("2.3.0.0")]

namespace EPlusRemoteViewersTool
{
    internal static class Program
    {
        [STAThread]
        private static void Main()
        {
            if (!IsAdministrator())
            {
                try
                {
                    ProcessStartInfo psi = new ProcessStartInfo
                    {
                        FileName = Application.ExecutablePath,
                        UseShellExecute = true,
                        Verb = "runas"
                    };
                    Process.Start(psi);
                    return;
                }
                catch
                {
                    // Continue and show warning in UI
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new RemoteViewersForm());
        }

        public static bool IsAdministrator()
        {
            try
            {
                using (WindowsIdentity identity = WindowsIdentity.GetCurrent())
                {
                    WindowsPrincipal principal = new WindowsPrincipal(identity);
                    return principal.IsInRole(WindowsBuiltInRole.Administrator);
                }
            }
            catch
            {
                return false;
            }
        }
    }

    public sealed class RemoteToolDef
    {
        public string Name { get; set; }
        public string Description { get; set; }
        public string WingetId { get; set; }
        public string[] RegistryKeywords { get; set; }
        public string[] ProcessNames { get; set; }
        public string[] ServiceNames { get; set; }
        public string[] LeftoverDirs { get; set; }
        public string FallbackInstallPs { get; set; }
        public bool DefaultInstall { get; set; }
        public bool IsInstalled { get; set; }
        public CheckBox CheckControl { get; set; }
        public Label StatusBadge { get; set; }
    }

    public sealed class RemoteViewersForm : Form
    {
        private static readonly Color BgWindow = Color.FromArgb(241, 245, 249);
        private static readonly Color BgHeader = Color.FromArgb(255, 255, 255);
        private static readonly Color BgCard = Color.FromArgb(255, 255, 255);
        private static readonly Color BorderColor = Color.FromArgb(203, 213, 225);
        private static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        private static readonly Color TextSecondary = Color.FromArgb(71, 85, 105);
        private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color AccentPurple = Color.FromArgb(124, 58, 237);
        private static readonly Color AccentRed = Color.FromArgb(220, 38, 38);
        private static readonly Color AccentGreen = Color.FromArgb(5, 150, 105);

        private readonly List<RemoteToolDef> tools = new List<RemoteToolDef>();
        private readonly StringBuilder currentRunLog = new StringBuilder();
        private Panel toolsContainer;
        private CheckBox chkDeepClean;
        private CheckBox chkAutoExportLog;
        private CheckBox chkSetVncPassword;
        private Button btnSetVncPassword;
        private string vncPrePassword = "";
        private Button btnUninstallAndInstall;
        private Button btnUninstallAll;
        private Button btnInstallChosen;
        private Button btnClearAnyDeskConfig;
        private Button btnRefresh;
        private Button btnSelRecommended;
        private Button btnSelAll;
        private Button btnSelNone;
        private Button btnClearLog;
        private RichTextBox txtLog;
        private Label lblStatus;
        private ProgressBar progressBar;
        private bool isBusy;

        public RemoteViewersForm()
        {
            InitializeTools();
            InitializeUi();
            RefreshDetection();
            this.FormClosing += (s, e) =>
            {
                if (isBusy)
                {
                    e.Cancel = true;
                    MessageBox.Show("An operation is currently running. Please wait until it finishes before closing.", "Operation In Progress", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            AppendLog("ePlus Remote Viewers Manager Pro v2.3 ready. Auto-export timestamped .log is enabled.\n", Color.FromArgb(56, 189, 248));
        }

        private void InitializeTools()
        {
            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            string localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);

            tools.Add(new RemoteToolDef
            {
                Name = "AnyDesk",
                Description = "Fast, lightweight remote desktop tool (winget + direct silent setup).",
                WingetId = "AnyDesk.AnyDesk",
                RegistryKeywords = new[] { "AnyDesk" },
                ProcessNames = new[] { "AnyDesk" },
                ServiceNames = new[] { "AnyDesk" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "AnyDesk"), Path.Combine(pf, "AnyDesk"), Path.Combine(pd, "AnyDesk"), Path.Combine(appData, "AnyDesk") },
                DefaultInstall = true,
                FallbackInstallPs =
                    "$u='https://download.anydesk.com/AnyDesk.exe'; " +
                    "$dest=Join-Path $env:TEMP 'AnyDeskSetup.exe'; " +
                    "$pfBase = if (${env:ProgramFiles(x86)}) { ${env:ProgramFiles(x86)} } elseif ($env:ProgramFiles) { $env:ProgramFiles } else { 'C:\\Program Files (x86)' }; " +
                    "$dir=Join-Path $pfBase 'AnyDesk'; " +
                    "New-Item -ItemType Directory -Force -Path $dir | Out-Null; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Start-Process -FilePath $dest -ArgumentList @('--install', $dir, '--start-with-win', '--create-shortcuts', '--create-desktop-icon', '--silent') -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "RustDesk",
                Description = "Open-source remote desktop & support client (winget + GitHub latest release).",
                WingetId = "RustDesk.RustDesk",
                RegistryKeywords = new[] { "RustDesk" },
                ProcessNames = new[] { "rustdesk" },
                ServiceNames = new[] { "RustDesk" },
                LeftoverDirs = new[] { Path.Combine(pf, "RustDesk"), Path.Combine(pfx86, "RustDesk"), Path.Combine(appData, "RustDesk") },
                DefaultInstall = true,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/rustdesk/rustdesk/releases/latest' -Headers @{'User-Agent'='ePlusRemoteViewersPro'}; " +
                    "$asset = $rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' -and $_.name -notmatch 'sciter' } | Select-Object -First 1; " +
                    "if (-not $asset) { $asset = $rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' } | Select-Object -First 1 }; " +
                    "if (-not $asset) { throw 'Could not find RustDesk x86_64.exe in latest GitHub release.' }; " +
                    "$dest = Join-Path $env:TEMP $asset.name; " +
                    "Write-Host ('Downloading ' + $asset.browser_download_url); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL $asset.browser_download_url -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { (New-Object System.Net.WebClient).DownloadFile($asset.browser_download_url, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '--silent-install' -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "TeamViewer",
                Description = "Enterprise remote support & unattended access (winget + silent setup).",
                WingetId = "TeamViewer.TeamViewer",
                RegistryKeywords = new[] { "TeamViewer" },
                ProcessNames = new[] { "TeamViewer", "TeamViewer_Service", "tv_w32", "tv_x64" },
                ServiceNames = new[] { "TeamViewer" },
                LeftoverDirs = new[] { Path.Combine(pf, "TeamViewer"), Path.Combine(pfx86, "TeamViewer"), Path.Combine(appData, "TeamViewer"), Path.Combine(localAppData, "TeamViewer") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$u='https://download.teamviewer.com/download/TeamViewer_Setup_x64.exe'; " +
                    "$dest=Join-Path $env:TEMP 'TeamViewer_Setup.exe'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Start-Process $dest -ArgumentList '/S' -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "UltraViewer",
                Description = "Lightweight remote support tool for Windows (winget + Inno silent setup).",
                WingetId = "UltraViewer.UltraViewer",
                RegistryKeywords = new[] { "UltraViewer" },
                ProcessNames = new[] { "UltraViewer_Desktop", "UltraViewer_Service" },
                ServiceNames = new[] { "UltraViewerService" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "UltraViewer"), Path.Combine(pf, "UltraViewer"), Path.Combine(appData, "UltraViewer") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$u = 'https://www.ultraviewer.net/en/UltraViewer_setup_6.6_en.exe'; " +
                    "try { $html = (Invoke-WebRequest -Uri 'https://www.ultraviewer.net/en/download.html' -UseBasicParsing -Headers @{'User-Agent'='Mozilla/5.0'}).Content; " +
                    "if ($html -match 'UltraViewer_setup_[0-9\\.]+_en\\.exe') { $u = 'https://www.ultraviewer.net/en/' + $Matches[0] } } catch {}; " +
                    "$dest = Join-Path $env:TEMP 'UltraViewer_setup.exe'; " +
                    "Write-Host ('Downloading ' + $u); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc = New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "TightVNC",
                Description = "Classic VNC server & viewer for LAN remote control (winget + MSI silent).",
                WingetId = "GlavSoft.TightVNC",
                RegistryKeywords = new[] { "TightVNC" },
                ProcessNames = new[] { "tvnserver", "tvnviewer" },
                ServiceNames = new[] { "tvnserver" },
                LeftoverDirs = new[] { Path.Combine(pf, "TightVNC"), Path.Combine(pfx86, "TightVNC") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$arch = if ([Environment]::Is64BitOperatingSystem) {'64bit'} else {'32bit'}; " +
                    "$u=\"https://www.tightvnc.com/download/2.8.84/tightvnc-2.8.84-gpl-setup-$arch.msi\"; " +
                    "$dest=Join-Path $env:TEMP 'tightvnc_setup.msi'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Start-Process 'msiexec.exe' -ArgumentList \"/i `\"$dest`\" /quiet /norestart\" -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "UltraVNC",
                Description = "Fast open-source VNC server & viewer for Windows (winget + silent setup).",
                WingetId = "uvncbvba.UltraVNC",
                RegistryKeywords = new[] { "UltraVNC" },
                ProcessNames = new[] { "winvnc", "vncviewer" },
                ServiceNames = new[] { "uvnc_service" },
                LeftoverDirs = new[] { Path.Combine(pf, "uvnc bvba"), Path.Combine(pfx86, "uvnc bvba"), Path.Combine(pf, "UltraVNC"), Path.Combine(pfx86, "UltraVNC") },
                DefaultInstall = false,
                FallbackInstallPs =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$arch = if ([Environment]::Is64BitOperatingSystem) {'X64'} else {'X86'}; " +
                    "$u = \"https://uvnc.com/component/jdownloads/send/0-/UltraVNC_1_4_3_6_${arch}_Setup.exe\"; " +
                    "$dest = Join-Path $env:TEMP 'UltraVNC_Setup.exe'; " +
                    "Write-Host ('Downloading ' + $u); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc = New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait"
            });

            tools.Add(new RemoteToolDef
            {
                Name = "RealVNC Viewer",
                Description = "RealVNC Viewer & Server client (winget install/uninstall).",
                WingetId = "RealVNC.VNCViewer",
                RegistryKeywords = new[] { "VNC Viewer", "VNC Server", "RealVNC" },
                ProcessNames = new[] { "vncviewer", "vncserver", "vncserverui" },
                ServiceNames = new[] { "vncserver" },
                LeftoverDirs = new[] { Path.Combine(pf, "RealVNC"), Path.Combine(pfx86, "RealVNC") },
                DefaultInstall = false,
                FallbackInstallPs = ""
            });

            tools.Add(new RemoteToolDef
            {
                Name = "Chrome Remote Desktop",
                Description = "Google Chrome Remote Desktop Host (winget + MSI uninstall).",
                WingetId = "Google.ChromeRemoteDesktopHost",
                RegistryKeywords = new[] { "Chrome Remote Desktop" },
                ProcessNames = new[] { "remoting_host", "remoting_desktop" },
                ServiceNames = new[] { "chromoting" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "Google\\Chrome Remote Desktop") },
                DefaultInstall = false,
                FallbackInstallPs = ""
            });

            tools.Add(new RemoteToolDef
            {
                Name = "Supremo / AeroAdmin (Cleanup)",
                Description = "Detects and removes Supremo & AeroAdmin installations/services.",
                WingetId = "",
                RegistryKeywords = new[] { "Supremo", "AeroAdmin" },
                ProcessNames = new[] { "Supremo", "SupremoService", "AeroAdmin" },
                ServiceNames = new[] { "SupremoService", "AeroAdminService" },
                LeftoverDirs = new[] { Path.Combine(pfx86, "Supremo"), Path.Combine(pd, "Supremo"), Path.Combine(pd, "AeroAdmin") },
                DefaultInstall = false,
                FallbackInstallPs = ""
            });
        }

        private void InitializeUi()
        {
            Text = "ePlus Remote Viewers Manager Pro v2.3 (Uninstall All & Install Chosen)";
            Size = new Size(960, 770);
            MinimumSize = new Size(900, 640);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgWindow;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch { }

            // Header
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 72,
                BackColor = BgHeader
            };
            headerPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 4, BackColor = AccentPurple });
            headerPanel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = BorderColor });

            Label lblTitle = new Label
            {
                Text = "ePlus Remote Viewers Manager Pro  v2.3",
                Font = new Font("Segoe UI Semibold", 14.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(18, 12)
            };

            string adminText = Program.IsAdministrator() ? "Administrator Mode" : "Standard User (Run as Admin Recommended)";
            Label lblSub = new Label
            {
                Text = "Cleanly uninstall all remote desktop tools, then silently install your chosen set  |  " + adminText,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = Program.IsAdministrator() ? AccentGreen : AccentRed,
                AutoSize = true,
                Location = new Point(20, 42)
            };

            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSub);

            // Action Toolbar
            Panel actionBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 52,
                BackColor = Color.FromArgb(248, 250, 252),
                Padding = new Padding(16, 8, 16, 8)
            };
            actionBar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = BorderColor });

            btnUninstallAndInstall = new Button
            {
                Text = "\u25B6 Start Uninstall && Install (0)",
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                BackColor = AccentRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(255, 34),
                Location = new Point(16, 8),
                Cursor = Cursors.Hand
            };
            btnUninstallAndInstall.FlatAppearance.BorderSize = 0;
            btnUninstallAndInstall.Click += async (s, e) => await ExecuteWorkflowAsync(true, true);

            btnUninstallAll = new Button
            {
                Text = "Uninstall All Only",
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                BackColor = Color.FromArgb(234, 88, 12),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(132, 34),
                Location = new Point(279, 8),
                Cursor = Cursors.Hand
            };
            btnUninstallAll.FlatAppearance.BorderSize = 0;
            btnUninstallAll.Click += async (s, e) => await ExecuteWorkflowAsync(true, false);

            btnInstallChosen = new Button
            {
                Text = "\u25B6 Start Install Chosen (0)",
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                BackColor = AccentBlue,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(192, 34),
                Location = new Point(419, 8),
                Cursor = Cursors.Hand
            };
            btnInstallChosen.FlatAppearance.BorderSize = 0;
            btnInstallChosen.Click += async (s, e) => await ExecuteWorkflowAsync(false, true);

            btnClearAnyDeskConfig = new Button
            {
                Text = "Clear AnyDesk Config",
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                BackColor = Color.FromArgb(124, 58, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(156, 34),
                Location = new Point(619, 8),
                Cursor = Cursors.Hand
            };
            btnClearAnyDeskConfig.FlatAppearance.BorderSize = 0;
            btnClearAnyDeskConfig.Click += async (s, e) => await ClearAnyDeskConfigOnlyAsync();

            btnRefresh = new Button
            {
                Text = "Refresh",
                Font = new Font("Segoe UI", 8.75f),
                BackColor = Color.White,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(80, 34),
                Location = new Point(783, 8),
                Cursor = Cursors.Hand
            };
            btnRefresh.FlatAppearance.BorderColor = BorderColor;
            btnRefresh.Click += (s, e) => RefreshDetection();

            actionBar.Controls.Add(btnUninstallAndInstall);
            actionBar.Controls.Add(btnUninstallAll);
            actionBar.Controls.Add(btnInstallChosen);
            actionBar.Controls.Add(btnClearAnyDeskConfig);
            actionBar.Controls.Add(btnRefresh);

            // Selection Options Bar (2 rows: clean/log + VNC pre-password)
            Panel optionsBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 68,
                BackColor = BgWindow,
                Padding = new Padding(16, 4, 16, 4)
            };

            chkDeepClean = new CheckBox
            {
                Text = "Deep clean leftover folders",
                Checked = true,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(18, 8),
                Cursor = Cursors.Hand
            };

            chkAutoExportLog = new CheckBox
            {
                Text = "Auto-export timestamped .log after each run",
                Checked = true,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = AccentGreen,
                Location = new Point(215, 8),
                Cursor = Cursors.Hand
            };

            chkSetVncPassword = new CheckBox
            {
                Text = "Pre-set VNC password (TightVNC / UltraVNC)",
                Checked = false,
                AutoSize = true,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = AccentPurple,
                Location = new Point(18, 38),
                Cursor = Cursors.Hand
            };
            chkSetVncPassword.CheckedChanged += (s, e) =>
            {
                if (chkSetVncPassword.Checked && string.IsNullOrEmpty(vncPrePassword))
                {
                    if (!ShowVncPasswordDialog())
                        chkSetVncPassword.Checked = false;
                }
                UpdateVncPasswordButtonLabel();
            };

            btnSetVncPassword = new Button
            {
                Text = "Set VNC Password... (Not Set)",
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = AccentPurple,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(215, 25),
                Location = new Point(315, 35),
                Cursor = Cursors.Hand
            };
            btnSetVncPassword.FlatAppearance.BorderColor = AccentPurple;
            btnSetVncPassword.Click += (s, e) =>
            {
                if (ShowVncPasswordDialog())
                    chkSetVncPassword.Checked = true;
                UpdateVncPasswordButtonLabel();
            };

            btnSelRecommended = new Button
            {
                Text = "Recommended",
                Font = new Font("Segoe UI", 8.25f),
                BackColor = Color.White,
                ForeColor = AccentBlue,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(105, 25),
                Location = new Point(525, 6),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnSelRecommended.FlatAppearance.BorderColor = BorderColor;
            btnSelRecommended.Click += (s, e) =>
            {
                foreach (RemoteToolDef t in tools)
                    if (t.CheckControl != null && t.CheckControl.Enabled)
                        t.CheckControl.Checked = (t.Name == "AnyDesk" || t.Name == "RustDesk");
                UpdateSelectionStartButtons();
            };

            btnSelAll = new Button
            {
                Text = "Select All",
                Font = new Font("Segoe UI", 8.25f),
                BackColor = Color.White,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(80, 25),
                Location = new Point(638, 6),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnSelAll.FlatAppearance.BorderColor = BorderColor;
            btnSelAll.Click += (s, e) =>
            {
                foreach (RemoteToolDef t in tools)
                    if (t.CheckControl != null && t.CheckControl.Enabled) t.CheckControl.Checked = true;
                UpdateSelectionStartButtons();
            };

            btnSelNone = new Button
            {
                Text = "Clear",
                Font = new Font("Segoe UI", 8.25f),
                BackColor = Color.White,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(70, 25),
                Location = new Point(726, 6),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnSelNone.FlatAppearance.BorderColor = BorderColor;
            btnSelNone.Click += (s, e) =>
            {
                foreach (RemoteToolDef t in tools)
                    if (t.CheckControl != null) t.CheckControl.Checked = false;
                UpdateSelectionStartButtons();
            };

            optionsBar.Controls.Add(chkDeepClean);
            optionsBar.Controls.Add(chkAutoExportLog);
            optionsBar.Controls.Add(chkSetVncPassword);
            optionsBar.Controls.Add(btnSetVncPassword);
            optionsBar.Controls.Add(btnSelRecommended);
            optionsBar.Controls.Add(btnSelAll);
            optionsBar.Controls.Add(btnSelNone);

            // Bottom Log Panel
            Panel bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 205,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 16, 12)
            };
            bottomPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = BorderColor });

            lblStatus = new Label
            {
                Text = "Ready.",
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(16, 8),
                Size = new Size(680, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Button btnExportLog = new Button
            {
                Text = "Export Log (.log)",
                Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                BackColor = BgWindow,
                ForeColor = AccentBlue,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(124, 24),
                Location = new Point(668, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnExportLog.FlatAppearance.BorderColor = BorderColor;
            btnExportLog.Click += (s, e) => ExportRunLogFile("ManualExport", true);

            btnClearLog = new Button
            {
                Text = "Clear Log",
                Font = new Font("Segoe UI", 8.5f),
                BackColor = BgWindow,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(88, 24),
                Location = new Point(800, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClearLog.FlatAppearance.BorderColor = BorderColor;
            btnClearLog.Click += (s, e) => { txtLog.Clear(); currentRunLog.Clear(); };

            progressBar = new ProgressBar
            {
                Location = new Point(16, 32),
                Size = new Size(872, 10),
                Style = ProgressBarStyle.Continuous,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtLog = new RichTextBox
            {
                Location = new Point(16, 48),
                Size = new Size(872, 144),
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Consolas", 9.25f),
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            bottomPanel.Controls.Add(lblStatus);
            bottomPanel.Controls.Add(btnExportLog);
            bottomPanel.Controls.Add(btnClearLog);
            bottomPanel.Controls.Add(progressBar);
            bottomPanel.Controls.Add(txtLog);

            // Center Tools List
            toolsContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BgWindow,
                Padding = new Padding(16, 4, 16, 12)
            };
            BuildToolCards();
            toolsContainer.Resize += (s, e) => LayoutToolCards();

            Controls.Add(toolsContainer);
            Controls.Add(bottomPanel);
            Controls.Add(optionsBar);
            Controls.Add(actionBar);
            Controls.Add(headerPanel);
        }

        private void BuildToolCards()
        {
            toolsContainer.Controls.Clear();
            foreach (RemoteToolDef tool in tools)
            {
                bool canInstall = !string.IsNullOrEmpty(tool.WingetId) || !string.IsNullOrEmpty(tool.FallbackInstallPs);

                Panel card = new Panel
                {
                    Size = new Size(800, 56),
                    BackColor = BgCard,
                    BorderStyle = BorderStyle.FixedSingle
                };

                Panel leftBar = new Panel
                {
                    Dock = DockStyle.Left,
                    Width = 5,
                    BackColor = canInstall ? AccentPurple : Color.FromArgb(148, 163, 184)
                };

                CheckBox chk = new CheckBox
                {
                    Checked = canInstall && tool.DefaultInstall,
                    Enabled = canInstall,
                    Location = new Point(16, 18),
                    Size = new Size(20, 20),
                    Cursor = Cursors.Hand
                };
                chk.CheckedChanged += (s, e) => UpdateSelectionStartButtons();
                tool.CheckControl = chk;

                Label lblName = new Label
                {
                    Text = tool.Name,
                    Font = new Font("Segoe UI Semibold", 10.0f, FontStyle.Bold),
                    ForeColor = TextPrimary,
                    Location = new Point(42, 7),
                    AutoSize = true,
                    Cursor = canInstall ? Cursors.Hand : Cursors.Default
                };
                lblName.Click += (s, e) => { if (chk.Enabled) chk.Checked = !chk.Checked; };

                Label lblDesc = new Label
                {
                    Text = tool.Description,
                    Font = new Font("Segoe UI", 8.75f),
                    ForeColor = TextSecondary,
                    Location = new Point(42, 29),
                    Size = new Size(600, 20),
                    AutoEllipsis = true,
                    Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
                };

                Label lblBadge = new Label
                {
                    Text = "Checking...",
                    Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                    TextAlign = ContentAlignment.MiddleCenter,
                    Size = new Size(106, 24),
                    Location = new Point(676, 15),
                    Anchor = AnchorStyles.Top | AnchorStyles.Right
                };
                tool.StatusBadge = lblBadge;

                card.Controls.Add(lblBadge);
                card.Controls.Add(lblDesc);
                card.Controls.Add(lblName);
                card.Controls.Add(chk);
                card.Controls.Add(leftBar);

                toolsContainer.Controls.Add(card);
            }
            LayoutToolCards();
            UpdateSelectionStartButtons();
        }

        private void UpdateSelectionStartButtons()
        {
            int count = 0;
            foreach (RemoteToolDef t in tools)
            {
                if (t.CheckControl != null && t.CheckControl.Checked) count++;
            }
            if (btnUninstallAndInstall != null)
                btnUninstallAndInstall.Text = string.Format("\u25B6 Start Uninstall && Install ({0})", count);
            if (btnInstallChosen != null)
                btnInstallChosen.Text = string.Format("\u25B6 Start Install Chosen ({0})", count);
        }

        private void LayoutToolCards()
        {
            if (toolsContainer == null || toolsContainer.Controls.Count == 0) return;
            int w = Math.Max(480, toolsContainer.ClientSize.Width - 36);
            int scrollY = toolsContainer.AutoScrollPosition.Y;
            for (int i = 0; i < toolsContainer.Controls.Count; i++)
            {
                toolsContainer.Controls[i].Bounds = new Rectangle(16, 6 + scrollY + i * 62, w, 56);
            }
        }

        private void RefreshDetection()
        {
            List<string> installedNames = GetAllInstalledDisplayNames();
            foreach (RemoteToolDef tool in tools)
            {
                bool found = false;
                foreach (string kw in tool.RegistryKeywords)
                {
                    if (installedNames.Any(n => n.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0))
                    {
                        found = true;
                        break;
                    }
                }
                if (!found && tool.LeftoverDirs != null)
                {
                    foreach (string dir in tool.LeftoverDirs)
                    {
                        try
                        {
                            if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir) && Directory.GetFiles(dir, "*.exe", SearchOption.TopDirectoryOnly).Length > 0)
                            {
                                found = true;
                                break;
                            }
                        }
                        catch { }
                    }
                }

                tool.IsInstalled = found;
                if (tool.StatusBadge != null)
                {
                    tool.StatusBadge.Text = found ? "INSTALLED" : "Not Installed";
                    tool.StatusBadge.BackColor = found ? Color.FromArgb(220, 252, 231) : Color.FromArgb(241, 245, 249);
                    tool.StatusBadge.ForeColor = found ? Color.FromArgb(21, 128, 61) : TextSecondary;
                }
            }
        }

        private List<string> GetAllInstalledDisplayNames()
        {
            List<string> names = new List<string>();
            string[] regPaths = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };

            RegistryKey[] roots = new[] { Registry.LocalMachine, Registry.CurrentUser };
            foreach (RegistryKey root in roots)
            {
                foreach (string path in regPaths)
                {
                    try
                    {
                        using (RegistryKey key = root.OpenSubKey(path))
                        {
                            if (key == null) continue;
                            foreach (string subName in key.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey sub = key.OpenSubKey(subName))
                                    {
                                        if (sub == null) continue;
                                        object dn = sub.GetValue("DisplayName");
                                        if (dn != null && !string.IsNullOrEmpty(dn.ToString()))
                                            names.Add(dn.ToString());
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            return names;
        }

        private async Task ExecuteWorkflowAsync(bool doUninstallAll, bool doInstallChosen)
        {
            if (isBusy)
            {
                MessageBox.Show("An operation is already running. Please wait.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<RemoteToolDef> chosen = tools.Where(t => t.CheckControl != null && t.CheckControl.Checked).ToList();
            if (doInstallChosen && !doUninstallAll && chosen.Count == 0)
            {
                MessageBox.Show("Please check at least one remote viewer tool to install.", "No Tools Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            string summary = doUninstallAll && doInstallChosen
                ? string.Format("This will:\n1. Uninstall ALL detected remote viewer tools\n2. Install {0} chosen tool(s): {1}\n\nContinue?",
                    chosen.Count, chosen.Count > 0 ? string.Join(", ", chosen.Select(c => c.Name).ToArray()) : "(none)")
                : (doUninstallAll
                    ? "This will stop and uninstall ALL detected remote viewer tools on this PC.\n\nContinue?"
                    : string.Format("Install {0} chosen tool(s): {1}?\n\nContinue?", chosen.Count, string.Join(", ", chosen.Select(c => c.Name).ToArray())));

            if (MessageBox.Show(summary, "Confirm Remote Viewers Operation", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                isBusy = true;
                currentRunLog.Clear();
                SetButtonsEnabled(false);
                progressBar.Style = ProgressBarStyle.Marquee;

                if (doUninstallAll)
                {
                    lblStatus.Text = "Uninstalling all remote viewer tools...";
                    AppendLog("\n================================================================================\n", Color.FromArgb(248, 113, 113));
                    AppendLog(" STEP 1: Uninstalling All Remote Viewer Tools\n", Color.FromArgb(248, 113, 113));
                    AppendLog("================================================================================\n", Color.FromArgb(248, 113, 113));
                    await UninstallAllRemoteToolsAsync(chkDeepClean.Checked);
                }

                if (doInstallChosen && chosen.Count > 0)
                {
                    lblStatus.Text = "Installing chosen remote viewer tools...";
                    AppendLog("\n================================================================================\n", Color.FromArgb(56, 189, 248));
                    AppendLog(string.Format(" STEP 2: Installing {0} Chosen Remote Viewer Tool(s)\n", chosen.Count), Color.FromArgb(56, 189, 248));
                    AppendLog("================================================================================\n", Color.FromArgb(56, 189, 248));

                    foreach (RemoteToolDef tool in chosen)
                    {
                        lblStatus.Text = "Installing " + tool.Name + "...";
                        await InstallToolAsync(tool);
                    }
                }

                RefreshDetection();
                lblStatus.Text = "Operation completed successfully.";
                AppendLog("\n[Done] Remote Viewers operation finished.\n", Color.FromArgb(74, 222, 128));
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                lblStatus.Text = "Completed with errors.";
            }
            finally
            {
                if (chkAutoExportLog != null && chkAutoExportLog.Checked)
                {
                    string opTag = doUninstallAll && doInstallChosen ? "UninstallAndInstall" : (doUninstallAll ? "UninstallAll" : "InstallChosen");
                    ExportRunLogFile(opTag, false);
                }
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetButtonsEnabled(true);
                isBusy = false;
            }
        }

        private void SetButtonsEnabled(bool enabled)
        {
            btnUninstallAndInstall.Enabled = enabled;
            btnUninstallAll.Enabled = enabled;
            btnInstallChosen.Enabled = enabled;
            btnClearAnyDeskConfig.Enabled = enabled;
            btnRefresh.Enabled = enabled;
            if (btnSelRecommended != null) btnSelRecommended.Enabled = enabled;
            if (btnSelAll != null) btnSelAll.Enabled = enabled;
            if (btnSelNone != null) btnSelNone.Enabled = enabled;
            if (btnClearLog != null) btnClearLog.Enabled = enabled;
            if (chkDeepClean != null) chkDeepClean.Enabled = enabled;
            if (chkSetVncPassword != null) chkSetVncPassword.Enabled = enabled;
            if (btnSetVncPassword != null) btnSetVncPassword.Enabled = enabled;
            foreach (RemoteToolDef t in tools)
            {
                if (t.CheckControl != null)
                {
                    bool canInstall = !string.IsNullOrEmpty(t.WingetId) || !string.IsNullOrEmpty(t.FallbackInstallPs);
                    t.CheckControl.Enabled = enabled && canInstall;
                }
            }
        }

        private async Task ClearAnyDeskConfigOnlyAsync()
        {
            if (isBusy)
            {
                MessageBox.Show("An operation is already running. Please wait.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            if (MessageBox.Show(
                "This will remove all AnyDesk configurations, saved profiles, recent sessions, and favorites WITHOUT uninstalling AnyDesk.\n\n" +
                "AnyDesk will remain installed and generate a fresh configuration on next launch.\n\nContinue?",
                "Clear AnyDesk Config & Profiles",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
                return;

            try
            {
                isBusy = true;
                currentRunLog.Clear();
                SetButtonsEnabled(false);
                progressBar.Style = ProgressBarStyle.Marquee;
                lblStatus.Text = "Clearing AnyDesk configurations & saved profiles...";

                AppendLog("\n================================================================================\n", Color.FromArgb(167, 139, 250));
                AppendLog(" Clearing AnyDesk Configurations & Saved Profiles (Without Uninstall)\n", Color.FromArgb(167, 139, 250));
                AppendLog("================================================================================\n", Color.FromArgb(167, 139, 250));

                await RunProcessSilentAsync("sc.exe", "stop AnyDesk");
                await RunProcessSilentAsync("taskkill.exe", "/F /IM AnyDesk.exe");
                AppendLog("Stopped AnyDesk service and processes.\n", Color.FromArgb(148, 163, 184));

                List<string> configDirs = new List<string>();
                string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                configDirs.Add(Path.Combine(pd, "AnyDesk"));
                configDirs.Add(Path.Combine(ad, "AnyDesk"));

                // Also clean all user profiles under C:\Users\*\AppData\Roaming\AnyDesk
                try
                {
                    string usersRoot = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    if (!string.IsNullOrEmpty(usersRoot) && Directory.Exists(usersRoot))
                    {
                        foreach (string userDir in Directory.GetDirectories(usersRoot))
                        {
                            string p = Path.Combine(userDir, @"AppData\Roaming\AnyDesk");
                            if (!configDirs.Contains(p, StringComparer.OrdinalIgnoreCase))
                                configDirs.Add(p);
                        }
                    }
                }
                catch { }

                int removedCount = 0;
                foreach (string dir in configDirs)
                {
                    try
                    {
                        if (Directory.Exists(dir))
                        {
                            Directory.Delete(dir, true);
                            AppendLog("Removed config/profile folder: " + dir + "\n", Color.FromArgb(74, 222, 128));
                            removedCount++;
                        }
                    }
                    catch (Exception ex)
                    {
                        AppendLog("Could not remove " + dir + ": " + ex.Message + "\n", Color.FromArgb(251, 191, 36));
                    }
                }

                if (removedCount == 0)
                    AppendLog("No existing AnyDesk configuration or profile folders were found.\n", Color.FromArgb(148, 163, 184));

                await RunProcessSilentAsync("sc.exe", "start AnyDesk");
                AppendLog("Restarted AnyDesk service (if installed). AnyDesk is ready with a clean profile.\n", Color.FromArgb(74, 222, 128));
                lblStatus.Text = "AnyDesk configurations and saved profiles cleared.";
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                lblStatus.Text = "Error clearing AnyDesk config.";
            }
            finally
            {
                if (chkAutoExportLog != null && chkAutoExportLog.Checked)
                {
                    ExportRunLogFile("ClearAnyDeskConfig", false);
                }
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetButtonsEnabled(true);
                isBusy = false;
            }
        }

        private async Task UninstallAllRemoteToolsAsync(bool deepClean)
        {
            // 1. Stop services and kill processes
            foreach (RemoteToolDef tool in tools)
            {
                if (tool.ServiceNames != null)
                {
                    foreach (string svc in tool.ServiceNames)
                    {
                        await RunProcessSilentAsync("sc.exe", "stop \"" + svc + "\"");
                    }
                }
                if (tool.ProcessNames != null)
                {
                    foreach (string proc in tool.ProcessNames)
                    {
                        await RunProcessSilentAsync("taskkill.exe", "/F /IM \"" + proc + ".exe\"");
                    }
                }
            }
            AppendLog("Stopped running remote viewer services and processes.\n", Color.FromArgb(148, 163, 184));
            await Task.Delay(1200);

            // 2. Winget uninstall for known IDs
            foreach (RemoteToolDef tool in tools)
            {
                if (!string.IsNullOrEmpty(tool.WingetId))
                {
                    AppendLog(string.Format("Checking winget uninstall for {0}...\n", tool.Name), Color.FromArgb(148, 163, 184));
                    await RunProcessSilentAsync("cmd.exe",
                        string.Format("/c winget uninstall --id {0} -e --silent --accept-source-agreements", tool.WingetId));
                }
            }

            // 3. Registry-based silent uninstall for any matching remote tool
            List<string> allKeywords = tools.SelectMany(t => t.RegistryKeywords).Distinct().ToList();
            List<Tuple<string, string>> uninstallEntries = FindUninstallStrings(allKeywords);

            foreach (Tuple<string, string> entry in uninstallEntries)
            {
                string dispName = entry.Item1;
                string cmd = entry.Item2;
                AppendLog(string.Format("Uninstalling '{0}' via registry uninstaller...\n", dispName), Color.FromArgb(250, 204, 21));
                await RunRegistryUninstallerAsync(cmd);
            }

            // 4. Deep clean leftover directories & services
            if (deepClean)
            {
                foreach (RemoteToolDef tool in tools)
                {
                    if (tool.ServiceNames != null)
                    {
                        foreach (string svc in tool.ServiceNames)
                            await RunProcessSilentAsync("sc.exe", "delete \"" + svc + "\"");
                    }
                    if (tool.LeftoverDirs != null)
                    {
                        List<string> dirsToClean = new List<string>(tool.LeftoverDirs);
                        if (tool.Name == "AnyDesk")
                        {
                            try
                            {
                                string usersRoot = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                                if (!string.IsNullOrEmpty(usersRoot) && Directory.Exists(usersRoot))
                                {
                                    foreach (string userDir in Directory.GetDirectories(usersRoot))
                                    {
                                        string p = Path.Combine(userDir, @"AppData\Roaming\AnyDesk");
                                        if (!dirsToClean.Contains(p, StringComparer.OrdinalIgnoreCase))
                                            dirsToClean.Add(p);
                                    }
                                }
                            }
                            catch { }
                        }
                        foreach (string dir in dirsToClean)
                        {
                            try
                            {
                                if (!string.IsNullOrEmpty(dir) && Directory.Exists(dir))
                                {
                                    Directory.Delete(dir, true);
                                    AppendLog("Cleaned folder: " + dir + "\n", Color.FromArgb(148, 163, 184));
                                }
                            }
                            catch (Exception ex)
                            {
                                AppendLog("Could not remove " + dir + ": " + ex.Message + "\n", Color.FromArgb(251, 191, 36));
                            }
                        }
                    }
                }
            }
        }

        private List<Tuple<string, string>> FindUninstallStrings(List<string> keywords)
        {
            List<Tuple<string, string>> results = new List<Tuple<string, string>>();
            string[] regPaths = new[]
            {
                @"SOFTWARE\Microsoft\Windows\CurrentVersion\Uninstall",
                @"SOFTWARE\WOW6432Node\Microsoft\Windows\CurrentVersion\Uninstall"
            };
            RegistryKey[] roots = new[] { Registry.LocalMachine, Registry.CurrentUser };

            foreach (RegistryKey root in roots)
            {
                foreach (string path in regPaths)
                {
                    try
                    {
                        using (RegistryKey key = root.OpenSubKey(path))
                        {
                            if (key == null) continue;
                            foreach (string subName in key.GetSubKeyNames())
                            {
                                try
                                {
                                    using (RegistryKey sub = key.OpenSubKey(subName))
                                    {
                                        if (sub == null) continue;
                                        string dn = sub.GetValue("DisplayName") as string;
                                        if (string.IsNullOrEmpty(dn)) continue;

                                        bool match = keywords.Any(kw => dn.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0);
                                        if (!match) continue;

                                        string quiet = sub.GetValue("QuietUninstallString") as string;
                                        string uninst = sub.GetValue("UninstallString") as string;
                                        string chosenCmd = !string.IsNullOrEmpty(quiet) ? quiet : uninst;
                                        if (!string.IsNullOrEmpty(chosenCmd))
                                            results.Add(Tuple.Create(dn, chosenCmd));
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }
            return results;
        }

        private async Task RunRegistryUninstallerAsync(string cmd)
        {
            string trimmed = cmd.Trim();
            if (trimmed.IndexOf("msiexec", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                string fixedArgs = Regex.Replace(trimmed, @"(?i)(^|\s)/i(\s|$)", "$1/X$2");
                if (fixedArgs.IndexOf("/q", StringComparison.OrdinalIgnoreCase) < 0)
                    fixedArgs += " /qn /norestart";
                await RunProcessSilentAsync("cmd.exe", "/c " + fixedArgs);
                return;
            }

            // Append silent flags if not already present
            if (trimmed.IndexOf("anydesk", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (trimmed.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) < 0)
                    trimmed += " --silent --remove";
            }
            else if (trimmed.IndexOf("unins", StringComparison.OrdinalIgnoreCase) >= 0)
            {
                if (trimmed.IndexOf("SILENT", StringComparison.OrdinalIgnoreCase) < 0)
                    trimmed += " /VERYSILENT /SUPPRESSMSGBOXES /NORESTART";
            }
            else if (trimmed.IndexOf("/S", StringComparison.Ordinal) < 0 && trimmed.IndexOf("--silent", StringComparison.OrdinalIgnoreCase) < 0)
            {
                trimmed += " /S";
            }

            await RunProcessSilentAsync("cmd.exe", "/c " + trimmed);
        }

        private void UpdateVncPasswordButtonLabel()
        {
            if (btnSetVncPassword == null) return;
            if (!string.IsNullOrEmpty(vncPrePassword) && chkSetVncPassword != null && chkSetVncPassword.Checked)
                btnSetVncPassword.Text = string.Format("VNC Password Set ({0})", new string('•', vncPrePassword.Length));
            else
                btnSetVncPassword.Text = "Set VNC Password... (Not Set)";
        }

        private bool ShowVncPasswordDialog()
        {
            bool saved = false;
            using (Form dlg = new Form())
            {
                dlg.Text = "Set VNC Pre-Password (TightVNC / UltraVNC)";
                dlg.Size = new Size(440, 250);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9.25f);

                Label lblInfo = new Label
                {
                    Text = "Enter a VNC access password (max 8 characters, standard VNC limit) to apply automatically for TightVNC and UltraVNC:",
                    Location = new Point(16, 14),
                    Size = new Size(392, 36),
                    ForeColor = TextPrimary
                };

                Label lblP1 = new Label
                {
                    Text = "VNC Password:",
                    Location = new Point(16, 62),
                    Size = new Size(120, 22),
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold)
                };

                TextBox txtP1 = new TextBox
                {
                    Location = new Point(140, 59),
                    Size = new Size(265, 25),
                    MaxLength = 8,
                    UseSystemPasswordChar = true,
                    Text = vncPrePassword
                };

                Label lblP2 = new Label
                {
                    Text = "Confirm Password:",
                    Location = new Point(16, 96),
                    Size = new Size(120, 22),
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold)
                };

                TextBox txtP2 = new TextBox
                {
                    Location = new Point(140, 93),
                    Size = new Size(265, 25),
                    MaxLength = 8,
                    UseSystemPasswordChar = true,
                    Text = vncPrePassword
                };

                CheckBox chkShow = new CheckBox
                {
                    Text = "Show password characters",
                    Location = new Point(140, 125),
                    AutoSize = true,
                    ForeColor = TextSecondary,
                    Cursor = Cursors.Hand
                };
                chkShow.CheckedChanged += (s, e) =>
                {
                    txtP1.UseSystemPasswordChar = !chkShow.Checked;
                    txtP2.UseSystemPasswordChar = !chkShow.Checked;
                };

                Button btnOk = new Button
                {
                    Text = "Apply Password",
                    BackColor = AccentPurple,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                    Size = new Size(140, 32),
                    Location = new Point(140, 162),
                    Cursor = Cursors.Hand
                };
                btnOk.FlatAppearance.BorderSize = 0;
                btnOk.Click += (s, e) =>
                {
                    if (string.IsNullOrEmpty(txtP1.Text))
                    {
                        MessageBox.Show("Please enter a VNC password (1 to 8 characters).", "Password Required", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    if (txtP1.Text != txtP2.Text)
                    {
                        MessageBox.Show("Passwords do not match. Please re-enter.", "Mismatch", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                        return;
                    }
                    vncPrePassword = txtP1.Text;
                    saved = true;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                Button btnCancel = new Button
                {
                    Text = "Cancel",
                    BackColor = BgWindow,
                    ForeColor = TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(95, 32),
                    Location = new Point(310, 162),
                    Cursor = Cursors.Hand
                };
                btnCancel.FlatAppearance.BorderColor = BorderColor;
                btnCancel.Click += (s, e) => dlg.Close();

                dlg.Controls.Add(lblInfo);
                dlg.Controls.Add(lblP1);
                dlg.Controls.Add(txtP1);
                dlg.Controls.Add(lblP2);
                dlg.Controls.Add(txtP2);
                dlg.Controls.Add(chkShow);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnOk;
                dlg.ShowDialog(this);
            }
            return saved;
        }

        private static string ComputeVncDesHex(string password)
        {
            // Standard VNC RFB fixed DES key (bit-reversed per RFB spec)
            byte[] key = new byte[] { 0xE8, 0x4A, 0xD6, 0x60, 0xC4, 0x72, 0x1A, 0xE0 };
            byte[] padded = new byte[8];
            byte[] raw = Encoding.ASCII.GetBytes(password ?? "");
            Array.Copy(raw, padded, Math.Min(8, raw.Length));

            using (DESCryptoServiceProvider des = new DESCryptoServiceProvider())
            {
                des.Mode = CipherMode.ECB;
                des.Padding = PaddingMode.None;
                des.Key = key;
                using (ICryptoTransform enc = des.CreateEncryptor())
                {
                    byte[] encrypted = enc.TransformFinalBlock(padded, 0, 8);
                    StringBuilder hex = new StringBuilder(16);
                    foreach (byte b in encrypted)
                        hex.Append(b.ToString("X2"));
                    return hex.ToString();
                }
            }
        }

        private async Task ApplyUltraVncPasswordAsync(string password)
        {
            if (string.IsNullOrEmpty(password)) return;
            AppendLog("Applying encrypted pre-set VNC password (********) to UltraVNC...\n", Color.FromArgb(167, 139, 250));

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            string[] candidates = new[]
            {
                Path.Combine(pf, @"uvnc bvba\UltraVNC"),
                Path.Combine(pfx86, @"uvnc bvba\UltraVNC"),
                Path.Combine(pf, "UltraVNC"),
                Path.Combine(pfx86, "UltraVNC")
            };

            string installDir = candidates.FirstOrDefault(d => Directory.Exists(d));
            if (string.IsNullOrEmpty(installDir))
            {
                AppendLog("UltraVNC install directory not found; skipped pre-password.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            string setPasswdExe = Path.Combine(installDir, "setpasswd.exe");
            if (File.Exists(setPasswdExe))
            {
                string quotedPwd = "\"" + password.Replace("\"", "\\\"") + "\"";
                await RunProcessSilentAsync(setPasswdExe, quotedPwd, installDir);
                AppendLog("Applied UltraVNC encrypted password via setpasswd.exe.\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                string iniPath = Path.Combine(installDir, "ultravnc.ini");
                string encHex = ComputeVncDesHex(password);
                List<string> lines = File.Exists(iniPath) ? File.ReadAllLines(iniPath).ToList() : new List<string> { "[ultravnc]" };
                int idx = lines.FindIndex(l => l.TrimStart().StartsWith("passwd=", StringComparison.OrdinalIgnoreCase));
                if (idx >= 0) lines[idx] = "passwd=" + encHex;
                else
                {
                    int secIdx = lines.FindIndex(l => l.Trim().Equals("[ultravnc]", StringComparison.OrdinalIgnoreCase));
                    if (secIdx >= 0) lines.Insert(secIdx + 1, "passwd=" + encHex);
                    else { lines.Add("[ultravnc]"); lines.Add("passwd=" + encHex); }
                }
                File.WriteAllLines(iniPath, lines.ToArray(), Encoding.ASCII);
                AppendLog("Wrote VNC DES-encrypted password to ultravnc.ini.\n", Color.FromArgb(74, 222, 128));
            }

            await RunProcessSilentAsync("sc.exe", "stop uvnc_service");
            await RunProcessSilentAsync("sc.exe", "start uvnc_service");
        }

        private async Task InstallToolAsync(RemoteToolDef tool)
        {
            AppendLog(string.Format("Installing {0}...\n", tool.Name), Color.FromArgb(56, 189, 248));
            string activeVncPwd = (chkSetVncPassword != null && chkSetVncPassword.Checked && !string.IsNullOrEmpty(vncPrePassword)) ? vncPrePassword : "";

            if (!string.IsNullOrEmpty(tool.WingetId))
            {
                string wgArgs = string.Format("/c winget install --id {0} -e --silent --accept-source-agreements --accept-package-agreements", tool.WingetId);
                if (tool.Name == "TightVNC" && !string.IsNullOrEmpty(activeVncPwd))
                {
                    AppendLog("Applying TightVNC pre-set password (********) via MSI properties...\n", Color.FromArgb(167, 139, 250));
                    wgArgs += string.Format(" --override \"/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=\\\"{0}\\\"\"", activeVncPwd.Replace("\"", ""));
                }

                int wg = await RunProcessAsync("cmd.exe", wgArgs);
                if (wg == 0 || wg == 3010)
                {
                    AppendLog(string.Format("{0} installed successfully via winget (exit code {1}).\n", tool.Name, wg), Color.FromArgb(74, 222, 128));
                    if (tool.Name == "UltraVNC" && !string.IsNullOrEmpty(activeVncPwd))
                        await ApplyUltraVncPasswordAsync(activeVncPwd);
                    return;
                }
            }

            if (!string.IsNullOrEmpty(tool.FallbackInstallPs))
            {
                AppendLog("winget unavailable or failed. Using direct silent installer...\n", Color.FromArgb(250, 204, 21));
                string psScript = tool.FallbackInstallPs;
                if (tool.Name == "TightVNC" && !string.IsNullOrEmpty(activeVncPwd))
                {
                    AppendLog("Applying TightVNC pre-set password (********) via MSI properties...\n", Color.FromArgb(167, 139, 250));
                    string safePwdPs = activeVncPwd.Replace("\"", "").Replace("'", "''");
                    psScript = "$vncPwd = '" + safePwdPs + "'; " +
                        psScript.Replace("/quiet /norestart", "/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=$vncPwd");
                }

                string encodedPs = Convert.ToBase64String(Encoding.Unicode.GetBytes(psScript));
                int ps = await RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encodedPs);
                if (ps == 0 || ps == 3010)
                {
                    AppendLog(string.Format("{0} installed successfully via direct installer (exit code {1}).\n", tool.Name, ps), Color.FromArgb(74, 222, 128));
                    if (tool.Name == "UltraVNC" && !string.IsNullOrEmpty(activeVncPwd))
                        await ApplyUltraVncPasswordAsync(activeVncPwd);
                }
                else
                    AppendLog(string.Format("Failed to install {0} (exit code {1}).\n", tool.Name, ps), Color.FromArgb(248, 113, 113));
            }
            else
            {
                AppendLog(string.Format("No direct fallback installer configured for {0}.\n", tool.Name), Color.FromArgb(251, 191, 36));
            }
        }

        private Task<int> RunProcessSilentAsync(string fileName, string arguments)
        {
            return RunProcessSilentAsync(fileName, arguments, null);
        }

        private Task<int> RunProcessSilentAsync(string fileName, string arguments, string workingDirectory)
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
                        CreateNoWindow = true
                    };
                    if (!string.IsNullOrEmpty(workingDirectory) && Directory.Exists(workingDirectory))
                        psi.WorkingDirectory = workingDirectory;
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return -1;
                        p.OutputDataReceived += (s, e) => { };
                        p.ErrorDataReceived += (s, e) => { };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(120000))
                        {
                            try { p.Kill(); } catch { }
                            return -1;
                        }
                        p.WaitForExit();
                        return p.ExitCode;
                    }
                }
                catch
                {
                    return -1;
                }
            });
        }

        private Task<int> RunProcessAsync(string fileName, string arguments)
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
                        StandardOutputEncoding = Encoding.UTF8,
                        StandardErrorEncoding = Encoding.UTF8,
                        CreateNoWindow = true
                    };
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return -1;
                        p.OutputDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) AppendLog(e.Data + "\n", Color.FromArgb(226, 232, 240)); };
                        p.ErrorDataReceived += (s, e) => { if (!string.IsNullOrEmpty(e.Data)) AppendLog(e.Data + "\n", Color.FromArgb(252, 165, 165)); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(300000))
                        {
                            try { p.Kill(); } catch { }
                            AppendLog("[Process Timeout] Command exceeded 5 minutes and was terminated.\n", Color.FromArgb(248, 113, 113));
                            return -1;
                        }
                        p.WaitForExit();
                        return p.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[Process Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                    return -1;
                }
            });
        }

        private void AppendLog(string text, Color color)
        {
            if (txtLog == null || txtLog.IsDisposed) return;
            if (txtLog.InvokeRequired)
            {
                txtLog.BeginInvoke(new Action<string, Color>(AppendLog), text, color);
                return;
            }
            currentRunLog.Append(text);
            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.SelectionLength = 0;
            txtLog.SelectionColor = color;
            txtLog.AppendText(text);
            txtLog.ScrollToCaret();
        }

        private void ExportRunLogFile(string operationName, bool showPopup)
        {
            try
            {
                string exeDir = Path.GetDirectoryName(Application.ExecutablePath);
                if (string.IsNullOrEmpty(exeDir)) exeDir = Environment.CurrentDirectory;
                string logsDir = Path.Combine(exeDir, "Logs");
                if (!Directory.Exists(logsDir)) Directory.CreateDirectory(logsDir);

                string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
                string fileName = string.Format("RemoteViewersPro_{0}_{1}.log", operationName, stamp);
                string fullPath = Path.Combine(logsDir, fileName);

                StringBuilder sb = new StringBuilder();
                sb.AppendLine("================================================================================");
                sb.AppendLine(" ePlus Remote Viewers Manager Pro v2.3 — Run Log");
                sb.AppendLine("================================================================================");
                sb.AppendLine("Timestamp   : " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss"));
                sb.AppendLine("Operation   : " + operationName);
                sb.AppendLine("Computer    : " + Environment.MachineName);
                sb.AppendLine("User        : " + Environment.UserName);
                sb.AppendLine("OS 64-bit   : " + Environment.Is64BitOperatingSystem);
                sb.AppendLine("================================================================================");
                sb.AppendLine();
                string body = currentRunLog.Length > 0 ? currentRunLog.ToString() : (txtLog != null ? txtLog.Text : "");
                sb.Append(body);

                File.WriteAllText(fullPath, sb.ToString(), Encoding.UTF8);
                AppendLog(string.Format("[Log Exported] {0}\n", fullPath), Color.FromArgb(56, 189, 248));

                if (showPopup)
                {
                    MessageBox.Show("Log exported successfully to:\n" + fullPath, "Log Exported", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Log Export Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
        }
    }
}
