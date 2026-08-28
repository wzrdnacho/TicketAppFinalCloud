using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos; // Ensure your DTO namespace is accessible

namespace TicketApp.Forms
{
    public class InventoryWarehouseMovementsForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        private readonly DataGridView dgvLog = new DataGridView();
        private readonly DateTimePicker dtFrom = new DateTimePicker();
        private readonly DateTimePicker dtTo = new DateTimePicker();
        private readonly CheckBox chkDateFilter = new CheckBox();
        private readonly KryptonTextBox txtSearch = new KryptonTextBox();
        private readonly KryptonButton btnRefresh = new KryptonButton();
        private readonly KryptonButton btnClear = new KryptonButton();
        private readonly Krypton.Toolkit.KryptonComboBox cmbCustomerFilter = new Krypton.Toolkit.KryptonComboBox();

        private bool _loading = false;

        public InventoryWarehouseMovementsForm()
        {
            InitializeLayout();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureGrid();

            btnRefresh.Click += async (s, e) => await LoadLogAsync();
            btnClear.Click += async (s, e) => await ClearFiltersAsync();
            txtSearch.TextChanged += async (s, e) =>
            {
                if (_loading) return;
                await LoadLogAsync();
            };
            chkDateFilter.CheckedChanged += async (s, e) =>
            {
                ToggleDateFilter();
                if (!_loading) await LoadLogAsync();
            };

            ToggleDateFilter();

            // Fire and forget loads for constructor
            _ = LoadCustomersAsync();
            _ = LoadLogAsync();
        }

