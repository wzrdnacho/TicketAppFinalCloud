using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;

namespace TicketApp.Forms
{
    public partial class Inventory : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();
        private bool _loading = false;
        private long? _selectedItemId = null;
        private List<InventoryItemDto> _allItems = new List<InventoryItemDto>();

        public Inventory()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            dgvItems.AutoGenerateColumns = false;
            dgvItems.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvItems.MultiSelect = false;
            dgvItems.ReadOnly = true;
            dgvItems.AllowUserToAddRows = false;
            dgvItems.AllowUserToDeleteRows = false;
            dgvItems.AllowUserToResizeRows = false;
            dgvItems.RowHeadersVisible = false;
            dgvItems.DataError += (s, e) => e.ThrowException = false;

            dgvMovements.AutoGenerateColumns = false;
            dgvMovements.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvMovements.MultiSelect = false;
            dgvMovements.ReadOnly = true;
            dgvMovements.AllowUserToAddRows = false;
            dgvMovements.AllowUserToDeleteRows = false;
            dgvMovements.AllowUserToResizeRows = false;
            dgvMovements.RowHeadersVisible = false;
            dgvMovements.DataError += (s, e) => e.ThrowException = false;

            ConfigureItemsGridColumns();
            ConfigureMovementsGridColumns();
            dgvItems.DataBindingComplete += (s, e) => ApplyLowStockHighlighting(); // ADD THIS LINE

            btnAddItem.Click += async (s, e) => await AddItemAsync();
            btnEditItem.Click += async (s, e) => await EditItemAsync();
            btnDeleteItem.Click += async (s, e) => await DeleteItemAsync();
            btnAddMovement.Click += async (s, e) => await AddMovementAsync();

            dgvItems.SelectionChanged += async (s, e) =>
            {
                if (_loading) return;
                await LoadSelectedItemAsync();
            };

            txtSearch.TextChanged += async (s, e) =>
            {
                if (_loading) return;
                ApplySearchFilter();
                SelectFirstVisibleRow();
                await LoadSelectedItemAsync();
            };

            cmbMoveType.Items.Clear();
            cmbMoveType.Items.AddRange(new object[]
            {
                "إضافة للمخزن",
                "صرف من المخزن"
            });
            cmbMoveType.SelectedIndex = 0;

            chkHistoryDate.CheckedChanged += (s, e) => ToggleHistoryFilterState();
            btnApplyHistoryFilter.Click += async (s, e) => await LoadMovementsForSelectedItemAsync();
            btnClearHistoryFilter.Click += async (s, e) => await ClearHistoryFilterAsync();

            ToggleHistoryFilterState();

            // Fire and forget initial load
            _ = LoadAllAsync();

