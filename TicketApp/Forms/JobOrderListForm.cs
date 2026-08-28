using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos; // Ensure this matches your DTO namespace

namespace TicketApp.Forms
{
    public partial class JobOrderListForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        public JobOrderListForm()
        {
            InitializeComponent();
            ApplyArabicStyling(this);

            // Setup the Grid securely
            SetupGrid();

            this.Load += async (s, e) => await LoadDataAsync();

            // Safely wire up the refresh button if it exists in your designer
            var refreshBtn = Controls.Find("btnRefresh", true).FirstOrDefault();
            if (refreshBtn != null)
            {
                refreshBtn.Click += async (s, e) => await LoadDataAsync();
            }
        }

        private void SetupGrid()
        {
            // THE FIX: We stop searching for a ghost name and use the real "dgvOrders" variable
            dgvOrders.AutoGenerateColumns = false;
            dgvOrders.Columns.Clear();
            dgvOrders.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvOrders.MultiSelect = false;
            dgvOrders.ReadOnly = true;
            dgvOrders.AllowUserToAddRows = false;
            dgvOrders.AllowUserToDeleteRows = false;
            dgvOrders.RowHeadersVisible = false;
            dgvOrders.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvOrders.Columns.Add(new DataGridViewTextBoxColumn { Name = "colId", DataPropertyName = "JobOrderID", HeaderText = "رقم الأمر", FillWeight = 15 });
            dgvOrders.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBranch", DataPropertyName = "BranchName", HeaderText = "الفرع", FillWeight = 20 });
            dgvOrders.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", DataPropertyName = "Status", HeaderText = "الحالة", FillWeight = 15 });
            dgvOrders.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTickets", DataPropertyName = "Tickets", HeaderText = "tickets", FillWeight = 25 });
            dgvOrders.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRemarks", DataPropertyName = "Remarks", HeaderText = "ملاحظات", FillWeight = 25 });

            var contextMenu = new ContextMenuStrip();
            contextMenu.RightToLeft = RightToLeft.Yes;

            var deleteItem = new ToolStripMenuItem("حذف أمر الشغل");
            deleteItem.ForeColor = Color.Red;
            deleteItem.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            deleteItem.Click += async (s, e) => await DeleteSelectedOrderAsync();

            contextMenu.Items.Add(deleteItem);
            dgvOrders.ContextMenuStrip = contextMenu;
        }

        private async Task LoadDataAsync()
        {
            try
            {
                string endpoint = "api/joborders";

                // THE FIX: Use the actual 'cmbStatusFilter' directly instead of searching for it
                if (cmbStatusFilter.SelectedIndex > 0)
                {
                    endpoint += $"?status={Uri.EscapeDataString(cmbStatusFilter.Text)}";
                }

                // THE FIX: Changed JobOrderDto to JobOrderListDto so the grid can read the BranchName!
                var data = await _api.GetAsync<List<JobOrderListDto>>(endpoint) ?? new List<JobOrderListDto>();
                dgvOrders.DataSource = data;
                dgvOrders.ClearSelection();
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل أوامر الشغل:\n" + ex.Message);
            }
        }

        private async Task DeleteSelectedOrderAsync()
        {
            // THE FIX: Talk directly to dgvOrders
            if (dgvOrders.CurrentRow == null)
            {
                MessageBox.Show("من فضلك اختر أمر شغل أولاً.");
                return;
            }

            var cellValue = dgvOrders.CurrentRow.Cells["colId"]?.Value;
            if (cellValue == null || !long.TryParse(cellValue.ToString(), out long orderId))
            {
                MessageBox.Show("لا يمكن تحديد رقم أمر الشغل.");
                return;
            }

            var confirm = MessageBox.Show(
                $"هل أنت متأكد أنك تريد حذف أمر الشغل رقم {orderId}؟\nسيتم فك ارتباط التذاكر بهذا الأمر.",
                "تأكيد الحذف",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                var response = await _api.DeleteAsync($"api/joborders/{orderId}");

                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("تم الحذف بنجاح.");
                    await LoadDataAsync();
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show($"فشل الحذف من الخادم:\n{err}");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show($"فشل الحذف:\n{ex.Message}");
            }
        }

        // =====================================================
        // ARABIC UI STYLING
        // =====================================================
        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f) { f.RightToLeft = RightToLeft.Yes; f.RightToLeftLayout = true; }
            try
            {
                switch (root)
                {
                    case Label lbl: lbl.ForeColor = Color.Black; lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold); lbl.TextAlign = ContentAlignment.MiddleRight; break;
                    case KryptonLabel kl: kl.StateCommon.ShortText.Color1 = Color.Black; var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold); kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far; kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center; break;
                    case DataGridView dgv: dgv.RightToLeft = RightToLeft.Yes; dgv.EnableHeadersVisualStyles = false; dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White; dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold); dgv.DefaultCellStyle.ForeColor = Color.Black; dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular); dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.RowHeadersDefaultCellStyle.BackColor = Color.White; break;
                }
            }
            catch { }
            foreach (Control child in root.Controls) ApplyArabicStyling(child);
        }
    }

    
}