        private void InitializeLayout()
        {
            Font = new Font("Segoe UI", 9.75F);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1350, 780);
            MinimumSize = new Size(1100, 650);
            Text = "سجل حركات المخزن";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12),
                RightToLeft = RightToLeft.Yes
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 82F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var filters = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 8,
                RowCount = 2,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 110F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 55F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 120F));
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180F)); // customer filter
            filters.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            filters.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));

            Label MakeLbl(string text) => new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black
            };

            chkDateFilter.Text = "فلتر التاريخ";
            chkDateFilter.Dock = DockStyle.Fill;
            chkDateFilter.TextAlign = ContentAlignment.MiddleRight;
            chkDateFilter.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            chkDateFilter.ForeColor = Color.Black;

            dtFrom.Dock = DockStyle.Fill;
            dtFrom.Format = DateTimePickerFormat.Short;
            dtFrom.Value = DateTime.Today.AddDays(-30);

            dtTo.Dock = DockStyle.Fill;
            dtTo.Format = DateTimePickerFormat.Short;
            dtTo.Value = DateTime.Today;

            txtSearch.Dock = DockStyle.Fill;
            txtSearch.CueHint.CueHintText = "ابحث باسم الصنف أو الملاحظة...";

            cmbCustomerFilter.Dock = DockStyle.Fill;
            cmbCustomerFilter.Items.Clear();
            cmbCustomerFilter.CueHint.CueHintText = "كل العملاء";
            cmbCustomerFilter.SelectedIndexChanged += async (s, e) =>
            {
                if (_loading) return;
                await LoadLogAsync();
            };

            btnRefresh.Text = "تحديث";
            btnRefresh.Dock = DockStyle.Fill;
            btnClear.Text = "مسح الفلاتر";
            btnClear.Dock = DockStyle.Fill;
            StyleButton(btnRefresh);
            StyleButton(btnClear);

            filters.Controls.Add(chkDateFilter, 0, 0);
            filters.Controls.Add(dtFrom, 1, 0);
            filters.Controls.Add(MakeLbl("من:"), 2, 0);
            filters.Controls.Add(dtTo, 3, 0);
            filters.Controls.Add(MakeLbl("إلى:"), 4, 0);
            filters.Controls.Add(btnRefresh, 5, 0);
            filters.Controls.Add(cmbCustomerFilter, 6, 0);
            filters.Controls.Add(txtSearch, 7, 0);
            filters.Controls.Add(btnClear, 5, 1);

            dgvLog.Dock = DockStyle.Fill;
            dgvLog.BackgroundColor = Color.White;
            dgvLog.BorderStyle = BorderStyle.FixedSingle;
            dgvLog.RightToLeft = RightToLeft.Yes;
            dgvLog.ReadOnly = true;
            dgvLog.AllowUserToAddRows = false;
            dgvLog.AllowUserToDeleteRows = false;
            dgvLog.RowHeadersVisible = false;
            dgvLog.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvLog.MultiSelect = false;

            root.Controls.Add(filters, 0, 0);
            root.Controls.Add(dgvLog, 0, 1);
            Controls.Add(root);
        }

        private void ConfigureGrid()
        {
            dgvLog.AutoGenerateColumns = false;
            dgvLog.Columns.Clear();
            dgvLog.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dgvLog.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvLog.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvLog.ColumnHeadersHeight = 44;
            dgvLog.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCreatedAt", DataPropertyName = "CreatedAt", HeaderText = "التاريخ", FillWeight = 18, ReadOnly = true });
            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCustomer", DataPropertyName = "CustomerName", HeaderText = "العميل", FillWeight = 18, ReadOnly = true });
            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItemName", DataPropertyName = "ItemName", HeaderText = "اسم الصنف", FillWeight = 26, ReadOnly = true });
            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "colMoveType", DataPropertyName = "Type", HeaderText = "النوع", FillWeight = 18, ReadOnly = true });
            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "acolQuantity", DataPropertyName = "Qty", HeaderText = "الكمية", FillWeight = 12, ReadOnly = true });
            dgvLog.Columns.Add(new DataGridViewTextBoxColumn { Name = "colNote", DataPropertyName = "Note", HeaderText = "ملاحظة", FillWeight = 30, ReadOnly = true });
        }

        private async Task LoadCustomersAsync()
        {
            _loading = true;
            try
            {
                cmbCustomerFilter.Items.Add("كل العملاء");
                var customers = await _api.GetAsync<List<CustomerDto>>("api/customers") ?? new List<CustomerDto>();

                foreach (var c in customers)
                {
                    cmbCustomerFilter.Items.Add($"{c.CustomerID}|{c.CustomerName}");
                }

                cmbCustomerFilter.SelectedIndex = 0;
            }
            catch { }
            finally
            {
                _loading = false;
            }
        }

        private void ToggleDateFilter()
        {
            bool enabled = chkDateFilter.Checked;
            dtFrom.Enabled = enabled;
            dtTo.Enabled = enabled;
        }

        private async Task ClearFiltersAsync()
        {
            _loading = true;

            chkDateFilter.Checked = false;
            dtFrom.Value = DateTime.Today.AddDays(-30);
            dtTo.Value = DateTime.Today;
            txtSearch.Text = string.Empty;
            if (cmbCustomerFilter.Items.Count > 0) cmbCustomerFilter.SelectedIndex = 0;

            _loading = false;
            await LoadLogAsync();
        }

        private async Task LoadLogAsync()
        {
            _loading = true;
            try
            {
                string endpoint = "api/inventory/movements/all?";
                var queryParams = new List<string>();

                if (chkDateFilter.Checked)
                {
                    DateTime from = dtFrom.Value.Date;
                    DateTime to = dtTo.Value.Date;
                    if (to < from)
                    {
                        MessageBox.Show("تاريخ النهاية يجب أن يكون أكبر من أو يساوي تاريخ البداية.");
                        return;
                    }
                    queryParams.Add($"from={from:yyyy-MM-dd}");
                    queryParams.Add($"to={to.AddDays(1):yyyy-MM-dd}");
                }

                try
                {
                    if (cmbCustomerFilter.SelectedItem != null && cmbCustomerFilter.SelectedIndex > 0)
                    {
                        var sel = cmbCustomerFilter.SelectedItem.ToString() ?? "";
                        var parts = sel.Split('|');
                        if (parts.Length > 0 && long.TryParse(parts[0], out var custId))
                        {
                            queryParams.Add($"customerId={custId}");
                        }
                    }
                }
                catch { }

                string search = (txtSearch.Text ?? string.Empty).Trim();
                if (!string.IsNullOrWhiteSpace(search))
                {
                    queryParams.Add($"search={Uri.EscapeDataString(search)}");
                }

                endpoint += string.Join("&", queryParams);

                var movements = await _api.GetAsync<List<DetailedInventoryMovementDto>>(endpoint) ?? new List<DetailedInventoryMovementDto>();

                // Format type for UI display
                foreach (var m in movements)
                {
                    if (m.Type == "IN") m.Type = "إضافة للمخزن";
                    if (m.Type == "OUT") m.Type = "صرف من المخزن";
                }

                dgvLog.DataSource = movements;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل السجل:\n" + ex.Message);
            }
            finally
            {
                _loading = false;
            }
        }

        private static void StyleButton(KryptonButton button)
        {
            button.StateCommon.Content.ShortText.Color1 = Color.White;
            button.StateCommon.Content.ShortText.Color2 = Color.White;
            button.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }
    }

    // ==========================================
    // DTO Classes (Ensure this exists in your API project)
    // ==========================================
    public class DetailedInventoryMovementDto
    {
        public DateTime CreatedAt { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string ItemName { get; set; } = string.Empty;
        public string Type { get; set; } = string.Empty;
        public double Qty { get; set; }
        public string Note { get; set; } = string.Empty;
    }
}