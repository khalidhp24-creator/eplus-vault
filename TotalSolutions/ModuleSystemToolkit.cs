using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using Microsoft.Win32;

namespace TotalSolutionsSuite
{
    public sealed class ToolkitActionItem
    {
        public int Id;
        public string Category;
        public string Title;
        public string Description;
        public Func<Task> Handler;
        public bool Selectable;
        public bool IsSelected;

        public ToolkitActionItem(int id, string category, string title, string description, Func<Task> handler, bool selectable = true)
        {
            Id = id; Category = category; Title = title; Description = description; Handler = handler; Selectable = selectable;
        }
    }

    public sealed class ModuleSystemToolkit : UserControl
    {
        private readonly ISuiteHost host;
        private readonly List<ToolkitActionItem> allActions = new List<ToolkitActionItem>();
        private readonly List<ToolkitActionItem> selectedQueue = new List<ToolkitActionItem>();
        private readonly List<Button> categoryButtons = new List<Button>();
        private string activeCategory = "All";

        private Panel topBar;
        private FlowLayoutPanel categoryBar;
        private TextBox txtSearch;
        private Panel cardsContainer;
        private Panel queuePanel;
        private Label lblQueueHeader;
        private Label lblQueueSub;
        private ListBox lstJobQueue;
        private Button btnStartSelected;
        private Button btnQueueRun;
        private Button btnQueueUp;
        private Button btnQueueDown;
        private Button btnQueueRemove;
        private Button btnQueueClear;
        private Button btnSelectVisible;
        private Button btnClearSelection;
        private int dragSourceIndex = -1;
        private Point dragStartPoint = Point.Empty;
        private Font queueHandleFont;
        private Font queueNumFont;
        private Font queueTitleFont;
        private Font queueCatFont;

        public ModuleSystemToolkit(ISuiteHost suiteHost)
        {
            host = suiteHost;
            Dock = DockStyle.Fill;
            InitializeActions();
            InitializeUi();
            RenderActionCards();
            this.HandleDestroyed += (s, e) =>
            {
                if (queueHandleFont != null) { queueHandleFont.Dispose(); queueHandleFont = null; }
                if (queueNumFont != null) { queueNumFont.Dispose(); queueNumFont = null; }
                if (queueTitleFont != null) { queueTitleFont.Dispose(); queueTitleFont = null; }
                if (queueCatFont != null) { queueCatFont.Dispose(); queueCatFont = null; }
            };
        }

        private void InitializeActions()
        {
            allActions.Add(new ToolkitActionItem(1, "System & Users", "[1] System Info (OS, Network, Adapters)", "Displays Windows edition/build, uptime, and active IPv4/MAC/DNS network info.", ExecuteSystemInfoAsync, false));
            allActions.Add(new ToolkitActionItem(2, "System & Users", "[2] Add Known Exclusions (Windows Security & Symantec SEP)", "Scans local drives and adds known application folders to Windows Security (Defender) and Symantec Endpoint Protection exclusions.", ExecuteAddKnownExclusionsAsync));
            allActions.Add(new ToolkitActionItem(3, "System & Users", "[3] Create 'backup' Folders on Drives (D: - H:)", "Scans available drives D: through H: and creates D:\\backup\\, E:\\backup\\, etc. if missing.", ExecuteCreateBackupFoldersAsync));
            allActions.Add(new ToolkitActionItem(4, "System & Users", "[4] Disable UAC (User Account Control)", "Sets EnableLUA = 0 in HKLM Policies\\System (requires restart).", () => { host.SetRegDword(Registry.LocalMachine, @"SOFTWARE\Microsoft\Windows\CurrentVersion\Policies\System", "EnableLUA", 0); return Task.FromResult(0); }));
            allActions.Add(new ToolkitActionItem(5, "System & Users", "[5] Disable Windows Update Service", "Stops and disables wuauserv service.", async () => { await host.RunProcessAsync("sc.exe", "stop wuauserv", true); await host.RunProcessAsync("sc.exe", "config wuauserv start= disabled"); }));
            allActions.Add(new ToolkitActionItem(6, "System & Users", "[6] Enable Windows Update Service", "Sets wuauserv startup to Automatic and starts the service.", async () => { await host.RunProcessAsync("sc.exe", "config wuauserv start= auto"); await host.RunProcessAsync("sc.exe", "start wuauserv"); }));

            allActions.Add(new ToolkitActionItem(7, "Power & Sleep", "[7] Disable Hibernation & Set AC Sleep to Never", "Runs powercfg /h off and sets AC standby timeout to 0 (Never).", async () => { await host.RunProcessAsync("powercfg.exe", "/h off"); await host.RunProcessAsync("powercfg.exe", "/change standby-timeout-ac 0"); }));
            allActions.Add(new ToolkitActionItem(8, "Power & Sleep", "[8] High Performance Power Plan + Disable USB Suspend", "Activates High Performance power scheme and disables USB selective suspend (AC & DC).", async () => { await host.RunProcessAsync("powercfg.exe", "/setactive 8c5e7fda-e8bf-4a96-9a85-a6e23a8c635c"); await host.RunProcessAsync("powercfg.exe", "/setacvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"); await host.RunProcessAsync("powercfg.exe", "/setdcvalueindex SCHEME_CURRENT 2a737441-1930-4402-8d77-b2bebba308a3 48e6b7a6-50f5-4782-a5d4-53bb8f07e226 0"); await host.RunProcessAsync("powercfg.exe", "/setactive SCHEME_CURRENT"); }));
            allActions.Add(new ToolkitActionItem(9, "Power & Sleep", "[9] Disable Windows Fast Startup", "Sets HiberbootEnabled = 0 for clean full shutdowns (prevents sharing/printer issues).", () => { host.SetRegDword(Registry.LocalMachine, @"SYSTEM\CurrentControlSet\Control\Session Manager\Power", "HiberbootEnabled", 0); return Task.FromResult(0); }));

            allActions.Add(new ToolkitActionItem(10, "Network & Firewall", "[10] Enable Firewall + Open SQL Ports 1433-1434 (TCP/UDP)", "Enables Windows Firewall on all profiles and opens inbound TCP & UDP ports 1433-1434.", ExecuteFirewallSqlPortsAsync));
            allActions.Add(new ToolkitActionItem(11, "Network & Firewall", "[11] Disable Windows Firewall (All Profiles)", "Turns off Windows Firewall for Domain, Private, and Public profiles.", async () => { await host.RunProcessAsync("netsh.exe", "advfirewall set allprofiles state off"); }));

            allActions.Add(new ToolkitActionItem(12, "Maintenance & Repair", "[12] Clear Temp, Recent & Prefetch Folders", "Safely cleans Windows\\Temp, %TEMP%, Recent items, and Prefetch.", ExecuteClearTempAsync));
            allActions.Add(new ToolkitActionItem(13, "Maintenance & Repair", "[13] Make System Restore Point Now", "Enables System Protection on C: and creates a timestamped restore point.", async () => { await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -Command \"Enable-ComputerRestore -Drive 'C:\\'; Checkpoint-Computer -Description 'TotalSolutions_RestorePoint' -RestorePointType MODIFY_SETTINGS\""); }));
            allActions.Add(new ToolkitActionItem(14, "Maintenance & Repair", "[14] SFC Scan (sfc /scannow)", "Scans and repairs corrupted Windows system files.", async () => { await host.RunProcessAsync("sfc.exe", "/scannow"); }));
            allActions.Add(new ToolkitActionItem(15, "Maintenance & Repair", "[15] DISM Scan (/RestoreHealth)", "Repairs Windows image component store via DISM.", async () => { await host.RunProcessAsync("dism.exe", "/Online /Cleanup-Image /RestoreHealth"); }));

