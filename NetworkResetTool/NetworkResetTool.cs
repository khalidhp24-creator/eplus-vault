using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Security.Principal;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

[assembly: AssemblyTitle("Windows Network & Shared Printer Quick-Connect Utility v2.5")]
[assembly: AssemblyDescription("GUI utility v2.5 to easily discover, fix, and connect network shared printers (0x0000011b / 0x00000709 / 0x00000bcb) and reset Winsock, TCP/IP stack, and DNS cache.")]
[assembly: AssemblyCompany("Network Utilities")]
[assembly: AssemblyProduct("NetworkResetTool")]
[assembly: AssemblyVersion("2.5.0.0")]
[assembly: AssemblyFileVersion("2.5.0.0")]

namespace NetworkResetUtility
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
                    // Continue and display warning banner if user cancels UAC prompt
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
        private CheckBox chkWinsock;
        private CheckBox chkTcpIp;
        private CheckBox chkFlushDns;
        private CheckBox chkRestart;
        private NumericUpDown numRestartSeconds;

        private Button btnRunSelected;
        private Button btnOnlyWinsock;
        private Button btnOnlyTcpIp;
        private Button btnOnlyDns;
        private Button btnAbortRestart;
        private Button btnClearLog;

        // Theme Switcher & Dynamic Controls
        private ComboBox cmbTheme;
        private Panel headerPanelRef;
        private Panel headerAccentRef;
        private Panel navBarRef;
        private Panel bodyPanelRef;
        private Panel bottomLogPanelRef;
        private Panel logHeaderRowRef;
        private Panel logSpacerRef;
        private Panel grpConnectRef;
        private Panel grpConnectBarRef;
        private Panel grpFixesRef;
        private Panel grpFixesBarRef;
        private GroupBox grpTasksRef;
        private Label lblTitleRef;
        private Label lblThemeRef;
        private Label lblSubtitleRef;
        private Label lblFixesTitleRef;
        private Button btnOpenPrintersRef;

        // Shared Printer Quick-Connect Controls
        private Panel pnlTabPrinters;
        private Panel pnlTabReset;
        private Button btnNavPrinters;
        private Button btnNavReset;
        private TextBox txtPrinterHost;
        private TextBox txtPrinterUser;
        private TextBox txtPrinterPass;
        private CheckBox chkSaveCreds;
        private ListBox lstPrinters;
        private TextBox txtManualShare;
        private Button btnDiscoverPrinters;
        private Button btnConnectPrinter;
        private Button btnSetDefaultPrinter;
        private Button btnFixClientPrinter;
        private Button btnFixHostPrinter;
        private Button btnRestartSpooler;

        private ProgressBar progressBar;
        private Label lblStatus;
        private RichTextBox txtLog;
        private Timer countdownTimer;

        private bool isBusy;
        private int remainingRestartSeconds;

        public MainForm()
        {
            InitializeUi();
            AppendBanner();
        }

        private void InitializeUi()
        {
            Text = string.Format(
                "Windows Network & Shared Printer Quick-Connect v2.5 ({0}-bit Mode)",
                IntPtr.Size == 8 ? "64" : "32");
            Size = new Size(860, 760);
            MinimumSize = new Size(800, 680);
            StartPosition = FormStartPosition.CenterScreen;
            BackColor = Color.FromArgb(241, 245, 249);
            ForeColor = Color.FromArgb(15, 23, 42);
            Font = new Font("Segoe UI", 9.25f, FontStyle.Regular);

            try
            {
                Icon = Icon.ExtractAssociatedIcon(Application.ExecutablePath);
            }
            catch
            {
                Icon = CreateRuntimeIcon();
            }

            // Header Panel (Themed)
            Panel headerPanel = new Panel
            {
                Dock = DockStyle.Top,
                Height = 76,
                BackColor = Color.FromArgb(248, 246, 242),
                Padding = new Padding(18, 12, 18, 12)
            };
            headerPanelRef = headerPanel;
            headerAccentRef = new Panel { Dock = DockStyle.Top, Height = 4, BackColor = Color.FromArgb(74, 107, 98) };
            headerPanel.Controls.Add(headerAccentRef);
            headerPanel.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(214, 209, 199) });

            PictureBox picIcon = new PictureBox
            {
                Image = CreateHeaderBadgeBitmap(48),
                Size = new Size(48, 48),
                Location = new Point(18, 14),
                SizeMode = PictureBoxSizeMode.Zoom
            };

            Label lblTitle = new Label
            {
                Text = "Network & Shared Printer Quick-Connect v2.5",
                Font = new Font("Segoe UI Semibold", 14.5f, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 42, 38),
                AutoSize = true,
                Location = new Point(78, 12)
            };
            lblTitleRef = lblTitle;

            Panel themeBox = new Panel
            {
                Dock = DockStyle.Right,
                Width = 225,
                BackColor = Color.Transparent
            };

            Label lblTheme = new Label
            {
                Text = "Theme:",
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = Color.FromArgb(107, 102, 94),
                AutoSize = true,
                Location = new Point(4, 26)
            };
            lblThemeRef = lblTheme;

            cmbTheme = new ComboBox
            {
                DropDownStyle = ComboBoxStyle.DropDownList,
                Font = new Font("Segoe UI", 8.75f),
                Location = new Point(58, 22),
                Size = new Size(156, 24)
            };
            cmbTheme.Items.AddRange(new object[]
            {
                "Warm Paper & Sage",
                "Nord Frost Dark",
                "Soft Slate Mist"
            });
            cmbTheme.SelectedIndex = 0;
            cmbTheme.SelectedIndexChanged += (s, e) => ApplyTheme(cmbTheme.SelectedIndex);
            themeBox.Controls.Add(lblTheme);
            themeBox.Controls.Add(cmbTheme);

            string adminStatus = Program.IsAdministrator() ? "Administrator" : "Standard User (Elevation Required)";
            string osArch = Environment.Is64BitOperatingSystem ? "64-bit OS" : "32-bit OS";

            Label lblSubtitle = new Label
            {
                Text = string.Format("Shared Printers (0x11b/0x709/0xbcb Fix)  |  SMB/SMB2  |  Network Reset   [{0} • {1}]", osArch, adminStatus),
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                ForeColor = Program.IsAdministrator() ? Color.FromArgb(74, 107, 98) : Color.FromArgb(185, 28, 28),
                AutoSize = true,
                Location = new Point(80, 42)
            };
            lblSubtitleRef = lblSubtitle;

            headerPanel.Controls.Add(themeBox);
            headerPanel.Controls.Add(picIcon);
            headerPanel.Controls.Add(lblTitle);
            headerPanel.Controls.Add(lblSubtitle);

            // Modern Pill Navigation Bar (replaces classic TabControl)
            Panel navBar = new Panel
            {
                Dock = DockStyle.Top,
                Height = 46,
                BackColor = Color.FromArgb(248, 246, 242),
                Padding = new Padding(16, 7, 16, 7)
            };
            navBarRef = navBar;
            navBar.Controls.Add(new Panel { Dock = DockStyle.Bottom, Height = 1, BackColor = Color.FromArgb(203, 213, 225) });

            btnNavPrinters = new Button
            {
                Text = "Shared Printers && SMB/SMB2 Fixes",
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(16, 7),
                Size = new Size(255, 32),
                Cursor = Cursors.Hand
            };
            btnNavPrinters.FlatAppearance.BorderSize = 0;

            btnNavReset = new Button
            {
                Text = "Network Reset (Winsock / TCP/IP / DNS)",
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                BackColor = Color.White,
                ForeColor = Color.FromArgb(71, 85, 105),
                FlatStyle = FlatStyle.Flat,
                Location = new Point(280, 7),
                Size = new Size(275, 32),
                Cursor = Cursors.Hand
            };
            btnNavReset.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

            navBar.Controls.Add(btnNavPrinters);
            navBar.Controls.Add(btnNavReset);

            // Main Container
            Panel bodyPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(239, 236, 230),
                Padding = new Padding(16, 10, 16, 12)
            };
            bodyPanelRef = bodyPanel;

            // =================================================================
            // VIEW 1: Shared Printers & SMB / SMB2 Fixes
            // =================================================================
            pnlTabPrinters = new Panel
            {
                Location = new Point(16, 10),
                Size = new Size(812, 336),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.Transparent
            };

            Panel grpConnect = new Panel
            {
                BackColor = Color.FromArgb(248, 246, 242),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, 0),
                Size = new Size(812, 226),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            grpConnectRef = grpConnect;
            grpConnectBarRef = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Color.FromArgb(74, 107, 98) };
            grpConnect.Controls.Add(grpConnectBarRef);

            Label lblHost = new Label { Text = "Host PC / IP:", ForeColor = Color.FromArgb(15, 23, 42), Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold), Location = new Point(18, 18), AutoSize = true };
            txtPrinterHost = new TextBox
            {
                Location = new Point(122, 15),
                Size = new Size(158, 24),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Text = "192.168.1."
            };

            Label lblUser = new Label { Text = "User (opt):", ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(292, 18), AutoSize = true };
            txtPrinterUser = new TextBox
            {
                Location = new Point(392, 15),
                Size = new Size(110, 24),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle
            };

            Label lblPass = new Label { Text = "Pass:", ForeColor = Color.FromArgb(71, 85, 105), Location = new Point(514, 18), AutoSize = true };
            txtPrinterPass = new TextBox
            {
                Location = new Point(568, 15),
                Size = new Size(114, 24),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                UseSystemPasswordChar = true
            };

            btnDiscoverPrinters = new Button
            {
                Text = "Discover",
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Location = new Point(694, 13),
                Size = new Size(100, 28),
                Cursor = Cursors.Hand
            };
            btnDiscoverPrinters.FlatAppearance.BorderSize = 0;
            btnDiscoverPrinters.Click += async (s, e) => await DiscoverSharedPrintersAsync();

            chkSaveCreds = new CheckBox
            {
                Text = "Save host credentials in Windows Credential Manager (persists after reboot)",
                Checked = true,
                AutoSize = true,
                ForeColor = Color.FromArgb(71, 85, 105),
                Font = new Font("Segoe UI", 8.5f),
                Location = new Point(18, 46)
            };

            lstPrinters = new ListBox
            {
                Location = new Point(18, 70),
                Size = new Size(515, 106),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Font = new Font("Consolas", 9.5f)
            };
            lstPrinters.SelectedIndexChanged += (s, e) =>
            {
                if (lstPrinters.SelectedItem != null)
                    txtManualShare.Text = lstPrinters.SelectedItem.ToString();
            };

            btnConnectPrinter = new Button
            {
                Text = "Connect Selected Printer",
                BackColor = Color.FromArgb(5, 150, 105),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                Location = new Point(546, 70),
                Size = new Size(250, 34),
                Cursor = Cursors.Hand
            };
            btnConnectPrinter.FlatAppearance.BorderSize = 0;
            btnConnectPrinter.Click += async (s, e) => await ConnectSelectedPrinterAsync(false);

            btnSetDefaultPrinter = new Button
            {
                Text = "Connect && Set as Default",
                BackColor = Color.FromArgb(37, 99, 235),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                Location = new Point(546, 110),
                Size = new Size(250, 32),
                Cursor = Cursors.Hand
            };
            btnSetDefaultPrinter.FlatAppearance.BorderSize = 0;
            btnSetDefaultPrinter.Click += async (s, e) => await ConnectSelectedPrinterAsync(true);

            Button btnOpenPrinters = new Button
            {
                Text = "Open Devices && Printers",
                BackColor = Color.FromArgb(239, 236, 230),
                ForeColor = Color.FromArgb(44, 42, 38),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold),
                Location = new Point(546, 148),
                Size = new Size(250, 28),
                Cursor = Cursors.Hand
            };
            btnOpenPrintersRef = btnOpenPrinters;
            btnOpenPrinters.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);
            btnOpenPrinters.Click += (s, e) => { try { Process.Start("control", "printers"); } catch { } };

            Label lblManual = new Label { Text = "UNC Path:", ForeColor = Color.FromArgb(71, 85, 105), Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), Location = new Point(18, 189), AutoSize = true };
            txtManualShare = new TextBox
            {
                Location = new Point(100, 185),
                Size = new Size(433, 24),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42),
                BorderStyle = BorderStyle.FixedSingle,
                Text = @"\\192.168.1.10\PrinterShareName"
            };

            grpConnect.Controls.Add(lblHost);
            grpConnect.Controls.Add(txtPrinterHost);
            grpConnect.Controls.Add(lblUser);
            grpConnect.Controls.Add(txtPrinterUser);
            grpConnect.Controls.Add(lblPass);
            grpConnect.Controls.Add(txtPrinterPass);
            grpConnect.Controls.Add(btnDiscoverPrinters);
            grpConnect.Controls.Add(chkSaveCreds);
            grpConnect.Controls.Add(lstPrinters);
            grpConnect.Controls.Add(btnConnectPrinter);
            grpConnect.Controls.Add(btnSetDefaultPrinter);
            grpConnect.Controls.Add(btnOpenPrinters);
            grpConnect.Controls.Add(lblManual);
            grpConnect.Controls.Add(txtManualShare);

            // One-Click SMB / SMB2 & Shared Printer Fixes Card
            Panel grpFixes = new Panel
            {
                BackColor = Color.FromArgb(248, 246, 242),
                BorderStyle = BorderStyle.FixedSingle,
                Location = new Point(0, 238),
                Size = new Size(812, 92),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            grpFixesRef = grpFixes;
            grpFixesBarRef = new Panel { Dock = DockStyle.Left, Width = 5, BackColor = Color.FromArgb(156, 107, 59) };
            grpFixes.Controls.Add(grpFixesBarRef);

            Label lblFixesTitle = new Label
            {
                Text = "One-Click SMB / SMB2 & Shared Printer Fixes (Win 10/11 0x0000011b / 0x00000709 / 0x00000bcb)",
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                ForeColor = Color.FromArgb(44, 42, 38),
                Location = new Point(18, 10),
                AutoSize = true
            };
            lblFixesTitleRef = lblFixesTitle;

            btnFixClientPrinter = new Button
            {
                Text = "Fix Client PC + SMB/SMB2 Sharing",
                BackColor = Color.FromArgb(124, 58, 237),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Location = new Point(18, 36),
                Size = new Size(264, 42),
                Cursor = Cursors.Hand
            };
            btnFixClientPrinter.FlatAppearance.BorderSize = 0;
            btnFixClientPrinter.Click += async (s, e) => await FixClientPrinterAndSmbAsync();

            btnFixHostPrinter = new Button
            {
                Text = "Fix Host / Server PC + SMB2",
                BackColor = Color.FromArgb(13, 148, 136),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Location = new Point(294, 36),
                Size = new Size(244, 42),
                Cursor = Cursors.Hand
            };
            btnFixHostPrinter.FlatAppearance.BorderSize = 0;
            btnFixHostPrinter.Click += async (s, e) => await FixHostPrinterSharingAsync();

            btnRestartSpooler = new Button
            {
                Text = "Restart Spooler && Clear Queue",
                BackColor = Color.FromArgb(217, 119, 6),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Location = new Point(550, 36),
                Size = new Size(246, 42),
                Cursor = Cursors.Hand
            };
            btnRestartSpooler.FlatAppearance.BorderSize = 0;
            btnRestartSpooler.Click += async (s, e) => await RestartSpoolerAndClearQueueAsync();

            grpFixes.Controls.Add(lblFixesTitle);
            grpFixes.Controls.Add(btnFixClientPrinter);
            grpFixes.Controls.Add(btnFixHostPrinter);
            grpFixes.Controls.Add(btnRestartSpooler);

            pnlTabPrinters.Controls.Add(grpConnect);
            pnlTabPrinters.Controls.Add(grpFixes);

            // =================================================================
            // VIEW 2: Network Reset (Winsock, TCP/IP, DNS)
            // =================================================================
            pnlTabReset = new Panel
            {
                Location = new Point(16, 10),
                Size = new Size(812, 336),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right,
                BackColor = Color.Transparent,
                Visible = false
            };

            // GroupBox: Operations
            GroupBox grpTasks = new GroupBox
            {
                Text = " Network Reset Operations ",
                ForeColor = Color.FromArgb(44, 42, 38),
                BackColor = Color.FromArgb(248, 246, 242),
                Location = new Point(0, 4),
                Size = new Size(812, 196),
                Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right
            };
            grpTasksRef = grpTasks;

            chkWinsock = CreateTaskCheckBox(
                "1. Reset Winsock Catalog  (netsh winsock reset)",
                new Point(18, 28),
                true);

            btnOnlyWinsock = CreateSmallActionButton("Run Step 1", new Point(560, 24));
            btnOnlyWinsock.Click += async (s, e) => await RunSingleOperationAsync(
                "Resetting Winsock Catalog", "netsh", "winsock reset");

            chkTcpIp = CreateTaskCheckBox(
                "2. Reset TCP/IP Stack  (netsh int ip reset)",
                new Point(18, 66),
                true);

            btnOnlyTcpIp = CreateSmallActionButton("Run Step 2", new Point(560, 62));
            btnOnlyTcpIp.Click += async (s, e) => await RunSingleOperationAsync(
                "Resetting TCP/IP Stack", "netsh", "int ip reset");

            chkFlushDns = CreateTaskCheckBox(
                "3. Flush DNS Resolver Cache  (ipconfig /flushdns)",
                new Point(18, 104),
                true);

            btnOnlyDns = CreateSmallActionButton("Run Step 3", new Point(560, 100));
            btnOnlyDns.Click += async (s, e) => await RunSingleOperationAsync(
                "Flushing DNS Cache", "ipconfig", "/flushdns");

            chkRestart = CreateTaskCheckBox(
                "4. Automatically restart computer after full reset",
                new Point(18, 144),
                true);
            chkRestart.ForeColor = Color.FromArgb(180, 83, 9);
            chkRestart.Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold);

            Label lblDelay = new Label
            {
                Text = "Delay (sec):",
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                AutoSize = true,
                Location = new Point(430, 147)
            };

            numRestartSeconds = new NumericUpDown
            {
                Minimum = 5,
                Maximum = 3600,
                Value = 15,
                Location = new Point(526, 144),
                Size = new Size(72, 24),
                BackColor = Color.FromArgb(248, 250, 252),
                ForeColor = Color.FromArgb(15, 23, 42)
            };

            grpTasks.Controls.Add(chkWinsock);
            grpTasks.Controls.Add(btnOnlyWinsock);
            grpTasks.Controls.Add(chkTcpIp);
            grpTasks.Controls.Add(btnOnlyTcpIp);
            grpTasks.Controls.Add(chkFlushDns);
            grpTasks.Controls.Add(btnOnlyDns);
            grpTasks.Controls.Add(chkRestart);
            grpTasks.Controls.Add(lblDelay);
            grpTasks.Controls.Add(numRestartSeconds);

            // Action Buttons Bar
            btnRunSelected = new Button
            {
                Text = "\u25B6 Start Selected Reset Steps (4)",
                Font = new Font("Segoe UI Semibold", 10.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(2, 132, 199),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(18, 214),
                Size = new Size(340, 42),
                Cursor = Cursors.Hand
            };
            btnRunSelected.FlatAppearance.BorderSize = 0;
            btnRunSelected.Click += async (s, e) => await ExecuteSelectedWorkflowAsync();

            chkWinsock.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkTcpIp.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkFlushDns.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            chkRestart.CheckedChanged += (s, e) => UpdateResetStartButtonLabel();
            UpdateResetStartButtonLabel();

            btnAbortRestart = new Button
            {
                Text = "Abort Pending Restart (shutdown /a)",
                Font = new Font("Segoe UI Semibold", 9.5f, FontStyle.Bold),
                BackColor = Color.FromArgb(185, 28, 28),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(370, 214),
                Size = new Size(235, 42),
                Enabled = false,
                Cursor = Cursors.Hand
            };
            btnAbortRestart.FlatAppearance.BorderSize = 0;
            btnAbortRestart.Click += async (s, e) => await AbortScheduledRestartAsync();

            btnClearLog = new Button
            {
                Text = "Clear Log",
                Font = new Font("Segoe UI", 9.0f, FontStyle.Regular),
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Location = new Point(615, 214),
                Size = new Size(109, 42),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btnClearLog.FlatAppearance.BorderSize = 0;
            btnClearLog.Click += (s, e) =>
            {
                txtLog.Clear();
                AppendBanner();
            };

            // Bottom Docked Log Panel (guarantees clean right boundary + vertical scroll + auto-scroll)
            Panel bottomLogPanel = new Panel
            {
                Dock = DockStyle.Bottom,
                Height = 232,
                BackColor = Color.FromArgb(248, 246, 242),
                Padding = new Padding(16, 8, 16, 12)
            };
            bottomLogPanelRef = bottomLogPanel;
            bottomLogPanel.Controls.Add(new Panel { Dock = DockStyle.Top, Height = 1, BackColor = Color.FromArgb(214, 209, 199) });

            Panel logHeaderRow = new Panel
            {
                Dock = DockStyle.Top,
                Height = 30,
                BackColor = Color.FromArgb(248, 246, 242)
            };
            logHeaderRowRef = logHeaderRow;

            lblStatus = new Label
            {
                Text = "Ready. Discover & connect shared printers, apply SMB/SMB2 fixes, or run Network Reset.",
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI Semibold", 9.0f, FontStyle.Bold),
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleLeft
            };

            btnClearLog.Dock = DockStyle.Right;
            btnClearLog.Width = 104;
            btnClearLog.BackColor = Color.FromArgb(241, 245, 249);
            btnClearLog.ForeColor = Color.FromArgb(15, 23, 42);
            btnClearLog.FlatAppearance.BorderSize = 1;
            btnClearLog.FlatAppearance.BorderColor = Color.FromArgb(203, 213, 225);

            logHeaderRow.Controls.Add(lblStatus);
            logHeaderRow.Controls.Add(btnClearLog);

            progressBar = new ProgressBar
            {
                Dock = DockStyle.Top,
                Height = 10,
                Style = ProgressBarStyle.Continuous
            };

            Panel logSpacer = new Panel { Dock = DockStyle.Top, Height = 6, BackColor = Color.FromArgb(248, 246, 242) };
            logSpacerRef = logSpacer;

            txtLog = new RichTextBox
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(15, 23, 42),
                ForeColor = Color.FromArgb(241, 245, 249),
                Font = new Font("Consolas", 9.5f, FontStyle.Regular),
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

            countdownTimer = new Timer { Interval = 1000 };
            countdownTimer.Tick += CountdownTimer_Tick;

            pnlTabReset.Controls.Add(grpTasks);
            pnlTabReset.Controls.Add(btnRunSelected);
            pnlTabReset.Controls.Add(btnAbortRestart);

            btnNavPrinters.Click += (s, e) =>
            {
                pnlTabPrinters.Visible = true;
                pnlTabReset.Visible = false;
                ApplyTheme(cmbTheme != null ? cmbTheme.SelectedIndex : 0);
            };
            btnNavReset.Click += (s, e) =>
            {
                pnlTabPrinters.Visible = false;
                pnlTabReset.Visible = true;
                ApplyTheme(cmbTheme != null ? cmbTheme.SelectedIndex : 0);
            };

            bodyPanel.Controls.Add(pnlTabPrinters);
            bodyPanel.Controls.Add(pnlTabReset);

            Controls.Add(bodyPanel);
            Controls.Add(bottomLogPanel);
            Controls.Add(navBar);
            Controls.Add(headerPanel);

            ApplyTheme(0);
        }

        private void ApplyTheme(int index)
        {
            Color cBg, cCard, cInput, cBorder, cText, cSub, cBtn1, cBtn2, cBtn3, cLog, cLogText;

            if (index == 1)
            {
                // Option 2: Nord Frost Dark (lighter dark-gray background)
                cBg = Color.FromArgb(53, 59, 69);        // #353B45 lighter dark gray
                cCard = Color.FromArgb(63, 71, 84);      // #3F4754 elevated card
                cInput = Color.FromArgb(44, 50, 59);     // #2C323B input
                cBorder = Color.FromArgb(82, 92, 108);   // #525C6C border
                cText = Color.FromArgb(236, 239, 244);   // #ECEFF4 snow text
                cSub = Color.FromArgb(182, 193, 209);    // #B6C1D1 cool silver
                cBtn1 = Color.FromArgb(94, 129, 172);    // #5E81AC frost blue
                cBtn2 = Color.FromArgb(107, 144, 128);   // #6B9080 muted pine
                cBtn3 = Color.FromArgb(139, 109, 138);   // #8B6D8A muted plum
                cLog = Color.FromArgb(42, 47, 55);       // #2A2F37 semi-dark log
                cLogText = Color.FromArgb(229, 233, 240);
            }
            else if (index == 2)
            {
                // Option 3: Soft Slate Mist (+10% contrast between elements)
                cBg = Color.FromArgb(207, 216, 225);     // #CFD8E1 deeper mist gray
                cCard = Color.FromArgb(238, 242, 246);   // #EEF2F6 crisp cloud card
                cInput = Color.FromArgb(248, 250, 252);  // #F8FAFC input
                cBorder = Color.FromArgb(159, 176, 194); // #9FB0C2 stronger border
                cText = Color.FromArgb(15, 23, 42);      // #0F172A deep slate
                cSub = Color.FromArgb(71, 85, 105);      // #475569 steel
                cBtn1 = Color.FromArgb(47, 94, 109);     // #2F5E6D ocean slate
                cBtn2 = Color.FromArgb(66, 107, 89);     // #426B59 calm eucalyptus
                cBtn3 = Color.FromArgb(97, 79, 114);     // #614F72 muted lavender
                cLog = Color.FromArgb(46, 54, 66);       // #2E3642 semi-dark gray log
                cLogText = Color.FromArgb(232, 236, 242);
            }
            else
            {
                // Option 1 (Default): Warm Paper & Sage (with semi-dark gray log)
                cBg = Color.FromArgb(239, 236, 230);     // #EFECE6 warm sand
                cCard = Color.FromArgb(248, 246, 242);   // #F8F6F2 soft linen
                cInput = Color.FromArgb(253, 252, 250);  // #FDFCFA input
                cBorder = Color.FromArgb(214, 209, 199); // #D6D1C7 warm stone
                cText = Color.FromArgb(44, 42, 38);      // #2C2A26 warm charcoal
                cSub = Color.FromArgb(107, 102, 94);     // #6B665E muted taupe
                cBtn1 = Color.FromArgb(74, 107, 98);     // #4A6B62 muted forest sage
                cBtn2 = Color.FromArgb(92, 111, 130);    // #5C6F82 dusty slate blue
                cBtn3 = Color.FromArgb(156, 107, 59);    // #9C6B3B soft terracotta
                cLog = Color.FromArgb(52, 56, 61);       // #34383D semi-dark gray log
                cLogText = Color.FromArgb(232, 236, 239);
            }

            BackColor = cBg;
            ForeColor = cText;
            if (bodyPanelRef != null) bodyPanelRef.BackColor = cBg;
            if (headerPanelRef != null) headerPanelRef.BackColor = cCard;
            if (headerAccentRef != null) headerAccentRef.BackColor = cBtn1;
            if (navBarRef != null) navBarRef.BackColor = cCard;
            if (lblTitleRef != null) lblTitleRef.ForeColor = cText;
            if (lblThemeRef != null) lblThemeRef.ForeColor = cSub;
            if (lblSubtitleRef != null)
            {
                lblSubtitleRef.ForeColor = Program.IsAdministrator()
                    ? (index == 1 ? Color.FromArgb(134, 239, 172) : cBtn1)
                    : (index == 1 ? Color.FromArgb(252, 165, 165) : Color.FromArgb(185, 28, 28));
            }

            if (grpConnectRef != null) { grpConnectRef.BackColor = cCard; ApplyTextColors(grpConnectRef, cText, cSub, cInput); }
            if (grpConnectBarRef != null) grpConnectBarRef.BackColor = cBtn1;
            if (grpFixesRef != null) { grpFixesRef.BackColor = cCard; ApplyTextColors(grpFixesRef, cText, cSub, cInput); }
            if (grpFixesBarRef != null) grpFixesBarRef.BackColor = cBtn3;
            if (lblFixesTitleRef != null) lblFixesTitleRef.ForeColor = cText;
            if (grpTasksRef != null) { grpTasksRef.BackColor = cCard; grpTasksRef.ForeColor = cText; ApplyTextColors(grpTasksRef, cText, cSub, cInput); }

            if (bottomLogPanelRef != null) bottomLogPanelRef.BackColor = cCard;
            if (logHeaderRowRef != null) logHeaderRowRef.BackColor = cCard;
            if (logSpacerRef != null) logSpacerRef.BackColor = cCard;
            if (lblStatus != null) lblStatus.ForeColor = cText;
            if (txtLog != null) { txtLog.BackColor = cLog; txtLog.ForeColor = cLogText; }

            // Active pill nav styling
            bool onPrinters = pnlTabPrinters != null && pnlTabPrinters.Visible;
            if (btnNavPrinters != null)
            {
                btnNavPrinters.BackColor = onPrinters ? cBtn1 : cBg;
                btnNavPrinters.ForeColor = onPrinters ? Color.White : cSub;
                btnNavPrinters.FlatAppearance.BorderSize = onPrinters ? 0 : 1;
                btnNavPrinters.FlatAppearance.BorderColor = cBorder;
            }
            if (btnNavReset != null)
            {
                btnNavReset.BackColor = !onPrinters ? cBtn1 : cBg;
                btnNavReset.ForeColor = !onPrinters ? Color.White : cSub;
                btnNavReset.FlatAppearance.BorderSize = !onPrinters ? 0 : 1;
                btnNavReset.FlatAppearance.BorderColor = cBorder;
            }

            // Action buttons
            if (btnDiscoverPrinters != null) btnDiscoverPrinters.BackColor = cBtn1;
            if (btnConnectPrinter != null) btnConnectPrinter.BackColor = cBtn2;
            if (btnSetDefaultPrinter != null) btnSetDefaultPrinter.BackColor = cBtn1;
            if (btnOpenPrintersRef != null) { btnOpenPrintersRef.BackColor = cBg; btnOpenPrintersRef.ForeColor = cText; btnOpenPrintersRef.FlatAppearance.BorderColor = cBorder; }
            if (btnFixClientPrinter != null) btnFixClientPrinter.BackColor = cBtn3;
            if (btnFixHostPrinter != null) btnFixHostPrinter.BackColor = cBtn2;
            if (btnRestartSpooler != null) btnRestartSpooler.BackColor = cBtn1;
            if (btnRunSelected != null) btnRunSelected.BackColor = cBtn1;
            if (btnClearLog != null) { btnClearLog.BackColor = cBg; btnClearLog.ForeColor = cText; btnClearLog.FlatAppearance.BorderColor = cBorder; }
            if (chkRestart != null) chkRestart.ForeColor = index == 1 ? Color.FromArgb(235, 203, 139) : Color.FromArgb(156, 107, 59);
        }

        private void ApplyTextColors(Control container, Color cText, Color cSub, Color cInput)
        {
            foreach (Control c in container.Controls)
            {
                if (c is Label) c.ForeColor = cText;
                else if (c is CheckBox) c.ForeColor = cText;
                else if (c is TextBox || c is ListBox || c is NumericUpDown)
                {
                    c.BackColor = cInput;
                    c.ForeColor = cText;
                }
            }
        }

        // =====================================================================
        // SHARED PRINTER QUICK-CONNECT & SMB / SMB2 FIXES
        // =====================================================================
        private static string QuoteCliArg(string value)
        {
            if (string.IsNullOrEmpty(value)) return "\"\"";
            return "\"" + value.Replace("\\", "\\\\").Replace("\"", "\\\"") + "\"";
        }

        private static string EncodePowerShellCommand(string script)
        {
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script ?? string.Empty));
        }

        private void UpdateResetStartButtonLabel()
        {
            if (btnRunSelected == null) return;
            int count = 0;
            if (chkWinsock != null && chkWinsock.Checked) count++;
            if (chkTcpIp != null && chkTcpIp.Checked) count++;
            if (chkFlushDns != null && chkFlushDns.Checked) count++;
            if (chkRestart != null && chkRestart.Checked) count++;
            btnRunSelected.Text = string.Format("\u25B6 Start Selected Reset Steps ({0})", count);
        }

        private async Task<bool> ApplyHostCredentialsAsync(string host, string user, string pass, bool saveInCredMgr)
        {
            if (string.IsNullOrEmpty(host) || string.IsNullOrEmpty(user)) return false;
            if (saveInCredMgr)
            {
                AppendLog(string.Format("Saving credentials for {0} (user: {1}) in Windows Credential Manager...\n", host, user), Color.FromArgb(148, 163, 184));
                int cmdCode = await RunProcessSilentOutputAsync("cmdkey.exe",
                    string.Format("/add:{0} /user:{1} /pass:{2}", QuoteCliArg(host), QuoteCliArg(user), QuoteCliArg(pass)));
                if (cmdCode != 0)
                {
                    AppendLog(string.Format("[WARN] cmdkey exited with code {0}.\n", cmdCode), Color.FromArgb(251, 191, 36));
                }
            }
            string ipcTarget = "\\\\" + host + "\\IPC$";
            int netCode = await RunProcessSilentOutputAsync("net.exe",
                string.Format("use {0} {1} /user:{2}", QuoteCliArg(ipcTarget), QuoteCliArg(pass), QuoteCliArg(user)));
            if (netCode != 0)
            {
                AppendLog(string.Format("[WARN] net use IPC$ returned exit code {0}.\n", netCode), Color.FromArgb(251, 191, 36));
            }
            return true;
        }

        private async Task DiscoverSharedPrintersAsync()
        {
            if (isBusy) return;
            string host = (txtPrinterHost.Text ?? "").Trim().TrimStart('\\');
            if (string.IsNullOrEmpty(host))
            {
                MessageBox.Show("Please enter a Host PC name or IP address (e.g. 192.168.1.10).", "Host Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            bool createdTempIpc = false;
            try
            {
                SetBusyState(true, "Discovering shared printers on \\\\" + host + "...");
                progressBar.Style = ProgressBarStyle.Marquee;
                lstPrinters.Items.Clear();
                AppendLog(string.Format("\n--- Discovering shared printers on \\\\{0} ---\n", host), Color.FromArgb(56, 189, 248));

                string user = (txtPrinterUser.Text ?? "").Trim();
                string pass = txtPrinterPass.Text ?? "";
                if (!string.IsNullOrEmpty(user))
                {
                    createdTempIpc = await ApplyHostCredentialsAsync(host, user, pass, chkSaveCreds.Checked);
                }

                string viewTarget = "\\\\" + host;
                string output = await RunProcessCaptureAsync("net.exe", "view " + QuoteCliArg(viewTarget) + " /all");
                int found = 0;
                foreach (string rawLine in output.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                {
                    int idx = rawLine.LastIndexOf(" Print ", StringComparison.OrdinalIgnoreCase);
                    if (idx > 0)
                    {
                        string shareName = rawLine.Substring(0, idx).Trim();
                        if (!string.IsNullOrEmpty(shareName))
                        {
                            string unc = string.Format("\\\\{0}\\{1}", host, shareName);
                            if (!lstPrinters.Items.Contains(unc))
                            {
                                lstPrinters.Items.Add(unc);
                                found++;
                            }
                        }
                    }
                }

                // Locale-independent fallback via WMI/CIM Win32_Share (Type = 1 => Print Queue)
                if (found == 0)
                {
                    string safeHost = host.Replace("'", "''");
                    string psScript = string.Format(
                        "$ErrorActionPreference='SilentlyContinue'; " +
                        "$shares = Get-CimInstance -ClassName Win32_Share -ComputerName '{0}' -Filter 'Type=1' | Select-Object -ExpandProperty Name; " +
                        "if (-not $shares) {{ $shares = Get-WmiObject -Class Win32_Share -ComputerName '{0}' -Filter 'Type=1' | Select-Object -ExpandProperty Name }}; " +
                        "if ($shares) {{ $shares }}", safeHost);
                    string cimOut = await RunProcessCaptureAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePowerShellCommand(psScript));
                    foreach (string line in cimOut.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries))
                    {
                        string shareName = line.Trim();
                        if (string.IsNullOrEmpty(shareName) || shareName.StartsWith("Get-", StringComparison.OrdinalIgnoreCase)) continue;
                        string unc = string.Format("\\\\{0}\\{1}", host, shareName);
                        if (!lstPrinters.Items.Contains(unc))
                        {
                            lstPrinters.Items.Add(unc);
                            found++;
                        }
                    }
                }

                if (createdTempIpc && !chkSaveCreds.Checked)
                {
                    await RunProcessSilentOutputAsync("net.exe", "use " + QuoteCliArg("\\\\" + host + "\\IPC$") + " /delete /y");
                }

                if (found > 0)
                {
                    lstPrinters.SelectedIndex = 0;
                    AppendLog(string.Format("Found {0} shared printer(s) on \\\\{1}.\n", found, host), Color.FromArgb(74, 222, 128));
                    lblStatus.Text = string.Format("Found {0} shared printer(s). Click 'Connect Selected Printer'.", found);
                }
                else
                {
                    AppendLog("No shared printers returned by 'net view' or WMI. Raw output:\n" + output + "\n", Color.FromArgb(250, 204, 21));
                    AppendLog("Tip: If you see Access Denied / System Error 5 or 53, click 'Fix Client PC + SMB/SMB2 Sharing' first.\n", Color.FromArgb(56, 189, 248));
                    lblStatus.Text = "No shared printers found (check SMB/SMB2 fixes or credentials).";
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetBusyState(false, lblStatus.Text);
            }
        }

        private async Task ConnectSelectedPrinterAsync(bool setDefault)
        {
            if (isBusy) return;
            string unc = (txtManualShare.Text ?? "").Trim();
            if (string.IsNullOrEmpty(unc) && lstPrinters.SelectedItem != null)
                unc = lstPrinters.SelectedItem.ToString();

            if (string.IsNullOrEmpty(unc) || !unc.StartsWith(@"\\"))
            {
                MessageBox.Show("Please select a discovered printer or enter a valid UNC path (e.g. \\\\192.168.1.10\\HPPrinter).", "Printer Path Required", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            try
            {
                SetBusyState(true, "Connecting to " + unc + "...");
                progressBar.Style = ProgressBarStyle.Marquee;
                AppendLog("\n--- Connecting Shared Printer: " + unc + " ---\n", Color.FromArgb(56, 189, 248));

                string user = (txtPrinterUser.Text ?? "").Trim();
                string pass = txtPrinterPass.Text ?? "";
                if (!string.IsNullOrEmpty(user))
                {
                    string[] parts = unc.TrimStart('\\').Split(new[] { '\\' }, StringSplitOptions.RemoveEmptyEntries);
                    if (parts.Length >= 1 && !string.IsNullOrEmpty(parts[0]))
                    {
                        await ApplyHostCredentialsAsync(parts[0], user, pass, chkSaveCreds.Checked);
                    }
                }

                CommandResult res = await RunCommandAsync("rundll32.exe", "printui.dll,PrintUIEntry /in /n " + QuoteCliArg(unc));
                int code = res != null ? res.ExitCode : -1;
                if (code == 0)
                {
                    AppendLog("Connected printer successfully: " + unc + "\n", Color.FromArgb(74, 222, 128));
                    if (setDefault)
                    {
                        CommandResult defRes = await RunCommandAsync("rundll32.exe", "printui.dll,PrintUIEntry /y /n " + QuoteCliArg(unc));
                        if (defRes != null && defRes.ExitCode == 0)
                        {
                            AppendLog("Set as default printer: " + unc + "\n", Color.FromArgb(74, 222, 128));
                        }
                        else
                        {
                            AppendLog(string.Format("[WARN] Setting default printer returned exit code {0}.\n", defRes != null ? defRes.ExitCode : -1), Color.FromArgb(250, 204, 21));
                        }
                    }
                    lblStatus.Text = "Connected: " + unc;
                }
                else
                {
                    AppendLog(string.Format("Connection returned exit code {0}. Try clicking 'Fix Client PC + SMB/SMB2 Sharing' first.\n", code), Color.FromArgb(250, 204, 21));
                    lblStatus.Text = "Printer connection failed (try SMB/SMB2 & Client Fix).";
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetBusyState(false, lblStatus.Text);
            }
        }

        private async Task FixClientPrinterAndSmbAsync()
        {
            if (isBusy) return;
            int warnings = 0;
            try
            {
                SetBusyState(true, "Applying Client Printer & SMB/SMB2 sharing fixes...");
                progressBar.Style = ProgressBarStyle.Marquee;
                AppendLog("\n=== Applying Client Printer (0x11b/0x709/0xbcb) & SMB / SMB2 Sharing Fixes ===\n", Color.FromArgb(167, 139, 250));

                // 1. PointAndPrint & RPC Named Pipes (Windows 10/11 0x0000011b / 0x00000709 / 0x00000bcb)
                SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\PointAndPrint", "RestrictDriverInstallationToAdministrators", 0);
                SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC", "RpcUseNamedPipeProtocol", 1);
                SetRegDword(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows NT\Printers\RPC", "RpcProtocols", 7);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Print", "RpcAuthnLevelPrivacyEnabled", 0);

                // 2. SMB / SMB2 Client & Guest Logon Fixes (Windows 11 24H2+ sharing issues)
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Policies\Microsoft\Windows\LanmanWorkstation", "AllowInsecureGuestAuth", 1);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "AllowInsecureGuestAuth", 1);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "RequireSecuritySignature", 0);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanWorkstation\Parameters", "EnableSecuritySignature", 0);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2", 1);

                string psCmd = "Set-SmbClientConfiguration -EnableInsecureGuestLogons $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue; " +
                               "Set-SmbServerConfiguration -EnableSMB2Protocol $true -Force -ErrorAction SilentlyContinue; " +
                               "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-28502' -ErrorAction SilentlyContinue; " +
                               "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-32752' -ErrorAction SilentlyContinue";
                CommandResult psRes = await RunCommandAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePowerShellCommand(psCmd));
                if (psRes.ExitCode != 0) { warnings++; AppendLog(string.Format("[WARN] PowerShell SMB/Firewall exited with code {0}.\n", psRes.ExitCode), Color.FromArgb(251, 191, 36)); }

                // 3. Firewall rules (English fallback) & Network Discovery services
                await RunProcessSilentOutputAsync("netsh.exe", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
                await RunProcessSilentOutputAsync("netsh.exe", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes");
                foreach (string svc in new[] { "FDResPub", "fdPHost", "SSDPSRV", "upnphost", "LanmanWorkstation", "LanmanServer" })
                {
                    int cfgCode = await RunProcessSilentOutputAsync("sc.exe", "config " + svc + " start= auto");
                    int startCode = await RunProcessSilentOutputAsync("sc.exe", "start " + svc);
                    if (cfgCode != 0) { warnings++; AppendLog(string.Format("[WARN] sc config {0} returned {1}.\n", svc, cfgCode), Color.FromArgb(251, 191, 36)); }
                    if (startCode != 0 && startCode != 1056) { warnings++; AppendLog(string.Format("[WARN] sc start {0} returned {1}.\n", svc, startCode), Color.FromArgb(251, 191, 36)); }
                }

                // 4. Restart Print Spooler
                CommandResult stopRes = await RunCommandAsync("net.exe", "stop spooler");
                if (stopRes.ExitCode != 0 && stopRes.ExitCode != 2) { warnings++; AppendLog(string.Format("[WARN] net stop spooler returned {0}.\n", stopRes.ExitCode), Color.FromArgb(251, 191, 36)); }
                CommandResult startRes = await RunCommandAsync("net.exe", "start spooler");
                if (startRes.ExitCode != 0) { warnings++; AppendLog(string.Format("[WARN] net start spooler returned {0}.\n", startRes.ExitCode), Color.FromArgb(251, 191, 36)); }

                if (warnings == 0)
                {
                    AppendLog("[OK] Client Printer & SMB/SMB2 sharing fixes applied successfully.\n", Color.FromArgb(74, 222, 128));
                    lblStatus.Text = "Client Printer & SMB/SMB2 fixes complete.";
                }
                else
                {
                    AppendLog(string.Format("[WARN] Client Printer fixes finished with {0} warning(s). Run as Administrator if access was denied.\n", warnings), Color.FromArgb(250, 204, 21));
                    lblStatus.Text = string.Format("Client Printer fixes finished with {0} warning(s).", warnings);
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetBusyState(false, lblStatus.Text);
            }
        }

        private async Task FixHostPrinterSharingAsync()
        {
            if (isBusy) return;
            int warnings = 0;
            try
            {
                SetBusyState(true, "Applying Host / Server Printer & SMB2 sharing fixes...");
                progressBar.Style = ProgressBarStyle.Marquee;
                AppendLog("\n=== Applying Host / Server PC Printer & SMB2 Sharing Fixes ===\n", Color.FromArgb(45, 212, 191));

                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Print", "RpcAuthnLevelPrivacyEnabled", 0);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "SMB2", 1);
                SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Services\LanmanServer\Parameters", "RequireSecuritySignature", 0);

                string psCmd = "Set-SmbServerConfiguration -EnableSMB2Protocol $true -RequireSecuritySignature $false -Force -ErrorAction SilentlyContinue; " +
                               "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-28502' -ErrorAction SilentlyContinue; " +
                               "Enable-NetFirewallRule -Group '@FirewallAPI.dll,-32752' -ErrorAction SilentlyContinue";
                CommandResult psRes = await RunCommandAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePowerShellCommand(psCmd));
                if (psRes.ExitCode != 0) { warnings++; AppendLog(string.Format("[WARN] PowerShell SMB/Firewall exited with code {0}.\n", psRes.ExitCode), Color.FromArgb(251, 191, 36)); }

                await RunProcessSilentOutputAsync("netsh.exe", "advfirewall firewall set rule group=\"File and Printer Sharing\" new enable=Yes");
                await RunProcessSilentOutputAsync("netsh.exe", "advfirewall firewall set rule group=\"Network Discovery\" new enable=Yes");
                foreach (string svc in new[] { "FDResPub", "fdPHost", "SSDPSRV", "upnphost", "LanmanWorkstation", "LanmanServer" })
                {
                    int cfgCode = await RunProcessSilentOutputAsync("sc.exe", "config " + svc + " start= auto");
                    int startCode = await RunProcessSilentOutputAsync("sc.exe", "start " + svc);
                    if (cfgCode != 0) { warnings++; AppendLog(string.Format("[WARN] sc config {0} returned {1}.\n", svc, cfgCode), Color.FromArgb(251, 191, 36)); }
                    if (startCode != 0 && startCode != 1056) { warnings++; AppendLog(string.Format("[WARN] sc start {0} returned {1}.\n", svc, startCode), Color.FromArgb(251, 191, 36)); }
                }
                CommandResult stopRes = await RunCommandAsync("net.exe", "stop spooler");
                if (stopRes.ExitCode != 0 && stopRes.ExitCode != 2) { warnings++; AppendLog(string.Format("[WARN] net stop spooler returned {0}.\n", stopRes.ExitCode), Color.FromArgb(251, 191, 36)); }
                CommandResult startRes = await RunCommandAsync("net.exe", "start spooler");
                if (startRes.ExitCode != 0) { warnings++; AppendLog(string.Format("[WARN] net start spooler returned {0}.\n", startRes.ExitCode), Color.FromArgb(251, 191, 36)); }

                if (warnings == 0)
                {
                    AppendLog("[OK] Host / Server Printer & SMB2 sharing fixes applied successfully.\n", Color.FromArgb(74, 222, 128));
                    lblStatus.Text = "Host / Server Printer & SMB2 fixes complete.";
                }
                else
                {
                    AppendLog(string.Format("[WARN] Host Printer fixes finished with {0} warning(s).\n", warnings), Color.FromArgb(250, 204, 21));
                    lblStatus.Text = string.Format("Host Printer fixes finished with {0} warning(s).", warnings);
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetBusyState(false, lblStatus.Text);
            }
        }

        private async Task RestartSpoolerAndClearQueueAsync()
        {
            if (isBusy) return;
            try
            {
                SetBusyState(true, "Restarting Print Spooler & clearing stuck print queue...");
                progressBar.Style = ProgressBarStyle.Marquee;
                AppendLog("\n=== Restarting Print Spooler & Clearing Queue ===\n", Color.FromArgb(250, 204, 21));

                CommandResult stopRes = await RunCommandAsync("net.exe", "stop spooler");
                if (stopRes.ExitCode != 0 && stopRes.ExitCode != 2)
                {
                    AppendLog(string.Format("[WARN] net stop spooler returned {0}.\n", stopRes.ExitCode), Color.FromArgb(251, 191, 36));
                }

                string spoolDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.System), @"spool\PRINTERS");
                int deleted = 0, failed = 0;
                if (Directory.Exists(spoolDir))
                {
                    foreach (string f in Directory.GetFiles(spoolDir))
                    {
                        try { File.Delete(f); deleted++; } catch { failed++; }
                    }
                    AppendLog(string.Format("Spool queue cleanup in {0}: deleted={1}, failed={2}\n", spoolDir, deleted, failed),
                        failed == 0 ? Color.FromArgb(148, 163, 184) : Color.FromArgb(251, 191, 36));
                }

                CommandResult startRes = await RunCommandAsync("net.exe", "start spooler");
                if (startRes.ExitCode == 0 && failed == 0)
                {
                    AppendLog("[OK] Print Spooler restarted cleanly.\n", Color.FromArgb(74, 222, 128));
                    lblStatus.Text = "Print Spooler restarted and queue cleared.";
                }
                else
                {
                    AppendLog(string.Format("[WARN] Spooler restart code={0}, undeleted queue files={1}.\n", startRes.ExitCode, failed), Color.FromArgb(250, 204, 21));
                    lblStatus.Text = "Print Spooler finished with warnings.";
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
            }
            finally
            {
                progressBar.Style = ProgressBarStyle.Continuous;
                progressBar.Value = 100;
                SetBusyState(false, lblStatus.Text);
            }
        }

        private void SetRegDword(RegistryKey root, string subKeyPath, string name, int value)
        {
            try
            {
                using (RegistryKey key = root.CreateSubKey(subKeyPath))
                {
                    if (key != null)
                    {
                        key.SetValue(name, value, RegistryValueKind.DWord);
                        AppendLog(string.Format("Registry set: {0}\\{1} = {2}\n", subKeyPath, name, value), Color.FromArgb(148, 163, 184));
                    }
                }
            }
            catch (Exception ex)
            {
                AppendLog(string.Format("[Registry Warning] {0}\\{1}: {2}\n", subKeyPath, name, ex.Message), Color.FromArgb(251, 191, 36));
            }
        }

        private Task<int> RunProcessSilentOutputAsync(string fileName, string arguments)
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
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return -1;
                        p.OutputDataReceived += (s, e) => { };
                        p.ErrorDataReceived += (s, e) => { };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(30000))
                        {
                            try { p.Kill(); } catch { }
                            return -1;
                        }
                        p.WaitForExit();
                        return p.ExitCode;
                    }
                }
                catch { return -1; }
            });
        }

        private Task<string> RunProcessCaptureAsync(string fileName, string arguments)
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
                    using (Process p = Process.Start(psi))
                    {
                        if (p == null) return "";
                        StringBuilder sbOut = new StringBuilder();
                        StringBuilder sbErr = new StringBuilder();
                        p.OutputDataReceived += (s, e) => { if (e.Data != null) sbOut.AppendLine(e.Data); };
                        p.ErrorDataReceived += (s, e) => { if (e.Data != null) sbErr.AppendLine(e.Data); };
                        p.BeginOutputReadLine();
                        p.BeginErrorReadLine();
                        if (!p.WaitForExit(30000))
                        {
                            try { p.Kill(); } catch { }
                            return sbOut.ToString() + "\n[Timed out]";
                        }
                        p.WaitForExit();
                        return sbOut.ToString() + "\n" + sbErr.ToString();
                    }
                }
                catch (Exception ex) { return ex.Message; }
            });
        }

        private CheckBox CreateTaskCheckBox(string text, Point location, bool isChecked)
        {
            return new CheckBox
            {
                Text = text,
                Checked = isChecked,
                AutoSize = true,
                Location = location,
                ForeColor = Color.FromArgb(15, 23, 42),
                Font = new Font("Segoe UI", 9.5f, FontStyle.Regular)
            };
        }

        private Button CreateSmallActionButton(string text, Point location)
        {
            Button btn = new Button
            {
                Text = text,
                Location = location,
                Size = new Size(126, 28),
                BackColor = Color.FromArgb(51, 65, 85),
                ForeColor = Color.FromArgb(226, 232, 240),
                FlatStyle = FlatStyle.Flat,
                Font = new Font("Segoe UI", 8.75f, FontStyle.Regular),
                Cursor = Cursors.Hand,
                Anchor = AnchorStyles.Top | AnchorStyles.Right
            };
            btn.FlatAppearance.BorderSize = 0;
            return btn;
        }

        private void AppendBanner()
        {
            AppendLog("=========================================\n", Color.FromArgb(56, 189, 248));
            AppendLog(" Windows Network Reset Utility Ready\n", Color.FromArgb(56, 189, 248));
            AppendLog(string.Format(" Architecture : {0} OS / {1}-bit Process\n",
                Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit",
                IntPtr.Size * 8), Color.FromArgb(148, 163, 184));
            AppendLog(string.Format(" Privilege    : {0}\n",
                Program.IsAdministrator() ? "Administrator" : "Standard User (Run as Admin for netsh)"),
                Program.IsAdministrator() ? Color.FromArgb(74, 222, 128) : Color.FromArgb(251, 191, 36));
            AppendLog("=========================================\n\n", Color.FromArgb(56, 189, 248));
        }

        private void SetBusyState(bool busy, string statusMessage)
        {
            isBusy = busy;
            if (btnRunSelected != null) btnRunSelected.Enabled = !busy;
            if (btnOnlyWinsock != null) btnOnlyWinsock.Enabled = !busy;
            if (btnOnlyTcpIp != null) btnOnlyTcpIp.Enabled = !busy;
            if (btnOnlyDns != null) btnOnlyDns.Enabled = !busy;
            if (chkWinsock != null) chkWinsock.Enabled = !busy;
            if (chkTcpIp != null) chkTcpIp.Enabled = !busy;
            if (chkFlushDns != null) chkFlushDns.Enabled = !busy;
            if (chkRestart != null) chkRestart.Enabled = !busy;
            if (numRestartSeconds != null) numRestartSeconds.Enabled = !busy;
            if (btnDiscoverPrinters != null) btnDiscoverPrinters.Enabled = !busy;
            if (btnConnectPrinter != null) btnConnectPrinter.Enabled = !busy;
            if (btnSetDefaultPrinter != null) btnSetDefaultPrinter.Enabled = !busy;
            if (btnFixClientPrinter != null) btnFixClientPrinter.Enabled = !busy;
            if (btnFixHostPrinter != null) btnFixHostPrinter.Enabled = !busy;
            if (btnRestartSpooler != null) btnRestartSpooler.Enabled = !busy;
            if (btnClearLog != null) btnClearLog.Enabled = !busy;
            if (cmbTheme != null) cmbTheme.Enabled = !busy;
            if (btnNavPrinters != null) btnNavPrinters.Enabled = !busy;
            if (btnNavReset != null) btnNavReset.Enabled = !busy;
            lblStatus.Text = statusMessage;
        }

        private async Task RunSingleOperationAsync(string title, string fileName, string arguments)
        {
            if (isBusy) return;
            countdownTimer.Stop();
            string finalMsg = title + " finished.";
            try
            {
                SetBusyState(true, title + "...");
                progressBar.Value = 25;

                AppendLog(string.Format(">>> {0} ({1} {2})\n", title, fileName, arguments), Color.FromArgb(56, 189, 248));
                CommandResult result = await RunCommandAsync(fileName, arguments);
                LogCommandResult(result);

                progressBar.Value = 100;
                finalMsg = string.Format("{0} completed (Exit Code: {1}).", title, result.ExitCode);
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                finalMsg = title + " failed.";
            }
            finally
            {
                SetBusyState(false, finalMsg);
            }
        }

        private async Task ExecuteSelectedWorkflowAsync()
        {
            if (isBusy) return;

            var steps = new List<Tuple<string, string, string>>();
            if (chkWinsock.Checked)
                steps.Add(Tuple.Create("1. Resetting Winsock...", "netsh", "winsock reset"));
            if (chkTcpIp.Checked)
                steps.Add(Tuple.Create("2. Resetting TCP/IP Stack...", "netsh", "int ip reset"));
            if (chkFlushDns.Checked)
                steps.Add(Tuple.Create("3. Flushing DNS Cache...", "ipconfig", "/flushdns"));

            if (steps.Count == 0 && !chkRestart.Checked)
            {
                MessageBox.Show(
                    "Please select at least one operation to run.",
                    "No Operation Selected",
                    MessageBoxButtons.OK,
                    MessageBoxIcon.Information);
                return;
            }

            countdownTimer.Stop();
            string finalMsg = "Network reset operations completed.";
            try
            {
                SetBusyState(true, "Resetting Network Configuration...");
                progressBar.Value = 0;

                AppendLog("=========================================\n", Color.FromArgb(56, 189, 248));
                AppendLog("Resetting Network Configuration...\n", Color.FromArgb(56, 189, 248));
                AppendLog("=========================================\n\n", Color.FromArgb(56, 189, 248));

                for (int i = 0; i < steps.Count; i++)
                {
                    var step = steps[i];
                    lblStatus.Text = step.Item1;
                    AppendLog(step.Item1 + "\n", Color.FromArgb(250, 204, 21));

                    CommandResult res = await RunCommandAsync(step.Item2, step.Item3);
                    LogCommandResult(res);

                    progressBar.Value = (int)(((i + 1) / (double)Math.Max(1, steps.Count)) * 100);
                }

                if (steps.Count == 0) progressBar.Value = 100;

                if (chkRestart.Checked)
                {
                    int delaySeconds = (int)numRestartSeconds.Value;
                    DialogResult confirm = MessageBox.Show(
                        string.Format("Network reset steps finished.\n\nSchedule computer restart in {0} seconds?", delaySeconds),
                        "Confirm System Restart",
                        MessageBoxButtons.YesNo,
                        MessageBoxIcon.Question);

                    if (confirm == DialogResult.Yes)
                    {
                        AppendLog("\n=========================================\n", Color.FromArgb(74, 222, 128));
                        AppendLog(string.Format("Done! Restarting the computer in {0} seconds.\n", delaySeconds), Color.FromArgb(74, 222, 128));
                        AppendLog("=========================================\n", Color.FromArgb(74, 222, 128));

                        string shutdownArgs = string.Format("/r /t {0} /c \"Restarting to complete network reset...\"", delaySeconds);
                        CommandResult shutdownRes = await RunCommandAsync("shutdown", shutdownArgs);
                        LogCommandResult(shutdownRes);

                        if (shutdownRes.ExitCode == 0)
                        {
                            remainingRestartSeconds = delaySeconds;
                            btnAbortRestart.Enabled = true;
                            countdownTimer.Start();
                            finalMsg = string.Format("Restart scheduled! Rebooting in {0} seconds...", remainingRestartSeconds);
                            return;
                        }
                    }
                    else
                    {
                        AppendLog("\n[Info] System restart skipped by user. Please restart manually later.\n", Color.FromArgb(251, 191, 36));
                    }
                }
                else
                {
                    AppendLog("\n=========================================\n", Color.FromArgb(74, 222, 128));
                    AppendLog("All selected network reset commands finished!\n", Color.FromArgb(74, 222, 128));
                    AppendLog("=========================================\n", Color.FromArgb(74, 222, 128));
                }
            }
            catch (Exception ex)
            {
                AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                finalMsg = "Network reset finished with errors.";
            }
            finally
            {
                SetBusyState(false, finalMsg);
            }
        }

        private async Task AbortScheduledRestartAsync()
        {
            if (!btnAbortRestart.Enabled) return;
            btnAbortRestart.Enabled = false;
            countdownTimer.Stop();
            CommandResult res = await RunCommandAsync("shutdown", "/a");
            LogCommandResult(res);
            lblStatus.Text = "Scheduled system restart aborted.";
            AppendLog("[Aborted] Scheduled system restart was cancelled (shutdown /a).\n\n", Color.FromArgb(251, 191, 36));
        }

        private void CountdownTimer_Tick(object sender, EventArgs e)
        {
            remainingRestartSeconds--;
            if (remainingRestartSeconds <= 0)
            {
                countdownTimer.Stop();
                btnAbortRestart.Enabled = false;
                lblStatus.Text = "Restarting computer now...";
            }
            else
            {
                lblStatus.Text = string.Format("Restarting computer in {0} seconds... (Click 'Abort Pending Restart' to cancel)", remainingRestartSeconds);
            }
        }

        private void LogCommandResult(CommandResult res)
        {
            if (!string.IsNullOrWhiteSpace(res.StdOut))
            {
                AppendLog(res.StdOut.TrimEnd() + "\n", Color.FromArgb(226, 232, 240));
            }
            if (!string.IsNullOrWhiteSpace(res.StdErr))
            {
                AppendLog(res.StdErr.TrimEnd() + "\n", Color.FromArgb(248, 113, 113));
            }
            AppendLog(string.Format("[Exit Code: {0}]\n\n", res.ExitCode),
                res.ExitCode == 0 ? Color.FromArgb(74, 222, 128) : Color.FromArgb(248, 113, 113));
        }

        private void AppendLog(string text, Color color)
        {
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
        }

        private static Task<CommandResult> RunCommandAsync(string fileName, string arguments)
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
                        CreateNoWindow = true,
                        StandardOutputEncoding = Encoding.Default
                    };

                    using (Process proc = new Process { StartInfo = psi })
                    {
                        StringBuilder stdout = new StringBuilder();
                        StringBuilder stderr = new StringBuilder();

                        proc.OutputDataReceived += (s, e) => { if (e.Data != null) stdout.AppendLine(e.Data); };
                        proc.ErrorDataReceived += (s, e) => { if (e.Data != null) stderr.AppendLine(e.Data); };

                        proc.Start();
                        proc.BeginOutputReadLine();
                        proc.BeginErrorReadLine();
                        proc.WaitForExit();

                        return new CommandResult
                        {
                            ExitCode = proc.ExitCode,
                            StdOut = stdout.ToString(),
                            StdErr = stderr.ToString()
                        };
                    }
                }
                catch (Exception ex)
                {
                    return new CommandResult
                    {
                        ExitCode = -1,
                        StdOut = string.Empty,
                        StdErr = ex.Message
                    };
                }
            });
        }

        private static Bitmap CreateHeaderBadgeBitmap(int size)
        {
            Bitmap bmp = new Bitmap(size, size);
            using (Graphics g = Graphics.FromImage(bmp))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                RectangleF rect = new RectangleF(2, 2, size - 4, size - 4);
                using (LinearGradientBrush bg = new LinearGradientBrush(
                    rect,
                    Color.FromArgb(14, 116, 144),
                    Color.FromArgb(30, 58, 138),
                    45f))
                {
                    g.FillEllipse(bg, rect);
                }
                using (Pen ring = new Pen(Color.FromArgb(56, 189, 248), 2.5f))
                {
                    g.DrawEllipse(ring, rect);
                }
                float pad = size * 0.23f;
                RectangleF inner = new RectangleF(pad, pad, size - 2 * pad, size - 2 * pad);
                using (Pen grid = new Pen(Color.White, 2.0f))
                {
                    g.DrawEllipse(grid, inner);
                    g.DrawLine(grid, pad, size / 2f, size - pad, size / 2f);
                    g.DrawLine(grid, size / 2f, pad, size / 2f, size - pad);
                }
            }
            return bmp;
        }

        private static Icon CreateRuntimeIcon()
        {
            using (Bitmap bmp = CreateHeaderBadgeBitmap(32))
            {
                return Icon.FromHandle(bmp.GetHicon());
            }
        }

        private sealed class CommandResult
        {
            public int ExitCode { get; set; }
            public string StdOut { get; set; }
            public string StdErr { get; set; }
        }
    }
}
