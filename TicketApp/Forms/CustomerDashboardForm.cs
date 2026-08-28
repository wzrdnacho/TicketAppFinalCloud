using Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicketApp.Client; // Using your API Client namespace

namespace TicketApp.Forms
{
    public class CustomerDashboardForm : KryptonForm
    {
        // Initialize your API Client
        private readonly ApiClient _api = new ApiClient();

        private readonly DataGridView dgv = new DataGridView();
        private readonly System.Windows.Forms.Timer _timer = new System.Windows.Forms.Timer();
        private bool _loading = false;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HostedInTabs { get; set; } = false;

        public event Action<long, string?>? NavigateToTicketsListRequested;

        private readonly List<string> _statuses = new List<string>
        {
            "عطل جديد",
            "قيد الإنتظار",
            "انتظار قطع غيار",
            "إنتظار موافقة العميل",
            "جاري العمل",
            "ملغى",
            "قطع الغيار جاهزة"
        };

        private const string COL_CUSTOMER_ID = "CustomerID";
        private const string COL_CUSTOMER = "Customer";
        private const string COL_TOTAL = "الإجمالي";
        private const string STATUS_GROUP_PREFIX = "__STATUS_GROUP__:";
        private DateTime _lastNavigateAt = DateTime.MinValue;
        private string _lastNavigateKey = string.Empty;

        private bool ShouldProcessNavigate(string key)
        {
            var now = DateTime.UtcNow;
            if (!string.IsNullOrEmpty(_lastNavigateKey) && _lastNavigateKey == key)
            {
                if ((now - _lastNavigateAt) < TimeSpan.FromMilliseconds(800))
                    return false;
            }
            _lastNavigateKey = key;
            _lastNavigateAt = now;
            return true;
        }

        private static string NormalizeText(string? s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Trim()
                  .Replace("\u200F", string.Empty)
                  .Replace("\u200E", string.Empty)
                  .Replace("\u00A0", " ")
                  .Replace("\u0649", "\u064A")
                  .Normalize(System.Text.NormalizationForm.FormC);
        }

        public CustomerDashboardForm()
        {
            Text = "Customer Dashboard";
            Width = 1200;
            Height = 700;
            StartPosition = FormStartPosition.CenterParent;
            PaletteMode = PaletteMode.Microsoft365Blue;

            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.CellSelect;
            dgv.MultiSelect = false;
            dgv.BackgroundColor = Color.White;
            dgv.GridColor = Color.FromArgb(220, 220, 220);
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgv.CellClick += dgv_CellClick;
            Controls.Add(dgv);

            _timer.Interval = 15000;
            _timer.Tick += async (s, e) =>
            {
                if (!Visible) return;
                if (_loading) return;
                await LoadDashboardAsync();
            };

            Shown += async (s, e) =>
            {
                await LoadDashboardAsync();
                _timer.Start();
            };

            FormClosing += (s, e) => _timer.Stop();
        }

        private async Task LoadDashboardAsync()
        {
            try
            {
                _loading = true;

                // API CALL REPLACEMENT
                var dashboardData = await _api.GetAsync<List<CustomerDashboardDto>>("api/dashboard/customers")
                                    ?? new List<CustomerDashboardDto>();

                var dt = new DataTable();
                dt.Columns.Add(COL_CUSTOMER_ID, typeof(long));
                dt.Columns.Add(COL_CUSTOMER, typeof(string));

                foreach (var st in _statuses)
                    dt.Columns.Add(st, typeof(int));

                dt.Columns.Add(COL_TOTAL, typeof(int));

                foreach (var c in dashboardData)
                {
                    var row = dt.NewRow();
                    row[COL_CUSTOMER_ID] = c.CustomerId;
                    row[COL_CUSTOMER] = c.CustomerName;

                    int total = 0;
                    foreach (var st in _statuses)
                    {
                        c.StatusCounts.TryGetValue(st, out int val);
                        row[st] = val;
                        total += val;
                    }

                    row[COL_TOTAL] = total;
                    dt.Rows.Add(row);
                }

                dgv.DataSource = dt;
                dgv.ClearSelection();

                if (dgv.Columns.Contains(COL_CUSTOMER_ID))
                    dgv.Columns[COL_CUSTOMER_ID].Visible = false;

                if (dgv.Columns.Contains(COL_CUSTOMER))
                {
                    var cust = dgv.Columns[COL_CUSTOMER];
                    cust.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    cust.Width = 180;
                    cust.MinimumWidth = 140;
                    cust.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
                }

                foreach (var st in _statuses)
                {
                    if (!dgv.Columns.Contains(st)) continue;
                    dgv.Columns[st].AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    dgv.Columns[st].MinimumWidth = 85;
                }

                if (dgv.Columns.Contains(COL_TOTAL))
                {
                    var totalCol = dgv.Columns[COL_TOTAL];
                    totalCol.AutoSizeMode = DataGridViewAutoSizeColumnMode.None;
                    totalCol.Width = 90;
                    totalCol.MinimumWidth = 80;
                    totalCol.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                }

                foreach (DataGridViewColumn col in dgv.Columns)
                    col.SortMode = DataGridViewColumnSortMode.NotSortable;

                dgv.DefaultCellStyle.BackColor = Color.White;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل البيانات:\n" + ex.Message);
            }
            finally
            {
                _loading = false;
            }
        }