            allActions.Add(new ToolkitActionItem(16, "Region & Language", "[16] Set Regional Settings (dd/MM/yyyy, en-US)", "Configures HKCU International short date (dd/MM/yyyy), time (hh:mm:ss tt), and en-US digits.", ExecuteRegionSettingsAsync));
            allActions.Add(new ToolkitActionItem(17, "Region & Language", "[17] Set Keyboard Layout to EN (US) & AR (Egypt)", "Resets HKCU\\Keyboard Layout\\Preload to 1=00000409 (EN-US) and 2=00000c01 (AR-EG).", ExecuteSetKeyboardAsync));

            allActions.Add(new ToolkitActionItem(18, "Maintenance & Repair", "[18] Enable / Restore Microsoft Store (Win 10 & 11)", "Unblocks Store policies, starts required AppX/Store services, re-registers Microsoft Store, and triggers wsreset -i if missing.", ExecuteEnableMicrosoftStoreAsync));
            allActions.Add(new ToolkitActionItem(19, "Maintenance & Repair", "[19] Enable / Restore Microsoft Defender & Security UI (Win 10 & 11)", "Clears Defender disable policies, restores Windows-Defender feature & services, enables Real-Time Protection, and repairs Windows Security (SecHealthUI).", ExecuteEnableMicrosoftDefenderAsync));
            allActions.Add(new ToolkitActionItem(20, "System & Users", "[20] Create Windows Local User", "Creates a new local Windows user account with optional Administrators group membership and Password Never Expires.", ExecuteCreateWindowsUserAsync, false));
            allActions.Add(new ToolkitActionItem(21, "Network & Firewall", "[21] Reset Radmin VPN ID", "Stops Radmin VPN, backs up and clears RID/IPv4/IPv6 under HKLM\\SOFTWARE\\WOW6432Node\\Famatech\\RadminVPN\\1.0, and restarts the service to generate a new ID.", ExecuteResetRadminVpnIdAsync, false));
        }