            VisibleChanged += async (s, e) =>
            {
                if (Visible && !IsDisposed && IsHandleCreated && !_loading)
                    await RefreshAfterExternalMovementAsync(_selectedItemId);
            };
        }

        private void ConfigureItemsGridColumns()
        {
            dgvItems.Columns.Clear();
            dgvItems.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvItems.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dgvItems.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvItems.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvItems.ColumnHeadersHeight = 42;
            dgvItems.RowTemplate.Height = 28;

            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItemID", DataPropertyName = "ItemID", HeaderText = "رقم", Width = 72, MinimumWidth = 65, ReadOnly = true });
            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItemName", DataPropertyName = "ItemName", HeaderText = "اسم الصنف", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 220, ReadOnly = true });

            // The "الوحدة" column was deleted here!

            dgvItems.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStock", DataPropertyName = "Qty", HeaderText = "الرصيد", Width = 88, MinimumWidth = 80, ReadOnly = true });
        }

        private void ConfigureMovementsGridColumns()
        {
            dgvMovements.Columns.Clear();
            dgvMovements.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            dgvMovements.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dgvMovements.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.False;
            dgvMovements.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvMovements.ColumnHeadersHeight = 42;
            dgvMovements.RowTemplate.Height = 28;

            dgvMovements.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCreatedAt", DataPropertyName = "CreatedAt", HeaderText = "التاريخ", Width = 135, MinimumWidth = 120, ReadOnly = true });
            dgvMovements.Columns.Add(new DataGridViewTextBoxColumn { Name = "colMoveType", DataPropertyName = "Type", HeaderText = "النوع", Width = 110, MinimumWidth = 95, ReadOnly = true });
            dgvMovements.Columns.Add(new DataGridViewTextBoxColumn { Name = "colQuantity", DataPropertyName = "Qty", HeaderText = "الكمية", Width = 75, MinimumWidth = 70, ReadOnly = true });
            dgvMovements.Columns.Add(new DataGridViewTextBoxColumn { Name = "colNote", DataPropertyName = "Note", HeaderText = "ملاحظة", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, MinimumWidth = 150, ReadOnly = true });
        }

        private void ApplyLowStockHighlighting()
        {
            foreach (DataGridViewRow row in dgvItems.Rows)
            {
                if (row.IsNewRow) continue;

                if (row.DataBoundItem is InventoryItemDto item)
                {
                    // If the actual stock falls below the minimum limit, paint it red!
                    if (item.Qty < item.MinLevel)
                    {
                        row.DefaultCellStyle.BackColor = Color.MistyRose;
                        row.DefaultCellStyle.ForeColor = Color.Maroon;

                        // Keep the colors readable even when the user clicks on the row
                        row.DefaultCellStyle.SelectionBackColor = Color.Crimson;
                        row.DefaultCellStyle.SelectionForeColor = Color.White;
                    }
                    else
                    {
                        // Standard colors for healthy stock
                        row.DefaultCellStyle.BackColor = Color.White;
                        row.DefaultCellStyle.ForeColor = Color.Black;

                        row.DefaultCellStyle.SelectionBackColor = SystemColors.Highlight;
                        row.DefaultCellStyle.SelectionForeColor = SystemColors.HighlightText;
                    }
                }
            }
        }
        private async Task LoadAllAsync()
        {
            _loading = true;
            try
            {
                _selectedItemId = null;
                _allItems = await _api.GetAsync<List<InventoryItemDto>>("api/inventory/items") ?? new List<InventoryItemDto>();
                ApplySearchFilter();
                SelectFirstVisibleRow();
                await LoadSelectedItemAsync();
            }
            finally
            {
                _loading = false;
            }
        }

        private void ApplySearchFilter()
        {
            string q = (txtSearch.Text ?? string.Empty).Trim();
            if (string.IsNullOrWhiteSpace(q))
            {
                dgvItems.DataSource = _allItems.ToList();
            }
            else
            {
                dgvItems.DataSource = _allItems
                    .Where(x => x.ItemName.Contains(q, StringComparison.OrdinalIgnoreCase))
                    .ToList();
            }
        }

        private void SelectFirstVisibleRow()
        {
            dgvItems.ClearSelection();
            foreach (DataGridViewRow row in dgvItems.Rows)
            {
                if (!row.Visible) continue;
                dgvItems.CurrentCell = row.Cells["colItemID"];
                row.Selected = true;
                return;
            }
        }

        private async Task LoadSelectedItemAsync()
        {
            if (dgvItems.CurrentRow == null || dgvItems.CurrentRow.Cells["colItemID"]?.Value == null)
            {
                _selectedItemId = null;
                dgvMovements.DataSource = null;
                SetMovementEnabled(false);
                return;
            }

            _selectedItemId = Convert.ToInt64(dgvItems.CurrentRow.Cells["colItemID"].Value);

            await LoadMovementsForSelectedItemAsync();
            SetMovementEnabled(true);
        }

        private void SetMovementEnabled(bool enabled)
        {
            cmbMoveType.Enabled = enabled;
            numQty.Enabled = enabled;
            txtMoveNote.Enabled = enabled;
            btnAddMovement.Enabled = enabled;
            chkHistoryDate.Enabled = enabled;
            ToggleHistoryFilterState();
        }

        private void ToggleHistoryFilterState()
        {
            bool enabled = _selectedItemId != null && chkHistoryDate.Enabled && chkHistoryDate.Checked;
            dtHistoryFrom.Enabled = enabled;
            dtHistoryTo.Enabled = enabled;
            btnApplyHistoryFilter.Enabled = _selectedItemId != null;
            btnClearHistoryFilter.Enabled = _selectedItemId != null;
        }

        private async Task ClearHistoryFilterAsync()
        {
            chkHistoryDate.Checked = false;
            dtHistoryFrom.Value = DateTime.Today.AddDays(-30);
            dtHistoryTo.Value = DateTime.Today;
            await LoadMovementsForSelectedItemAsync();
        }

        private async Task LoadMovementsForSelectedItemAsync()
        {
            if (_selectedItemId == null)
            {
                dgvMovements.DataSource = null;
                return;
            }

            string endpoint = $"api/inventory/movements/{_selectedItemId.Value}";

            if (chkHistoryDate.Checked)
            {
                DateTime from = dtHistoryFrom.Value.Date;
                DateTime to = dtHistoryTo.Value.Date;
                if (to < from)
                {
                    MessageBox.Show("تاريخ النهاية يجب أن يكون أكبر من أو يساوي تاريخ البداية.");
                    return;
                }
                endpoint += $"?from={from:yyyy-MM-dd}&to={to.AddDays(1):yyyy-MM-dd}";
            }

            try
            {
                var movements = await _api.GetAsync<List<InventoryMovementDto>>(endpoint);

                // Format type for UI display
                if (movements != null)
                {
                    foreach (var m in movements)
                    {
                        if (m.Type == "IN") m.Type = "إضافة للمخزن";
                        if (m.Type == "OUT") m.Type = "صرف من المخزن";
                    }
                }

                dgvMovements.DataSource = movements;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل السجل:\n" + ex.Message);
            }
        }

        private async Task AddItemAsync()
        {
            using var f = new InventoryItemEditForm();
            if (f.ShowDialog(this) != DialogResult.OK) return;

            var dto = new CreateInventoryItemDto
            {
                ItemName = f.ItemNameValue,
                Unit = f.UnitValue,
                MinLevel = f.MinLevelValue
            };

            var response = await _api.PostAsync("api/inventory/items", dto);
            if (response.IsSuccessStatusCode)
                await LoadAllAsync();
            else
                MessageBox.Show("فشل إضافة الصنف");
        }

        private async Task EditItemAsync()
        {
            if (_selectedItemId == null)
            {
                MessageBox.Show("اختر صنف أولاً.");
                return;
            }

            var item = _allItems.FirstOrDefault(x => x.ItemID == _selectedItemId.Value);
            if (item == null) return;

            using var f = new InventoryItemEditForm(item.ItemName, item.Unit ?? "", (int)item.MinLevel, item.IsActive);
            if (f.ShowDialog(this) != DialogResult.OK) return;

            var dto = new UpdateInventoryItemDto
            {
                ItemName = f.ItemNameValue,
                Unit = f.UnitValue,
                MinLevel = f.MinLevelValue,
                IsActive = f.IsActiveValue
            };

            var response = await _api.PostAsync($"api/inventory/items/{_selectedItemId.Value}", dto);
            if (response.IsSuccessStatusCode)
            {
                await LoadAllAsync();
                Reselect(_selectedItemId.Value);
            }
        }

        private async Task DeleteItemAsync()
        {
            if (_selectedItemId == null)
            {
                MessageBox.Show("اختر صنف أولاً.");
                return;
            }

            if (MessageBox.Show("متأكد من حذف الصنف؟ سيتم حذف حركات المخزن المرتبطة به.", "تأكيد",
                MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            var response = await _api.PostAsync($"api/inventory/items/delete/{_selectedItemId.Value}", new { });
            if (response.IsSuccessStatusCode)
                await LoadAllAsync();
            else
                MessageBox.Show("فشل الحذف. قد يكون الصنف مستخدماً.");
        }

        private async Task AddMovementAsync()
        {
            if (_selectedItemId == null)
            {
                MessageBox.Show("اختر صنف أولاً.");
                return;
            }

            int qty = (int)numQty.Value;
            if (qty <= 0)
            {
                MessageBox.Show("اكتب كمية صحيحة أكبر من صفر.");
                return;
            }

            string moveType = cmbMoveType.SelectedIndex == 0 ? "IN" : "OUT";

            if (moveType == "OUT")
            {
                var item = _allItems.FirstOrDefault(x => x.ItemID == _selectedItemId.Value);
                if (item != null && qty > item.Qty)
                {
                    MessageBox.Show($"لا يمكن صرف كمية أكبر من الرصيد الحالي ({item.Qty}).");
                    return;
                }
            }

            var dto = new AdjustInventoryStockDto
            {
                Type = moveType,
                Qty = qty,
                Note = (txtMoveNote.Text ?? string.Empty).Trim()
            };

            var response = await _api.PostAsync($"api/inventory/stock/{_selectedItemId.Value}", dto);
            if (response.IsSuccessStatusCode)
            {
                await RefreshMovementsAndStockAsync();

                numQty.Value = 1;
                txtMoveNote.Text = string.Empty;
                cmbMoveType.SelectedIndex = 0;
            }
            else
            {
                MessageBox.Show("فشل تسجيل الحركة.");
            }
        }

        private void Reselect(long itemId)
        {
            foreach (DataGridViewRow row in dgvItems.Rows)
            {
                if (!row.Visible) continue;
                if (row.Cells["colItemID"]?.Value == null) continue;
                if (Convert.ToInt64(row.Cells["colItemID"].Value) != itemId) continue;

                dgvItems.ClearSelection();
                dgvItems.CurrentCell = row.Cells["colItemID"];
                row.Selected = true;
                if (row.Index >= 0)
                    dgvItems.FirstDisplayedScrollingRowIndex = Math.Max(0, row.Index);
                break;
            }
        }

        public async Task FocusOnItemAsync(long itemId)
        {
            try
            {
                _loading = true;
                dgvItems.DataSource = _allItems.Where(x => x.ItemID == itemId).ToList();
                Reselect(itemId);
                await LoadSelectedItemAsync();
            }
            finally
            {
                _loading = false;
            }
        }

        public async Task FocusOnItemByNameAsync(string itemName)
        {
            string safeName = (itemName ?? string.Empty).Trim();
            try
            {
                _loading = true;
                txtSearch.Text = safeName;
                ApplySearchFilter();
                SelectFirstVisibleRow();
                await LoadSelectedItemAsync();
            }
            finally
            {
                _loading = false;
            }
        }

        public async Task RefreshAfterExternalMovementAsync(long? focusItemId = null)
        {
            if (InvokeRequired)
            {
                BeginInvoke(new Action(async () => await RefreshAfterExternalMovementAsync(focusItemId)));
                return;
            }

            long? targetItemId = focusItemId ?? _selectedItemId;
            string currentSearch = txtSearch.Text ?? string.Empty;

            _loading = true;
            try
            {
                dgvItems.SuspendLayout();
                dgvMovements.SuspendLayout();

                _allItems = await _api.GetAsync<List<InventoryItemDto>>("api/inventory/items") ?? new List<InventoryItemDto>();

                txtSearch.Text = currentSearch;
                ApplySearchFilter();

                if (targetItemId.HasValue && targetItemId.Value > 0)
                {
                    if (string.IsNullOrWhiteSpace(currentSearch))
                    {
                        Reselect(targetItemId.Value);
                        await LoadSelectedItemAsync();
                    }
                    else
                    {
                        await FocusOnItemAsync(targetItemId.Value);
                    }
                }
                else
                {
                    SelectFirstVisibleRow();
                    await LoadSelectedItemAsync();
                }
            }
            finally
            {
                dgvMovements.ResumeLayout();
                dgvItems.ResumeLayout();
                _loading = false;
            }

            dgvItems.Refresh();
            dgvMovements.Refresh();
            Invalidate(true);
            Update();
        }

        private async Task RefreshMovementsAndStockAsync()
        {
            if (_selectedItemId == null) return;

            // Re-fetch the item list to get updated stock
            _allItems = await _api.GetAsync<List<InventoryItemDto>>("api/inventory/items") ?? new List<InventoryItemDto>();
            ApplySearchFilter();
            RefreshSelectedRowStock();

            await LoadMovementsForSelectedItemAsync();
            dgvMovements.Refresh();
        }

        private void RefreshSelectedRowStock()
        {
            if (_selectedItemId == null || dgvItems.CurrentRow == null) return;

            var item = _allItems.FirstOrDefault(x => x.ItemID == _selectedItemId.Value);
            if (item != null && dgvItems.CurrentRow.Cells["colStock"] != null)
                dgvItems.CurrentRow.Cells["colStock"].Value = item.Qty;
        }
    }

    // ==========================================
    // DTO definitions added so this form compiles
    // (Adjust these to match your server DTOs if they exist)
    // ==========================================
    public class InventoryItemDto
    {
        public long ItemID { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public double MinLevel { get; set; }
        public bool IsActive { get; set; }
        public double Qty { get; set; }
    }

    public class CreateInventoryItemDto
    {
        public string ItemName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public int MinLevel { get; set; }
    }

    public class UpdateInventoryItemDto
    {
        public string ItemName { get; set; } = string.Empty;
        public string? Unit { get; set; }
        public int MinLevel { get; set; }
        public bool IsActive { get; set; }
    }

    public class AdjustInventoryStockDto
    {
        public string Type { get; set; } = string.Empty; // "IN" or "OUT"
        public double Qty { get; set; }
        public string? Note { get; set; }
    }

    // Existing movement DTO (kept)
    public class InventoryMovementDto
    {
        public DateTime CreatedAt { get; set; }

        public string ItemName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public double Qty { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}