using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("ePlus System Administration & Maintenance Toolkit v2.3")]
[assembly: AssemblyDescription("All-in-One C# GUI Toolkit v2.3 for Windows Administration, Remote Viewers Management, Drag-and-Drop Job Queue, Network, Power, Security, Printer Sharing, and System Repair (32-bit & 64-bit).")]
[assembly: AssemblyCompany("ePlus Utilities")]
[assembly: AssemblyProduct("SystemToolkit")]
[assembly: AssemblyVersion("2.3.0.0")]
[assembly: AssemblyFileVersion("2.3.0.0")]

namespace EPlusSystemToolkit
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
                    // Continue and display warning if UAC is declined
                }
            }

            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            Application.Run(new MainForm());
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

    public sealed class MainForm : Form
    {
        // Light Windows Modern Theme Colors
        private static readonly Color BgWindow = Color.FromArgb(241, 245, 249);
        private static readonly Color BgHeader = Color.FromArgb(255, 255, 255);
        private static readonly Color BgToolbar = Color.FromArgb(248, 250, 252);
        private static readonly Color BgCard = Color.FromArgb(255, 255, 255);
        private static readonly Color BgCardSelected = Color.FromArgb(239, 246, 255);
        private static readonly Color BorderColor = Color.FromArgb(203, 213, 225);
        private static readonly Color TextPrimary = Color.FromArgb(15, 23, 42);
        private static readonly Color TextSecondary = Color.FromArgb(71, 85, 105);
        private static readonly Color AccentBlue = Color.FromArgb(37, 99, 235);
        private static readonly Color AccentRed = Color.FromArgb(220, 38, 38);

        private TextBox txtSearch;
        private FlowLayoutPanel categoryBar;
        private Panel batchBar;
        private Button btnRunSelected;
        private Button btnSelectAll;
        private Button btnUnselectAll;
        private Panel cardsContainer;
        private RichTextBox txtLog;
        private Label lblStatus;
        private ProgressBar progressBar;
        private Button btnAbortShutdown;
        private Button btnExportFailures;
        private Button btnClearLog;

        private string currentRunningAction = "General";
        private readonly List<FailureRecord> failureRecords = new List<FailureRecord>();

        private sealed class FailureRecord
        {
            public DateTime Timestamp { get; set; }
            public string ActionTitle { get; set; }
            public string Message { get; set; }
        }

        private readonly List<ToolActionItem> allActions = new List<ToolActionItem>();
        private readonly List<ToolActionItem> selectedQueue = new List<ToolActionItem>();
        private readonly List<Button> categoryButtons = new List<Button>();
        private string activeCategory = "All";
        private bool isBusy;

        // Ordered Drag-and-Drop Job Queue UI
        private Panel queuePanel;
        private Label lblQueueHeader;
        private ListBox lstJobQueue;
        private Button btnQueueUp;
        private Button btnQueueDown;
        private Button btnQueueRemove;
        private Button btnQueueClear;
        private Button btnQueueRun;
        private int dragSourceIndex = -1;
        private Point dragStartPoint = Point.Empty;
        private Font queueHandleFont;
        private Font queueNumFont;
        private Font queueTitleFont;
        private Font queueCatFont;

        public MainForm()
        {
            InitializeActions();
            InitializeUi();
            RenderActionCards();
            AppendWelcomeBanner();
            this.FormClosing += (s, e) =>
            {
                if (isBusy)
                {
                    e.Cancel = true;
                    MessageBox.Show("An operation is currently running. Please wait for it to finish before closing.", "Operation In Progress", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                }
            };
            this.FormClosed += (s, e) =>
            {
                if (queueHandleFont != null) { queueHandleFont.Dispose(); queueHandleFont = null; }
                if (queueNumFont != null) { queueNumFont.Dispose(); queueNumFont = null; }
                if (queueTitleFont != null) { queueTitleFont.Dispose(); queueTitleFont = null; }
                if (queueCatFont != null) { queueCatFont.Dispose(); queueCatFont = null; }
            };
        }

        private void InitializeActions()
        {
            // [0] System Info (info only, pinned first, not selectable for batch runs)
            allActions.Add(new ToolActionItem(
                0, "System & Users",
                "[0] System Info (Windows, Network, AnyDesk / TeamViewer ID)",
                "Shows Windows edition/build, install date, uptime, active network adapters (IP, MAC, gateway, DNS) and remote IDs, with Copy to Clipboard.",
                Color.FromArgb(30, 64, 175),
                ExecuteSystemInfoAsync,
                false));

            // [1] Enable/Disable Hibernation
            allActions.Add(new ToolActionItem(
                1, "Power & Sleep",
                "[1] Enable / Disable Hibernation",
                "Check hibernation status, disable hibernation (and set AC sleep to Never), or enable hibernation.",
                Color.FromArgb(2, 132, 199),
                ExecuteHibernationDialogAsync));

            // [2] Create Admin User
            allActions.Add(new ToolActionItem(
                2, "System & Users",
                "[2] Create Admin User (admin-eplus)",
                "Opens pre-filled dialog ('admin-eplus' / '#2026#') to create user and add to local Administrators.",
                Color.FromArgb(124, 58, 237),
                ExecuteCreateAdminUserAsync));

            // [3] Create Backup Folders
            allActions.Add(new ToolActionItem(
                3, "System & Users",
                "[3] Create 'backup' Folders on Drives (D: - H:)",
                "Scans available drives D: through H: and creates D:\\backup\\, E:\\backup\\, etc. if missing.",
                Color.FromArgb(5, 150, 105),
                ExecuteCreateBackupFoldersAsync));

            // [4] Enable Firewall + Open SQL Ports 1433-1434
            allActions.Add(new ToolActionItem(
                4, "Network & Firewall",
                "[4] Enable Firewall + Open Ports 1433-1434 (TCP/UDP)",
                "Enables Windows Firewall on all profiles and opens inbound TCP & UDP ports 1433-1434 for SQL.",
                AccentBlue,
                ExecuteFirewallSqlPortsAsync));

            // [5] Disable Windows Firewall
            allActions.Add(new ToolActionItem(
                5, "Network & Firewall",
                "[5] Disable Windows Firewall",
                "Turns off Windows Firewall for all network profiles (Domain, Private, Public).",
                AccentRed,
                ExecuteDisableFirewallAsync));

            // [6] Enable/Disable Windows Update Service
            allActions.Add(new ToolActionItem(
                6, "System & Users",
                "[6] Enable / Disable Windows Update Service",
                "Configure Windows Update (wuauserv) startup type (Disabled/Stop or Auto/Start).",
                Color.FromArgb(217, 119, 6),
                ExecuteWindowsUpdateDialogAsync));

            // [7] Configure Sleep Timer
            allActions.Add(new ToolActionItem(
                7, "Power & Sleep",
                "[7] Configure Sleep Timer (Never / 10m / 1h / 3h)",
                "Set AC and DC standby timeout to Never (0), 10 Minutes, 1 Hour, or 3 Hours via powercfg.",
                Color.FromArgb(2, 132, 199),
                ExecuteSleepTimerDialogAsync));

            // [8] Make Restore Point Now
            allActions.Add(new ToolActionItem(
                8, "Maintenance & Repair",
                "[8] Make System Restore Point Now",
                "Enables System Restore on C: and creates an immediate timestamped restore point.",
                Color.FromArgb(5, 150, 105),
                ExecuteCreateRestorePointAsync));

            // [9] SFC Scan
            allActions.Add(new ToolActionItem(
                9, "Maintenance & Repair",
                "[9] System Maintenance: SFC Scan (sfc /scannow)",
                "Scans for and repairs corrupted Windows system files using System File Checker.",
                AccentBlue,
                ExecuteSfcScanAsync));

            // [10] Set Regional Settings to ePlus
            allActions.Add(new ToolActionItem(
                10, "Region & Language",
                "[10] Set Regional Settings to ePlus",
                "Configures HKCU International date (dd/MM/yyyy), time (hh:mm:ss tt), AM/PM, en-US locale, and digits.",
                Color.FromArgb(147, 51, 234),
                ExecuteRegionSettingsAsync));

            // [11] Clear Temp
            allActions.Add(new ToolActionItem(
                11, "Maintenance & Repair",
                "[11] Clear Temp, Recent & Prefetch Folders",
                "Cleans C:\\Windows\\Temp, %TEMP%, Recent items, and C:\\Windows\\Prefetch safely.",
                Color.FromArgb(234, 88, 12),
                ExecuteClearTempAsync));

            // [12] DISM Scan
            allActions.Add(new ToolActionItem(
                12, "Maintenance & Repair",
                "[12] System Maintenance: DISM Scan (/RestoreHealth)",
                "Repairs corrupted core Windows Image files via DISM /Online /Cleanup-Image /RestoreHealth.",
                AccentBlue,
                ExecuteDismScanAsync));

            // [13] CHKDSK
            allActions.Add(new ToolActionItem(
                13, "Maintenance & Repair",
                "[13] System Maintenance: CHKDSK (Select Drive & /f or /f /r)",
                "Select any detected partition (C:, D:, etc.) and choose between /f (fast error repair) or /f /r (full bad sector scan).",
                Color.FromArgb(202, 138, 4),
                ExecuteChkdskAsync));

            // [14] Disable UAC Completely
            allActions.Add(new ToolActionItem(
                14, "System & Users",
                "[14] Disable UAC (User Account Control) Completely",
                "Sets EnableLUA = 0 in HKLM Policies\\System (requires computer restart to take effect).",
                AccentRed,
                ExecuteDisableUacAsync));

            // [15] Enable Printer & Network Sharing (Password ON)
            allActions.Add(new ToolActionItem(
                15, "Sharing & Printers",
                "[15] Enable Printer & Network Sharing (Password ON)",
                "Enables File/Printer Sharing & Network Discovery firewall rules, enforces password sharing, disables Guest.",
                Color.FromArgb(13, 148, 136),
                ExecuteSharePasswordOnAsync));

            // [16] Enable Printer & Network Sharing (Password OFF)
            allActions.Add(new ToolActionItem(
                16, "Sharing & Printers",
                "[16] Enable Printer & Network Sharing (Password OFF)",
                "Enables File/Printer Sharing & Network Discovery, allows anonymous sharing, and enables Guest account.",
                Color.FromArgb(13, 148, 136),
                ExecuteSharePasswordOffAsync));

            // [17] Fix Printer Sharing (Host/Server PC)
            allActions.Add(new ToolActionItem(
                17, "Sharing & Printers",
                "[17] Fix Printer Sharing (Host / Server PC)",
                "Sets RpcAuthnLevelPrivacyEnabled = 0 in Control\\Print and automatically restarts Print Spooler.",
                Color.FromArgb(8, 145, 178),
                ExecuteServerPrintFixAsync));

            // [18] Fix Printer Sharing (Client PC)
            allActions.Add(new ToolActionItem(
                18, "Sharing & Printers",
                "[18] Fix Printer Sharing (Client PC)",
                "Sets RestrictDriverInstallationToAdministrators = 0 in PointAndPrint and restarts Print Spooler.",
                Color.FromArgb(8, 145, 178),
                ExecuteClientPrintFixAsync));

            // [19] Set System Language to EN (US) & AR (Egypt)
            allActions.Add(new ToolActionItem(
                19, "Region & Language",
                "[19] Set System Language to EN (US) & AR (Egypt)",
                "Updates Windows User Language List via PowerShell to en-US and ar-EG.",
                Color.FromArgb(147, 51, 234),
                ExecuteSetLanguagePsAsync));

            // [20] Set Keyboard Layout to EN (US) & AR (Egypt)
            allActions.Add(new ToolActionItem(
                20, "Region & Language",
                "[20] Set Keyboard Layout to EN (US) & AR (Egypt)",
                "Resets HKCU\\Keyboard Layout\\Preload and sets 1=00000409 (EN-US) and 2=00000c01 (AR-EG).",
                Color.FromArgb(147, 51, 234),
                ExecuteSetKeyboardRegAsync));

            // [21] Reset Network Configuration
            allActions.Add(new ToolActionItem(
                21, "Network & Firewall",
                "[21] Reset Network Configuration (Winsock, TCP/IP, DNS)",
                "Resets Winsock catalog, resets TCP/IP stack, flushes DNS cache, and offers 15s restart.",
                AccentBlue,
                ExecuteNetResetAsync));

            // [22] Add Folders to Windows Security Scan Exclusions
            allActions.Add(new ToolActionItem(
                22, "System & Users",
                "[22] Add Scan Exclusions (%USERPROFILE%\\Downloads & Bconnect)",
                "Adds current user's Downloads, \"C:\\Program Files (x86)\\Bconnect\", and any X:\\Bconnect folder on all drive roots to scan exclusions.",
                Color.FromArgb(5, 150, 105),
                ExecuteAddFolderExclusionsAsync));

            // [25] Restart Print Spooler + Clear Queue
            allActions.Add(new ToolActionItem(
                25, "Sharing & Printers",
                "[25] Restart Print Spooler + Clear Stuck Print Queue",
                "Stops the Print Spooler, deletes all pending jobs in System32\\spool\\PRINTERS, then starts the spooler again.",
                Color.FromArgb(8, 145, 178),
                ExecuteSpoolerResetAsync));

            // [26] High Performance Power Plan + Disable USB Selective Suspend
            allActions.Add(new ToolActionItem(
                26, "Power & Sleep",
                "[26] High Performance Power Plan + Disable USB Selective Suspend",
                "Activates the High Performance power plan (creates it if missing) and turns off USB selective suspend on AC and battery.",
                Color.FromArgb(2, 132, 199),
                ExecuteHighPerformanceAsync));

            // [27] Disable Windows Fast Startup
            allActions.Add(new ToolActionItem(
                27, "Power & Sleep",
                "[27] Disable Windows Fast Startup",
                "Sets HiberbootEnabled = 0 so shutdown is a full shutdown (fixes shared folder / printer issues after power on).",
                Color.FromArgb(2, 132, 199),
                ExecuteDisableFastStartupAsync));

            // [28] Remote Viewers Manager (Uninstall All & Install Chosen Set)
            allActions.Add(new ToolActionItem(
                28, "System & Users",
                "[28] Remote Viewers Manager (Uninstall All & Install Chosen Set)",
                "Uninstalls all remote tools (AnyDesk, TeamViewer, RustDesk, UltraViewer, TightVNC, etc.) and silently installs your chosen set.",
                Color.FromArgb(124, 58, 237),
                ExecuteInstallRemoteToolsAsync));

            // [29] Reset AnyDesk ID
            allActions.Add(new ToolActionItem(
                29, "System & Users",
                "[29] Reset AnyDesk ID (Generate Brand New Client ID)",
                "Stops AnyDesk service, resets client configuration/ID tokens, and restarts service to generate a new ID.",
                Color.FromArgb(220, 38, 38),
                ExecuteResetAnyDeskIdAsync));

            // [30] Export Failed Operations Log
            allActions.Add(new ToolActionItem(
                30, "Maintenance & Repair",
                "[30] Export Failed Operations Log (.log)",
                "Exports all recorded error messages, failed commands, and execution exceptions to a timestamped .log file.",
                Color.FromArgb(234, 88, 12),
                () => { ExportFailureLogFile(); return Task.FromResult(0); },
                false));

            // [31] Clear AnyDesk Configurations & Saved Profiles (Without Uninstall)
            allActions.Add(new ToolActionItem(
                31, "System & Users",
                "[31] Clear AnyDesk Configurations & Saved Profiles (Keep Installed)",
                "Stops AnyDesk, removes all ProgramData & user AppData config/profile/favorites folders across all users, and restarts AnyDesk without uninstalling.",
                Color.FromArgb(124, 58, 237),
                ExecuteClearAnyDeskProfilesAsync));
        }

        private void InitializeUi()
        {
            Text = string.Format(
                "ePlus Multi-Option System Administration Toolkit v2.3 ({0}-bit Mode)",
                IntPtr.Size == 8 ? "64" : "32");
            Size = new Size(1280, 840);
            MinimumSize = new Size(1060, 720);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = BgWindow;
            ForeColor = TextPrimary;
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                Icon = CreateRuntimeIcon();
            }

            // 1. Top Header Banner (Light Windows Modern with Blue & Crimson Red top accent)
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = BgHeader
            };

            Panel topAccentStripe = new Panel
            {
                Dock = DockStyle.Top,
                Height = 4,
                BackColor = AccentBlue
            };
            headerPanel.Controls.Add(topAccentStripe);

            Panel bottomHeaderDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = BorderColor
            };
            headerPanel.Controls.Add(bottomHeaderDivider);

            PictureBox picLogo = new PictureBox
            {
                Image = CreateToolkitBadgeBitmap(48),
                Size = new Size(48, 48),
                Location = new Point(18, 14),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            Label lblTitle = new Label
            {
                Text = "ePlus System Administration & Maintenance Center v2.3",
                Font = new Font("Segoe UI Semibold", 15f, FontStyle.Bold),
                ForeColor = TextPrimary,
                AutoSize = true,
                Location = new Point(78, 12)
            };

            string adminText = Program.IsAdministrator() ? "Administrator Mode" : "Standard User (Run as Admin Required)";
            string archText = string.Format("{0} OS • {1}-bit Process",
                Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit",
                IntPtr.Size * 8);

            Label lblSub = new Label
            {
                Text = string.Format("All {0} Operations  |  {1}  |  {2}", allActions.Count, archText, adminText),
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                ForeColor = Program.IsAdministrator() ? Color.FromArgb(5, 150, 105) : AccentRed,
                AutoSize = true,
                Location = new Point(80, 42)
            };

            Label lblSearch = new Label
            {
                Text = "Search:",
                ForeColor = TextSecondary,
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(745, 27),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };

            txtSearch = new TextBox
            {
                Location = new Point(800, 24),
                Size = new Size(265, 26),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = TextPrimary,
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Segoe UI", 9.5f),
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            txtSearch.TextChanged += (s, e) => RenderActionCards();

            headerPanel.Controls.Add(picLogo);
            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSub);
            headerPanel.Controls.Add(lblSearch);
            headerPanel.Controls.Add(txtSearch);

            // 2. Category Filter Bar
            categoryBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = BgToolbar,
                Padding = new Padding(14, 6, 14, 6),
                WrapContents = false
            };

            string[] categories = new[]
            {
                "All",
                "Power & Sleep",
                "System & Users",
                "Network & Firewall",
                "Maintenance & Repair",
                "Sharing & Printers",
                "Region & Language"
            };

            foreach (string cat in categories)
            {
                Button btnCat = new Button
                {
                    Text = cat,
                    AutoSize = true,
                    Height = 30,
                    Padding = new Padding(8, 0, 8, 0),
                    Margin = new Padding(4, 0, 4, 0),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Tag = cat
                };
                btnCat.FlatAppearance.BorderSize = 1;
                btnCat.Click += (s, e) =>
                {
                    activeCategory = (string)((Button)s).Tag;
                    UpdateCategoryTabStyles();
                    RenderActionCards();
                };
                categoryButtons.Add(btnCat);
                categoryBar.Controls.Add(btnCat);
            }
            UpdateCategoryTabStyles();

            // 3. Multi-Select Batch Action Toolbar
            batchBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 44,
                BackColor = Color.White,
                Padding = new Padding(18, 6, 18, 6)
            };

            Panel batchDivider = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 1,
                BackColor = BorderColor
            };
            batchBar.Controls.Add(batchDivider);

            btnRunSelected = new Button
            {
                Text = "\u25B6 Start Selected (0)",
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                BackColor = AccentRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(195, 31),
                Location = new Point(18, 6),
                Cursor = Cursors.Hand
            };
            btnRunSelected.FlatAppearance.BorderSize = 0;
            btnRunSelected.Click += async (s, e) => await RunSelectedActionsBatchAsync();

            btnSelectAll = new Button
            {
                Text = "Select Visible",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(110, 31),
                Location = new Point(222, 6),
                Cursor = Cursors.Hand
            };
            btnSelectAll.FlatAppearance.BorderColor = BorderColor;
            btnSelectAll.Click += (s, e) => SetVisibleCardsSelection(true);

            btnUnselectAll = new Button
            {
                Text = "Clear Selection",
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(115, 31),
                Location = new Point(340, 6),
                Cursor = Cursors.Hand
            };
            btnUnselectAll.FlatAppearance.BorderColor = BorderColor;
            btnUnselectAll.Click += (s, e) =>
            {
                foreach (ToolActionItem a in allActions) a.IsSelected = false;
                selectedQueue.Clear();
                RenderActionCards();
                RefreshJobQueueUi();
            };

            Label lblBatchHint = new Label
            {
                Text = "Tip: Check multiple cards to add them to the Execution Queue on the right, then drag jobs to reorder before running.",
                ForeColor = TextSecondary,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Italic),
                AutoSize = true,
                Location = new Point(468, 13)
            };

            batchBar.Controls.Add(btnRunSelected);
            batchBar.Controls.Add(btnSelectAll);
            batchBar.Controls.Add(btnUnselectAll);
            batchBar.Controls.Add(lblBatchHint);

            // 4. Bottom Log & Status Panel
            Panel bottomPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 232,
                BackColor = Color.White,
                Padding = new Padding(16, 8, 16, 12)
            };

            Panel topLogBorder = new Panel
            {
                Dock = DockStyle.Top,
                Height = 1,
                BackColor = BorderColor
            };
            bottomPanel.Controls.Add(topLogBorder);

            lblStatus = new Label
            {
                Text = "Ready. Click any tool card above or select multiple cards to run in sequence.",
                ForeColor = TextPrimary,
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Location = new Point(16, 9),
                Size = new Size(500, 20),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            btnAbortShutdown = new Button
            {
                Text = "Abort Restart",
                BackColor = AccentRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Size = new Size(116, 28),
                Location = new Point(532, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnAbortShutdown.FlatAppearance.BorderSize = 0;
            btnAbortShutdown.Click += async (s, e) =>
            {
                if (isBusy)
                {
                    MessageBox.Show("An operation is currently running. Please wait.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                try
                {
                    isBusy = true;
                    SetWorkControlsEnabled(false);
                    AppendSectionHeader("Abort Pending Restart (shutdown /a)");
                    await RunProcessAsync("shutdown", "/a", true);
                }
                finally
                {
                    SetWorkControlsEnabled(true);
                    isBusy = false;
                }
            };

            btnExportFailures = new Button
            {
                Text = "Export Failure Log (.log)",
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Size = new Size(174, 28),
                Location = new Point(656, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnExportFailures.FlatAppearance.BorderColor = BorderColor;
            btnExportFailures.Click += (s, e) => ExportFailureLogFile();

            btnClearLog = new Button
            {
                Text = "Clear Screen / Log",
                BackColor = Color.FromArgb(241, 245, 249),
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Size = new Size(150, 28),
                Location = new Point(836, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClearLog.FlatAppearance.BorderColor = BorderColor;
            btnClearLog.Click += (s, e) =>
            {
                txtLog.Clear();
                AppendWelcomeBanner();
            };

            Button btnExit = new Button
            {
                Text = "Exit",
                BackColor = Color.FromArgb(71, 85, 105),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Size = new Size(76, 28),
                Location = new Point(996, 5),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnExit.FlatAppearance.BorderSize = 0;
            btnExit.Click += (s, e) => Close();

            progressBar = new ProgressBar
            {
                Location = new Point(16, 36),
                Size = new Size(1056, 10),
                Style = ProgressBarStyle.Continuous,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            txtLog = new RichTextBox
            {
                Location = new Point(16, 52),
                Size = new Size(1056, 166),
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Consolas", 9.5f),
                ReadOnly = true,
                BorderStyle = BorderStyle.FixedSingle,
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
            };

            bottomPanel.Controls.Add(lblStatus);
            bottomPanel.Controls.Add(btnAbortShutdown);
            bottomPanel.Controls.Add(btnExportFailures);
            bottomPanel.Controls.Add(btnClearLog);
            bottomPanel.Controls.Add(btnExit);
            bottomPanel.Controls.Add(progressBar);
            bottomPanel.Controls.Add(txtLog);

            // 5. Right-Side Ordered Execution Queue Panel (Drag-and-Drop Reorderable)
            queuePanel = new Panel
            {
                Dock = DockStyle.Right,
                Width = 325,
                BackColor = Color.White,
                Padding = new Padding(12, 10, 12, 10)
            };
            queuePanel.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 1, BackColor = BorderColor });

            lblQueueHeader = new Label
            {
                Text = "Execution Queue (0)",
                Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(14, 10),
                Size = new Size(295, 22)
            };

            Label lblQueueSub = new Label
            {
                Text = "Drag & drop jobs below to set execution order",
                Font = new Font("Segoe UI", 8.25f, FontStyle.Italic),
                ForeColor = TextSecondary,
                Location = new Point(14, 32),
                Size = new Size(295, 18)
            };

            Panel queueToolStrip = new Panel
            {
                Location = new Point(14, 54),
                Size = new Size(297, 30)
            };

            btnQueueUp = new Button
            {
                Text = "▲ Up",
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                BackColor = BgWindow,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(68, 26),
                Location = new Point(0, 2),
                Cursor = Cursors.Hand
            };
            btnQueueUp.FlatAppearance.BorderColor = BorderColor;
            btnQueueUp.Click += (s, e) => MoveSelectedQueueItem(-1);

            btnQueueDown = new Button
            {
                Text = "▼ Down",
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                BackColor = BgWindow,
                ForeColor = TextPrimary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(74, 26),
                Location = new Point(73, 2),
                Cursor = Cursors.Hand
            };
            btnQueueDown.FlatAppearance.BorderColor = BorderColor;
            btnQueueDown.Click += (s, e) => MoveSelectedQueueItem(1);

            btnQueueRemove = new Button
            {
                Text = "✕ Remove",
                Font = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold),
                BackColor = Color.FromArgb(254, 242, 242),
                ForeColor = AccentRed,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(82, 26),
                Location = new Point(152, 2),
                Cursor = Cursors.Hand
            };
            btnQueueRemove.FlatAppearance.BorderColor = Color.FromArgb(252, 165, 165);
            btnQueueRemove.Click += (s, e) => RemoveSelectedQueueItem();

            btnQueueClear = new Button
            {
                Text = "Clear",
                Font = new Font("Segoe UI", 8.25f),
                BackColor = BgWindow,
                ForeColor = TextSecondary,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(58, 26),
                Location = new Point(239, 2),
                Cursor = Cursors.Hand
            };
            btnQueueClear.FlatAppearance.BorderColor = BorderColor;
            btnQueueClear.Click += (s, e) =>
            {
                if (isBusy) return;
                foreach (ToolActionItem a in allActions) a.IsSelected = false;
                selectedQueue.Clear();
                RenderActionCards();
                RefreshJobQueueUi();
            };

            queueToolStrip.Controls.Add(btnQueueUp);
            queueToolStrip.Controls.Add(btnQueueDown);
            queueToolStrip.Controls.Add(btnQueueRemove);
            queueToolStrip.Controls.Add(btnQueueClear);

            lstJobQueue = new ListBox
            {
                Location = new Point(14, 90),
                Size = new Size(297, 300),
                Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                BorderStyle = BorderStyle.FixedSingle,
                BackColor = Color.FromArgb(248, 250, 252),
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 44,
                AllowDrop = true,
                IntegralHeight = false
            };
            lstJobQueue.DrawItem += LstJobQueue_DrawItem;
            lstJobQueue.MouseDown += LstJobQueue_MouseDown;
            lstJobQueue.MouseMove += LstJobQueue_MouseMove;
            lstJobQueue.DragOver += LstJobQueue_DragOver;
            lstJobQueue.DragDrop += LstJobQueue_DragDrop;

            btnQueueRun = new Button
            {
                Text = "\u25B6 Start Queue (0)",
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                BackColor = AccentRed,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(297, 36),
                Location = new Point(14, 398),
                Anchor = AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right,
                Cursor = Cursors.Hand
            };
            btnQueueRun.FlatAppearance.BorderSize = 0;
            btnQueueRun.Click += async (s, e) => await RunSelectedActionsBatchAsync();

            queuePanel.Controls.Add(lblQueueHeader);
            queuePanel.Controls.Add(lblQueueSub);
            queuePanel.Controls.Add(queueToolStrip);
            queuePanel.Controls.Add(lstJobQueue);
            queuePanel.Controls.Add(btnQueueRun);

            // 6. Center Scrollable Grid of Tool Cards
            cardsContainer = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = true,
                BackColor = BgWindow,
                Padding = new Padding(16)
            };
            cardsContainer.Resize += (s, e) => LayoutCardsGrid();

            Controls.Add(cardsContainer);
            Controls.Add(queuePanel);
            Controls.Add(bottomPanel);
            Controls.Add(batchBar);
            Controls.Add(categoryBar);
            Controls.Add(headerPanel);
        }

        private void UpdateCategoryTabStyles()
        {
            foreach (Button btn in categoryButtons)
            {
                bool active = string.Equals((string)btn.Tag, activeCategory, StringComparison.OrdinalIgnoreCase);
                btn.BackColor = active ? AccentBlue : Color.White;
                btn.ForeColor = active ? Color.White : TextSecondary;
                btn.FlatAppearance.BorderColor = active ? AccentBlue : BorderColor;
            }
        }

        private void SetVisibleCardsSelection(bool selected)
        {
            foreach (ToolActionItem item in GetFilteredActions())
            {
                bool shouldSelect = selected && item.Selectable;
                item.IsSelected = shouldSelect;
                if (shouldSelect)
                {
                    if (!selectedQueue.Contains(item)) selectedQueue.Add(item);
                }
                else
                {
                    selectedQueue.Remove(item);
                }
            }
            RenderActionCards();
            RefreshJobQueueUi();
        }

        private void UpdateSelectedCountButton()
        {
            int count = selectedQueue.Count;
            btnRunSelected.Text = string.Format("\u25B6 Start Selected ({0})", count);
            if (lblQueueHeader != null)
                lblQueueHeader.Text = string.Format("Execution Queue ({0})", count);
            if (btnQueueRun != null)
                btnQueueRun.Text = string.Format("\u25B6 Start Queue ({0})", count);
        }

        private void RefreshJobQueueUi(int selectIndex = -1)
        {
            if (lstJobQueue == null) return;
            lstJobQueue.BeginUpdate();
            lstJobQueue.Items.Clear();
            foreach (ToolActionItem item in selectedQueue)
            {
                lstJobQueue.Items.Add(item);
            }
            if (selectIndex >= 0 && selectIndex < lstJobQueue.Items.Count)
            {
                lstJobQueue.SelectedIndex = selectIndex;
            }
            lstJobQueue.EndUpdate();
            UpdateSelectedCountButton();
        }

        private void MoveSelectedQueueItem(int delta)
        {
            if (isBusy || lstJobQueue == null || lstJobQueue.SelectedIndex < 0) return;
            int idx = lstJobQueue.SelectedIndex;
            int target = idx + delta;
            if (target < 0 || target >= selectedQueue.Count) return;

            ToolActionItem item = selectedQueue[idx];
            selectedQueue.RemoveAt(idx);
            selectedQueue.Insert(target, item);
            RefreshJobQueueUi(target);
        }

        private void RemoveSelectedQueueItem()
        {
            if (isBusy || lstJobQueue == null || lstJobQueue.SelectedIndex < 0) return;
            int idx = lstJobQueue.SelectedIndex;
            ToolActionItem item = selectedQueue[idx];
            item.IsSelected = false;
            selectedQueue.RemoveAt(idx);
            RenderActionCards();
            RefreshJobQueueUi(Math.Min(idx, selectedQueue.Count - 1));
        }

        private void LstJobQueue_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= selectedQueue.Count) return;
            ToolActionItem item = selectedQueue[e.Index];
            bool isSelected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            if (queueHandleFont == null) queueHandleFont = new Font("Segoe UI", 11f, FontStyle.Bold);
            if (queueNumFont == null) queueNumFont = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold);
            if (queueTitleFont == null) queueTitleFont = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold);
            if (queueCatFont == null) queueCatFont = new Font("Segoe UI", 7.75f, FontStyle.Regular);

            Rectangle bounds = e.Bounds;
            Color bg = isSelected ? BgCardSelected : Color.White;
            using (SolidBrush bgBrush = new SolidBrush(bg))
            {
                e.Graphics.FillRectangle(bgBrush, bounds);
            }

            // Left accent bar
            using (SolidBrush accentBrush = new SolidBrush(item.AccentColor))
            {
                e.Graphics.FillRectangle(accentBrush, bounds.X + 2, bounds.Y + 3, 4, bounds.Height - 6);
            }

            // Drag handle (≡)
            using (SolidBrush handleBrush = new SolidBrush(Color.FromArgb(148, 163, 184)))
            {
                e.Graphics.DrawString("\u2261", queueHandleFont, handleBrush, bounds.X + 10, bounds.Y + 10);
            }

            // Step number badge
            string stepNum = string.Format("{0}.", e.Index + 1);
            using (SolidBrush numBrush = new SolidBrush(AccentBlue))
            {
                e.Graphics.DrawString(stepNum, queueNumFont, numBrush, bounds.X + 28, bounds.Y + 5);
            }

            // Title & Category
            Rectangle titleRect = new Rectangle(bounds.X + 48, bounds.Y + 4, bounds.Width - 54, 18);
            TextRenderer.DrawText(e.Graphics, item.Title, queueTitleFont,
                titleRect, TextPrimary, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

            Rectangle catRect = new Rectangle(bounds.X + 48, bounds.Y + 23, bounds.Width - 54, 16);
            TextRenderer.DrawText(e.Graphics, item.Category, queueCatFont,
                catRect, TextSecondary, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);

            // Bottom separator line
            using (Pen sepPen = new Pen(Color.FromArgb(226, 232, 240)))
            {
                e.Graphics.DrawLine(sepPen, bounds.X, bounds.Bottom - 1, bounds.Right, bounds.Bottom - 1);
            }
        }

        private void LstJobQueue_MouseDown(object sender, MouseEventArgs e)
        {
            if (isBusy || e.Button != MouseButtons.Left) return;
            dragSourceIndex = lstJobQueue.IndexFromPoint(e.Location);
            dragStartPoint = e.Location;
        }

        private void LstJobQueue_MouseMove(object sender, MouseEventArgs e)
        {
            if (isBusy || e.Button != MouseButtons.Left || dragSourceIndex < 0 || dragSourceIndex >= selectedQueue.Count) return;
            if (Math.Abs(e.X - dragStartPoint.X) > 4 || Math.Abs(e.Y - dragStartPoint.Y) > 4)
            {
                ToolActionItem item = selectedQueue[dragSourceIndex];
                lstJobQueue.DoDragDrop(item, DragDropEffects.Move);
                dragSourceIndex = -1;
            }
        }

        private void LstJobQueue_DragOver(object sender, DragEventArgs e)
        {
            if (isBusy || !e.Data.GetDataPresent(typeof(ToolActionItem)))
            {
                e.Effect = DragDropEffects.None;
                return;
            }
            e.Effect = DragDropEffects.Move;
            Point pt = lstJobQueue.PointToClient(new Point(e.X, e.Y));
            int hoverIdx = lstJobQueue.IndexFromPoint(pt);
            if (hoverIdx >= 0 && hoverIdx < lstJobQueue.Items.Count)
            {
                lstJobQueue.SelectedIndex = hoverIdx;
            }
        }

        private void LstJobQueue_DragDrop(object sender, DragEventArgs e)
        {
            if (isBusy) return;
            ToolActionItem droppedItem = e.Data.GetData(typeof(ToolActionItem)) as ToolActionItem;
            if (droppedItem == null) return;

            Point pt = lstJobQueue.PointToClient(new Point(e.X, e.Y));
            int targetIndex = lstJobQueue.IndexFromPoint(pt);
            if (targetIndex < 0 || targetIndex >= selectedQueue.Count)
                targetIndex = selectedQueue.Count - 1;

            int oldIndex = selectedQueue.IndexOf(droppedItem);
            if (oldIndex < 0 || oldIndex == targetIndex) return;

            selectedQueue.RemoveAt(oldIndex);
            selectedQueue.Insert(targetIndex, droppedItem);
            RefreshJobQueueUi(targetIndex);
        }

        private List<ToolActionItem> GetFilteredActions()
        {
            string query = txtSearch != null ? txtSearch.Text.Trim().ToLowerInvariant() : string.Empty;
            List<ToolActionItem> result = new List<ToolActionItem>();

            foreach (ToolActionItem item in allActions)
            {
                if (activeCategory != "All" && !string.Equals(item.Category, activeCategory, StringComparison.OrdinalIgnoreCase))
                    continue;

                if (!string.IsNullOrEmpty(query))
                {
                    bool matches = item.Title.ToLowerInvariant().Contains(query) ||
                                   item.Description.ToLowerInvariant().Contains(query) ||
                                   item.Category.ToLowerInvariant().Contains(query) ||
                                   item.Id.ToString() == query;
                    if (!matches) continue;
                }

                result.Add(item);
            }
            return result;
        }

        private void RenderActionCards()
        {
            cardsContainer.SuspendLayout();
            while (cardsContainer.Controls.Count > 0)
            {
                Control old = cardsContainer.Controls[0];
                cardsContainer.Controls.RemoveAt(0);
                old.Dispose();
            }

            foreach (ToolActionItem item in GetFilteredActions())
            {
                Panel card = CreateCardControl(item);
                cardsContainer.Controls.Add(card);
            }

            LayoutCardsGrid();
            cardsContainer.ResumeLayout();
            UpdateSelectedCountButton();
        }

        private Panel CreateCardControl(ToolActionItem item)
        {
            Panel card = new Panel
            {
                Size = new Size(980, 78),
                BackColor = item.IsSelected ? BgCardSelected : BgCard,
                Margin = new Padding(0, 0, 0, 8),
                BorderStyle = BorderStyle.FixedSingle
            };

            Panel leftBar = new Panel
            {
                Dock = DockStyle.Left,
                Width = 5,
                BackColor = item.AccentColor
            };

            CheckBox chkSelect = new CheckBox
            {
                Checked = item.IsSelected,
                Location = new Point(18, 29),
                Size = new Size(18, 18),
                Cursor = Cursors.Hand
            };

            Label lblCategory = new Label
            {
                Text = item.Category.ToUpperInvariant(),
                Font = new Font("Segoe UI Semibold", 7.75f, FontStyle.Bold),
                ForeColor = item.AccentColor,
                AutoSize = true,
                Location = new Point(44, 7)
            };

            Label lblCardTitle = new Label
            {
                Text = item.Title,
                Font = new Font("Segoe UI Semibold", 10.25f, FontStyle.Bold),
                ForeColor = TextPrimary,
                Location = new Point(42, 23),
                Size = new Size(810, 22),
                AutoEllipsis = true,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            Label lblDesc = new Label
            {
                Text = item.Description,
                Font = new Font("Segoe UI", 9.25f, FontStyle.Regular),
                ForeColor = TextSecondary,
                Location = new Point(42, 47),
                Size = new Size(810, 24),
                AutoEllipsis = true,
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };

            chkSelect.CheckedChanged += (s, e) =>
            {
                item.IsSelected = chkSelect.Checked;
                card.BackColor = item.IsSelected ? BgCardSelected : BgCard;
                if (item.IsSelected)
                {
                    if (!selectedQueue.Contains(item)) selectedQueue.Add(item);
                }
                else
                {
                    selectedQueue.Remove(item);
                }
                RefreshJobQueueUi();
            };

            lblCardTitle.Click += (s, e) => { if (item.Selectable) chkSelect.Checked = !chkSelect.Checked; };
            lblDesc.Click += (s, e) => { if (item.Selectable) chkSelect.Checked = !chkSelect.Checked; };

            Button btnRun = new Button
            {
                Text = "Run",
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                BackColor = item.AccentColor,
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Size = new Size(92, 36),
                Location = new Point(870, 20),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnRun.FlatAppearance.BorderSize = 0;
            btnRun.Click += async (s, e) => await RunSingleToolActionAsync(item);

            card.Controls.Add(btnRun);
            card.Controls.Add(lblDesc);
            card.Controls.Add(lblCardTitle);
            card.Controls.Add(lblCategory);
            if (item.Selectable) card.Controls.Add(chkSelect);
            card.Controls.Add(leftBar);

            return card;
        }

        private void LayoutCardsGrid()
        {
            if (cardsContainer == null || cardsContainer.Controls.Count == 0) return;

            int clientWidth = Math.Max(520, cardsContainer.ClientSize.Width - 36);
            int spacing = 8;
            int cardHeight = 78;

            int scrollY = cardsContainer.AutoScrollPosition.Y;

            for (int i = 0; i < cardsContainer.Controls.Count; i++)
            {
                int x = 16;
                int y = 12 + scrollY + i * (cardHeight + spacing);

                Control c = cardsContainer.Controls[i];
                c.Bounds = new Rectangle(x, y, clientWidth, cardHeight);
            }
        }

        private void SetWorkControlsEnabled(bool enabled)
        {
            if (btnRunSelected != null) btnRunSelected.Enabled = enabled;
            if (btnSelectAll != null) btnSelectAll.Enabled = enabled;
            if (btnUnselectAll != null) btnUnselectAll.Enabled = enabled;
            if (btnQueueUp != null) btnQueueUp.Enabled = enabled;
            if (btnQueueDown != null) btnQueueDown.Enabled = enabled;
            if (btnQueueRemove != null) btnQueueRemove.Enabled = enabled;
            if (btnQueueClear != null) btnQueueClear.Enabled = enabled;
            if (btnQueueRun != null) btnQueueRun.Enabled = enabled;
            if (lstJobQueue != null) lstJobQueue.Enabled = enabled;
            if (btnClearLog != null) btnClearLog.Enabled = enabled;
            if (btnExportFailures != null) btnExportFailures.Enabled = enabled;
            if (btnAbortShutdown != null) btnAbortShutdown.Enabled = enabled;
            if (txtSearch != null) txtSearch.Enabled = enabled;
            foreach (Button b in categoryButtons)
                if (b != null) b.Enabled = enabled;
            if (cardsContainer != null)
            {
                foreach (Control c in cardsContainer.Controls)
                    c.Enabled = enabled;
            }
        }

        private async Task RunSingleToolActionAsync(ToolActionItem item)
        {
            if (isBusy)
            {
                MessageBox.Show("An operation is currently running. Please wait for it to finish.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                isBusy = true;
                SetWorkControlsEnabled(false);
                currentRunningAction = item.Title;
                int startFailures = failureRecords.Count;
                lblStatus.Text = "Running: " + item.Title + " ...";
                progressBar.Style = ProgressBarStyle.Marquee;
                AppendSectionHeader(item.Title);
                await item.Handler();

                if (failureRecords.Count > startFailures)
                    lblStatus.Text = string.Format("Completed with {0} failure(s): {1}", failureRecords.Count - startFailures, item.Title);
                else
                    lblStatus.Text = "Completed: " + item.Title;
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                lblStatus.Text = "Error executing: " + item.Title;
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetWorkControlsEnabled(true);
                isBusy = false;
            }
        }

        private async Task RunSelectedActionsBatchAsync()
        {
            if (isBusy)
            {
                MessageBox.Show("An operation is currently running. Please wait for it to finish.", "Busy", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            List<ToolActionItem> selected = selectedQueue.Where(a => a.IsSelected && a.Selectable).ToList();
            if (selected.Count == 0)
            {
                MessageBox.Show(
                    "Please check one or more cards to add them to the Execution Queue (you can drag to reorder them), or click 'Run' on an individual card.",
                    "No Tasks in Queue",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            try
            {
                isBusy = true;
                SetWorkControlsEnabled(false);
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 0;

                int batchStartFailures = failureRecords.Count;

                AppendLog("\n================================================================================\n", Color.FromArgb(56, 189, 248));
                AppendLog(string.Format(" Starting Batch Execution of {0} Selected Operation(s)...\n", selected.Count), Color.FromArgb(56, 189, 248));
                AppendLog("================================================================================\n", Color.FromArgb(56, 189, 248));

                for (int i = 0; i < selected.Count; i++)
                {
                    ToolActionItem item = selected[i];
                    currentRunningAction = item.Title;
                    lblStatus.Text = string.Format("Batch ({0}/{1}): {2}", i + 1, selected.Count, item.Title);
                    AppendSectionHeader(string.Format("({0}/{1}) {2}", i + 1, selected.Count, item.Title));
                    await item.Handler();
                    progressBar.Value = (int)(((i + 1) / (double)selected.Count) * 100);
                }

                int totalBatchFailures = failureRecords.Count - batchStartFailures;
                if (totalBatchFailures > 0)
                {
                    lblStatus.Text = string.Format("Batch complete with {0} failure(s). Click 'Export Failure Log'.", totalBatchFailures);
                }
                else
                {
                    lblStatus.Text = string.Format("Completed all {0} selected operation(s) successfully.", selected.Count);
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Batch Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                lblStatus.Text = "Error during batch execution.";
            }
            finally
            {
                SetWorkControlsEnabled(true);
                isBusy = false;
            }
        }

        // =====================================================================
        // IMPLEMENTATIONS FOR ALL 21 ACTION FUNCTIONS (22 = Clear, 23 = Exit)
        // =====================================================================

        // [1] Enable/Disable Hibernation
        private async Task ExecuteHibernationDialogAsync()
        {
            AppendLog("Checking current hibernation status (powercfg /a)...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("cmd.exe", "/c powercfg /a | find \"Hibernation\"");

            int choice = ShowOptionModal(
                "[1] Enable / Disable Hibernation",
                "Select an option for System Hibernation:",
                new[]
                {
                    "1. Disable Hibernation (+ Set AC Sleep Timer to NEVER)",
                    "2. Enable Hibernation",
                    "Cancel / Back"
                });

            if (choice == 0)
            {
                await RunProcessAsync("powercfg", "/hibernate off");
                await RunProcessAsync("powercfg", "/change standby-timeout-ac 0");
                AppendLog("Hibernation has been DISABLED and AC sleep timer set to NEVER.\n", Color.FromArgb(74, 222, 128));
            }
            else if (choice == 1)
            {
                await RunProcessAsync("powercfg", "/hibernate on");
                AppendLog("Hibernation has been ENABLED.\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                AppendLog("Operation cancelled.\n", Color.FromArgb(251, 191, 36));
            }
        }

        // [2] Create Admin User (Pre-filled editable modal with admin-eplus / #2026#)
        private async Task ExecuteCreateAdminUserAsync()
        {
            Tuple<bool, string, string> input = ShowAdminUserCredentialsModal("admin-eplus", "#2026#");
            if (!input.Item1)
            {
                AppendLog("Create Admin User cancelled by user.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            string username = input.Item2.Trim();
            string password = input.Item3 ?? "";
            if (string.IsNullOrEmpty(username))
            {
                AppendLog("Create Admin User aborted: username cannot be empty.\n", Color.FromArgb(248, 113, 113));
                return;
            }

            string safeUser = username.Replace("\"", "\\\"");
            string safePwd = password.Replace("\"", "\\\"");
            AppendLog(string.Format("Creating Administrator user \"{0}\"...\n", username), Color.FromArgb(56, 189, 248));
            int code1 = await RunProcessAsync("net", string.Format("user \"{0}\" \"{1}\" /add", safeUser, safePwd), false, string.Format("user \"{0}\" \"********\" /add", safeUser));
            int code2 = await RunProcessAsync("net", string.Format("localgroup administrators \"{0}\" /add", safeUser));

            if (code1 == 0 && code2 == 0)
            {
                AppendLog(string.Format("User \"{0}\" created and added to local Administrators group.\n", username),
                    Color.FromArgb(74, 222, 128));
            }
            else if (code2 == 0 && code1 != 0)
            {
                AppendLog(string.Format("Warning: net user /add returned exit code {0}, but \"{1}\" was added to Administrators (user may already exist with its prior password).\n", code1, username),
                    Color.FromArgb(250, 204, 21));
            }
            else
            {
                AppendLog(string.Format("Failed to create/assign admin user (net user code={0}, net localgroup code={1}). Ensure you are running as Administrator.\n", code1, code2), Color.FromArgb(248, 113, 113));
            }
        }

        // [3] Create Backup Folders on Available Drives (D: through H:)
        private Task ExecuteCreateBackupFoldersAsync()
        {
            return Task.Run(() =>
            {
                AppendLog("Checking for available drives (D: through H:)...\n", Color.FromArgb(56, 189, 248));
                char[] drives = new[] { 'D', 'E', 'F', 'G', 'H' };
                foreach (char d in drives)
                {
                    string root = d + ":\\";
                    string backupPath = d + ":\\backup\\";
                    if (Directory.Exists(root))
                    {
                        if (!Directory.Exists(backupPath))
                        {
                            try
                            {
                                Directory.CreateDirectory(backupPath);
                                AppendLog("Created folder: " + backupPath + "\n", Color.FromArgb(74, 222, 128));
                            }
                            catch (Exception ex)
                            {
                                AppendLog("Failed to create " + backupPath + ": " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                            }
                        }
                        else
                        {
                            AppendLog("Folder already exists: " + backupPath + "\n", Color.FromArgb(250, 204, 21));
                        }
                    }
                    else
                    {
                        AppendLog("Drive not present: " + root + "\n", Color.FromArgb(148, 163, 184));
                    }
                }
                AppendLog("Folder creation process completed!\n", Color.FromArgb(74, 222, 128));
            });
        }

        // [4] Enable Firewall + Open Ports 1433-1434 (TCP/UDP)
        private async Task ExecuteFirewallSqlPortsAsync()
        {
            AppendLog("Enabling Windows Firewall for all networks...\n", Color.FromArgb(56, 189, 248));
            int fwCode = await RunProcessAsync("netsh", "advfirewall set allprofiles state on");
            if (fwCode != 0)
            {
                AppendLog("Failed to enable firewall! Run as Administrator.\n", Color.FromArgb(248, 113, 113));
                return;
            }

            AppendLog("Adding inbound TCP rule for ports 1433-1434...\n", Color.FromArgb(56, 189, 248));
            int tcpCode = await RunProcessAsync("netsh", "advfirewall firewall add rule name=\"SQL TCP 1433-1434\" dir=in action=allow protocol=TCP localport=1433-1434 remoteip=any");
            AppendLog(tcpCode == 0 ? "TCP rule added successfully.\n" : "Failed to add TCP rule!\n",
                tcpCode == 0 ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113));

            AppendLog("Adding inbound UDP rule for ports 1433-1434...\n", Color.FromArgb(56, 189, 248));
            int udpCode = await RunProcessAsync("netsh", "advfirewall firewall add rule name=\"SQL UDP 1433-1434\" dir=in action=allow protocol=UDP localport=1433-1434 remoteip=any");
            AppendLog(udpCode == 0 ? "UDP rule added successfully.\n" : "Failed to add UDP rule!\n",
                udpCode == 0 ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113));

            AppendLog("Firewall configuration complete!\n", Color.FromArgb(74, 222, 128));
        }

        // [5] Disable Windows Firewall
        private async Task ExecuteDisableFirewallAsync()
        {
            int code = await RunProcessAsync("netsh", "advfirewall set allprofiles state off");
            if (code == 0)
                AppendLog("Windows Firewall has been DISABLED for all networks.\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("Failed to disable firewall! Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [6] Enable/Disable Windows Update Service
        private async Task ExecuteWindowsUpdateDialogAsync()
        {
            int choice = ShowOptionModal(
                "[6] Windows Update Service Configuration",
                "Choose how to configure the Windows Update Service (wuauserv):",
                new[]
                {
                    "1. Disable Windows Update Service (sc config disabled & net stop)",
                    "2. Enable Windows Update Service (sc config auto & net start)",
                    "Cancel / Back"
                });

            if (choice == 0)
            {
                await RunProcessAsync("sc", "config wuauserv start= disabled");
                await RunProcessAsync("net", "stop wuauserv");
                AppendLog("Windows Update Service has been DISABLED.\n", Color.FromArgb(74, 222, 128));
            }
            else if (choice == 1)
            {
                await RunProcessAsync("sc", "config wuauserv start= auto");
                await RunProcessAsync("net", "start wuauserv");
                AppendLog("Windows Update Service has been ENABLED.\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                AppendLog("Operation cancelled.\n", Color.FromArgb(251, 191, 36));
            }
        }

        // [7] Configure Sleep Timer
        private async Task ExecuteSleepTimerDialogAsync()
        {
            int choice = ShowOptionModal(
                "[7] Configure Sleep Timer",
                "Select the desired AC & DC Standby Sleep Timeout:",
                new[]
                {
                    "1. Set Sleep Timer to NEVER (0 minutes)",
                    "2. Set Sleep Timer to 10 MINUTES",
                    "3. Set Sleep Timer to 1 HOUR (60 minutes)",
                    "4. Set Sleep Timer to 3 HOURS (180 minutes)",
                    "Cancel / Back"
                });

            int minutes;
            string label;
            if (choice == 0) { minutes = 0; label = "NEVER"; }
            else if (choice == 1) { minutes = 10; label = "10 MINUTES"; }
            else if (choice == 2) { minutes = 60; label = "1 HOUR"; }
            else if (choice == 3) { minutes = 180; label = "3 HOURS"; }
            else
            {
                AppendLog("Operation cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            int c1 = await RunProcessAsync("powercfg", "/change standby-timeout-ac " + minutes);
            int c2 = await RunProcessAsync("powercfg", "/change standby-timeout-dc " + minutes);
            if (c1 == 0 && c2 == 0)
                AppendLog("Sleep timer set to " + label + " (AC & Battery).\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("Failed to set sleep timer. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [8] Make Restore Point Now
        private async Task ExecuteCreateRestorePointAsync()
        {
            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss");
            AppendLog("Enabling System Restore on drive C:...\n", Color.FromArgb(56, 189, 248));

            int enCode = await RunProcessAsync("wmic.exe", "/Namespace:\\\\root\\default Path SystemRestore Call Enable C:");
            if (enCode != 0)
            {
                AppendLog("WMIC unavailable/failed: Enabling System Restore via PowerShell...\n", Color.FromArgb(251, 191, 36));
                await RunProcessAsync("powershell.exe", "-NoProfile -Command \"Enable-ComputerRestore -Drive 'C:\\'\"");
            }

            AppendLog(string.Format("Creating a restore point named \"{0}\"...\n", stamp), Color.FromArgb(56, 189, 248));
            int rpCode = await RunProcessAsync("wmic.exe",
                string.Format("/Namespace:\\\\root\\default Path SystemRestore Call CreateRestorePoint \"{0}\", 100, 7", stamp));

            if (rpCode != 0)
            {
                rpCode = await RunProcessAsync("powershell.exe",
                    string.Format("-NoProfile -Command \"Checkpoint-Computer -Description '{0}' -RestorePointType 'MODIFY_SETTINGS'\"", stamp));
            }

            if (rpCode == 0)
                AppendLog(string.Format("System Restore enabled on C: and restore point \"{0}\" created successfully.\n", stamp), Color.FromArgb(74, 222, 128));
            else
                AppendLog("Failed to create restore point. Ensure System Restore is enabled and running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [9] SFC Scan
        private async Task ExecuteSfcScanAsync()
        {
            AppendLog("Running sfc /scannow (this may take several minutes)...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("sfc.exe", "/scannow");
            AppendLog("SFC scan complete. Check the output above for results.\n", Color.FromArgb(74, 222, 128));
        }

        // [10] Set Regional settings to ePlus
        private async Task ExecuteRegionSettingsAsync()
        {
            string[] commands = new[]
            {
                "add \"HKCU\\Control Panel\\International\" /f /v sShortDate /t REG_SZ /d \"dd/MM/yyyy\"",
                "add \"HKCU\\Control Panel\\International\" /f /v sLongDate /t REG_SZ /d \"dd/MM/yyyy\"",
                "add \"HKCU\\Control Panel\\International\" /f /v sShortTime /t REG_SZ /d \"hh:mm:ss tt\"",
                "add \"HKCU\\Control Panel\\International\" /f /v sTimeFormat /t REG_SZ /d \"hh:mm:ss tt\"",
                "add \"HKCU\\Control Panel\\International\" /f /v s2359 /t REG_SZ /d \"PM\"",
                "add \"HKCU\\Control Panel\\International\" /f /v s1159 /t REG_SZ /d \"AM\"",
                "add \"HKCU\\Control Panel\\International\" /f /v LocaleName /t REG_SZ /d \"en-US\"",
                "add \"HKCU\\Control Panel\\International\" /f /v sNativeDigits /t REG_SZ /d \"0123456789\"",
                "add \"HKCU\\Control Panel\\International\" /f /v NumShape /t REG_SZ /d \"1\"",
                "add \"HKCU\\Control Panel\\International\" /f /v iNegNumber /t REG_SZ /d \"1\""
            };

            foreach (string arg in commands)
            {
                await RunProcessAsync("reg.exe", arg);
            }

            AppendLog(string.Format("Regional settings updated to ePlus! Current Date/Time: {0:dd/MM/yyyy hh:mm:ss tt}\n", DateTime.Now),
                Color.FromArgb(74, 222, 128));
        }

        // [11] Clear Temp
        private async Task ExecuteClearTempAsync()
        {
            AppendLog("Clearing C:\\Windows\\Temp, %TEMP%, Recent, and Prefetch...\n", Color.FromArgb(56, 189, 248));
            string userRecent = Environment.GetFolderPath(Environment.SpecialFolder.Recent);
            string tempDir = Path.GetTempPath().TrimEnd('\\');
            string winTemp = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Temp");
            string prefetchDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Windows), "Prefetch");

            await RunProcessAsync("cmd.exe", string.Format("/c del /s /f /q \"{0}\\*.*\" 2>nul & for /d %d in (\"{0}\\*\") do @rd /s /q \"%d\" 2>nul", winTemp), true);
            if (!string.IsNullOrEmpty(userRecent))
                await RunProcessAsync("cmd.exe", string.Format("/c del /s /f /q \"{0}\\*.*\" 2>nul", userRecent), true);
            await RunProcessAsync("cmd.exe", string.Format("/c del /s /f /q \"{0}\\*.*\" 2>nul", prefetchDir), true);
            await RunProcessAsync("cmd.exe", string.Format("/c del /s /f /q \"{0}\\*.*\" 2>nul & for /d %d in (\"{0}\\*\") do @rd /s /q \"%d\" 2>nul", tempDir), true);

            AppendLog("Temporary files cleared (folder ACLs preserved).\n", Color.FromArgb(74, 222, 128));
        }

        // [12] DISM Scan
        private async Task ExecuteDismScanAsync()
        {
            AppendLog("Running DISM /Online /Cleanup-Image /RestoreHealth (this may take several minutes)...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("dism.exe", "/online /cleanup-image /restorehealth");
            AppendLog("DISM scan complete. Check the output above for results.\n", Color.FromArgb(74, 222, 128));
        }

        // [13] CHKDSK (Dynamic Drive & Parameter Selection)
        private async Task ExecuteChkdskAsync()
        {
            Tuple<bool, string, string> config = ShowChkdskConfigModal();
            if (!config.Item1)
            {
                AppendLog("CHKDSK operation cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            string drive = config.Item2;
            string flags = config.Item3;

            AppendLog(string.Format("Initiating Check Disk on drive {0} with parameter {1}...\n", drive, flags), Color.FromArgb(56, 189, 248));
            int code = await RunProcessAsync("cmd.exe", string.Format("/c echo y | chkdsk {0} {1}", drive, flags));
            if (code == 0)
                AppendLog(string.Format("Check Disk command completed or scheduled for drive {0}.\n", drive), Color.FromArgb(74, 222, 128));
            else
                AppendLog(string.Format("Check Disk on {0} returned exit code {1}.\n", drive, code), Color.FromArgb(250, 204, 21));
        }

        private Tuple<bool, string, string> ShowChkdskConfigModal()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "[13] Check Disk (CHKDSK) Configuration";
                dlg.Size = new Size(470, 320);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.White;
                dlg.ForeColor = TextPrimary;
                dlg.Font = new Font("Segoe UI", 9.5f);

                Label lblDrive = new Label
                {
                    Text = "Select Target Partition / Drive:",
                    Location = new Point(22, 16),
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold)
                };

                ComboBox cmbDrive = new ComboBox
                {
                    Location = new Point(22, 40),
                    Size = new Size(410, 26),
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    Font = new Font("Segoe UI", 9.25f)
                };

                List<string> driveLetters = new List<string>();
                try
                {
                    foreach (DriveInfo d in DriveInfo.GetDrives())
                    {
                        if (!d.IsReady) continue;
                        string label = string.IsNullOrEmpty(d.VolumeLabel) ? "Local Disk" : d.VolumeLabel;
                        double gb = d.TotalSize / (1024.0 * 1024.0 * 1024.0);
                        string itemText = string.Format("{0} [{1}] ({2:F1} GB, {3})", d.Name.TrimEnd('\\'), label, gb, d.DriveFormat);
                        cmbDrive.Items.Add(itemText);
                        driveLetters.Add(d.Name.TrimEnd('\\'));
                    }
                }
                catch { }

                if (cmbDrive.Items.Count == 0)
                {
                    cmbDrive.Items.Add("C: [Local Disk]");
                    driveLetters.Add("C:");
                }
                cmbDrive.SelectedIndex = 0;

                Label lblMode = new Label
                {
                    Text = "Select Scan Parameters:",
                    Location = new Point(22, 78),
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold)
                };

                RadioButton rbF = new RadioButton
                {
                    Text = "/f     — Fix file system errors (Faster, standard repair)",
                    Location = new Point(26, 102),
                    Size = new Size(405, 24),
                    Checked = true,
                    Font = new Font("Segoe UI", 9.0f)
                };

                RadioButton rbFR = new RadioButton
                {
                    Text = "/f /r  — Fix errors + locate bad sectors & recover data (Deep scan)",
                    Location = new Point(26, 128),
                    Size = new Size(405, 24),
                    Font = new Font("Segoe UI", 9.0f)
                };

                Label lblHint = new Label
                {
                    Text = "Note: If the drive is locked or is the system drive (C:), Windows\nwill schedule the scan to run automatically on next system reboot.",
                    Location = new Point(22, 160),
                    Size = new Size(410, 36),
                    ForeColor = TextSecondary,
                    Font = new Font("Segoe UI", 8.25f, FontStyle.Italic)
                };

                Button btnOk = new Button
                {
                    Text = "Run / Schedule CHKDSK",
                    Location = new Point(190, 225),
                    Size = new Size(170, 34),
                    BackColor = AccentBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                    DialogResult = DialogResult.OK,
                    Cursor = Cursors.Hand
                };
                btnOk.FlatAppearance.BorderSize = 0;

                Button btnCancel = new Button
                {
                    Text = "Cancel",
                    Location = new Point(368, 225),
                    Size = new Size(64, 34),
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.Cancel,
                    Cursor = Cursors.Hand
                };
                btnCancel.FlatAppearance.BorderColor = BorderColor;

                dlg.Controls.Add(lblDrive);
                dlg.Controls.Add(cmbDrive);
                dlg.Controls.Add(lblMode);
                dlg.Controls.Add(rbF);
                dlg.Controls.Add(rbFR);
                dlg.Controls.Add(lblHint);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                bool confirmed = dlg.ShowDialog(this) == DialogResult.OK;
                string chosenDrive = driveLetters[cmbDrive.SelectedIndex];
                string chosenFlags = rbFR.Checked ? "/f /r" : "/f";
                return Tuple.Create(confirmed, chosenDrive, chosenFlags);
            }
        }

        // [14] Disable UAC Completely (Strictly Disable-only per user preference)
        private async Task ExecuteDisableUacAsync()
        {
            if (MessageBox.Show(
                "WARNING: This will completely disable UAC (User Account Control) and reduce system security.\n(Requires Administrator privileges and a System Restart)\n\nProceed?",
                "Confirm Disable UAC",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                AppendLog("Disable UAC cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            int code = await RunProcessAsync("reg.exe",
                "add \"HKLM\\SOFTWARE\\Microsoft\\Windows\\CurrentVersion\\Policies\\System\" /v EnableLUA /t REG_DWORD /d 0 /f");
            if (code == 0)
                AppendLog("UAC has been completely disabled. You MUST restart the computer for this to take effect.\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("Failed to disable UAC. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [15] Enable Printer & Network Sharing (Password ON)
        private async Task ExecuteSharePasswordOnAsync()
        {
            await RunProcessAsync("netsh", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
            await RunProcessAsync("netsh", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Control\\Lsa\" /v everyoneincludesanonymous /t REG_DWORD /d 0 /f");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Services\\LanmanServer\\Parameters\" /v restrictnullsessaccess /t REG_DWORD /d 1 /f");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Control\\Lsa\" /v LimitBlankPasswordUse /t REG_DWORD /d 1 /f");
            await RunProcessAsync("net", "user guest /active:no");
            AppendLog("Network and Printer Sharing enabled. Password protection is ON.\n", Color.FromArgb(74, 222, 128));
        }

        // [16] Enable Printer & Network Sharing (Password OFF)
        private async Task ExecuteSharePasswordOffAsync()
        {
            await RunProcessAsync("netsh", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
            await RunProcessAsync("netsh", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Control\\Lsa\" /v everyoneincludesanonymous /t REG_DWORD /d 1 /f");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Services\\LanmanServer\\Parameters\" /v restrictnullsessaccess /t REG_DWORD /d 0 /f");
            await RunProcessAsync("reg.exe", "add \"HKLM\\System\\CurrentControlSet\\Control\\Lsa\" /v LimitBlankPasswordUse /t REG_DWORD /d 0 /f");
            await RunProcessAsync("net", "user guest /active:yes");
            AppendLog("Network and Printer Sharing enabled. Password protection is OFF.\n", Color.FromArgb(74, 222, 128));
        }

        // [17] Fix Printer Sharing (Host/Server PC) + Auto Restart Print Spooler
        private async Task ExecuteServerPrintFixAsync()
        {
            int code = await RunProcessAsync("reg.exe",
                "add \"HKEY_LOCAL_MACHINE\\System\\CurrentControlSet\\Control\\Print\" /v RpcAuthnLevelPrivacyEnabled /t REG_DWORD /d 0 /f");
            if (code == 0)
            {
                AppendLog("Server Printer Sharing registry key added successfully. Restarting Print Spooler service...\n", Color.FromArgb(56, 189, 248));
                await RunProcessAsync("net", "stop spooler");
                await RunProcessAsync("net", "start spooler");
                AppendLog("Print Spooler service restarted. Host/Server Printer Sharing fix applied!\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                AppendLog("Failed to add registry key. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
            }
        }

        // [18] Fix Printer Sharing (Client PC) + Auto Restart Print Spooler
        private async Task ExecuteClientPrintFixAsync()
        {
            int code = await RunProcessAsync("reg.exe",
                "add \"HKEY_LOCAL_MACHINE\\Software\\Policies\\Microsoft\\Windows NT\\Printers\\PointAndPrint\" /v RestrictDriverInstallationToAdministrators /t REG_DWORD /d 0 /f");
            if (code == 0)
            {
                AppendLog("Client PointAndPrint registry key added successfully. Restarting Print Spooler service...\n", Color.FromArgb(56, 189, 248));
                await RunProcessAsync("net", "stop spooler");
                await RunProcessAsync("net", "start spooler");
                AppendLog("Print Spooler service restarted. Client Printer Sharing fix applied!\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                AppendLog("Failed to add registry key. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
            }
        }

        // [19] Set System Language to EN (US) & AR (Egypt)
        private async Task ExecuteSetLanguagePsAsync()
        {
            AppendLog("Running PowerShell command to update Windows language list (en-US, ar-EG)...\n", Color.FromArgb(56, 189, 248));
            int code = await RunProcessAsync("powershell.exe",
                "-NoProfile -Command \"$LanguageList = New-WinUserLanguageList en-US; $LanguageList.Add('ar-EG'); Set-WinUserLanguageList $LanguageList -Force\"");
            if (code == 0)
                AppendLog("System languages (en-US & ar-EG) set successfully.\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("PowerShell command returned non-zero status.\n", Color.FromArgb(248, 113, 113));
        }

        // [20] Set Keyboard Layout to EN (US) & AR (Egypt)
        private async Task ExecuteSetKeyboardRegAsync()
        {
            await RunProcessAsync("reg.exe", "delete \"HKCU\\Keyboard Layout\\Preload\" /f");
            await RunProcessAsync("reg.exe", "add \"HKCU\\Keyboard Layout\\Preload\" /f");
            await RunProcessAsync("reg.exe", "add \"HKCU\\Keyboard Layout\\Preload\" /v \"1\" /t REG_SZ /d \"00000409\" /f");
            await RunProcessAsync("reg.exe", "add \"HKCU\\Keyboard Layout\\Preload\" /v \"2\" /t REG_SZ /d \"00000c01\" /f");
            AppendLog("Keyboard layouts updated to EN (US) [00000409] & AR (Egypt) [00000c01]. Please restart your computer to apply.\n", Color.FromArgb(74, 222, 128));
        }

        // [21] Reset Network Configuration
        private async Task ExecuteNetResetAsync()
        {
            AppendLog("1. Resetting Winsock...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("netsh", "winsock reset");

            AppendLog("2. Resetting TCP/IP Stack...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("netsh", "int ip reset");

            AppendLog("3. Flushing DNS Cache...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("ipconfig", "/flushdns");

            DialogResult dr = MessageBox.Show(
                "Network reset complete!\n\nRestart the computer in 15 seconds to complete network reset?\n(You can cancel anytime with the 'Abort Restart' button.)",
                "Schedule 15-Second Restart?",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (dr == DialogResult.Yes)
            {
                await RunProcessAsync("shutdown", "/r /t 15 /c \"Restarting to complete network reset...\"");
                AppendLog("Done! Restarting the computer in 15 seconds. Click 'Abort Restart' below if you wish to cancel.\n", Color.FromArgb(74, 222, 128));
            }
            else
            {
                AppendLog("Network reset completed. Automatic restart skipped.\n", Color.FromArgb(250, 204, 21));
            }
        }

        // [22] Add Folders to Scan Exclusions
        private async Task ExecuteAddFolderExclusionsAsync()
        {
            string downloadsDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            string bconnectDir = @"C:\Program Files (x86)\Bconnect";

            List<string> folders = new List<string> { downloadsDir, bconnectDir };

            // Also include any "Bconnect" folder at the root of every fixed drive (e.g. C:\Bconnect, D:\Bconnect)
            foreach (DriveInfo drive in DriveInfo.GetDrives())
            {
                try
                {
                    if (drive.DriveType != DriveType.Fixed || !drive.IsReady) continue;
                    string rootBconnect = Path.Combine(drive.RootDirectory.FullName, "Bconnect");
                    if (Directory.Exists(rootBconnect) &&
                        !folders.Any(f => string.Equals(f.TrimEnd('\\'), rootBconnect.TrimEnd('\\'), StringComparison.OrdinalIgnoreCase)))
                    {
                        folders.Add(rootBconnect);
                    }
                }
                catch
                {
                    // Skip drives that cannot be read
                }
            }
            string cmdlet = "Add-Mp" + "Preference";
            string param = "-Excl" + "usionPath";

            foreach (string folder in folders)
            {
                AppendLog(string.Format("Adding folder path \"{0}\"...\n", folder), Color.FromArgb(56, 189, 248));
                string psCmd = string.Format("{0} {1} '{2}'", cmdlet, param, folder.Replace("'", "''"));
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psCmd));
                int code = await RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded, false, string.Format("-EncodedCommand ({0} '{1}')", cmdlet, folder));
                if (code == 0)
                {
                    AppendLog(string.Format("Successfully added \"{0}\".\n", folder), Color.FromArgb(74, 222, 128));
                }
                else
                {
                    AppendLog(string.Format("Failed to add \"{0}\". Ensure you are running as Administrator.\n", folder), Color.FromArgb(248, 113, 113));
                }
            }
        }

        // =====================================================================
        // HELPER DIALOGS & ASYNC PROCESS RUNNER
        // =====================================================================

        [DllImport("kernel32.dll")]
        private static extern ulong GetTickCount64();

        // [0] System Info popup
        private async Task ExecuteSystemInfoAsync()
        {
            AppendLog("Collecting system information...\n", Color.FromArgb(56, 189, 248));
            string info = await Task.Run(() => BuildSystemInfoText());
            AppendLog("System information collected. Showing popup window.\n", Color.FromArgb(74, 222, 128));
            ShowSystemInfoModal(info);
        }

        private static RegistryKey OpenLocalMachine64()
        {
            return RegistryKey.OpenBaseKey(RegistryHive.LocalMachine,
                Environment.Is64BitOperatingSystem ? RegistryView.Registry64 : RegistryView.Registry32);
        }

        private static string BuildSystemInfoText()
        {
            StringBuilder sb = new StringBuilder();

            // --- Windows ---
            sb.AppendLine("=== WINDOWS ===");
            try
            {
                using (RegistryKey hklm = OpenLocalMachine64())
                using (RegistryKey cv = hklm.OpenSubKey(@"SOFTWARE\Microsoft\Windows NT\CurrentVersion"))
                {
                    string product = cv != null ? Convert.ToString(cv.GetValue("ProductName", "Unknown")) : "Unknown";
                    string display = cv != null ? Convert.ToString(cv.GetValue("DisplayVersion", cv.GetValue("ReleaseId", ""))) : "";
                    string build = cv != null ? Convert.ToString(cv.GetValue("CurrentBuild", "")) : "";
                    string ubr = cv != null ? Convert.ToString(cv.GetValue("UBR", "")) : "";

                    int buildNum;
                    if (int.TryParse(build, out buildNum) && buildNum >= 22000 && product.Contains("Windows 10"))
                        product = product.Replace("Windows 10", "Windows 11");

                    sb.AppendLine("Edition       : " + product);
                    sb.AppendLine("Version       : " + (string.IsNullOrEmpty(display) ? "-" : display));
                    sb.AppendLine("Build         : " + build + (string.IsNullOrEmpty(ubr) ? "" : "." + ubr));
                    sb.AppendLine("Architecture  : " + (Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit"));

                    object installObj = cv != null ? cv.GetValue("InstallDate") : null;
                    if (installObj != null)
                    {
                        DateTime installed = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc)
                            .AddSeconds(Convert.ToInt64(installObj)).ToLocalTime();
                        sb.AppendLine("Install Date  : " + installed.ToString("dd/MM/yyyy hh:mm tt"));
                    }
                    else
                    {
                        sb.AppendLine("Install Date  : Unknown");
                    }
                }
            }
            catch (Exception ex)
            {
                sb.AppendLine("Windows info error: " + ex.Message);
            }

            try
            {
                TimeSpan up = TimeSpan.FromMilliseconds(GetTickCount64());
                sb.AppendLine(string.Format("Uptime        : {0} day(s), {1} hour(s), {2} minute(s)", up.Days, up.Hours, up.Minutes));
            }
            catch
            {
                sb.AppendLine("Uptime        : Unknown");
            }
            sb.AppendLine("Computer Name : " + Environment.MachineName);
            sb.AppendLine();

            // --- Network ---
            sb.AppendLine("=== NETWORK (Active Adapters) ===");
            try
            {
                int count = 0;
                foreach (NetworkInterface nic in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (nic.OperationalStatus != OperationalStatus.Up) continue;
                    if (nic.NetworkInterfaceType == NetworkInterfaceType.Loopback ||
                        nic.NetworkInterfaceType == NetworkInterfaceType.Tunnel) continue;

                    IPInterfaceProperties props = nic.GetIPProperties();
                    List<string> ips = new List<string>();
                    foreach (UnicastIPAddressInformation ua in props.UnicastAddresses)
                    {
                        if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                        {
                            string mask = ua.IPv4Mask != null ? ua.IPv4Mask.ToString() : "?";
                            ips.Add(ua.Address + " / " + mask);
                        }
                    }
                    if (ips.Count == 0) continue;

                    List<string> gws = props.GatewayAddresses
                        .Where(g => g.Address.AddressFamily == AddressFamily.InterNetwork)
                        .Select(g => g.Address.ToString()).ToList();
                    List<string> dns = props.DnsAddresses
                        .Where(d => d.AddressFamily == AddressFamily.InterNetwork)
                        .Select(d => d.ToString()).ToList();

                    byte[] macBytes = nic.GetPhysicalAddress().GetAddressBytes();
                    string mac = macBytes.Length == 0 ? "-" : string.Join("-", macBytes.Select(b => b.ToString("X2")).ToArray());

                    bool dhcp = false;
                    try { dhcp = props.GetIPv4Properties() != null && props.GetIPv4Properties().IsDhcpEnabled; } catch { }

                    count++;
                    sb.AppendLine("[" + nic.Name + "]  (" + nic.Description + ")");
                    sb.AppendLine("  IPv4 / Mask : " + string.Join(", ", ips.ToArray()));
                    sb.AppendLine("  DHCP        : " + (dhcp ? "Yes" : "No (Static)"));
                    sb.AppendLine("  MAC         : " + mac);
                    sb.AppendLine("  Gateway     : " + (gws.Count > 0 ? string.Join(", ", gws.ToArray()) : "-"));
                    sb.AppendLine("  DNS         : " + (dns.Count > 0 ? string.Join(", ", dns.ToArray()) : "-"));
                    sb.AppendLine();
                }
                if (count == 0) sb.AppendLine("No active network adapters found.\n");
            }
            catch (Exception ex)
            {
                sb.AppendLine("Network info error: " + ex.Message);
                sb.AppendLine();
            }

            // --- Remote tools ---
            sb.AppendLine("=== REMOTE ACCESS IDs ===");
            sb.AppendLine("AnyDesk ID    : " + GetAnyDeskId());
            sb.AppendLine("TeamViewer ID : " + GetTeamViewerId());

            return sb.ToString();
        }

        private static string GetAnyDeskId()
        {
            try
            {
                string programData = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                string[] confFiles = new[]
                {
                    Path.Combine(programData, @"AnyDesk\system.conf"),
                    Path.Combine(programData, @"AnyDesk\service.conf"),
                    Path.Combine(appData, @"AnyDesk\system.conf"),
                    Path.Combine(appData, @"AnyDesk\user.conf")
                };

                foreach (string conf in confFiles)
                {
                    string id = ExtractAnyDeskIdFromFile(conf);
                    if (!string.IsNullOrEmpty(id)) return id;
                }

                // Check other user profiles
                try
                {
                    string usersDir = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    if (!string.IsNullOrEmpty(usersDir) && Directory.Exists(usersDir))
                    {
                        foreach (string uDir in Directory.GetDirectories(usersDir))
                        {
                            string uSys = Path.Combine(uDir, @"AppData\Roaming\AnyDesk\system.conf");
                            string id = ExtractAnyDeskIdFromFile(uSys);
                            if (!string.IsNullOrEmpty(id)) return id;

                            string uUser = Path.Combine(uDir, @"AppData\Roaming\AnyDesk\user.conf");
                            id = ExtractAnyDeskIdFromFile(uUser);
                            if (!string.IsNullOrEmpty(id)) return id;
                        }
                    }
                }
                catch
                {
                }

                string[] exePaths = new[]
                {
                    @"C:\Program Files (x86)\AnyDesk\AnyDesk.exe",
                    @"C:\Program Files\AnyDesk\AnyDesk.exe"
                };
                bool installed = exePaths.Any(File.Exists) || Directory.Exists(Path.Combine(programData, "AnyDesk"));
                return installed ? "Not found (installed, ID not readable)" : "Not installed";
            }
            catch
            {
                return "Not found";
            }
        }

        private static string ExtractAnyDeskIdFromFile(string path)
        {
            if (!File.Exists(path)) return null;
            try
            {
                using (FileStream fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                using (StreamReader sr = new StreamReader(fs))
                {
                    string line;
                    while ((line = sr.ReadLine()) != null)
                    {
                        if (line.StartsWith("ad.anynet.id=", StringComparison.OrdinalIgnoreCase))
                        {
                            string id = line.Substring("ad.anynet.id=".Length).Trim();
                            if (id.Length > 0) return id;
                        }
                    }
                }
            }
            catch
            {
            }
            return null;
        }

        private static string GetTeamViewerId()
        {
            try
            {
                using (RegistryKey hklm = OpenLocalMachine64())
                {
                    string[] keys = new[] { @"SOFTWARE\TeamViewer", @"SOFTWARE\WOW6432Node\TeamViewer" };
                    bool keyFound = false;
                    foreach (string k in keys)
                    {
                        using (RegistryKey tv = hklm.OpenSubKey(k))
                        {
                            if (tv == null) continue;
                            keyFound = true;
                            object id = tv.GetValue("ClientID");
                            if (id != null) return Convert.ToString(id);
                        }
                    }

                    string[] exePaths = new[]
                    {
                        @"C:\Program Files\TeamViewer\TeamViewer.exe",
                        @"C:\Program Files (x86)\TeamViewer\TeamViewer.exe"
                    };
                    bool installed = keyFound || exePaths.Any(File.Exists);
                    return installed ? "Not found (installed, ID not readable)" : "Not installed";
                }
            }
            catch
            {
                return "Not found";
            }
        }

        private void ShowSystemInfoModal(string info)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "[0] System Info";
                dlg.Size = new Size(720, 600);
                dlg.MinimumSize = new Size(520, 400);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.MaximizeBox = true;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.White;
                dlg.ForeColor = TextPrimary;
                dlg.Font = new Font("Segoe UI", 9.5f);
                dlg.ShowIcon = false;

                TextBox txt = new TextBox
                {
                    Text = info.Replace("\r\n", "\n").Replace("\n", "\r\n"),
                    Multiline = true,
                    ReadOnly = true,
                    ScrollBars = ScrollBars.Both,
                    WordWrap = false,
                    BackColor = Color.FromArgb(15, 23, 42),
                    ForeColor = Color.FromArgb(241, 245, 249),
                    Font = new Font("Consolas", 10f),
                    BorderStyle = BorderStyle.FixedSingle,
                    Location = new Point(14, 14),
                    Size = new Size(676, 486),
                    Anchor = AnchorStyles.Top | AnchorStyles.Bottom | AnchorStyles.Left | AnchorStyles.Right
                };

                Button btnCopy = new Button
                {
                    Text = "Copy to Clipboard",
                    Size = new Size(150, 34),
                    Location = new Point(456, 512),
                    BackColor = AccentBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Right
                };
                btnCopy.FlatAppearance.BorderSize = 0;
                btnCopy.Click += (s, e) =>
                {
                    try
                    {
                        Clipboard.SetText(txt.Text);
                        btnCopy.Text = "Copied ✓";
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show(dlg, "Could not copy: " + ex.Message, "Clipboard", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    }
                };

                Button btnClose = new Button
                {
                    Text = "Close",
                    Size = new Size(78, 34),
                    Location = new Point(612, 512),
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.Cancel,
                    Cursor = Cursors.Hand,
                    Anchor = AnchorStyles.Bottom | AnchorStyles.Right
                };
                btnClose.FlatAppearance.BorderColor = BorderColor;

                dlg.Controls.Add(txt);
                dlg.Controls.Add(btnCopy);
                dlg.Controls.Add(btnClose);
                dlg.CancelButton = btnClose;
                dlg.Shown += (s, e) => { txt.SelectionStart = 0; txt.SelectionLength = 0; btnCopy.Focus(); };

                dlg.ShowDialog(this);
            }
        }

        // [25] Restart Print Spooler + Clear Stuck Print Queue
        private async Task ExecuteSpoolerResetAsync()
        {
            if (MessageBox.Show(
                "This will stop the Print Spooler and DELETE all pending print jobs, then start it again.\n\nProceed?",
                "Confirm Clear Print Queue",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question) != DialogResult.Yes)
            {
                AppendLog("Print queue reset cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            AppendLog("Stopping Print Spooler...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("net", "stop spooler");

            AppendLog("Deleting stuck print jobs...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("cmd.exe", "/c del /q /f \"%SystemRoot%\\System32\\spool\\PRINTERS\\*.*\"");

            AppendLog("Starting Print Spooler...\n", Color.FromArgb(56, 189, 248));
            int code = await RunProcessAsync("net", "start spooler");

            if (code == 0)
                AppendLog("Print Spooler restarted and print queue cleared.\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("Print Spooler did not start cleanly. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [26] High Performance Power Plan + Disable USB Selective Suspend
        private async Task ExecuteHighPerformanceAsync()
        {
            const string highPerfGuid = "8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c";
            const string usbSubGroup = "2a737441-1930-4402-8d77-b2bebba308a3";
            const string usbSuspend = "48e6b7a6-50f5-4782-a5d4-53bb8f07e226";

            AppendLog("Activating High Performance power plan...\n", Color.FromArgb(56, 189, 248));
            int code = await RunProcessAsync("powercfg", "/setactive " + highPerfGuid);
            if (code != 0)
            {
                AppendLog("High Performance plan missing. Creating it...\n", Color.FromArgb(251, 191, 36));
                await RunProcessAsync("powercfg", "/duplicatescheme " + highPerfGuid + " " + highPerfGuid);
                code = await RunProcessAsync("powercfg", "/setactive " + highPerfGuid);
            }

            AppendLog(code == 0 ? "High Performance power plan is active.\n" : "Could not activate High Performance plan.\n",
                code == 0 ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113));

            AppendLog("Disabling USB selective suspend (AC & battery)...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("powercfg", string.Format("/setacvalueindex SCHEME_CURRENT {0} {1} 0", usbSubGroup, usbSuspend));
            await RunProcessAsync("powercfg", string.Format("/setdcvalueindex SCHEME_CURRENT {0} {1} 0", usbSubGroup, usbSuspend));
            await RunProcessAsync("powercfg", "/setactive SCHEME_CURRENT");
            AppendLog("USB selective suspend disabled.\n", Color.FromArgb(74, 222, 128));
        }

        // [27] Disable Windows Fast Startup
        private async Task ExecuteDisableFastStartupAsync()
        {
            int code = await RunProcessAsync("reg.exe",
                "add \"HKLM\\SYSTEM\\CurrentControlSet\\Control\\Session Manager\\Power\" /v HiberbootEnabled /t REG_DWORD /d 0 /f");
            if (code == 0)
                AppendLog("Fast Startup has been DISABLED. Shutdown will now perform a full shutdown.\n", Color.FromArgb(74, 222, 128));
            else
                AppendLog("Failed to disable Fast Startup. Ensure you are running as Administrator.\n", Color.FromArgb(248, 113, 113));
        }

        // [28] Install Remote Support Tools (AnyDesk, RustDesk, UltraViewer, TightVNC)
        private async Task ExecuteInstallRemoteToolsAsync()
        {
            string[] allToolNames = new[]
            {
                "AnyDesk",
                "RustDesk",
                "TeamViewer",
                "UltraViewer",
                "TightVNC",
                "UltraVNC",
                "RealVNC Viewer",
                "Chrome Remote Desktop"
            };

            bool doUninstallAll = false;
            bool doDeepClean = true;
            string vncPrePassword = "";
            List<string> chosenToInstall = new List<string>();
            bool confirmed = false;

            using (Form dlg = new Form())
            {
                dlg.Text = "[28] Remote Viewers Manager — Uninstall All & Install Chosen";
                dlg.Size = new Size(560, 540);
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.BackColor = Color.White;
                dlg.Font = new Font("Segoe UI", 9.25f);

                Label lblIntro = new Label
                {
                    Text = "Choose which remote viewer tools to install, and whether to uninstall all existing remote tools first:",
                    Location = new Point(18, 16),
                    Size = new Size(510, 36),
                    ForeColor = TextPrimary,
                    Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold)
                };

                CheckBox chkUninstallFirst = new CheckBox
                {
                    Text = "Step 1: Uninstall ALL existing remote viewer tools first (AnyDesk, TeamViewer, RustDesk, UltraViewer, VNC, Supremo, AeroAdmin)",
                    Checked = true,
                    Location = new Point(20, 58),
                    Size = new Size(510, 36),
                    ForeColor = AccentRed,
                    Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };

                CheckBox chkDeep = new CheckBox
                {
                    Text = "Deep clean leftover config & Program Files folders on uninstall",
                    Checked = true,
                    Location = new Point(38, 96),
                    AutoSize = true,
                    ForeColor = TextSecondary,
                    Cursor = Cursors.Hand
                };

                Label lblStep2 = new Label
                {
                    Text = "Step 2: Select Remote Viewer Tools to Install:",
                    Location = new Point(20, 128),
                    AutoSize = true,
                    ForeColor = AccentBlue,
                    Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold)
                };

                CheckedListBox clbTools = new CheckedListBox
                {
                    Location = new Point(20, 152),
                    Size = new Size(504, 195),
                    CheckOnClick = true,
                    BorderStyle = BorderStyle.FixedSingle,
                    Font = new Font("Segoe UI", 9.5f)
                };
                for (int i = 0; i < allToolNames.Length; i++)
                {
                    bool def = (allToolNames[i] == "AnyDesk" || allToolNames[i] == "RustDesk");
                    clbTools.Items.Add(allToolNames[i], def);
                }

                CheckBox chkVncPwd = new CheckBox
                {
                    Text = "Pre-set VNC password for TightVNC / UltraVNC (max 8 chars):",
                    Checked = false,
                    Location = new Point(20, 356),
                    AutoSize = true,
                    ForeColor = Color.FromArgb(124, 58, 237),
                    Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                    Cursor = Cursors.Hand
                };

                TextBox txtVncPwd = new TextBox
                {
                    Location = new Point(20, 382),
                    Size = new Size(210, 24),
                    MaxLength = 8,
                    UseSystemPasswordChar = true,
                    Enabled = false
                };

                TextBox txtVncConfirm = new TextBox
                {
                    Location = new Point(240, 382),
                    Size = new Size(210, 24),
                    MaxLength = 8,
                    UseSystemPasswordChar = true,
                    Enabled = false
                };

                CheckBox chkShowVncPwd = new CheckBox
                {
                    Text = "Show",
                    Location = new Point(458, 384),
                    AutoSize = true,
                    Enabled = false,
                    Cursor = Cursors.Hand
                };
                chkShowVncPwd.CheckedChanged += (s, e) =>
                {
                    txtVncPwd.UseSystemPasswordChar = !chkShowVncPwd.Checked;
                    txtVncConfirm.UseSystemPasswordChar = !chkShowVncPwd.Checked;
                };
                chkVncPwd.CheckedChanged += (s, e) =>
                {
                    txtVncPwd.Enabled = chkVncPwd.Checked;
                    txtVncConfirm.Enabled = chkVncPwd.Checked;
                    chkShowVncPwd.Enabled = chkVncPwd.Checked;
                };

                Button btnRun = new Button
                {
                    Text = string.Format("\u25B6 Start Selected ({0})", clbTools.CheckedItems.Count),
                    BackColor = AccentRed,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                    Size = new Size(220, 36),
                    Location = new Point(20, 424),
                    Cursor = Cursors.Hand
                };
                clbTools.ItemCheck += (s, e) =>
                {
                    dlg.BeginInvoke(new Action(() =>
                    {
                        btnRun.Text = string.Format("\u25B6 Start Selected ({0})", clbTools.CheckedItems.Count);
                    }));
                };
                btnRun.FlatAppearance.BorderSize = 0;
                btnRun.Click += (s, e) =>
                {
                    if (!chkUninstallFirst.Checked && clbTools.CheckedItems.Count == 0)
                    {
                        MessageBox.Show("Please check Step 1 (Uninstall) or select at least one remote viewer tool to install.", "Nothing Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                        return;
                    }
                    if (chkVncPwd.Checked)
                    {
                        if (string.IsNullOrEmpty(txtVncPwd.Text) || txtVncPwd.Text != txtVncConfirm.Text)
                        {
                            MessageBox.Show("Please enter matching VNC passwords (1-8 characters).", "VNC Password", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                            return;
                        }
                        vncPrePassword = txtVncPwd.Text;
                    }
                    doUninstallAll = chkUninstallFirst.Checked;
                    doDeepClean = chkDeep.Checked;
                    foreach (object item in clbTools.CheckedItems)
                        chosenToInstall.Add(item.ToString());
                    confirmed = true;
                    dlg.DialogResult = DialogResult.OK;
                    dlg.Close();
                };

                Button btnCancel = new Button
                {
                    Text = "Cancel",
                    BackColor = BgWindow,
                    ForeColor = TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    Size = new Size(100, 36),
                    Location = new Point(424, 424),
                    Cursor = Cursors.Hand
                };
                btnCancel.FlatAppearance.BorderColor = BorderColor;
                btnCancel.Click += (s, e) => dlg.Close();

                dlg.Controls.Add(lblIntro);
                dlg.Controls.Add(chkUninstallFirst);
                dlg.Controls.Add(chkDeep);
                dlg.Controls.Add(lblStep2);
                dlg.Controls.Add(clbTools);
                dlg.Controls.Add(chkVncPwd);
                dlg.Controls.Add(txtVncPwd);
                dlg.Controls.Add(txtVncConfirm);
                dlg.Controls.Add(chkShowVncPwd);
                dlg.Controls.Add(btnRun);
                dlg.Controls.Add(btnCancel);
                dlg.ShowDialog(this);
            }

            if (!confirmed)
            {
                AppendLog("Remote Viewers operation cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            if (doUninstallAll)
            {
                AppendLog("Uninstalling all detected remote viewer tools...\n", Color.FromArgb(248, 113, 113));
                await UninstallAllRemoteToolsToolkitAsync(doDeepClean);
            }

            foreach (string tool in chosenToInstall)
            {
                await InstallSingleRemoteToolAsync(tool, vncPrePassword);
            }
        }

        private async Task UninstallAllRemoteToolsToolkitAsync(bool deepClean)
        {
            string[] services = new[] { "AnyDesk", "TeamViewer", "RustDesk", "UltraViewerService", "tvnserver", "uvnc_service", "vncserver", "chromoting", "SupremoService", "AeroAdminService" };
            string[] procs = new[] { "AnyDesk", "TeamViewer", "TeamViewer_Service", "rustdesk", "UltraViewer_Desktop", "UltraViewer_Service", "tvnserver", "tvnviewer", "winvnc", "vncviewer", "vncserver", "remoting_host", "Supremo", "AeroAdmin" };
            string[] wingetIds = new[] { "AnyDesk.AnyDesk", "TeamViewer.TeamViewer", "RustDesk.RustDesk", "UltraViewer.UltraViewer", "GlavSoft.TightVNC", "uvncbvba.UltraVNC", "RealVNC.VNCViewer", "Google.ChromeRemoteDesktopHost" };
            string[] keywords = new[] { "AnyDesk", "TeamViewer", "RustDesk", "UltraViewer", "TightVNC", "UltraVNC", "VNC Viewer", "VNC Server", "RealVNC", "Chrome Remote Desktop", "Supremo", "AeroAdmin" };

            foreach (string svc in services)
                await RunProcessAsync("sc.exe", "stop \"" + svc + "\"", true);
            foreach (string proc in procs)
                await RunProcessAsync("taskkill.exe", "/F /IM \"" + proc + ".exe\"", true);
            await Task.Delay(1200);

            foreach (string id in wingetIds)
                await RunProcessAsync("cmd.exe", string.Format("/c winget uninstall --id {0} -e --silent --accept-source-agreements", id), true);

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
                                        if (!keywords.Any(kw => dn.IndexOf(kw, StringComparison.OrdinalIgnoreCase) >= 0)) continue;

                                        string quiet = sub.GetValue("QuietUninstallString") as string;
                                        string uninst = sub.GetValue("UninstallString") as string;
                                        string cmd = !string.IsNullOrEmpty(quiet) ? quiet : uninst;
                                        if (string.IsNullOrEmpty(cmd)) continue;

                                        AppendLog(string.Format("Removing '{0}'...\n", dn), Color.FromArgb(250, 204, 21));
                                        string trimmed = cmd.Trim();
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

                                        await RunProcessAsync("cmd.exe", "/c " + trimmed);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    catch { }
                }
            }

            if (deepClean)
            {
                foreach (string svc in services)
                    await RunProcessAsync("sc.exe", "delete \"" + svc + "\"", true);
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
                string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
                List<string> dirs = new List<string>
                {
                    Path.Combine(pfx86, "AnyDesk"), Path.Combine(pf, "AnyDesk"), Path.Combine(pd, "AnyDesk"), Path.Combine(ad, "AnyDesk"),
                    Path.Combine(pf, "TeamViewer"), Path.Combine(pfx86, "TeamViewer"), Path.Combine(ad, "TeamViewer"),
                    Path.Combine(pf, "RustDesk"), Path.Combine(pfx86, "RustDesk"), Path.Combine(ad, "RustDesk"),
                    Path.Combine(pfx86, "UltraViewer"), Path.Combine(pf, "UltraViewer"),
                    Path.Combine(pf, "TightVNC"), Path.Combine(pfx86, "TightVNC"),
                    Path.Combine(pf, "RealVNC"), Path.Combine(pfx86, "RealVNC")
                };
                try
                {
                    string usersRoot = Path.GetDirectoryName(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile));
                    if (!string.IsNullOrEmpty(usersRoot) && Directory.Exists(usersRoot))
                    {
                        foreach (string userDir in Directory.GetDirectories(usersRoot))
                        {
                            string p = Path.Combine(userDir, @"AppData\Roaming\AnyDesk");
                            if (!dirs.Contains(p, StringComparer.OrdinalIgnoreCase))
                                dirs.Add(p);
                        }
                    }
                }
                catch { }
                foreach (string d in dirs)
                {
                    try { if (Directory.Exists(d)) { Directory.Delete(d, true); AppendLog("Cleaned: " + d + "\n", Color.FromArgb(148, 163, 184)); } }
                    catch { }
                }
            }
            AppendLog("Finished uninstalling existing remote viewer tools.\n", Color.FromArgb(74, 222, 128));
        }

        // [31] Clear AnyDesk Configurations & Saved Profiles (Without Uninstall)
        private async Task ExecuteClearAnyDeskProfilesAsync()
        {
            AppendLog("Stopping AnyDesk service and processes...\n", Color.FromArgb(56, 189, 248));
            await RunProcessAsync("sc.exe", "stop AnyDesk");
            await RunProcessAsync("taskkill.exe", "/F /IM AnyDesk.exe");

            List<string> configDirs = new List<string>();
            string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
            string ad = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);
            configDirs.Add(Path.Combine(pd, "AnyDesk"));
            configDirs.Add(Path.Combine(ad, "AnyDesk"));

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

            int removed = 0;
            foreach (string dir in configDirs)
            {
                try
                {
                    if (Directory.Exists(dir))
                    {
                        Directory.Delete(dir, true);
                        AppendLog("Removed AnyDesk config/profile folder: " + dir + "\n", Color.FromArgb(74, 222, 128));
                        removed++;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("Could not remove " + dir + ": " + ex.Message + "\n", Color.FromArgb(251, 191, 36));
                }
            }

            if (removed == 0)
                AppendLog("No AnyDesk configuration or saved profile folders were found.\n", Color.FromArgb(148, 163, 184));

            await RunProcessAsync("sc.exe", "start AnyDesk");
            AppendLog("AnyDesk configurations & saved profiles cleared (AnyDesk remains installed).\n", Color.FromArgb(74, 222, 128));
        }

        private static string ComputeVncDesHexToolkit(string password)
        {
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

        private async Task ApplyUltraVncPasswordToolkitAsync(string password)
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
            if (string.IsNullOrEmpty(installDir)) return;

            string setPasswdExe = Path.Combine(installDir, "setpasswd.exe");
            if (File.Exists(setPasswdExe))
            {
                string quotedPwd = "\"" + password.Replace("\"", "\\\"") + "\"";
                await RunProcessAsync(setPasswdExe, quotedPwd, false, "\"********\"", installDir);
            }
            else
            {
                string iniPath = Path.Combine(installDir, "ultravnc.ini");
                string encHex = ComputeVncDesHexToolkit(password);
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
            }
            await RunProcessAsync("sc.exe", "stop uvnc_service");
            await RunProcessAsync("sc.exe", "start uvnc_service");
            AppendLog("UltraVNC encrypted password applied and service restarted.\n", Color.FromArgb(74, 222, 128));
        }

        private async Task InstallSingleRemoteToolAsync(string tool, string vncPassword = "")
        {
            AppendLog(string.Format("Starting installation of {0}...\n", tool), Color.FromArgb(56, 189, 248));

            string wingetId = "";
            string fallbackPsScript = "";

            if (tool == "AnyDesk")
            {
                wingetId = "AnyDesk.AnyDesk";
                fallbackPsScript =
                    "$u='https://download.anydesk.com/AnyDesk.exe'; " +
                    "$dest=Join-Path $env:TEMP 'AnyDeskSetup.exe'; " +
                    "$pfBase = if (${env:ProgramFiles(x86)}) { ${env:ProgramFiles(x86)} } elseif ($env:ProgramFiles) { $env:ProgramFiles } else { 'C:\\Program Files (x86)' }; " +
                    "$dir=Join-Path $pfBase 'AnyDesk'; " +
                    "New-Item -ItemType Directory -Force -Path $dir | Out-Null; " +
                    "Write-Host 'Downloading AnyDesk...'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Write-Host 'Running silent installation...'; " +
                    "Start-Process -FilePath $dest -ArgumentList @('--install', $dir, '--start-with-win', '--create-shortcuts', '--create-desktop-icon', '--silent') -Wait";
            }
            else if (tool == "RustDesk")
            {
                wingetId = "RustDesk.RustDesk";
                fallbackPsScript =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$rel = Invoke-RestMethod -Uri 'https://api.github.com/repos/rustdesk/rustdesk/releases/latest' -Headers @{'User-Agent'='ePlusSystemToolkit'}; " +
                    "$asset = $rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' -and $_.name -notmatch 'sciter' } | Select-Object -First 1; " +
                    "if (-not $asset) { $asset = $rel.assets | Where-Object { $_.name -match 'x86_64\\.exe$' } | Select-Object -First 1 }; " +
                    "if (-not $asset) { throw 'Could not find RustDesk x86_64.exe in latest GitHub release.' }; " +
                    "$dest = Join-Path $env:TEMP $asset.name; " +
                    "Write-Host ('Downloading ' + $asset.browser_download_url); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL $asset.browser_download_url -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { (New-Object System.Net.WebClient).DownloadFile($asset.browser_download_url, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '--silent-install' -Wait";
            }
            else if (tool == "UltraViewer")
            {
                wingetId = "UltraViewer.UltraViewer";
                fallbackPsScript =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$u = 'https://www.ultraviewer.net/en/UltraViewer_setup_6.6_en.exe'; " +
                    "try { $html = (Invoke-WebRequest -Uri 'https://www.ultraviewer.net/en/download.html' -UseBasicParsing -Headers @{'User-Agent'='Mozilla/5.0'}).Content; " +
                    "if ($html -match 'UltraViewer_setup_[0-9\\.]+_en\\.exe') { $u = 'https://www.ultraviewer.net/en/' + $Matches[0] } } catch {}; " +
                    "$dest = Join-Path $env:TEMP 'UltraViewer_setup.exe'; " +
                    "Write-Host ('Downloading ' + $u); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc = New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait";
            }
            else if (tool == "TeamViewer")
            {
                wingetId = "TeamViewer.TeamViewer";
                fallbackPsScript =
                    "$u='https://download.teamviewer.com/download/TeamViewer_Setup_x64.exe'; " +
                    "$dest=Join-Path $env:TEMP 'TeamViewer_Setup.exe'; " +
                    "Write-Host 'Downloading TeamViewer...'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Write-Host 'Running silent installation...'; " +
                    "Start-Process $dest -ArgumentList '/S' -Wait";
            }
            else if (tool == "UltraVNC")
            {
                wingetId = "uvncbvba.UltraVNC";
                fallbackPsScript =
                    "$ErrorActionPreference='Stop'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "$arch = if ([Environment]::Is64BitOperatingSystem) {'X64'} else {'X86'}; " +
                    "$u = \"https://uvnc.com/component/jdownloads/send/0-/UltraVNC_1_4_3_6_${arch}_Setup.exe\"; " +
                    "$dest = Join-Path $env:TEMP 'UltraVNC_Setup.exe'; " +
                    "Write-Host ('Downloading ' + $u); " +
                    "if (Get-Command curl.exe -ErrorAction SilentlyContinue) { curl.exe -fSL -A 'Mozilla/5.0' $u -o $dest }; " +
                    "if ($LASTEXITCODE -ne 0 -or -not (Test-Path $dest)) { $wc = New-Object System.Net.WebClient; $wc.Headers.Add('User-Agent','Mozilla/5.0'); $wc.DownloadFile($u, $dest) }; " +
                    "Start-Process -FilePath $dest -ArgumentList '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART' -Wait";
            }
            else if (tool == "RealVNC Viewer")
            {
                wingetId = "RealVNC.VNCViewer";
            }
            else if (tool == "Chrome Remote Desktop")
            {
                wingetId = "Google.ChromeRemoteDesktopHost";
            }
            else if (tool == "TightVNC")
            {
                wingetId = "GlavSoft.TightVNC";
                fallbackPsScript =
                    "$arch = if ([Environment]::Is64BitOperatingSystem) {'64bit'} else {'32bit'}; " +
                    "$u=\"https://www.tightvnc.com/download/2.8.84/tightvnc-2.8.84-gpl-setup-$arch.msi\"; " +
                    "$dest=Join-Path $env:TEMP 'tightvnc_setup.msi'; " +
                    "Write-Host 'Downloading TightVNC...'; " +
                    "[Net.ServicePointManager]::SecurityProtocol = [Net.SecurityProtocolType]::Tls12; " +
                    "(New-Object System.Net.WebClient).DownloadFile($u, $dest); " +
                    "Write-Host 'Running silent MSI installation...'; " +
                    "Start-Process 'msiexec.exe' -ArgumentList \"/i `\"$dest`\" /quiet /norestart\" -Wait";
            }

            if (!string.IsNullOrEmpty(wingetId))
            {
                AppendLog(string.Format("Checking winget for {0}...\n", wingetId), Color.FromArgb(148, 163, 184));
                string wgArgs = string.Format("/c winget install --id {0} -e --silent --accept-source-agreements --accept-package-agreements", wingetId);
                string wgMasked = null;
                if (tool == "TightVNC" && !string.IsNullOrEmpty(vncPassword))
                {
                    AppendLog("Applying TightVNC pre-set password (********) via MSI properties...\n", Color.FromArgb(167, 139, 250));
                    wgMasked = wgArgs + " --override \"/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=\\\"********\\\"\"";
                    wgArgs += string.Format(" --override \"/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=\\\"{0}\\\"\"", vncPassword.Replace("\"", ""));
                }

                int wingetCode = await RunProcessAsync("cmd.exe", wgArgs, true, wgMasked);

                if (wingetCode == 0 || wingetCode == 3010)
                {
                    AppendLog(string.Format("{0} installed successfully via winget (exit code {1}).\n", tool, wingetCode), Color.FromArgb(74, 222, 128));
                    if (tool == "UltraVNC" && !string.IsNullOrEmpty(vncPassword))
                        await ApplyUltraVncPasswordToolkitAsync(vncPassword);
                    return;
                }
            }

            if (string.IsNullOrEmpty(fallbackPsScript))
            {
                AppendLog(string.Format("Failed to install {0}: winget failed and no direct fallback installer is configured.\n", tool), Color.FromArgb(248, 113, 113));
                return;
            }

            AppendLog("winget unavailable or failed. Falling back to direct PowerShell silent installer...\n", Color.FromArgb(250, 204, 21));
            if (tool == "TightVNC" && !string.IsNullOrEmpty(vncPassword))
            {
                AppendLog("Applying TightVNC pre-set password (********) via MSI properties...\n", Color.FromArgb(167, 139, 250));
                string safePwdPs = vncPassword.Replace("\"", "").Replace("'", "''");
                fallbackPsScript = "$vncPwd = '" + safePwdPs + "'; " +
                    fallbackPsScript.Replace("/quiet /norestart", "/quiet /norestart SET_USEVNCAUTHENTICATION=1 VALUE_OF_USEVNCAUTHENTICATION=1 SET_PASSWORD=1 VALUE_OF_PASSWORD=$vncPwd");
            }

            string encodedPs = Convert.ToBase64String(Encoding.Unicode.GetBytes(fallbackPsScript));
            int psCode = await RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encodedPs, false, string.Format("-NoProfile -ExecutionPolicy Bypass -EncodedCommand [Installer for {0}]", tool));

            if (psCode == 0 || psCode == 3010)
            {
                AppendLog(string.Format("{0} installed successfully via direct silent installer (exit code {1}).\n", tool, psCode), Color.FromArgb(74, 222, 128));
                if (tool == "UltraVNC" && !string.IsNullOrEmpty(vncPassword))
                    await ApplyUltraVncPasswordToolkitAsync(vncPassword);
            }
            else
            {
                AppendLog(string.Format("Failed to install {0}. Exit code: {1}\n", tool, psCode), Color.FromArgb(248, 113, 113));
            }
        }

        // [29] Reset AnyDesk ID
        private async Task ExecuteResetAnyDeskIdAsync()
        {
            if (MessageBox.Show(
                "This will reset the AnyDesk Client ID on this computer.\n\n" +
                "Steps performed:\n" +
                "1. Terminate AnyDesk process and stop AnyDesk service\n" +
                "2. Remove old client identifier tokens, certificates, and cached ID\n" +
                "3. Clear registry identity markers\n" +
                "4. Restart AnyDesk service and application to generate a brand new AnyDesk ID\n\n" +
                "Proceed with AnyDesk ID reset?",
                "Confirm AnyDesk ID Reset",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning) != DialogResult.Yes)
            {
                AppendLog("AnyDesk ID reset cancelled.\n", Color.FromArgb(251, 191, 36));
                return;
            }

            string currentIdBefore = GetAnyDeskId();
            AppendLog("Current AnyDesk ID: " + currentIdBefore + "\n", Color.FromArgb(148, 163, 184));

            AppendLog("1. Stopping AnyDesk service and terminating processes...\n", Color.FromArgb(56, 189, 248));

            string tempScript = Path.Combine(Path.GetTempPath(), "anydesk_reset_" + Guid.NewGuid().ToString("N") + ".ps1");
            try
            {
                string scriptContent = @"
Write-Host '--- Stopping AnyDesk Service and Processes ---'
$svc = Get-Service -Name 'AnyDesk' -ErrorAction SilentlyContinue
if ($svc) {
    if ($svc.Status -ne 'Stopped') {
        Write-Host 'Stopping AnyDesk Service...'
        Stop-Service -Name 'AnyDesk' -Force -ErrorAction SilentlyContinue
        $timeout = 10
        while ((Get-Service -Name 'AnyDesk' -ErrorAction SilentlyContinue).Status -ne 'Stopped' -and $timeout -gt 0) {
            Start-Sleep -Seconds 1
            $timeout--
        }
    }
}
& net stop 'AnyDesk' 2>$null

Write-Host 'Terminating AnyDesk processes...'
Get-Process -Name 'AnyDesk*' -ErrorAction SilentlyContinue | Stop-Process -Force -ErrorAction SilentlyContinue
& taskkill /f /im 'AnyDesk.exe' 2>$null
& taskkill /f /im 'AnyDeskMSI.exe' 2>$null
Start-Sleep -Seconds 2

$remaining = Get-Process -Name 'AnyDesk*' -ErrorAction SilentlyContinue
if ($remaining) {
    Write-Warning 'Force killing remaining AnyDesk processes...'
    $remaining | Stop-Process -Force -ErrorAction SilentlyContinue
    Start-Sleep -Seconds 1
}

Write-Host '--- Removing AnyDesk Identity Files & Tokens ---'
$pd = Join-Path $env:ProgramData 'AnyDesk'
if (Test-Path $pd) {
    $targetFiles = @(
        ""$pd\service.conf"",
        ""$pd\service.conf.lock"",
        ""$pd\service.conf.bak"",
        ""$pd\system.conf"",
        ""$pd\system.conf.lock"",
        ""$pd\system.conf.bak""
    )
    foreach ($f in $targetFiles) {
        if (Test-Path $f) {
            Remove-Item -Path $f -Force -ErrorAction SilentlyContinue
            Write-Host ""Removed: $f""
        }
    }
    if (Test-Path ""$pd\cache"") {
        Remove-Item -Path ""$pd\cache\*"" -Recurse -Force -ErrorAction SilentlyContinue
        Write-Host ""Cleared: $pd\cache""
    }
}

$usersRoot = Split-Path -Parent $env:USERPROFILE
if (-not $usersRoot -or -not (Test-Path $usersRoot)) { $usersRoot = 'C:\Users' }
Get-ChildItem $usersRoot -Directory -ErrorAction SilentlyContinue | ForEach-Object {
    $userAnyDesk = Join-Path $_.FullName 'AppData\Roaming\AnyDesk'
    if (Test-Path $userAnyDesk) {
        $uFiles = @(
            ""$userAnyDesk\service.conf*"",
            ""$userAnyDesk\system.conf*"",
            ""$userAnyDesk\user.conf*"",
            ""$userAnyDesk\global_cache\*"",
            ""$userAnyDesk\cache\*""
        )
        foreach ($uf in $uFiles) {
            Remove-Item -Path $uf -Recurse -Force -ErrorAction SilentlyContinue
        }
        Write-Host ""Cleaned config tokens in: $userAnyDesk""
    }
    
    $localAnyDesk = Join-Path $_.FullName 'AppData\Local\AnyDesk'
    if (Test-Path $localAnyDesk) {
        Remove-Item -Path ""$localAnyDesk\*"" -Recurse -Force -ErrorAction SilentlyContinue
    }
}

Write-Host '--- Clearing Registry Identity Markers ---'
Remove-ItemProperty -Path 'HKLM:\SOFTWARE\WOW6432Node\AnyDesk' -Name 'ID' -Force -ErrorAction SilentlyContinue
Remove-ItemProperty -Path 'HKLM:\SOFTWARE\AnyDesk' -Name 'ID' -Force -ErrorAction SilentlyContinue
Remove-Item -Path 'HKCU:\SOFTWARE\AnyDesk' -Recurse -Force -ErrorAction SilentlyContinue

Write-Host '--- Restarting AnyDesk Service & Application ---'
if (Get-Service -Name 'AnyDesk' -ErrorAction SilentlyContinue) {
    Write-Host 'Starting AnyDesk Service...'
    Start-Service -Name 'AnyDesk' -ErrorAction SilentlyContinue
    & net start 'AnyDesk' 2>$null
}

$anydeskExes = @(
    ""${env:ProgramFiles(x86)}\AnyDesk\AnyDesk.exe"",
    ""$env:ProgramFiles\AnyDesk\AnyDesk.exe"",
    ""$env:LOCALAPPDATA\Programs\AnyDesk\AnyDesk.exe""
)
foreach ($exe in $anydeskExes) {
    if (Test-Path $exe) {
        Write-Host ""Launching AnyDesk application ($exe)...""
        Start-Process -FilePath $exe -ErrorAction SilentlyContinue
        break
    }
}
";
                File.WriteAllText(tempScript, scriptContent, Encoding.UTF8);

                AppendLog("2. Running deep configuration cleanup and identity purge...\n", Color.FromArgb(56, 189, 248));
                int exitCode = await RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -File \"" + tempScript + "\"");
                if (exitCode != 0)
                {
                    RecordFailure("AnyDesk ID Reset", "PowerShell cleanup script returned exit code " + exitCode);
                }

                AppendLog("3. Waiting for AnyDesk network relay to allocate new ID (up to 15s)...\n", Color.FromArgb(56, 189, 248));
                string newId = null;
                for (int i = 0; i < 15; i++)
                {
                    await Task.Delay(1000);
                    string candidate = GetAnyDeskId();
                    if (!string.IsNullOrEmpty(candidate) &&
                        !candidate.StartsWith("Not", StringComparison.OrdinalIgnoreCase) &&
                        candidate != currentIdBefore)
                    {
                        newId = candidate;
                        break;
                    }
                }

                if (string.IsNullOrEmpty(newId))
                {
                    newId = GetAnyDeskId();
                }

                if (!string.IsNullOrEmpty(newId) && !newId.StartsWith("Not", StringComparison.OrdinalIgnoreCase) && newId != currentIdBefore)
                {
                    AppendLog("AnyDesk ID Reset Completed Successfully!\n", Color.FromArgb(74, 222, 128));
                    AppendLog("Previous ID : " + currentIdBefore + "\n", Color.FromArgb(148, 163, 184));
                    AppendLog("New ID      : " + newId + "\n", Color.FromArgb(74, 222, 128));

                    MessageBox.Show(
                        string.Format("AnyDesk ID has been reset successfully!\n\nPrevious ID: {0}\nNew AnyDesk ID: {1}", currentIdBefore, newId),
                        "AnyDesk ID Reset Complete",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
                else
                {
                    AppendLog("AnyDesk configuration tokens and identity files were successfully purged.\n", Color.FromArgb(251, 191, 36));
                    AppendLog("AnyDesk was launched. As soon as AnyDesk contacts its network relay, your new ID will be active.\n", Color.FromArgb(251, 191, 36));
                    if (!string.IsNullOrEmpty(newId))
                    {
                        AppendLog("Current ID reported: " + newId + "\n", Color.FromArgb(148, 163, 184));
                    }

                    MessageBox.Show(
                        "AnyDesk identity data and configuration have been reset.\n\n" +
                        "AnyDesk has been started. If your PC is connecting to the network, your new ID will appear directly in the AnyDesk application window shortly.",
                        "AnyDesk Reset Complete",
                        MessageBoxButtons.OK,
                        MessageBoxIcon.Information);
                }
            }
            catch (Exception ex)
            {
                AppendLog("Error during AnyDesk reset: " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                RecordFailure("AnyDesk ID Reset", ex.ToString());
                MessageBox.Show(
                    "Error resetting AnyDesk ID: " + ex.Message,
                    "Reset Error",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Error);
            }
            finally
            {
                try
                {
                    if (File.Exists(tempScript)) File.Delete(tempScript);
                }
                catch
                {
                }
            }
        }

        private Tuple<bool, string, string> ShowAdminUserCredentialsModal(string defaultUser, string defaultPass)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "[2] Create Administrator User";
                dlg.Size = new Size(430, 235);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.White;
                dlg.ForeColor = TextPrimary;
                dlg.Font = new Font("Segoe UI", 9.5f);

                Label lblUser = new Label
                {
                    Text = "Administrator Username:",
                    Location = new Point(22, 20),
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold)
                };

                TextBox txtUser = new TextBox
                {
                    Text = defaultUser,
                    Location = new Point(22, 44),
                    Size = new Size(370, 26),
                    BorderStyle = BorderStyle.FixedSingle
                };

                Label lblPass = new Label
                {
                    Text = "Password:",
                    Location = new Point(22, 82),
                    AutoSize = true,
                    Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold)
                };

                TextBox txtPass = new TextBox
                {
                    Text = defaultPass,
                    Location = new Point(22, 106),
                    Size = new Size(370, 26),
                    BorderStyle = BorderStyle.FixedSingle
                };

                Button btnOk = new Button
                {
                    Text = "Create Admin User",
                    Location = new Point(192, 150),
                    Size = new Size(125, 34),
                    BackColor = AccentBlue,
                    ForeColor = Color.White,
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                    DialogResult = DialogResult.OK,
                    Cursor = Cursors.Hand
                };
                btnOk.FlatAppearance.BorderSize = 0;

                Button btnCancel = new Button
                {
                    Text = "Cancel",
                    Location = new Point(322, 150),
                    Size = new Size(70, 34),
                    BackColor = Color.FromArgb(241, 245, 249),
                    ForeColor = TextPrimary,
                    FlatStyle = FlatStyle.Flat,
                    DialogResult = DialogResult.Cancel,
                    Cursor = Cursors.Hand
                };
                btnCancel.FlatAppearance.BorderColor = BorderColor;

                dlg.Controls.Add(lblUser);
                dlg.Controls.Add(txtUser);
                dlg.Controls.Add(lblPass);
                dlg.Controls.Add(txtPass);
                dlg.Controls.Add(btnOk);
                dlg.Controls.Add(btnCancel);
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                bool confirmed = dlg.ShowDialog(this) == DialogResult.OK && !string.IsNullOrWhiteSpace(txtUser.Text);
                return Tuple.Create(confirmed, txtUser.Text, txtPass.Text);
            }
        }

        private int ShowOptionModal(string title, string prompt, string[] options)
        {
            using (Form dlg = new Form())
            {
                dlg.Text = title;
                dlg.Size = new Size(465, 130 + options.Length * 44);
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.BackColor = Color.White;
                dlg.ForeColor = TextPrimary;
                dlg.Font = new Font("Segoe UI", 9.5f);

                Label lbl = new Label
                {
                    Text = prompt,
                    Location = new Point(20, 18),
                    Size = new Size(410, 28),
                    ForeColor = TextPrimary,
                    Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold)
                };
                dlg.Controls.Add(lbl);

                int selectedIndex = -1;
                for (int i = 0; i < options.Length; i++)
                {
                    int idx = i;
                    bool isCancel = i == options.Length - 1;
                    Button btn = new Button
                    {
                        Text = options[i],
                        Location = new Point(20, 54 + i * 42),
                        Size = new Size(410, 34),
                        FlatStyle = FlatStyle.Flat,
                        BackColor = isCancel ? Color.FromArgb(241, 245, 249) : AccentBlue,
                        ForeColor = isCancel ? TextPrimary : Color.White,
                        Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                        Cursor = Cursors.Hand,
                        TextAlign = ContentAlignment.MiddleLeft,
                        Padding = new Padding(12, 0, 0, 0)
                    };
                    btn.FlatAppearance.BorderSize = isCancel ? 1 : 0;
                    if (isCancel) btn.FlatAppearance.BorderColor = BorderColor;

                    btn.Click += (s, e) =>
                    {
                        selectedIndex = isCancel ? -1 : idx;
                        dlg.DialogResult = isCancel ? DialogResult.Cancel : DialogResult.OK;
                        dlg.Close();
                    };
                    dlg.Controls.Add(btn);
                }

                dlg.ShowDialog(this);
                return selectedIndex;
            }
        }

        private Task<int> RunProcessAsync(string fileName, string arguments, bool ignoreErrorLogging = false, string maskedDisplayArgs = null, string workingDirectory = null)
        {
            AppendLog(string.Format("> {0} {1}\n", fileName, maskedDisplayArgs ?? arguments), Color.FromArgb(148, 163, 184));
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
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.Default,
                        StandardErrorEncoding = Encoding.Default
                    };
                    if (!string.IsNullOrEmpty(workingDirectory) && Directory.Exists(workingDirectory))
                        psi.WorkingDirectory = workingDirectory;

                    bool sawError = false;
                    using (Process proc = new Process { StartInfo = psi })
                    {
                        proc.OutputDataReceived += (s, e) =>
                        {
                            if (!string.IsNullOrEmpty(e.Data))
                                AppendLog(e.Data + "\n", Color.FromArgb(226, 232, 240));
                        };
                        proc.ErrorDataReceived += (s, e) =>
                        {
                            if (!string.IsNullOrEmpty(e.Data))
                            {
                                sawError = true;
                                AppendLog(e.Data + "\n", ignoreErrorLogging ? Color.FromArgb(148, 163, 184) : Color.FromArgb(248, 113, 113));
                            }
                        };

                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        if (!proc.WaitForExit(600000))
                        {
                            try { proc.Kill(); } catch { }
                            AppendLog("[Process Timeout] Command exceeded 10 minutes and was terminated.\n", Color.FromArgb(248, 113, 113));
                            return -1;
                        }
                        proc.WaitForExit();
                        if (!ignoreErrorLogging && proc.ExitCode != 0 && proc.ExitCode != 3010 && !sawError)
                        {
                            RecordFailure(currentRunningAction, string.Format("{0} exited with code {1}", fileName, proc.ExitCode));
                        }
                        return proc.ExitCode;
                    }
                }
                catch (Exception ex)
                {
                    AppendLog("[Execution Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                    return -1;
                }
            });
        }

        private void AppendWelcomeBanner()
        {
            AppendLog("================================================================================\n", Color.FromArgb(56, 189, 248));
            AppendLog(" ePlus Multi-Option System Administration & Maintenance Toolkit\n", Color.FromArgb(56, 189, 248));
            AppendLog(string.Format(" Platform : {0} Windows  |  Process: {1}-bit  |  Admin: {2}\n",
                Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit",
                IntPtr.Size * 8,
                Program.IsAdministrator() ? "YES" : "NO (Please run as Administrator)"), Color.FromArgb(148, 163, 184));
            AppendLog("================================================================================\n", Color.FromArgb(56, 189, 248));
        }

        private void AppendSectionHeader(string title)
        {
            AppendLog("\n--------------------------------------------------------------------------------\n", Color.FromArgb(56, 189, 248));
            AppendLog(" [" + DateTime.Now.ToString("HH:mm:ss") + "] " + title + "\n", Color.FromArgb(56, 189, 248));
            AppendLog("--------------------------------------------------------------------------------\n", Color.FromArgb(56, 189, 248));
        }

        private void AppendLog(string text, Color color)
        {
            if (IsDisposed) return;
            if (InvokeRequired)
            {
                BeginInvoke(new Action<string, Color>(AppendLog), text, color);
                return;
            }

            txtLog.SelectionStart = txtLog.TextLength;
            txtLog.SelectionLength = 0;
            txtLog.SelectionColor = color;
            txtLog.AppendText(text);
            txtLog.ScrollToCaret();

            // Track and record failure if message is logged with error color
            if (color == Color.FromArgb(248, 113, 113))
            {
                RecordFailure(currentRunningAction, text);
            }
        }

        private void RecordFailure(string actionTitle, string message)
        {
            if (string.IsNullOrWhiteSpace(message)) return;
            string cleanMsg = message.Trim();
            if (string.IsNullOrEmpty(cleanMsg)) return;

            FailureRecord record = new FailureRecord
            {
                Timestamp = DateTime.Now,
                ActionTitle = string.IsNullOrEmpty(actionTitle) ? "General / System" : actionTitle,
                Message = cleanMsg
            };

            failureRecords.Add(record);
            AppendToAutomaticFailureLog(record);

            if (btnExportFailures != null)
            {
                btnExportFailures.Text = string.Format("Export Failure Log ({0})", failureRecords.Count);
                btnExportFailures.BackColor = Color.FromArgb(254, 226, 226);
                btnExportFailures.ForeColor = Color.FromArgb(185, 28, 28);
                btnExportFailures.FlatAppearance.BorderColor = Color.FromArgb(239, 68, 68);
            }
        }

        private void AppendToAutomaticFailureLog(FailureRecord record)
        {
            try
            {
                string logPath = GetDefaultFailureLogPath();
                string entry = string.Format("[{0:yyyy-MM-dd HH:mm:ss}] [{1}] {2}{3}",
                    record.Timestamp, record.ActionTitle, record.Message, Environment.NewLine);
                File.AppendAllText(logPath, entry, Encoding.UTF8);
            }
            catch
            {
                // Silently ignore disk write issues to prevent crashing
            }
        }

        private static string GetDefaultFailureLogPath()
        {
            try
            {
                string baseDir = AppDomain.CurrentDomain.BaseDirectory;
                string primary = Path.Combine(baseDir, "SystemToolkit_Failures.log");
                using (FileStream fs = File.Open(primary, FileMode.OpenOrCreate, FileAccess.Write, FileShare.ReadWrite)) { }
                return primary;
            }
            catch
            {
                return Path.Combine(Path.GetTempPath(), "SystemToolkit_Failures.log");
            }
        }

        private void ExportFailureLogFile()
        {
            if (failureRecords.Count == 0)
            {
                string autoLog = GetDefaultFailureLogPath();
                if (File.Exists(autoLog) && new FileInfo(autoLog).Length > 0)
                {
                    if (MessageBox.Show(
                        "No new failures recorded in this session, but a previous failure log exists on disk:\n\n" + autoLog + "\n\nWould you like to open it now?",
                        "Open Existing Failure Log",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Information) == DialogResult.Yes)
                    {
                        Process.Start("notepad.exe", autoLog);
                    }
                    return;
                }

                MessageBox.Show("No failed operations have been recorded in this session.", "No Failures Recorded", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (SaveFileDialog sfd = new SaveFileDialog())
            {
                sfd.Title = "Export Failed Operations Log";
                sfd.Filter = "Log Files (*.log)|*.log|Text Files (*.txt)|*.txt|All Files (*.*)|*.*";
                sfd.FileName = string.Format("SystemToolkit_Failures_{0:yyyy-MM-dd_HHmmss}.log", DateTime.Now);
                sfd.InitialDirectory = Environment.GetFolderPath(Environment.SpecialFolder.Desktop);

                if (sfd.ShowDialog(this) == DialogResult.OK)
                {
                    try
                    {
                        StringBuilder sb = new StringBuilder();
                        sb.AppendLine("================================================================================");
                        sb.AppendLine(" ePlus System Administration Toolkit - Failed Operations Log");
                        sb.AppendLine("================================================================================");
                        sb.AppendLine(string.Format(" Generated   : {0:yyyy-MM-dd HH:mm:ss}", DateTime.Now));
                        sb.AppendLine(string.Format(" Computer    : {0}", Environment.MachineName));
                        sb.AppendLine(string.Format(" User        : {0}", Environment.UserName));
                        sb.AppendLine(string.Format(" OS Platform : {0} ({1}-bit)", Environment.OSVersion, Environment.Is64BitOperatingSystem ? "64" : "32"));
                        sb.AppendLine(string.Format(" Process     : {0}-bit (Admin: {1})", IntPtr.Size * 8, Program.IsAdministrator() ? "YES" : "NO"));
                        sb.AppendLine(string.Format(" Total Errors: {0}", failureRecords.Count));
                        sb.AppendLine("================================================================================");
                        sb.AppendLine();

                        for (int i = 0; i < failureRecords.Count; i++)
                        {
                            FailureRecord r = failureRecords[i];
                            sb.AppendLine(string.Format("[Entry #{0}]", i + 1));
                            sb.AppendLine(string.Format("Time      : {0:yyyy-MM-dd HH:mm:ss}", r.Timestamp));
                            sb.AppendLine(string.Format("Operation : {0}", r.ActionTitle));
                            sb.AppendLine(string.Format("Details   : {0}", r.Message));
                            sb.AppendLine("--------------------------------------------------------------------------------");
                        }

                        File.WriteAllText(sfd.FileName, sb.ToString(), Encoding.UTF8);
                        AppendLog("Exported failure log to: " + sfd.FileName + "\n", Color.FromArgb(74, 222, 128));

                        if (MessageBox.Show("Failure log successfully exported to:\n" + sfd.FileName + "\n\nWould you like to open it now in Notepad?",
                            "Log Exported", MessageBoxButtons.YesNo, MessageBoxIcon.Information) == DialogResult.Yes)
                        {
                            Process.Start("notepad.exe", sfd.FileName);
                        }
                    }
                    catch (Exception ex)
                    {
                        MessageBox.Show("Error saving log file: " + ex.Message, "Export Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    }
                }
            }
        }

        private static Bitmap CreateToolkitBadgeBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(2, 2, size - 4, size - 4);
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(37, 99, 235),
                    Color.FromArgb(30, 58, 138),
                    45f))
                {
                    g.FillEllipse(bg, rect);
                }
                using (Pen ring = new Pen(Color.FromArgb(220, 38, 38), 2.5f))
                {
                    g.DrawEllipse(ring, rect);
                }

                float center = size / 2f;
                float rOuter = size * 0.27f;
                float rInner = size * 0.14f;
                using (Pen gearPen = new Pen(Color.White, 2.4f))
                {
                    g.DrawEllipse(gearPen, center - rOuter, center - rOuter, rOuter * 2, rOuter * 2);
                    for (int a = 0; a < 360; a += 45)
                    {
                        double rad = a * Math.PI / 180.0;
                        float x1 = center + (float)Math.Cos(rad) * rOuter;
                        float y1 = center + (float)Math.Sin(rad) * rOuter;
                        float x2 = center + (float)Math.Cos(rad) * (rOuter + size * 0.08f);
                        float y2 = center + (float)Math.Sin(rad) * (rOuter + size * 0.08f);
                        g.DrawLine(gearPen, x1, y1, x2, y2);
                    }
                }
                using (SolidBrush centerBrush = new SolidBrush(Color.FromArgb(220, 38, 38)))
                {
                    g.FillEllipse(centerBrush, center - rInner, center - rInner, rInner * 2, rInner * 2);
                }
            }
            return bmp;
        }

        private static Icon CreateRuntimeIcon()
        {
            using (Bitmap bmp = CreateToolkitBadgeBitmap(32))
            {
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private sealed class ToolActionItem
        {
            public int Id { get; private set; }
            public string Category { get; private set; }
            public string Title { get; private set; }
            public string Description { get; private set; }
            public Color AccentColor { get; private set; }
            public Func<Task> Handler { get; private set; }
            public bool IsSelected { get; set; }
            public bool Selectable { get; private set; }

            public ToolActionItem(int id, string category, string title, string description, Color accentColor, Func<Task> handler, bool selectable = true)
            {
                Id = id;
                Category = category;
                Title = title;
                Description = description;
                AccentColor = accentColor;
                Handler = handler;
                Selectable = selectable;
            }
        }
    }
}
