using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public partial class InventoryRequestsForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();
        private readonly System.Windows.Forms.Timer _autoRefreshTimer = new System.Windows.Forms.Timer();

        private bool _loading = false;
        private bool _isFetching = false;
        private DateTime _lastRefresh = DateTime.MinValue;

        private long? _selectedTicket = null;
        private string? _selectedStatusDb = null;
        private List<InventoryRequestDto> _allRequests = new List<InventoryRequestDto>();

        private readonly string[] FilterOptionsArabic =
        {
            "الكل", "متوفر", "متوفر جزئياً", "غير متوفر", "تحت الطلب", "تم الصرف"
        };

        private static string UiStatusToDb(string ui) => ui switch
        {
            "متوفر" => "Available",
            "متوفر جزئياً" => "Partial",
            "غير متوفر" => "NotAvailable",
            "تم الصرف" => "Issued",
            "الكل" => "All",
            _ => ui
        };

        private static string DbStatusToUi(string db) => db switch
        {
            "Available" => "متوفر",
            "Partial" => "متوفر جزئياً",
            "NotAvailable" => "غير متوفر",
            "Issued" => "تم الصرف",
            _ => db
        };

        private static bool IsValidDbStatus(string dbStatus)
    => dbStatus is "Available" or "Partial" or "NotAvailable" or "Issued";

        public InventoryRequestsForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureRequestsGrid();
            ConfigureRequestedPartsGrid();

            cmbFilter.Items.Clear();
            cmbFilter.Items.AddRange(FilterOptionsArabic);
            cmbFilter.SelectedIndex = 0;
            cmbFilter.SelectedValueChanged += async (s, e) =>
            {
                if (_loading) return;
                await LoadRequestsAsync();
            };

            dgvRequests.SelectionChanged += (s, e) => { if (!_loading) LoadSelectedIntoDetails(); };
            dgvRequests.CellClick += (s, e) => { if (!_loading && e.RowIndex >= 0) LoadSelectedIntoDetails(); };

            btnAvail.Click += (s, e) => SelectStatus("Available");
            btnPartial.Click += (s, e) => SelectStatus("Partial");
            btnNotAvail.Click += (s, e) => SelectStatus("NotAvailable");
            

            btnRefresh.Click += async (s, e) => await LoadRequestsAsync();
            btnSave.Click += async (s, e) => await SaveSelectedRequestAsync();
            btnIssueSelected.Click += async (s, e) => await IssueSelectedPartAsync();

            btnPurchasePlan.Click += (s, e) =>
            {
                using var frm = new InventoryPurchasePlanForm();
                frm.ShowDialog(this);
            };

            FixButtonVisuals(btnAvail);
            FixButtonVisuals(btnPartial);
            FixButtonVisuals(btnNotAvail);
           

            ClearDetails();

            _autoRefreshTimer.Interval = 3000;
            _autoRefreshTimer.Tick += async (s, e) =>
            {
                if (_loading || !Visible) return;
                if ((DateTime.Now - _lastRefresh).TotalMilliseconds < 2500) return;
                await LoadRequestsAsync();
            };

            VisibleChanged += async (s, e) => { if (Visible) await LoadRequestsAsync(); };
            FormClosing += (s, e) => _autoRefreshTimer.Stop();

            _autoRefreshTimer.Start();
        }

        private async Task LoadRequestsAsync()
        {
            // Prevent duplicate server calls
            if (_isFetching) return;
            _isFetching = true;

            try
            {
                // 1. Fetch fresh data from the server in the background
                // We do NOT set _loading = true yet, so you can still click around freely!
                var newData = await _api.GetAsync<List<InventoryRequestDto>>("api/inventory/requests/detailed") ?? new();

                // 2. NOW we freeze the grid for a split millisecond to paint the new rows
                _loading = true;

                // Grab exactly what is visually highlighted RIGHT NOW before we wipe the grid
                long? targetSelection = _selectedTicket;
                if (dgvRequests.CurrentRow != null && dgvRequests.CurrentRow.Cells["colTicket"]?.Value != null)
                {
                    targetSelection = Convert.ToInt64(dgvRequests.CurrentRow.Cells["colTicket"].Value);
                }

                int scrollIdx = -1;
                try { if (dgvRequests.Rows.Count > 0) scrollIdx = dgvRequests.FirstDisplayedScrollingRowIndex; } catch { }

                _allRequests = newData;
                dgvRequests.Rows.Clear();

                string dbFilter = UiStatusToDb(cmbFilter.Text ?? "الكل");
                var filtered = dbFilter == "All" ? _allRequests : _allRequests.Where(r => string.Equals(r.StatusDb, dbFilter, StringComparison.OrdinalIgnoreCase)).ToList();

                int OrderOf(string s) => s switch { "Available" => 1, "Partial" => 2, "NotAvailable" => 3, "Issued" => 4, _ => 5 };
                var ordered = filtered.OrderBy(r => OrderOf(r.StatusDb)).ThenByDescending(r => r.UpdatedAt).ThenByDescending(r => r.TicketNumber).ToList();

                foreach (var row in ordered)
                {
                    string statusUi = DbStatusToUi(row.StatusDb);
                    int idx = dgvRequests.Rows.Add(row.TicketNumber, row.CustomerName, row.BranchName, statusUi, row.StatusDb, row.RequestComment, row.UpdatedAt.ToString("yyyy-MM-dd HH:mm"));

                    dgvRequests.Rows[idx].DefaultCellStyle.BackColor = row.StatusDb switch
                    {
                        "Available" => Color.LightGreen,
                        "Partial" => Color.Khaki,
                        "NotAvailable" => Color.MistyRose,
                        "Issued" => Color.LightBlue,
                        _ => Color.White
                    };
                }

                dgvRequests.ClearSelection();

                // Restore the exact selection you clicked on
                if (targetSelection.HasValue) ReselectTicket(targetSelection.Value);
                else ClearDetails();

                if (scrollIdx >= 0 && scrollIdx < dgvRequests.Rows.Count) dgvRequests.FirstDisplayedScrollingRowIndex = scrollIdx;

                _lastRefresh = DateTime.Now;
            }
            catch (Exception ex)
            {
                // Silent catch for background refresh
            }
            finally
            {
                // Unfreeze the UI
                _loading = false;
                _isFetching = false;
            }
        }

        private void LoadSelectedIntoDetails()
        {
            // FIX: Read the highlighted row (SelectedRows) instead of the hidden cursor (CurrentRow)
            if (dgvRequests.SelectedRows.Count == 0 || dgvRequests.SelectedRows[0].Cells["colTicket"]?.Value == null)
            {
                ClearDetails();
                return;
            }

            var row = dgvRequests.SelectedRows[0];

            _selectedTicket = Convert.ToInt64(row.Cells["colTicket"].Value);
            _selectedStatusDb = Convert.ToString(row.Cells["colStatusDb"].Value) ?? "Requested";

            LoadRequestedPartsGrid(_selectedTicket.Value);
            ApplyStatusButtonUI(_selectedStatusDb);
            UpdateIssueHint();
        }

        private void LoadRequestedPartsGrid(long ticketNumber)
        {
            dgvRequestedParts.Rows.Clear();
            var req = _allRequests.FirstOrDefault(r => r.TicketNumber == ticketNumber);
            if (req == null) return;

            foreach (var p in req.Parts)
            {
                dgvRequestedParts.Rows.Add(true, p.PartName, p.RequestedQty, p.CurrentStock, p.ItemId);
            }
            dgvRequestedParts.ClearSelection();
        }

        private async Task IssueSelectedPartAsync()
        {
            if (_selectedTicket == null)
            {
                MessageBox.Show("اختر طلب أولاً.");
                return;
            }

            dgvRequestedParts.EndEdit();
            var selectedParts = GetCheckedRequestedParts();
            if (selectedParts.Count == 0)
            {
                MessageBox.Show("اختر الأصناف المطلوب صرفها من الجدول.");
                return;
            }

            foreach (var part in selectedParts)
            {
                if (part.Qty > part.Stock)
                {
                    MessageBox.Show($"لا يمكن صرف {part.Qty} من \"{part.PartName}\" لأن الرصيد الحالي هو {part.Stock} فقط.");
                    return;
                }
            }

            string summaryText = string.Join(Environment.NewLine, selectedParts.Select(p => $"• {p.PartName} | الكمية: {p.Qty}"));

            using var dialog = new Form
            {
                Text = "صرف من المخزن",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                ClientSize = new Size(560, 390),
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                Font = new Font("Segoe UI", 10F)
            };

            var txtRecipient = new KryptonTextBox { Dock = DockStyle.Fill };
            var txtExtraNote = new KryptonTextBox { Dock = DockStyle.Fill, Multiline = true };
            var btnOk = new KryptonButton { Text = "تأكيد الصرف", Width = 120, Height = 34, DialogResult = DialogResult.OK };
            var btnCancel = new KryptonButton { Text = "إلغاء", Width = 100, Height = 34, DialogResult = DialogResult.Cancel };

            var root = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 5, Padding = new Padding(12) };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            root.Controls.Add(new Label { Text = "الأصناف المختارة:", AutoSize = true }, 0, 0);
            root.Controls.Add(new TextBox { Text = summaryText, Multiline = true, Dock = DockStyle.Fill, ReadOnly = true }, 1, 0);
            root.Controls.Add(new Label { Text = "سيتم التسليم إلى:", AutoSize = true }, 0, 1);
            root.Controls.Add(txtRecipient, 1, 1);
            root.Controls.Add(new Label { Text = "ملاحظة:", AutoSize = true }, 0, 3);
            root.Controls.Add(txtExtraNote, 1, 3);

            var flow = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.RightToLeft };
            flow.Controls.Add(btnCancel); flow.Controls.Add(btnOk);
            root.Controls.Add(flow, 1, 4);

            dialog.Controls.Add(root);

            if (dialog.ShowDialog(this) != DialogResult.OK) return;

            if (string.IsNullOrWhiteSpace(txtRecipient.Text))
            {
                MessageBox.Show("اكتب اسم الشخص أو الجهة التي سيُصرف لها الصنف.");
                return;
            }

            var payload = new IssuePartsPayloadDto
            {
                Recipient = txtRecipient.Text.Trim(),
                Note = txtExtraNote.Text.Trim(),
                IssuedParts = selectedParts.Select(p => new IssuedPartItemDto { ItemId = p.ItemId, PartName = p.PartName, Qty = p.Qty }).ToList()
            };

            try
            {
                var response = await _api.PostAsync($"api/inventory/requests/{_selectedTicket.Value}/issue-parts", payload);
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("تم الصرف وتسجيل الحركة بنجاح.");
                    await LoadRequestsAsync();
                }
                else
                {
                    MessageBox.Show("حدث خطأ أثناء الصرف.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Server Error: " + ex.Message);
            }
        }

        private async Task SaveSelectedRequestAsync()
        {
            if (_selectedTicket == null)
            {
                MessageBox.Show("من فضلك اختر طلب أولاً.");
                return;
            }

            if (string.IsNullOrWhiteSpace(_selectedStatusDb) || !IsValidDbStatus(_selectedStatusDb))
            {
                MessageBox.Show("من فضلك اختر حالة التوفر من الأزرار.");
                return;
            }

            try
            {
                // This anonymous object perfectly matches the DTO we just built on the server
                var payload = new { Status = _selectedStatusDb };
                var response = await _api.PostAsync($"api/inventory/requests/{_selectedTicket.Value}/update-status", payload);

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("تم حفظ الحالة يدوياً بنجاح.");
                    await LoadRequestsAsync();
                }
                else
                {
                    MessageBox.Show("حدث خطأ أثناء حفظ الحالة في الخادم.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Server Error: " + ex.Message);
            }
        }

        private List<dynamic> GetCheckedRequestedParts()
        {
            var result = new List<dynamic>();
            foreach (DataGridViewRow row in dgvRequestedParts.Rows)
            {
                if (Convert.ToBoolean(row.Cells["colSelect"]?.Value ?? false))
                {
                    result.Add(new
                    {
                        PartName = Convert.ToString(row.Cells["colPartName"].Value),
                        Qty = Convert.ToInt32(row.Cells["colQty"].Value),
                        Stock = Convert.ToInt32(row.Cells["colStock"].Value),
                        ItemId = Convert.ToInt64(row.Cells["colHiddenItemId"].Value)
                    });
                }
            }
            return result;
        }

        private void UpdateIssueHint()
        {
            dgvRequestedParts.EndEdit();
            var checkedParts = GetCheckedRequestedParts();
            if (checkedParts.Count == 0) lblIssueHint.Text = "حدد الأصناف المطلوب صرفها من الجدول.";
            else lblIssueHint.Text = $"سيتم صرف {checkedParts.Count} أصناف | إجمالي الكميات: {checkedParts.Sum(x => (int)x.Qty)}";
        }

        private void ClearDetails()
        {
            _selectedTicket = null;
            dgvRequestedParts.Rows.Clear();
            lblIssueHint.Text = "اختر التذكرة ثم حدد الأصناف المطلوب صرفها.";
        }

        private void ReselectTicket(long ticketNumber)
        {
            foreach (DataGridViewRow row in dgvRequests.Rows)
            {
                if (Convert.ToInt64(row.Cells["colTicket"].Value) == ticketNumber)
                {
                    row.Selected = true;
                    // THIS is the magic line that fixes the bounce/stuck bug
                    dgvRequests.CurrentCell = row.Cells[0];
                    LoadSelectedIntoDetails();
                    return;
                }
            }
            ClearDetails();
        }

        private void SelectStatus(string dbStatus)
        {
            _selectedStatusDb = dbStatus;
            ApplyStatusButtonUI(dbStatus);
        }

        private void ApplyStatusButtonUI(string dbStatus)
        {
            StyleStatusButton(btnAvail, dbStatus == "Available");
            StyleStatusButton(btnPartial, dbStatus == "Partial");
            StyleStatusButton(btnNotAvail, dbStatus == "NotAvailable");
            
        }

        private static void StyleStatusButton(KryptonButton btn, bool selected)
        {
            btn.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, selected ? FontStyle.Bold : FontStyle.Regular);
            btn.StateCommon.Back.Color1 = selected ? Color.FromArgb(220, 235, 255) : Color.White;
            btn.StateCommon.Border.Color1 = selected ? Color.FromArgb(60, 120, 200) : Color.FromArgb(180, 180, 180);
            btn.StateCommon.Border.Width = selected ? 2 : 1;
        }

        private static void FixButtonVisuals(KryptonButton b)
        {
            b.StateCommon.Content.ShortText.Color1 = Color.Black;
            b.StateCommon.Content.ShortText.Color2 = Color.Black;
        }

        private void ConfigureRequestsGrid()
        {
            dgvRequests.AutoGenerateColumns = false;
            dgvRequests.Columns.Clear();
            dgvRequests.AllowUserToAddRows = false;
            dgvRequests.AllowUserToDeleteRows = false;
            dgvRequests.RowHeadersVisible = false;
            dgvRequests.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRequests.MultiSelect = false;
            dgvRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRequests.RightToLeft = RightToLeft.Yes;

            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTicket", HeaderText = "رقم التذكرة", FillWeight = 10, ReadOnly = true });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCustomer", HeaderText = "العميل", FillWeight = 18, ReadOnly = true });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBranch", HeaderText = "الفرع", FillWeight = 14, ReadOnly = true });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", HeaderText = "الرد", FillWeight = 12, ReadOnly = true });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatusDb", Visible = false });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRequestComment", HeaderText = "ملاحظات", FillWeight = 20, ReadOnly = true });
            dgvRequests.Columns.Add(new DataGridViewTextBoxColumn { Name = "colUpdated", HeaderText = "آخر تحديث", FillWeight = 18, ReadOnly = true });
        }

        private void ConfigureRequestedPartsGrid()
        {
            dgvRequestedParts.AutoGenerateColumns = false;
            dgvRequestedParts.Columns.Clear();
            dgvRequestedParts.AllowUserToAddRows = false;
            dgvRequestedParts.RowHeadersVisible = false;
            dgvRequestedParts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRequestedParts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRequestedParts.RightToLeft = RightToLeft.Yes;

            dgvRequestedParts.Columns.Add(new DataGridViewCheckBoxColumn { Name = "colSelect", HeaderText = "صرف", FillWeight = 16 });
            dgvRequestedParts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colPartName", HeaderText = "قطعة الغيار", FillWeight = 62, ReadOnly = true });
            dgvRequestedParts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colQty", HeaderText = "الكمية", FillWeight = 22, ReadOnly = true });
            dgvRequestedParts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStock", HeaderText = "الرصيد", FillWeight = 18, ReadOnly = true });
            dgvRequestedParts.Columns.Add(new DataGridViewTextBoxColumn { Name = "colHiddenItemId", Visible = false });

            dgvRequestedParts.CellValueChanged += (s, e) => { if (e.RowIndex >= 0) UpdateIssueHint(); };
            dgvRequestedParts.CurrentCellDirtyStateChanged += (s, e) => { if (dgvRequestedParts.IsCurrentCellDirty) dgvRequestedParts.CommitEdit(DataGridViewDataErrorContexts.Commit); };
        }

        public void TriggerImmediateRefresh()
        {
            if (IsDisposed) return;
            if (IsHandleCreated) BeginInvoke(new Action(async () => await LoadRequestsAsync()));
        }
    }
}