        private void InitializeUi()
        {
            // Top filter + batch Start + search bar (2 clean rows so categories never clip)
            topBar = new Panel { Dock = DockStyle.Top, Height = 78, Padding = new Padding(12, 6, 12, 6) };

            categoryBar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 34, WrapContents = false, Padding = new Padding(0, 2, 0, 0) };
            string[] cats = new[] { "All", "System & Users", "Power & Sleep", "Network & Firewall", "Maintenance & Repair", "Region & Language" };
            foreach (string cat in cats)
            {
                Button b = new Button
                {
                    Text = cat,
                    AutoSize = true,
                    Height = 28,
                    Padding = new Padding(8, 0, 8, 0),
                    Margin = new Padding(3, 0, 3, 0),
                    FlatStyle = FlatStyle.Flat,
                    Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold),
                    Cursor = Cursors.Hand,
                    Tag = cat
                };
                b.Click += (s, e) => { activeCategory = (string)((Button)s).Tag; StyleCategoryButtons(host.CurrentTheme); RenderActionCards(); };
                categoryButtons.Add(b);
                categoryBar.Controls.Add(b);
            }

            Panel searchBox = new Panel { Dock = DockStyle.Top, Height = 34, Padding = new Padding(0, 4, 0, 0) };
            btnStartSelected = new Button { Text = "\u25B6 Start Selected (0)", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), ForeColor = Color.White, Location = new Point(0, 4), Size = new Size(165, 28), Cursor = Cursors.Hand };
            btnStartSelected.FlatAppearance.BorderSize = 0;
            btnStartSelected.Click += async (s, e) => await RunQueueAsync();

            btnSelectVisible = new Button { Text = "Select Visible", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.25f), Location = new Point(172, 4), Size = new Size(96, 28), Cursor = Cursors.Hand };
            btnSelectVisible.Click += (s, e) =>
            {
                if (host.IsBusy) return;
                foreach (ToolkitActionItem a in GetFilteredActions())
                {
                    if (!a.Selectable) continue;
                    a.IsSelected = true;
                    if (!selectedQueue.Contains(a)) selectedQueue.Add(a);
                }
                RenderActionCards(); RefreshJobQueueUi();
            };
            btnClearSelection = new Button { Text = "Clear", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.25f), Location = new Point(274, 4), Size = new Size(64, 28), Cursor = Cursors.Hand };
            btnClearSelection.Click += (s, e) =>
            {
                if (host.IsBusy) return;
                foreach (ToolkitActionItem a in allActions) a.IsSelected = false;
                selectedQueue.Clear();
                RenderActionCards(); RefreshJobQueueUi();
            };
            Label lblFind = new Label { Text = "Filter:", Font = new Font("Segoe UI Semibold", 8.5f, FontStyle.Bold), Location = new Point(352, 9), AutoSize = true };
            txtSearch = new TextBox { Location = new Point(400, 6), Size = new Size(235, 24), BorderStyle = BorderStyle.FixedSingle, Font = new Font("Segoe UI", 9.0f) };
            txtSearch.TextChanged += (s, e) => RenderActionCards();
            searchBox.Controls.Add(btnStartSelected);
            searchBox.Controls.Add(btnSelectVisible);
            searchBox.Controls.Add(btnClearSelection);
            searchBox.Controls.Add(lblFind);
            searchBox.Controls.Add(txtSearch);

            topBar.Controls.Add(searchBox);
            topBar.Controls.Add(categoryBar);

            // Right-Side Drag-and-Drop Execution Queue Panel
            queuePanel = new Panel { Dock = DockStyle.Right, Width = 320, Padding = new Padding(12, 8, 12, 10) };

            Panel qHeader = new Panel { Dock = DockStyle.Top, Height = 76 };
            lblQueueHeader = new Label { Text = "Execution Queue (0)", Font = new Font("Segoe UI Semibold", 10.25f, FontStyle.Bold), Location = new Point(0, 0), Size = new Size(292, 20) };
            lblQueueSub = new Label { Text = "Drag & drop jobs below to set execution order", Font = new Font("Segoe UI", 8.0f, FontStyle.Italic), Location = new Point(0, 20), Size = new Size(292, 16) };

            Panel qTools = new Panel { Location = new Point(0, 40), Size = new Size(294, 28) };
            btnQueueUp = new Button { Text = "▲ Up", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.0f, FontStyle.Bold), Location = new Point(0, 1), Size = new Size(66, 25), Cursor = Cursors.Hand };
            btnQueueUp.Click += (s, e) => MoveQueueItem(-1);
            btnQueueDown = new Button { Text = "▼ Down", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.0f, FontStyle.Bold), Location = new Point(71, 1), Size = new Size(72, 25), Cursor = Cursors.Hand };
            btnQueueDown.Click += (s, e) => MoveQueueItem(1);
            btnQueueRemove = new Button { Text = "✕ Remove", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI Semibold", 8.0f, FontStyle.Bold), Location = new Point(148, 1), Size = new Size(80, 25), Cursor = Cursors.Hand };
            btnQueueRemove.Click += (s, e) => RemoveQueueItem();
            btnQueueClear = new Button { Text = "Clear", FlatStyle = FlatStyle.Flat, Font = new Font("Segoe UI", 8.0f), Location = new Point(233, 1), Size = new Size(58, 25), Cursor = Cursors.Hand };
            btnQueueClear.Click += (s, e) => { if (host.IsBusy) return; foreach (ToolkitActionItem a in allActions) a.IsSelected = false; selectedQueue.Clear(); RenderActionCards(); RefreshJobQueueUi(); };
            qTools.Controls.Add(btnQueueUp); qTools.Controls.Add(btnQueueDown); qTools.Controls.Add(btnQueueRemove); qTools.Controls.Add(btnQueueClear);
            qHeader.Controls.Add(lblQueueHeader);
            qHeader.Controls.Add(lblQueueSub);
            qHeader.Controls.Add(qTools);

            lstJobQueue = new ListBox
            {
                Dock = DockStyle.Fill,
                BorderStyle = BorderStyle.FixedSingle,
                DrawMode = DrawMode.OwnerDrawFixed,
                ItemHeight = 42,
                AllowDrop = true,
                IntegralHeight = false
            };
            lstJobQueue.DrawItem += LstJobQueue_DrawItem;
            lstJobQueue.MouseDown += (s, e) => { if (!host.IsBusy && e.Button == MouseButtons.Left) { dragSourceIndex = lstJobQueue.IndexFromPoint(e.Location); dragStartPoint = e.Location; } };
            lstJobQueue.MouseMove += (s, e) =>
            {
                if (!host.IsBusy && e.Button == MouseButtons.Left && dragSourceIndex >= 0 && dragSourceIndex < selectedQueue.Count)
                {
                    if (Math.Abs(e.X - dragStartPoint.X) > 4 || Math.Abs(e.Y - dragStartPoint.Y) > 4)
                    {
                        lstJobQueue.DoDragDrop(selectedQueue[dragSourceIndex], DragDropEffects.Move);
                        dragSourceIndex = -1;
                    }
                }
            };
            lstJobQueue.DragOver += (s, e) =>
            {
                if (host.IsBusy || !e.Data.GetDataPresent(typeof(ToolkitActionItem)))
                {
                    e.Effect = DragDropEffects.None;
                    return;
                }
                e.Effect = DragDropEffects.Move;
                int idx = lstJobQueue.IndexFromPoint(lstJobQueue.PointToClient(new Point(e.X, e.Y)));
                if (idx >= 0 && idx < lstJobQueue.Items.Count) lstJobQueue.SelectedIndex = idx;
            };
            lstJobQueue.DragDrop += (s, e) =>
            {
                if (host.IsBusy) return;
                ToolkitActionItem dropped = e.Data.GetData(typeof(ToolkitActionItem)) as ToolkitActionItem;
                if (dropped == null) return;
                int target = lstJobQueue.IndexFromPoint(lstJobQueue.PointToClient(new Point(e.X, e.Y)));
                if (target < 0 || target >= selectedQueue.Count) target = selectedQueue.Count - 1;
                int old = selectedQueue.IndexOf(dropped);
                if (old < 0 || old == target) return;
                selectedQueue.RemoveAt(old);
                selectedQueue.Insert(target, dropped);
                RefreshJobQueueUi(target);
            };

            Panel qFooter = new Panel { Dock = DockStyle.Bottom, Height = 44, Padding = new Padding(0, 8, 0, 0) };
            btnQueueRun = new Button
            {
                Text = "\u25B6 Start Queue (0)",
                Font = new Font("Segoe UI Semibold", 9.25f, FontStyle.Bold),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Dock = DockStyle.Fill,
                Cursor = Cursors.Hand
            };
            btnQueueRun.FlatAppearance.BorderSize = 0;
            btnQueueRun.Click += async (s, e) => await RunQueueAsync();
            qFooter.Controls.Add(btnQueueRun);

            queuePanel.Controls.Add(lstJobQueue);
            queuePanel.Controls.Add(qFooter);
            queuePanel.Controls.Add(qHeader);

            // Center scrollable cards
            cardsContainer = new Panel { Dock = DockStyle.Fill, AutoScroll = true, Padding = new Padding(12) };
            cardsContainer.Resize += (s, e) => LayoutCards();

            Controls.Add(cardsContainer);
            Controls.Add(queuePanel);
            Controls.Add(topBar);
        }

        private void StyleCategoryButtons(ThemePalette t)
        {
            foreach (Button b in categoryButtons)
            {
                bool active = string.Equals((string)b.Tag, activeCategory, StringComparison.OrdinalIgnoreCase);
                b.BackColor = active ? t.Btn1 : t.Bg;
                b.ForeColor = active ? Color.White : t.SubText;
                b.FlatAppearance.BorderColor = active ? t.Btn1 : t.Border;
            }
        }

        public void SetControlsEnabled(bool enabled)
        {
            if (btnStartSelected != null) btnStartSelected.Enabled = enabled;
            if (btnSelectVisible != null) btnSelectVisible.Enabled = enabled;
            if (btnClearSelection != null) btnClearSelection.Enabled = enabled;
            if (txtSearch != null) txtSearch.Enabled = enabled;
            if (btnQueueUp != null) btnQueueUp.Enabled = enabled;
            if (btnQueueDown != null) btnQueueDown.Enabled = enabled;
            if (btnQueueRemove != null) btnQueueRemove.Enabled = enabled;
            if (btnQueueClear != null) btnQueueClear.Enabled = enabled;
            if (btnQueueRun != null) btnQueueRun.Enabled = enabled;
            if (lstJobQueue != null) lstJobQueue.Enabled = enabled;
            foreach (Button b in categoryButtons) if (b != null) b.Enabled = enabled;
            if (cardsContainer != null)
            {
                foreach (Control c in cardsContainer.Controls) c.Enabled = enabled;
            }
        }

        public void ApplyTheme(ThemePalette t)
        {
            BackColor = t.Bg;
            topBar.BackColor = t.Card;
            cardsContainer.BackColor = t.Bg;
            queuePanel.BackColor = t.Card;
            lblQueueHeader.ForeColor = t.Text;
            lblQueueSub.ForeColor = t.SubText;
            txtSearch.BackColor = t.Input; txtSearch.ForeColor = t.Text;
            lstJobQueue.BackColor = t.Input; lstJobQueue.ForeColor = t.Text;
            btnStartSelected.BackColor = t.Danger;
            btnQueueRun.BackColor = t.Danger;

            foreach (Control c in topBar.Controls)
            {
                foreach (Control child in c.Controls)
                    if (child is Label) child.ForeColor = t.SubText;
            }

            foreach (Button b in new[] { btnSelectVisible, btnClearSelection, btnQueueUp, btnQueueDown, btnQueueClear })
            {
                b.BackColor = t.Bg; b.ForeColor = t.Text; b.FlatAppearance.BorderColor = t.Border;
            }
            btnQueueRemove.BackColor = t.Bg; btnQueueRemove.ForeColor = t.Danger; btnQueueRemove.FlatAppearance.BorderColor = t.Danger;

            StyleCategoryButtons(t);
            RenderActionCards();
            lstJobQueue.Invalidate();
        }

        private List<ToolkitActionItem> GetFilteredActions()
        {
            string q = txtSearch != null ? txtSearch.Text.Trim().ToLowerInvariant() : "";
            return allActions.Where(a =>
                (activeCategory == "All" || string.Equals(a.Category, activeCategory, StringComparison.OrdinalIgnoreCase)) &&
                (string.IsNullOrEmpty(q) || a.Title.ToLowerInvariant().Contains(q) || a.Description.ToLowerInvariant().Contains(q))
            ).ToList();
        }

        private void RenderActionCards()
        {
            ThemePalette t = host.CurrentTheme;
            cardsContainer.SuspendLayout();
            while (cardsContainer.Controls.Count > 0)
            {
                Control old = cardsContainer.Controls[0];
                cardsContainer.Controls.RemoveAt(0);
                old.Dispose();
            }
            foreach (ToolkitActionItem item in GetFilteredActions())
            {
                Panel card = new Panel { Size = new Size(760, 68), BackColor = item.IsSelected ? t.CardSelected : t.Card, BorderStyle = BorderStyle.FixedSingle };
                card.Controls.Add(new Panel { Dock = DockStyle.Left, Width = 5, BackColor = t.Btn1 });

                CheckBox chk = new CheckBox { Checked = item.IsSelected, Location = new Point(14, 24), Size = new Size(18, 18), Cursor = Cursors.Hand };
                chk.CheckedChanged += (s, e) =>
                {
                    item.IsSelected = chk.Checked;
                    card.BackColor = item.IsSelected ? t.CardSelected : t.Card;
                    if (item.IsSelected) { if (!selectedQueue.Contains(item)) selectedQueue.Add(item); }
                    else selectedQueue.Remove(item);
                    RefreshJobQueueUi();
                };

                Label lblT = new Label { Text = item.Title, Font = new Font("Segoe UI Semibold", 9.75f, FontStyle.Bold), ForeColor = t.Text, Location = new Point(38, 10), Size = new Size(610, 20), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Cursor = Cursors.Hand };
                Label lblD = new Label { Text = item.Description, Font = new Font("Segoe UI", 8.5f), ForeColor = t.SubText, Location = new Point(38, 34), Size = new Size(610, 20), AutoEllipsis = true, Anchor = AnchorStyles.Top | AnchorStyles.Left | AnchorStyles.Right, Cursor = Cursors.Hand };
                lblT.Click += (s, e) => { if (item.Selectable) chk.Checked = !chk.Checked; };
                lblD.Click += (s, e) => { if (item.Selectable) chk.Checked = !chk.Checked; };

                Button btnRun = new Button { Text = "Run", Font = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold), BackColor = t.Btn2, ForeColor = Color.White, FlatStyle = FlatStyle.Flat, Size = new Size(82, 32), Location = new Point(664, 17), Anchor = AnchorStyles.Top | AnchorStyles.Right, Cursor = Cursors.Hand };
                btnRun.FlatAppearance.BorderSize = 0;
                btnRun.Click += async (s, e) => await RunSingleAsync(item);

                card.Controls.Add(btnRun); card.Controls.Add(lblD); card.Controls.Add(lblT);
                if (item.Selectable) card.Controls.Add(chk);
                cardsContainer.Controls.Add(card);
            }
            LayoutCards();
            cardsContainer.ResumeLayout();
        }

        private void LayoutCards()
        {
            if (cardsContainer.Controls.Count == 0) return;
            int w = Math.Max(420, cardsContainer.ClientSize.Width - 32);
            int sy = cardsContainer.AutoScrollPosition.Y;
            for (int i = 0; i < cardsContainer.Controls.Count; i++)
                cardsContainer.Controls[i].Bounds = new Rectangle(12, 8 + sy + i * 74, w, 68);
        }

        private void RefreshJobQueueUi(int selectIndex = -1)
        {
            lstJobQueue.BeginUpdate();
            lstJobQueue.Items.Clear();
            foreach (ToolkitActionItem item in selectedQueue) lstJobQueue.Items.Add(item);
            if (selectIndex >= 0 && selectIndex < lstJobQueue.Items.Count) lstJobQueue.SelectedIndex = selectIndex;
            lstJobQueue.EndUpdate();
            lblQueueHeader.Text = string.Format("Execution Queue ({0})", selectedQueue.Count);
            if (btnStartSelected != null) btnStartSelected.Text = string.Format("\u25B6 Start Selected ({0})", selectedQueue.Count);
            btnQueueRun.Text = string.Format("\u25B6 Start Queue ({0})", selectedQueue.Count);
        }

        private void MoveQueueItem(int delta)
        {
            if (host.IsBusy) return;
            int idx = lstJobQueue.SelectedIndex;
            int target = idx + delta;
            if (idx < 0 || target < 0 || target >= selectedQueue.Count) return;
            ToolkitActionItem item = selectedQueue[idx];
            selectedQueue.RemoveAt(idx);
            selectedQueue.Insert(target, item);
            RefreshJobQueueUi(target);
        }

        private void RemoveQueueItem()
        {
            if (host.IsBusy) return;
            int idx = lstJobQueue.SelectedIndex;
            if (idx < 0) return;
            selectedQueue[idx].IsSelected = false;
            selectedQueue.RemoveAt(idx);
            RenderActionCards();
            RefreshJobQueueUi(Math.Min(idx, selectedQueue.Count - 1));
        }

        private void LstJobQueue_DrawItem(object sender, DrawItemEventArgs e)
        {
            if (e.Index < 0 || e.Index >= selectedQueue.Count) return;
            if (queueHandleFont == null) queueHandleFont = new Font("Segoe UI", 10f, FontStyle.Bold);
            if (queueNumFont == null) queueNumFont = new Font("Segoe UI Semibold", 8.75f, FontStyle.Bold);
            if (queueTitleFont == null) queueTitleFont = new Font("Segoe UI Semibold", 8.25f, FontStyle.Bold);
            if (queueCatFont == null) queueCatFont = new Font("Segoe UI", 7.5f);
            ThemePalette t = host.CurrentTheme;
            ToolkitActionItem item = selectedQueue[e.Index];
            bool sel = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush bg = new SolidBrush(sel ? t.CardSelected : t.Card)) e.Graphics.FillRectangle(bg, e.Bounds);
            using (SolidBrush bar = new SolidBrush(t.Btn1)) e.Graphics.FillRectangle(bar, e.Bounds.X + 2, e.Bounds.Y + 3, 4, e.Bounds.Height - 6);
            TextRenderer.DrawText(e.Graphics, "\u2261", queueHandleFont, new Rectangle(e.Bounds.X + 10, e.Bounds.Y + 10, 18, 22), t.SubText);
            TextRenderer.DrawText(e.Graphics, string.Format("{0}.", e.Index + 1), queueNumFont, new Rectangle(e.Bounds.X + 28, e.Bounds.Y + 5, 24, 18), t.Btn1);
            TextRenderer.DrawText(e.Graphics, item.Title, queueTitleFont, new Rectangle(e.Bounds.X + 48, e.Bounds.Y + 4, e.Bounds.Width - 54, 18), t.Text, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            TextRenderer.DrawText(e.Graphics, item.Category, queueCatFont, new Rectangle(e.Bounds.X + 48, e.Bounds.Y + 22, e.Bounds.Width - 54, 16), t.SubText, TextFormatFlags.EndEllipsis | TextFormatFlags.SingleLine);
            using (Pen p = new Pen(t.Border)) e.Graphics.DrawLine(p, e.Bounds.X, e.Bounds.Bottom - 1, e.Bounds.Right, e.Bounds.Bottom - 1);
        }

        private async Task RunSingleAsync(ToolkitActionItem item)
        {
            if (host.IsBusy) return;
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, true);
                host.SetStatus("Running: " + item.Title);
                host.AppendLog("\n=== " + item.Title + " ===\n", Color.FromArgb(125, 211, 252));
                await item.Handler();
                host.SetStatus("Completed: " + item.Title);
            }
            catch (Exception ex) { host.AppendLog("[Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113)); }
            finally { host.SetProgress(100, false); host.FinishRunLog("SystemTool_" + item.Id); host.IsBusy = false; }
        }

        private async Task RunQueueAsync()
        {
            if (host.IsBusy) return;
            List<ToolkitActionItem> snapshot = selectedQueue.Where(a => a.IsSelected && a.Selectable).ToList();
            if (snapshot.Count == 0)
            {
                MessageBox.Show("Please check one or more cards to add them to the Execution Queue before starting.", "No Tasks Selected", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                host.IsBusy = true; host.BeginRunLog(); host.SetProgress(0, false);
                host.AppendLog(string.Format("\n=== Running Execution Queue ({0} job(s)) ===\n", snapshot.Count), Color.FromArgb(125, 211, 252));
                for (int i = 0; i < snapshot.Count; i++)
                {
                    ToolkitActionItem item = snapshot[i];
                    host.SetStatus(string.Format("Queue ({0}/{1}): {2}", i + 1, snapshot.Count, item.Title));
                    host.AppendLog(string.Format("\n--- ({0}/{1}) {2} ---\n", i + 1, snapshot.Count, item.Title), Color.FromArgb(125, 211, 252));
                    await item.Handler();
                    host.SetProgress((int)(((i + 1) / (double)snapshot.Count) * 100), false);
                }
                host.SetStatus("Execution Queue completed.");
            }
            catch (Exception ex) { host.AppendLog("[Queue Error] " + ex.Message + "\n", Color.FromArgb(248, 113, 113)); }
            finally { host.SetProgress(100, false); host.FinishRunLog("SystemQueue"); host.IsBusy = false; }
        }

        // --- Action Implementations ---
        private Task ExecuteSystemInfoAsync()
        {
            host.AppendLog("Machine Name : " + Environment.MachineName + "\n", Color.White);
            host.AppendLog("User Name    : " + Environment.UserName + "\n", Color.White);
            host.AppendLog("OS Version   : " + Environment.OSVersion + (Environment.Is64BitOperatingSystem ? " (64-bit)" : " (32-bit)") + "\n", Color.White);
            foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
            {
                if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
                foreach (UnicastIPAddressInformation ip in ni.GetIPProperties().UnicastAddresses)
                    if (ip.Address.AddressFamily == AddressFamily.InterNetwork)
                        host.AppendLog(string.Format("Adapter      : {0} -> {1}\n", ni.Name, ip.Address), Color.FromArgb(134, 239, 172));
            }
            return Task.FromResult(0);
        }

        private async Task ExecuteAddKnownExclusionsAsync()
        {
            string[] targetNames = new[] { "B.Connect", "Bconnect", "B-connect" };
            List<string> paths = new List<string>();
            string downloads = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "Downloads");
            if (Directory.Exists(downloads)) paths.Add(downloads);

            string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
            string pfx86 = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86);
            foreach (string name in targetNames)
            {
                string c86 = Path.Combine(pfx86, name);
                if (!string.IsNullOrEmpty(pfx86) && Directory.Exists(c86)) paths.Add(c86);
                string cpf = Path.Combine(pf, name);
                if (!string.IsNullOrEmpty(pf) && Directory.Exists(cpf)) paths.Add(cpf);
            }
            foreach (DriveInfo d in DriveInfo.GetDrives())
            {
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    foreach (string name in targetNames)
                    {
                        string candidate = Path.Combine(d.RootDirectory.FullName, name);
                        if (Directory.Exists(candidate)) paths.Add(candidate);
                    }
                }
                catch { }
            }
            paths = paths.Distinct(StringComparer.OrdinalIgnoreCase).ToList();

            host.AppendLog(string.Format("Applying {0} known exclusion path(s) to Windows Security (Microsoft Defender)...\n", paths.Count), Color.FromArgb(125, 211, 252));
            int defFailures = 0;
            foreach (string p in paths)
            {
                string psCmd = string.Format("Add-MpPreference -ExclusionPath '{0}' -ErrorAction Stop", p.Replace("'", "''"));
                string encoded = Convert.ToBase64String(Encoding.Unicode.GetBytes(psCmd));
                int code = await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + encoded, true);
                if (code != 0) defFailures++;
            }
            if (defFailures == 0)
                host.AppendLog("[OK] Windows Security exclusions updated.\n", Color.FromArgb(134, 239, 172));
            else
                host.AppendLog(string.Format("[Warning] {0} of {1} Windows Security exclusions could not be added (ensure Administrator / Defender active).\n", defFailures, paths.Count), Color.FromArgb(253, 224, 71));

            // Symantec Endpoint Protection (SEP) local directory exclusions
            string[] sepRoots = new[]
            {
                @"SOFTWARE\Symantec\Symantec Endpoint Protection\AV\Exclusions\ScanningEngines\Directory\Admin",
                @"SOFTWARE\WOW6432Node\Symantec\Symantec Endpoint Protection\AV\Exclusions\ScanningEngines\Directory\Admin"
            };
            bool sepFound = false;
            bool sepBlocked = false;
            foreach (string rootPath in sepRoots)
            {
                try
                {
                    using (RegistryKey baseKey = Registry.LocalMachine.OpenSubKey(rootPath, true))
                    {
                        if (baseKey == null) continue;
                        sepFound = true;
                        int idx = 1;
                        foreach (string p in paths)
                        {
                            using (RegistryKey sub = baseKey.CreateSubKey("KnownExclusion_" + idx++))
                            {
                                if (sub != null)
                                {
                                    sub.SetValue("DirectoryName", p, RegistryValueKind.String);
                                    sub.SetValue("SubFolders", 1, RegistryValueKind.DWord);
                                    sub.SetValue("Type", 0, RegistryValueKind.DWord);
                                }
                            }
                        }
                    }
                }
                catch (UnauthorizedAccessException) { sepFound = true; sepBlocked = true; }
                catch { }
            }

            if (sepFound && !sepBlocked)
                host.AppendLog("[OK] Symantec Endpoint Protection (SEP) local exclusions updated.\n", Color.FromArgb(134, 239, 172));
            else if (sepBlocked)
                host.AppendLog("[Symantec SEP Notice] Symantec Tamper Protection blocked registry write. Temporarily pause SEP Tamper Protection or add exclusions in SEPM.\n", Color.FromArgb(253, 224, 71));
            else
                host.AppendLog("Symantec Endpoint Protection not detected on this PC (Windows Security exclusions applied).\n", Color.FromArgb(182, 193, 209));
        }

        private Task ExecuteCreateBackupFoldersAsync()
        {
            foreach (char letter in new[] { 'D', 'E', 'F', 'G', 'H' })
            {
                string root = letter + ":\\";
                if (Directory.Exists(root))
                {
                    string target = Path.Combine(root, "backup");
                    if (!Directory.Exists(target)) { Directory.CreateDirectory(target); host.AppendLog("Created: " + target + "\n", Color.FromArgb(134, 239, 172)); }
                    else host.AppendLog("Exists : " + target + "\n", Color.FromArgb(182, 193, 209));
                }
            }
            return Task.FromResult(0);
        }

        private async Task ExecuteFirewallSqlPortsAsync()
        {
            await host.RunProcessAsync("netsh.exe", "advfirewall set allprofiles state on");
            await host.RunProcessAsync("netsh.exe", "advfirewall firewall add rule name=\"SQL Server TCP 1433-1434\" dir=in action=allow protocol=TCP localport=1433-1434");
            await host.RunProcessAsync("netsh.exe", "advfirewall firewall add rule name=\"SQL Server UDP 1433-1434\" dir=in action=allow protocol=UDP localport=1433-1434");
        }

        private Task ExecuteClearTempAsync()
        {
            string winDir = Environment.GetFolderPath(Environment.SpecialFolder.Windows);
            string[] dirs = new[]
            {
                Path.GetTempPath().TrimEnd('\\'),
                Path.Combine(winDir, "Temp"),
                Environment.GetFolderPath(Environment.SpecialFolder.Recent),
                Path.Combine(winDir, "Prefetch")
            };
            foreach (string d in dirs)
            {
                if (string.IsNullOrEmpty(d) || !Directory.Exists(d)) continue;
                int fileCount = 0;
                int dirCount = 0;
                try
                {
                    foreach (string f in Directory.GetFiles(d)) { try { File.Delete(f); fileCount++; } catch { } }
                    foreach (string sub in Directory.GetDirectories(d)) { try { Directory.Delete(sub, true); dirCount++; } catch { } }
                }
                catch { }
                host.AppendLog(string.Format("Cleaned {0} file(s), {1} subfolder(s) in {2}\n", fileCount, dirCount, d), Color.FromArgb(134, 239, 172));
            }
            return Task.FromResult(0);
        }

        private Task ExecuteRegionSettingsAsync()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Control Panel\International"))
            {
                if (key != null)
                {
                    key.SetValue("sShortDate", "dd/MM/yyyy");
                    key.SetValue("sTimeFormat", "hh:mm:ss tt");
                    key.SetValue("LocaleName", "en-US");
                }
            }
            host.AppendLog("Regional settings updated (dd/MM/yyyy, hh:mm:ss tt, en-US).\n", Color.FromArgb(134, 239, 172));
            return Task.FromResult(0);
        }

        private Task ExecuteSetKeyboardAsync()
        {
            using (RegistryKey key = Registry.CurrentUser.CreateSubKey(@"Keyboard Layout\Preload"))
            {
                if (key != null)
                {
                    foreach (string name in key.GetValueNames()) key.DeleteValue(name, false);
                    key.SetValue("1", "00000409");
                    key.SetValue("2", "00000c01");
                }
            }
            host.AppendLog("Keyboard layout set to EN-US (1) and AR-EG (2).\n", Color.FromArgb(134, 239, 172));
            return Task.FromResult(0);
        }

        private static string EncodePsCommand(string script)
        {
            return Convert.ToBase64String(Encoding.Unicode.GetBytes(script ?? ""));
        }

        private void DeleteRegValueIfExists(RegistryKey root, string subKeyPath, string valueName)
        {
            try
            {
                using (RegistryKey key = root.OpenSubKey(subKeyPath, true))
                {
                    if (key != null && key.GetValue(valueName) != null)
                    {
                        key.DeleteValue(valueName, false);
                        host.AppendLog(string.Format("Removed policy block: {0}\\{1}\n", subKeyPath, valueName), Color.FromArgb(134, 239, 172));
                    }
                }
            }
            catch (Exception ex)
            {
                host.AppendLog(string.Format("[Reg Notice] Could not remove {0}\\{1}: {2}\n", subKeyPath, valueName, ex.Message), Color.FromArgb(253, 224, 71));
            }
        }

        private static bool IsDefenderBinaryPresent()
        {
            try
            {
                string pf = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
                if (!string.IsNullOrEmpty(pf) && File.Exists(Path.Combine(pf, @"Windows Defender\MsMpEng.exe")))
                    return true;
                string pd = Environment.GetFolderPath(Environment.SpecialFolder.CommonApplicationData);
                string platformRoot = !string.IsNullOrEmpty(pd) ? Path.Combine(pd, @"Microsoft\Windows Defender\Platform") : "";
                if (!string.IsNullOrEmpty(platformRoot) && Directory.Exists(platformRoot))
                {
                    foreach (string dir in Directory.GetDirectories(platformRoot))
                    {
                        if (File.Exists(Path.Combine(dir, "MsMpEng.exe")))
                            return true;
                    }
                }
            }
            catch { }
            return false;
        }

        private async Task ExecuteEnableMicrosoftStoreAsync()
        {
            host.AppendLog("Unblocking Microsoft Store policies...\n", Color.FromArgb(125, 211, 252));
            string storePolicy = @"SOFTWARE\Policies\Microsoft\WindowsStore";
            foreach (RegistryKey root in new[] { Registry.LocalMachine, Registry.CurrentUser })
            {
                DeleteRegValueIfExists(root, storePolicy, "RemoveWindowsStore");
                DeleteRegValueIfExists(root, storePolicy, "DisableStoreApps");
            }

            host.AppendLog("Ensuring AppX and Microsoft Store services are enabled and running...\n", Color.FromArgb(125, 211, 252));
            string[] demandServices = new[] { "InstallService", "ClipSVC", "AppXSvc", "LicenseManager", "BITS" };
            foreach (string svc in demandServices)
            {
                await host.RunProcessAsync("sc.exe", "config " + svc + " start= demand", true);
                await host.RunProcessAsync("sc.exe", "start " + svc, true);
            }
            await host.RunProcessAsync("sc.exe", "config wuauserv start= auto", true);
            await host.RunProcessAsync("sc.exe", "start wuauserv", true);

            string psStore =
                "$ErrorActionPreference = 'Continue'; " +
                "$pkg = Get-AppxPackage -AllUsers Microsoft.WindowsStore -ErrorAction SilentlyContinue; " +
                "if ($pkg) { " +
                "  Write-Output 'Found existing Microsoft.WindowsStore package files. Re-registering manifests...'; " +
                "  Get-AppxPackage -AllUsers Microsoft.WindowsStore | ForEach-Object { " +
                "    $m = Join-Path $_.InstallLocation 'AppXManifest.xml'; " +
                "    if (Test-Path $m) { Add-AppxPackage -DisableDevelopmentMode -Register $m -ErrorAction SilentlyContinue } " +
                "  }; " +
                "  Get-AppxPackage -AllUsers Microsoft.StorePurchaseApp | ForEach-Object { " +
                "    $m = Join-Path $_.InstallLocation 'AppXManifest.xml'; " +
                "    if (Test-Path $m) { Add-AppxPackage -DisableDevelopmentMode -Register $m -ErrorAction SilentlyContinue } " +
                "  }; " +
                "} " +
                "$pkgAfter = Get-AppxPackage Microsoft.WindowsStore -ErrorAction SilentlyContinue; " +
                "if (-not $pkgAfter) { " +
                "  $ws = Join-Path $env:WINDIR 'System32\\wsreset.exe'; " +
                "  if (Test-Path $ws) { " +
                "    Write-Output 'Microsoft Store package not registered for current user. Triggering wsreset.exe -i (downloads from Microsoft servers; internet required)...'; " +
                "    Start-Process -FilePath $ws -ArgumentList '-i' -ErrorAction SilentlyContinue; " +
                "    $deadline = (Get-Date).AddSeconds(30); " +
                "    while ((Get-Date) -lt $deadline) { " +
                "      Start-Sleep -Seconds 3; " +
                "      $pkgAfter = Get-AppxPackage Microsoft.WindowsStore -ErrorAction SilentlyContinue; " +
                "      if ($pkgAfter) { break } " +
                "    } " +
                "    if ($pkgAfter) { Write-Output ('Microsoft Store registered: ' + $pkgAfter.PackageFullName) } " +
                "    else { Write-Output 'Microsoft Store installation was triggered in the background via wsreset -i. Keep internet connected and check Start Menu in 1-2 minutes.' } " +
                "  } else { " +
                "    Write-Output 'wsreset.exe not found; Microsoft Store install requires Windows 10 21H2+ or Windows 11 with Store prerequisites.' " +
                "  } " +
                "} else { " +
                "  Write-Output ('Microsoft Store ready: ' + $pkgAfter.PackageFullName) " +
                "}";

            int code = await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(psStore), false, 240000);
            if (code == 0)
                host.AppendLog("[OK] Microsoft Store enable/restore workflow completed.\n", Color.FromArgb(134, 239, 172));
            else
                host.AppendLog(string.Format("[Warning] Microsoft Store restore script exited with code {0}. Check output above.\n", code), Color.FromArgb(253, 224, 71));
        }

        private async Task ExecuteEnableMicrosoftDefenderAsync()
        {
            host.AppendLog("Clearing Microsoft Defender disable policies...\n", Color.FromArgb(125, 211, 252));
            string defRoot = @"SOFTWARE\Policies\Microsoft\Windows Defender";
            DeleteRegValueIfExists(Registry.LocalMachine, defRoot, "DisableAntiSpyware");
            DeleteRegValueIfExists(Registry.LocalMachine, defRoot, "DisableAntiVirus");

            string rtpPath = defRoot + @"\Real-Time Protection";
            DeleteRegValueIfExists(Registry.LocalMachine, rtpPath, "DisableRealtimeMonitoring");
            DeleteRegValueIfExists(Registry.LocalMachine, rtpPath, "DisableBehaviorMonitoring");
            DeleteRegValueIfExists(Registry.LocalMachine, rtpPath, "DisableOnAccessProtection");
            DeleteRegValueIfExists(Registry.LocalMachine, rtpPath, "DisableScanOnRealtimeEnable");
            DeleteRegValueIfExists(Registry.LocalMachine, rtpPath, "DisableIOAVProtection");

            DeleteRegValueIfExists(Registry.LocalMachine, defRoot + @"\Spynet", "DisableBlockAtFirstSeen");
            DeleteRegValueIfExists(Registry.LocalMachine, @"SOFTWARE\Policies\Microsoft\Windows Defender Security Center\Systray", "HideSystray");

            if (!IsDefenderBinaryPresent())
            {
                host.AppendLog("MsMpEng.exe not found. Attempting DISM restore of Windows-Defender feature...\n", Color.FromArgb(253, 224, 71));
                await host.RunProcessAsync("dism.exe", "/Online /Enable-Feature /FeatureName:Windows-Defender /All /NoRestart", false, 300000);
                if (!IsDefenderBinaryPresent())
                {
                    host.AppendLog("[Warning] Microsoft Defender binaries (MsMpEng.exe) are still missing. This Windows installation may have had Defender stripped from the ISO — a Windows in-place repair upgrade is required to restore missing binaries.\n", Color.FromArgb(253, 224, 71));
                }
            }

            host.AppendLog("Ensuring Windows Security & Defender services are enabled...\n", Color.FromArgb(125, 211, 252));
            string[] secServices = new[] { "SecurityHealthService", "wscsvc", "mpssvc", "WinDefend", "WdNisSvc" };
            foreach (string svc in secServices)
            {
                await host.RunProcessAsync("sc.exe", "config " + svc + " start= auto", true);
                await host.RunProcessAsync("sc.exe", "start " + svc, true);
            }

            string psDef =
                "$ErrorActionPreference = 'Continue'; " +
                "try { Set-MpPreference -DisableRealtimeMonitoring $false -DisableBehaviorMonitoring $false -DisableIOAVProtection $false -ErrorAction SilentlyContinue } catch {}; " +
                "$secPkg = Get-AppxPackage -AllUsers Microsoft.SecHealthUI -ErrorAction SilentlyContinue; " +
                "if ($secPkg) { " +
                "  Write-Output 'Repairing Windows Security UI (Microsoft.SecHealthUI)...'; " +
                "  Get-AppxPackage -AllUsers Microsoft.SecHealthUI | ForEach-Object { " +
                "    $m = Join-Path $_.InstallLocation 'AppXManifest.xml'; " +
                "    if (Test-Path $m) { Add-AppxPackage -DisableDevelopmentMode -Register $m -ErrorAction SilentlyContinue } " +
                "  }; " +
                "  if (Get-Command Reset-AppxPackage -ErrorAction SilentlyContinue) { " +
                "    Get-AppxPackage Microsoft.SecHealthUI | ForEach-Object { Reset-AppxPackage -Package $_.PackageFullName -ErrorAction SilentlyContinue } " +
                "  } " +
                "} else { " +
                "  Write-Output 'Note: Microsoft.SecHealthUI package files were not found in WindowsApps.' " +
                "} " +
                "try { " +
                "  $st = Get-MpComputerStatus -ErrorAction Stop; " +
                "  Write-Output ('Defender Status -> AMServiceEnabled=' + $st.AMServiceEnabled + ', AntivirusEnabled=' + $st.AntivirusEnabled + ', RealTimeProtectionEnabled=' + $st.RealTimeProtectionEnabled) " +
                "} catch { " +
                "  Write-Output 'Defender status check unavailable right now (a restart may be needed, or Defender binaries are stripped on this image).' " +
                "}";

            int code = await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(psDef), false, 180000);
            if (code == 0)
                host.AppendLog("[OK] Microsoft Defender & Windows Security UI restore completed.\n", Color.FromArgb(134, 239, 172));
            else
                host.AppendLog(string.Format("[Warning] Defender restore script exited with code {0}. Review log above (restart may be required).\n", code), Color.FromArgb(253, 224, 71));
        }

        private async Task ExecuteCreateWindowsUserAsync()
        {
            using (Form dlg = new Form())
            {
                dlg.Text = "Create Windows Local User";
                dlg.StartPosition = FormStartPosition.CenterParent;
                dlg.FormBorderStyle = FormBorderStyle.FixedDialog;
                dlg.MaximizeBox = false;
                dlg.MinimizeBox = false;
                dlg.Size = new Size(410, 290);

                Label lUser = new Label { Text = "Username:", Location = new Point(18, 18), AutoSize = true };
                TextBox txtUser = new TextBox { Location = new Point(140, 15), Size = new Size(234, 24) };

                Label lFull = new Label { Text = "Full Name (opt):", Location = new Point(18, 52), AutoSize = true };
                TextBox txtFull = new TextBox { Location = new Point(140, 49), Size = new Size(234, 24) };

                Label lPass = new Label { Text = "Password:", Location = new Point(18, 86), AutoSize = true };
                TextBox txtPass = new TextBox { Location = new Point(140, 83), Size = new Size(234, 24), UseSystemPasswordChar = true };

                CheckBox chkShow = new CheckBox { Text = "Show password", Location = new Point(140, 112), AutoSize = true };
                chkShow.CheckedChanged += (s, e) => txtPass.UseSystemPasswordChar = !chkShow.Checked;

                CheckBox chkAdmin = new CheckBox { Text = "Add to Administrators group", Location = new Point(18, 144), Checked = true, AutoSize = true };
                CheckBox chkNeverExpire = new CheckBox { Text = "Password never expires", Location = new Point(18, 170), Checked = true, AutoSize = true };

                Button btnOk = new Button { Text = "Create User", DialogResult = DialogResult.OK, Location = new Point(196, 206), Size = new Size(92, 30) };
                Button btnCancel = new Button { Text = "Cancel", DialogResult = DialogResult.Cancel, Location = new Point(296, 206), Size = new Size(78, 30) };

                dlg.Controls.AddRange(new Control[] { lUser, txtUser, lFull, txtFull, lPass, txtPass, chkShow, chkAdmin, chkNeverExpire, btnOk, btnCancel });
                dlg.AcceptButton = btnOk;
                dlg.CancelButton = btnCancel;

                if (dlg.ShowDialog(this.FindForm()) != DialogResult.OK)
                    return;

                string user = txtUser.Text.Trim();
                string fullName = txtFull.Text.Trim();
                string pass = txtPass.Text;

                if (string.IsNullOrEmpty(user))
                {
                    MessageBox.Show("Username is required.", "Create Windows User", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                host.AppendLog(string.Format("Creating Windows local user '{0}'...\n", user), Color.FromArgb(125, 211, 252));
                string addArgs = string.Format("user \"{0}\" \"{1}\" /add /y", user, pass);
                if (!string.IsNullOrEmpty(fullName))
                    addArgs += string.Format(" /fullname:\"{0}\"", fullName);

                int code = await host.RunProcessAsync("net.exe", addArgs);
                if (code != 0)
                {
                    host.AppendLog(string.Format("[Error] Failed to create user '{0}' (exit code {1}).\n", user, code), Color.FromArgb(248, 113, 113));
                    return;
                }

                if (chkAdmin.Checked)
                {
                    host.AppendLog(string.Format("Adding '{0}' to Administrators group...\n", user), Color.FromArgb(125, 211, 252));
                    await host.RunProcessAsync("net.exe", string.Format("localgroup Administrators \"{0}\" /add", user));
                }

                if (chkNeverExpire.Checked)
                {
                    string safeUser = user.Replace("'", "''");
                    string ps = string.Format("try {{ Set-LocalUser -Name '{0}' -PasswordNeverExpires $true -ErrorAction Stop; Write-Output 'PasswordNeverExpires enabled.' }} catch {{ Write-Output ('Note: ' + $_.Exception.Message) }}", safeUser);
                    await host.RunProcessAsync("powershell.exe", "-NoProfile -ExecutionPolicy Bypass -EncodedCommand " + EncodePsCommand(ps), true);
                }

                host.AppendLog(string.Format("[OK] Windows local user '{0}' created successfully.\n", user), Color.FromArgb(134, 239, 172));
            }
        }

        private async Task ExecuteResetRadminVpnIdAsync()
        {
            DialogResult confirm = MessageBox.Show(
                "This will stop Radmin VPN, remove RID / IPv4 / IPv6 from:\n" +
                "HKLM\\SOFTWARE\\WOW6432Node\\Famatech\\RadminVPN\\1.0\n" +
                "and restart Radmin VPN so it generates a new ID.\n\n" +
                "Your previous values will be logged before deletion.\nContinue?",
                "Reset Radmin VPN ID",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes)
                return;

            const string radminRegPath = @"SOFTWARE\WOW6432Node\Famatech\RadminVPN\1.0";
            host.AppendLog("Stopping Radmin VPN service and GUI...\n", Color.FromArgb(125, 211, 252));
            await host.RunProcessAsync("taskkill.exe", "/F /IM RvRvpnGui.exe", true);
            await host.RunProcessAsync("net.exe", "stop RvControlSvc", true);

            try
            {
                using (RegistryKey key = Registry.LocalMachine.OpenSubKey(radminRegPath, true))
                {
                    if (key == null)
                    {
                        host.AppendLog("[Error] Radmin VPN registry key not found: HKLM\\" + radminRegPath + "\n", Color.FromArgb(248, 113, 113));
                        return;
                    }

                    string[] backupNames = new[] { "Alias", "RID", "IPv4", "IPv6" };
                    foreach (string name in backupNames)
                    {
                        object val = key.GetValue(name);
                        if (val != null)
                        {
                            byte[] bytes = val as byte[];
                            string valStr = bytes != null ? BitConverter.ToString(bytes) : val.ToString();
                            host.AppendLog(string.Format("Backup {0} = {1}\n", name, valStr), Color.FromArgb(203, 213, 225));
                        }
                    }

                    string[] deleteNames = new[] { "RID", "IPv4", "IPv6" };
                    foreach (string name in deleteNames)
                    {
                        if (key.GetValue(name) != null)
                        {
                            key.DeleteValue(name, false);
                            host.AppendLog("Deleted registry value: " + name + "\n", Color.FromArgb(253, 224, 71));
                        }
                    }
                }
            }
            catch (Exception ex)
            {
                host.AppendLog("[Error] Failed to update Radmin VPN registry: " + ex.Message + "\n", Color.FromArgb(248, 113, 113));
                return;
            }

            host.AppendLog("Restarting Radmin VPN service (RvControlSvc)...\n", Color.FromArgb(125, 211, 252));
            await host.RunProcessAsync("net.exe", "start RvControlSvc", true);

            string guiPath = @"C:\Program Files (x86)\Radmin VPN\RvRvpnGui.exe";
            if (File.Exists(guiPath))
            {
                try { Process.Start(guiPath); } catch { }
            }

            host.AppendLog("[OK] Radmin VPN ID reset complete. Open Radmin VPN to obtain the new ID.\n", Color.FromArgb(134, 239, 172));
        }
    }
}
