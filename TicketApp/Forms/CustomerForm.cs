using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client; // Using your API Client namespace

namespace TicketApp.Forms
{
    public partial class CustomerForm : KryptonForm
    {
        // Initialize your API Client
        private readonly ApiClient _api = new ApiClient();

        private bool _loadingGrid = false;

        public CustomerForm()
        {
            InitializeComponent();

            ApplyArabicStyling(this);
            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureCustomersGrid();

            // Fire and forget load for constructor
            _ = LoadCustomersAsync();
        }

        private void ConfigureCustomersGrid()
        {
            dgvCustomers.AutoGenerateColumns = false;
            dgvCustomers.Columns.Clear();

            dgvCustomers.AllowUserToAddRows = false;
            dgvCustomers.AllowUserToDeleteRows = false;
            dgvCustomers.AllowUserToResizeRows = false;
            dgvCustomers.RowHeadersVisible = false;
            dgvCustomers.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvCustomers.MultiSelect = false;
            dgvCustomers.ReadOnly = true;

            dgvCustomers.BackgroundColor = Color.White;
            dgvCustomers.BorderStyle = BorderStyle.FixedSingle;
            dgvCustomers.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvCustomers.GridColor = Color.FromArgb(160, 160, 160);

            dgvCustomers.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvCustomers.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvCustomers.ColumnHeadersHeight = 28;
            dgvCustomers.RowTemplate.Height = 26;

            dgvCustomers.EnableHeadersVisualStyles = false;
            dgvCustomers.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvCustomers.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvCustomers.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dgvCustomers.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            var colId = new DataGridViewTextBoxColumn
            {
                Name = "CustomerID",
                HeaderText = "ID",
                DataPropertyName = "CustomerID",
                Visible = false
            };

            var colName = new DataGridViewTextBoxColumn
            {
                Name = "CustomerName",
                HeaderText = "العميل",
                DataPropertyName = "CustomerName",
                ReadOnly = true
            };

            dgvCustomers.Columns.AddRange(new DataGridViewColumn[] { colId, colName });
        }

        private async Task LoadCustomersAsync()
        {
            _loadingGrid = true;
            try
            {
                var data = await _api.GetAsync<List<CustomerDto>>("api/customers") ?? new List<CustomerDto>();

                var table = new DataTable();
                table.Columns.Add("CustomerID", typeof(long));
                table.Columns.Add("CustomerName", typeof(string));

                foreach (var customer in data)
                {
                    table.Rows.Add(customer.CustomerID, customer.CustomerName);
                }

                dgvCustomers.DataSource = table;
                dgvCustomers.ClearSelection();
                dgvCustomers.CurrentCell = null;
                btnDeleteCustomer.Enabled = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل العملاء:\n" + ex.Message);
            }
            finally
            {
                _loadingGrid = false;
            }
        }

        private async void btnSaveCustomer_Click(object sender, EventArgs e)
        {
            ValidateChildren();
            txtCustomerName.Focus();
            this.ActiveControl = null;

            if (string.IsNullOrWhiteSpace(txtCustomerName.Text))
            {
                MessageBox.Show(this, "أدخل اسم العميل", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            var dto = new CreateCustomerDto
            {
                CustomerName = txtCustomerName.Text.Trim()
            };

            try
            {
                var response = await _api.PostAsync("api/customers", dto);

                if (!response.IsSuccessStatusCode)
                {
                    // NEW: Get the full response as a string to see what the server is complaining about
                    string error = await response.Content.ReadAsStringAsync();

                    // If the error string is empty, provide a fallback
                    string displayMessage = string.IsNullOrWhiteSpace(error)
                        ? $"خطأ غير معروف (Status Code: {response.StatusCode})"
                        : error;

                    MessageBox.Show(this, "لا يمكن الحفظ:\n" + displayMessage, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }

                txtCustomerName.Clear();
                await LoadCustomersAsync(); // This will now refresh your list correctly
                MessageBox.Show("تم الحفظ بنجاح!");
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل الحفظ (استثناء):\n" + ex.Message);
            }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadCustomersAsync();
        }

        private async void btnDeleteCustomer_Click(object sender, EventArgs e)
        {
            if (dgvCustomers.CurrentRow == null) return;

            var idObj = dgvCustomers.CurrentRow.Cells["CustomerID"]?.Value;
            if (idObj == null) return;

            long customerId = Convert.ToInt64(idObj);
            string name = Convert.ToString(dgvCustomers.CurrentRow.Cells["CustomerName"]?.Value) ?? "";

            var confirm = MessageBox.Show(this, $"حذف عميل: {name}?\n\nلا يمكن التراجع عن هذا.",
                "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                // Post to delete endpoint since generic ApiClient lacks DeleteAsync
                var response = await _api.PostAsync($"api/customers/delete/{customerId}", new { });

                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show(this, $"لا يمكن حذف '{name}'.\n\n{error}", "تعذر الحذف", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                await LoadCustomersAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Delete failed:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void dgvCustomers_SelectionChanged(object sender, EventArgs e)
        {
            if (_loadingGrid) return;
            btnDeleteCustomer.Enabled = dgvCustomers.CurrentRow != null;
        }

        // =====================================================
        // ARABIC UI STYLING (RTL + bold black labels/headers)
        // =====================================================
        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f)
            {
                f.RightToLeft = RightToLeft.Yes;
                f.RightToLeftLayout = true;
            }

            try
            {
                switch (root)
                {
                    case Label lbl:
                        lbl.ForeColor = Color.Black;
                        lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold);
                        lbl.TextAlign = ContentAlignment.MiddleRight;
                        break;
                    case KryptonLabel kl:
                        {
                            kl.StateCommon.ShortText.Color1 = Color.Black;
                            var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular);
                            kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold);
                            kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far;
                            kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center;
                            break;
                        }
                    case GroupBox gb:
                        gb.ForeColor = Color.Black;
                        gb.Font = new Font(gb.Font.FontFamily, gb.Font.Size, FontStyle.Bold);
                        break;
                    case DataGridView dgv:
                        dgv.RightToLeft = RightToLeft.Yes;
                        dgv.EnableHeadersVisualStyles = false;
                        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
                        dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
                        dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                        dgv.DefaultCellStyle.ForeColor = Color.Black;
                        dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                        dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black;
                        dgv.RowHeadersDefaultCellStyle.BackColor = Color.White;
                        break;
                    case KryptonGroupBox kgb:
                        {
                            kgb.RightToLeft = RightToLeft.Yes;
                            kgb.StateCommon.Content.ShortText.Color1 = Color.Black;
                            var capFont = kgb.StateCommon.Content.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular);
                            kgb.StateCommon.Content.ShortText.Font = new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold);
                            break;
                        }
                }
            }
            catch { }

            foreach (Control child in root.Controls)
                ApplyArabicStyling(child);
        }
    }

    // ==========================================
    // DTO Classes (Data Shapes for API mapping)
    // ==========================================
    public class CustomerDto
    {
        public long CustomerID { get; set; }
        public string CustomerName { get; set; } = string.Empty;
    }

    public class CreateCustomerDto
    {
        public string CustomerName { get; set; } = string.Empty;
    }
}