        private void dgv_CellClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (_loading) return;
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;

            var gridCol = dgv.Columns[e.ColumnIndex];
            string colName = gridCol.DataPropertyName;

            DataRowView? drv = dgv.Rows[e.RowIndex].DataBoundItem as DataRowView;

            if (string.IsNullOrWhiteSpace(colName))
            {
                if (drv != null)
                {
                    var tbl = drv.Row.Table;
                    if (!string.IsNullOrWhiteSpace(gridCol.Name) && tbl.Columns.Contains(gridCol.Name))
                        colName = gridCol.Name;
                    else if (!string.IsNullOrWhiteSpace(gridCol.HeaderText) && tbl.Columns.Contains(gridCol.HeaderText))
                        colName = gridCol.HeaderText;
                    else
                    {
                        foreach (DataColumn dc in tbl.Columns)
                        {
                            if (string.Equals(dc.ColumnName.Trim(), gridCol.HeaderText?.Trim() ?? string.Empty, StringComparison.OrdinalIgnoreCase))
                            {
                                colName = dc.ColumnName;
                                break;
                            }
                        }
                    }
                }
                else colName = gridCol.HeaderText ?? string.Empty;
            }

            if (string.IsNullOrWhiteSpace(colName)) return;
            if (colName == COL_CUSTOMER_ID || colName == COL_CUSTOMER) return;

            long customerId;
            if (drv != null)
            {
                var customerIdObj = drv.Row[COL_CUSTOMER_ID];
                if (customerIdObj == null || customerIdObj == DBNull.Value) return;
                customerId = Convert.ToInt64(customerIdObj);
            }
            else
            {
                var customerIdObj = dgv.Rows[e.RowIndex].Cells[COL_CUSTOMER_ID].Value;
                if (customerIdObj == null || customerIdObj == DBNull.Value) return;
                customerId = Convert.ToInt64(customerIdObj);
            }

            object? cellValObj = null;
            if (drv != null && drv.Row.Table.Columns.Contains(colName))
                cellValObj = drv.Row[colName];
            else
                cellValObj = dgv.Rows[e.RowIndex].Cells[e.ColumnIndex].Value;

            int count = (cellValObj == null || cellValObj == DBNull.Value) ? 0 : Convert.ToInt32(cellValObj);
            if (count <= 0) return;

            bool isTotal = string.Equals(NormalizeText(colName), NormalizeText(COL_TOTAL), StringComparison.OrdinalIgnoreCase)
                || string.Equals(NormalizeText(gridCol.Name), NormalizeText(COL_TOTAL), StringComparison.OrdinalIgnoreCase)
                || string.Equals(NormalizeText(gridCol.HeaderText), NormalizeText(COL_TOTAL), StringComparison.OrdinalIgnoreCase);

            if (isTotal)
            {
                var key = $"{customerId}:TOTAL";
                if (ShouldProcessNavigate(key))
                    NavigateToTicketsListRequested?.Invoke(customerId, STATUS_GROUP_PREFIX + string.Join("|", _statuses));
                return;
            }

            string normInput = NormalizeText(colName);
            string? canonical = _statuses.FirstOrDefault(s => string.Equals(NormalizeText(s), normInput, StringComparison.OrdinalIgnoreCase));
            if (canonical == null)
                canonical = _statuses.FirstOrDefault(s => string.Equals(NormalizeText(s), NormalizeText(dgv.Columns[e.ColumnIndex].HeaderText), StringComparison.OrdinalIgnoreCase));
            if (canonical == null)
                canonical = _statuses.FirstOrDefault(s => string.Equals(NormalizeText(s), NormalizeText(gridCol.Name), StringComparison.OrdinalIgnoreCase));
            if (canonical == null)
                canonical = NormalizeText(gridCol.HeaderText ?? colName ?? string.Empty);

            var navKey = $"{customerId}:{NormalizeText(canonical)}";
            if (ShouldProcessNavigate(navKey))
                NavigateToTicketsListRequested?.Invoke(customerId, canonical);
        }
    }

    // ==========================================
    // DTO Classes (Data Shapes for API mapping)
    // ==========================================
    public class CustomerDashboardDto
    {
        public long CustomerId { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public Dictionary<string, int> StatusCounts { get; set; } = new Dictionary<string, int>();
    }
}