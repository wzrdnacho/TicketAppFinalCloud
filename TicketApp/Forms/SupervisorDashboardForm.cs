using System;
using System.Collections.Generic;
using System.Drawing;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public class SupervisorDashboardForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        private readonly TabControl tabMain = new TabControl();

        private readonly TabPage tabApprovals = new TabPage("Approvals");
        private readonly TabPage tabTickets = new TabPage("Tickets");
        private readonly TabPage tabInventorySystem = new TabPage("Inventory System");
        private readonly TabPage tabRequests = new TabPage("Requests");
        private readonly TabPage tabWorkshop = new TabPage("Workshop");

        // Approvals
        private readonly DataGridView dgvApprovals = new DataGridView();
        private readonly TextBox txtDetails = new TextBox();
        private readonly TextBox txtNoteTech = new TextBox();
        private readonly TextBox txtNoteFin = new TextBox();

        private readonly KryptonButton btnTechApprove = new KryptonButton();
        private readonly KryptonButton btnTechReject = new KryptonButton();
        private readonly KryptonButton btnFinApprove = new KryptonButton();
        private readonly KryptonButton btnFinReject = new KryptonButton();
        private readonly KryptonButton btnRefresh = new KryptonButton();
        private readonly KryptonButton btnSaveNotes = new KryptonButton();
        private readonly System.Windows.Forms.Timer _autoRefreshTimer = new System.Windows.Forms.Timer();

        private long? _selectedTicket = null;

        // Embedded forms
        private Inventory? _inv;
        private InventoryRequestsForm? _invRequests;
        private WorkshopTicketsForm? _workshop;
        private Form? _ticketsListForm;

        public SupervisorDashboardForm()
        {
            Text = "Supervisor Dashboard";
            WindowState = FormWindowState.Maximized;

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            tabMain.Dock = DockStyle.Fill;
            Controls.Add(tabMain);

            tabMain.TabPages.Add(tabApprovals);
            tabMain.TabPages.Add(tabTickets);
            tabMain.TabPages.Add(tabInventorySystem);
            tabMain.TabPages.Add(tabRequests);
            tabMain.TabPages.Add(tabWorkshop);

            BuildApprovalsTab(tabApprovals);
            EmbedTicketList(tabTickets);

            Shown += (s, e) =>
            {
                try
                {
                    if (_ticketsListForm is TicketListForm tlf)
                    {
                        tlf.ForceAdminButtonsVisible(true); // Supervisor always true
                    }
                    else if (_ticketsListForm != null)
                    {
                        var method = _ticketsListForm.GetType().GetMethod("ForceAdminButtonsVisible", BindingFlags.Public | BindingFlags.Instance);
                        if (method != null) method.Invoke(_ticketsListForm, new object[] { true });
                    }
                }
                catch { }
            };

            EmbedForm(tabInventorySystem, ref _inv, () => new Inventory());
            EmbedForm(tabRequests, ref _invRequests, () => new InventoryRequestsForm());
            EmbedForm(tabWorkshop, ref _workshop, () => new WorkshopTicketsForm());

            Shown += async (s, e) => await LoadApprovalsQueueAsync();
            _autoRefreshTimer.Interval = 5000; // Refresh every 5 seconds
            _autoRefreshTimer.Tick += async (s, e) =>
            {
                if (!Visible || tabMain.SelectedTab != tabApprovals) return;

                // CRITICAL: Pause auto-refresh if the supervisor is actively typing a note!
                if (txtNoteTech.Focused || txtNoteFin.Focused) return;

                await LoadApprovalsQueueAsync(preserveState: true);
            };
            _autoRefreshTimer.Start();
            FormClosing += (s, e) => _autoRefreshTimer.Stop();
        }

        private void BuildApprovalsTab(TabPage tab)
        {
            tab.Controls.Clear();

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel2,
                Panel1MinSize = 0,
                Panel2MinSize = 0,
                SplitterWidth = 6
            };
            tab.Controls.Add(split);

            tab.Resize += (s, e) => FitApprovalsSplit(split);
            FitApprovalsSplit(split);

            var leftLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2, Padding = new Padding(10) };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 46));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            split.Panel1.Controls.Add(leftLayout);

            var topBar = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.LeftToRight, WrapContents = false, Padding = new Padding(0, 4, 0, 4) };

            btnRefresh.Text = "Refresh";
            btnRefresh.Width = 140;
            btnRefresh.Height = 32;
            btnRefresh.Click += async (s, e) => await LoadApprovalsQueueAsync();
            topBar.Controls.Add(btnRefresh);
            leftLayout.Controls.Add(topBar, 0, 0);

            ConfigureApprovalsGrid();
            dgvApprovals.Dock = DockStyle.Fill;

            dgvApprovals.CellDoubleClick += (s, e) =>
            {
                if (e.RowIndex < 0) return;
                if (dgvApprovals.Rows[e.RowIndex].DataBoundItem is SupervisorApprovalQueueItemDto item)
                    JumpToTicket(item.TicketNumber);
            };

            dgvApprovals.SelectionChanged += (s, e) => OnApprovalsSelectionChanged();

            var gridHost = new Panel { Dock = DockStyle.Fill, BackColor = Color.White, Padding = new Padding(0) };
            gridHost.Controls.Add(dgvApprovals);
            leftLayout.Controls.Add(gridHost, 0, 1);

            var rightRoot = new Panel { Dock = DockStyle.Fill, Padding = new Padding(10) };
            split.Panel2.Controls.Add(rightRoot);

            var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 6 };
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 96));
            // THE FIX 1: Gave the parent row slightly more height (140 instead of 130)
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rightRoot.Controls.Add(rightLayout);

            var lblTech = new Label { Text = "Technical Note", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            txtNoteTech.Multiline = true; txtNoteTech.Dock = DockStyle.Fill; txtNoteTech.ScrollBars = ScrollBars.Vertical;

            var lblFin = new Label { Text = "Financial Note", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft, Font = new Font("Segoe UI", 9.5F, FontStyle.Regular) };
            txtNoteFin.Multiline = true; txtNoteFin.Dock = DockStyle.Fill; txtNoteFin.ScrollBars = ScrollBars.Vertical;

            btnTechApprove.Text = "Approve Technical";
            btnTechReject.Text = "Reject Technical";
            btnFinApprove.Text = "Approve Financial";
            btnFinReject.Text = "Reject Financial";
            btnSaveNotes.Text = "Save Notes Only";

            btnTechApprove.Click += async (s, e) => await DecideAsync("Tech", "Approved");
            btnTechReject.Click += async (s, e) => await DecideAsync("Tech", "Rejected");
            btnFinApprove.Click += async (s, e) => await DecideAsync("Fin", "Approved");
            btnFinReject.Click += async (s, e) => await DecideAsync("Fin", "Rejected");
            btnSaveNotes.Click += async (s, e) => await SaveNotesOnlyAsync();

            // THE FIX 2: Explicitly set Height = 130 so it stops defaulting to 100!
            var buttonsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 130,
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(0, 8, 0, 0)
            };

            buttonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttonsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            buttonsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            buttonsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

            foreach (var b in new[] { btnTechApprove, btnTechReject, btnFinApprove, btnFinReject, btnSaveNotes })
            {
                b.Dock = DockStyle.Fill;
                b.Margin = new Padding(4);
            }

            buttonsLayout.Controls.Add(btnTechApprove, 0, 0);
            buttonsLayout.Controls.Add(btnTechReject, 1, 0);
            buttonsLayout.Controls.Add(btnFinApprove, 0, 1);
            buttonsLayout.Controls.Add(btnFinReject, 1, 1);

            buttonsLayout.Controls.Add(btnSaveNotes, 0, 2);
            buttonsLayout.SetColumnSpan(btnSaveNotes, 2);

            rightLayout.Controls.Add(lblTech, 0, 0);
            rightLayout.Controls.Add(txtNoteTech, 0, 1);
            rightLayout.Controls.Add(lblFin, 0, 2);
            rightLayout.Controls.Add(txtNoteFin, 0, 3);
            rightLayout.Controls.Add(buttonsLayout, 0, 4);
            rightLayout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 5);
        }

        private void FitApprovalsSplit(SplitContainer split)
        {
            if (split == null || split.IsDisposed) return;
            if (!split.IsHandleCreated && split.Width <= 0) return;

            int desiredRightWidth = 340;
            int availableWidth = split.ClientSize.Width - split.SplitterWidth;
            if (availableWidth <= 0) return;

            int splitterDistance = availableWidth - desiredRightWidth;
            splitterDistance = Math.Max(split.Panel1MinSize, splitterDistance);
            splitterDistance = Math.Min(splitterDistance, availableWidth - split.Panel2MinSize);

            if (splitterDistance > 0 && splitterDistance < availableWidth)
                split.SplitterDistance = splitterDistance;
        }

        private void EmbedTicketList(TabPage tab)
        {
            tab.Controls.Clear();
            var host = new Panel { Dock = DockStyle.Fill, Padding = new Padding(0), BackColor = Color.Transparent };
            tab.Controls.Add(host);

            _ticketsListForm = new TicketListForm(allowTicketEdit: true, hostedInSupervisor: true);
            try
            {
                if (_ticketsListForm is TicketListForm tlf) tlf.HostedInSupervisor = true;
                else
                {
                    var prop = _ticketsListForm.GetType().GetProperty("HostedInSupervisor", BindingFlags.Public | BindingFlags.Instance);
                    if (prop != null && prop.CanWrite) prop.SetValue(_ticketsListForm, true);
                }
            }
            catch { }

            _ticketsListForm.WindowState = FormWindowState.Normal;
            _ticketsListForm.TopLevel = false;
            _ticketsListForm.FormBorderStyle = FormBorderStyle.None;
            _ticketsListForm.Dock = DockStyle.Fill;
            _ticketsListForm.ShowInTaskbar = false;

            _ticketsListForm.SizeChanged += (s, e) => { if (_ticketsListForm.Dock != DockStyle.Fill) _ticketsListForm.Dock = DockStyle.Fill; };

            host.Controls.Add(_ticketsListForm);
            _ticketsListForm.Show();

            try
            {
                if (_ticketsListForm is TicketListForm tlf2)
                {
                    tlf2.HostedInSupervisor = true;
                    tlf2.ForceAdminButtonsVisible(true);
                }
                else
                {
                    var prop2 = _ticketsListForm.GetType().GetProperty("HostedInSupervisor", BindingFlags.Public | BindingFlags.Instance);
                    if (prop2 != null && prop2.CanWrite) prop2.SetValue(_ticketsListForm, true);
                    var method = _ticketsListForm.GetType().GetMethod("ForceAdminButtonsVisible", BindingFlags.Public | BindingFlags.Instance);
                    if (method != null) method.Invoke(_ticketsListForm, new object[] { true });
                }
            }
            catch { }
            _ticketsListForm.BringToFront();
        }

        private void ConfigureApprovalsGrid()
        {
            dgvApprovals.ReadOnly = true;
            dgvApprovals.AllowUserToAddRows = false;
            dgvApprovals.AllowUserToDeleteRows = false;
            dgvApprovals.AllowUserToResizeRows = false;
            dgvApprovals.RowHeadersVisible = false;
            dgvApprovals.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvApprovals.MultiSelect = false;
            dgvApprovals.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvApprovals.ScrollBars = ScrollBars.Vertical;
            dgvApprovals.BackgroundColor = Color.White;
            dgvApprovals.BorderStyle = BorderStyle.FixedSingle;
            dgvApprovals.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvApprovals.GridColor = Color.FromArgb(160, 160, 160);
            dgvApprovals.EnableHeadersVisualStyles = false;
            dgvApprovals.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvApprovals.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvApprovals.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvApprovals.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvApprovals.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvApprovals.ColumnHeadersHeight = 42;
            dgvApprovals.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dgvApprovals.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgvApprovals.RowTemplate.Height = 32;

            dgvApprovals.AutoGenerateColumns = false;
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "رقم التذكرة", FillWeight = 11 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "CustomerName", DataPropertyName = "CustomerName", HeaderText = "العميل", FillWeight = 16 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "BranchName", DataPropertyName = "BranchName", HeaderText = "الفرع", FillWeight = 15 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "Equipment", DataPropertyName = "Equipment", HeaderText = "المعدة", FillWeight = 15 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "Issue", DataPropertyName = "Issue", HeaderText = "العطل", FillWeight = 18 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "SpareParts", DataPropertyName = "SpareParts", HeaderText = "قطع الغيار", FillWeight = 18 });
            // Since DTO lacks "NeedsSpare", we map it visually or manually add it if necessary. Assuming we drop it or map it from SpareParts length.
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "TechApproval", DataPropertyName = "TechApprovalStatus", HeaderText = "موافقة فنية", FillWeight = 12 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "FinApproval", DataPropertyName = "FinApprovalStatus", HeaderText = "موافقة مالية", FillWeight = 12 });
            dgvApprovals.Columns.Add(new DataGridViewTextBoxColumn { Name = "ApprovalState", DataPropertyName = "ApprovalState", HeaderText = "الحالة", FillWeight = 12 });
        }

        private async Task LoadApprovalsQueueAsync(bool preserveState = false)
        {
            try
            {
                var queue = await _api.GetAsync<List<SupervisorApprovalQueueItemDto>>("api/supervisor/approvals") ?? new();

                // 1. Save memory of where we are
                long? memTicket = _selectedTicket;
                int scroll = 0;
                if (preserveState && dgvApprovals.FirstDisplayedScrollingRowIndex >= 0)
                    scroll = dgvApprovals.FirstDisplayedScrollingRowIndex;

                dgvApprovals.SuspendLayout();
                dgvApprovals.DataSource = queue;
                ApplyApprovalsRowColors();
                dgvApprovals.ResumeLayout();

                if (dgvApprovals.Rows.Count > 0)
                {
                    dgvApprovals.ClearSelection();

                    DataGridViewRow? targetRow = null;
                    if (preserveState && memTicket.HasValue)
                    {
                        foreach (DataGridViewRow r in dgvApprovals.Rows)
                        {
                            if (r.DataBoundItem is SupervisorApprovalQueueItemDto item && item.TicketNumber == memTicket.Value)
                            {
                                targetRow = r;
                                break;
                            }
                        }
                    }

                    if (targetRow != null)
                    {
                        targetRow.Selected = true;
                        dgvApprovals.CurrentCell = targetRow.Cells[0];
                    }
                    else
                    {
                        dgvApprovals.Rows[0].Selected = true;
                        dgvApprovals.CurrentCell = dgvApprovals.Rows[0].Cells[0];
                    }

                    // 2. Restore scroll position
                    try { if (preserveState && scroll > 0 && scroll < dgvApprovals.Rows.Count) dgvApprovals.FirstDisplayedScrollingRowIndex = scroll; } catch { }

                    OnApprovalsSelectionChanged();
                }
                else
                {
                    _selectedTicket = null;
                    txtNoteTech.Text = "";
                    txtNoteFin.Text = "";
                    btnTechApprove.Enabled = false;
                    btnTechReject.Enabled = false;
                    btnFinApprove.Enabled = false;
                    btnFinReject.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load approvals queue:\n" + ex.Message);
            }
        }

        private void ApplyApprovalsRowColors()
        {
            foreach (DataGridViewRow row in dgvApprovals.Rows)
            {
                if (row.IsNewRow) continue;

                var tech = row.Cells["TechApproval"]?.Value?.ToString() ?? string.Empty;
                var fin = row.Cells["FinApproval"]?.Value?.ToString() ?? string.Empty;

                if (string.Equals(tech, "Approved", StringComparison.OrdinalIgnoreCase) && string.Equals(fin, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.LightGreen;
                    continue;
                }

                if (string.Equals(tech, "Rejected", StringComparison.OrdinalIgnoreCase) || string.Equals(fin, "Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
                    continue;
                }

                if (string.Equals(tech, "Pending", StringComparison.OrdinalIgnoreCase) && string.Equals(fin, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.LightGoldenrodYellow;
                    continue;
                }

                if (string.Equals(tech, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
                    continue;
                }

                if (string.Equals(fin, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.LightYellow;
                    continue;
                }

                row.DefaultCellStyle.BackColor = Color.White;
            }
        }

        private void OnApprovalsSelectionChanged()
        {
            _selectedTicket = null;
            txtNoteTech.Text = "";
            txtNoteFin.Text = "";

            if (dgvApprovals.CurrentRow == null)
            {
                btnTechApprove.Enabled = false;
                btnTechReject.Enabled = false;
                btnFinApprove.Enabled = false;
                btnFinReject.Enabled = false;
                return;
            }

            if (dgvApprovals.CurrentRow.DataBoundItem is not SupervisorApprovalQueueItemDto item) return;

            _selectedTicket = item.TicketNumber;

            // THE FIX: Load the saved notes into the text boxes!
            txtNoteTech.Text = item.TechApprovalNote ?? "";
            txtNoteFin.Text = item.FinApprovalNote ?? "";

            btnTechApprove.Enabled = true;
            btnTechReject.Enabled = true;
            btnFinApprove.Enabled = true;
            btnFinReject.Enabled = true;
            btnSaveNotes.Enabled = true;
        }

        private async Task DecideAsync(string type, string status)
        {
            if (_selectedTicket == null) return;

            // Take a snapshot of the current state before the UI reloads!
            long currentTicket = _selectedTicket.Value;
            string currentTechText = txtNoteTech.Text;
            string currentFinText = txtNoteFin.Text;

            var note = type == "Tech" ? currentTechText.Trim() : currentFinText.Trim();
            var dto = new ApprovalDecisionDto { Status = status, Note = note };

            try
            {
                string endpoint = type == "Tech"
                    ? $"api/supervisor/approvals/{currentTicket}/tech"
                    : $"api/supervisor/approvals/{currentTicket}/fin";

                var response = await _api.PostAsync(endpoint, dto);

                if (response.IsSuccessStatusCode)
                {
                    // THE FIX: Tell it to preserve state (true) instead of passing the ticket number!
                    await LoadApprovalsQueueAsync(true);

                    // RESTORE the unsaved text in the OTHER box so it doesn't get wiped!
                    if (type == "Tech" && _selectedTicket == currentTicket) txtNoteFin.Text = currentFinText;
                    if (type == "Fin" && _selectedTicket == currentTicket) txtNoteTech.Text = currentTechText;
                }
                else
                {
                    MessageBox.Show("فشل تسجيل القرار.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تسجيل القرار:\n" + ex.Message);
            }
        }

        private async Task SaveNotesOnlyAsync()
        {
            if (_selectedTicket == null) return;
            long currentTicket = _selectedTicket.Value;

            // Grab the exact text currently sitting in both boxes
            var dto = new { TechNote = txtNoteTech.Text.Trim(), FinNote = txtNoteFin.Text.Trim() };

            try
            {
                var response = await _api.PostAsync($"api/supervisor/approvals/{currentTicket}/notes", dto);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("تم حفظ الملاحظات بنجاح.", "Success", MessageBoxButtons.OK, MessageBoxIcon.Information);

                    // THE FIX: Tell it to preserve state (true) instead of passing the ticket number!
                    await LoadApprovalsQueueAsync(true);
                }
                else
                {
                    MessageBox.Show("فشل حفظ الملاحظات.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل حفظ الملاحظات:\n" + ex.Message);
            }
        }

        private void JumpToTicket(long ticketNo)
        {
            tabMain.SelectedTab = tabTickets;

            if (_ticketsListForm == null) return;

            BeginInvoke(new Action(() =>
            {
                SafeHighlightTicket(_ticketsListForm, ticketNo, attempt: 1);
            }));
        }

        private void SafeHighlightTicket(Form ticketsForm, long ticketNo, int attempt)
        {
            try
            {
                var mi = ticketsForm.GetType().GetMethod("HighlightTicket", BindingFlags.Public | BindingFlags.Instance);
                if (mi == null) return;
                mi.Invoke(ticketsForm, new object[] { ticketNo });
            }
            catch (TargetInvocationException)
            {
                if (attempt >= 5) return;
                var timer = new System.Windows.Forms.Timer { Interval = 120 };
                timer.Tick += (s, e) =>
                {
                    timer.Stop();
                    timer.Dispose();
                    SafeHighlightTicket(ticketsForm, ticketNo, attempt + 1);
                };
                timer.Start();
            }
            catch { }
        }

        private void EmbedForm<T>(TabPage tab, ref T? instance, Func<T> factory) where T : Form
        {
            tab.Controls.Clear();

            instance = factory();
            instance.TopLevel = false;
            instance.FormBorderStyle = FormBorderStyle.None;
            instance.Dock = DockStyle.Fill;
            instance.ShowInTaskbar = false;

            tab.Controls.Add(instance);
            instance.Show();
        }
    }
}