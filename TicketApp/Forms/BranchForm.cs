using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using System.ComponentModel;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public partial class BranchForm : KryptonForm
    {
        // Add this at the top of your class
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public TicketForm? AssociatedTicketForm { get; set; }
        private readonly ApiClient _api = new ApiClient();

        public sealed class LookupItem
        {
            public long Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public LookupItem() { }
            public LookupItem(long id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }

        private bool _loading = false;

        public BranchForm()
        {
            InitializeComponent();

            ApplyArabicStyling(this);
            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureBranchesGrid();

            _ = LoadCustomersAsync();
            _ = LoadBranchLinksAsync();
        }

        private void ConfigureBranchesGrid()
        {
            dgvBranchLinks.AutoGenerateColumns = false;
            dgvBranchLinks.Columns.Clear();
            dgvBranchLinks.AllowUserToAddRows = false;
            dgvBranchLinks.AllowUserToDeleteRows = false;
            dgvBranchLinks.AllowUserToResizeRows = false;
            dgvBranchLinks.RowHeadersVisible = false;
            dgvBranchLinks.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvBranchLinks.MultiSelect = false;
            dgvBranchLinks.ReadOnly = true;
            dgvBranchLinks.BackgroundColor = Color.White;
            dgvBranchLinks.BorderStyle = BorderStyle.FixedSingle;
            dgvBranchLinks.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvBranchLinks.GridColor = Color.FromArgb(160, 160, 160);
            dgvBranchLinks.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvBranchLinks.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvBranchLinks.ColumnHeadersHeight = 28;
            dgvBranchLinks.RowTemplate.Height = 26;
            dgvBranchLinks.EnableHeadersVisualStyles = false;
            dgvBranchLinks.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvBranchLinks.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvBranchLinks.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dgvBranchLinks.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            var colBranchId = new DataGridViewTextBoxColumn { Name = "BranchID", DataPropertyName = "BranchID", Visible = false };
            var colCustomerId = new DataGridViewTextBoxColumn { Name = "CustomerID", DataPropertyName = "CustomerID", Visible = false };
            var colCustomer = new DataGridViewTextBoxColumn { Name = "CustomerName", HeaderText = "العميل", DataPropertyName = "CustomerName", ReadOnly = true, FillWeight = 45 };
            var colBranch = new DataGridViewTextBoxColumn { Name = "BranchName", HeaderText = "الفرع", DataPropertyName = "BranchName", ReadOnly = true, FillWeight = 55 };

            dgvBranchLinks.Columns.AddRange(new DataGridViewColumn[] { colBranchId, colCustomerId, colCustomer, colBranch });

            dgvBranchLinks.SelectionChanged += (s, e) => { btnDeleteBranch.Enabled = dgvBranchLinks.CurrentRow != null; };
        }

        private async Task LoadCustomersAsync()
        {
            try
            {
                var list = await _api.GetAsync<List<LookupItem>>("api/customers/lookup") ?? new List<LookupItem>();
                cmbCustomer.DataSource = list;
                cmbCustomer.DisplayMember = nameof(LookupItem.Name);
                cmbCustomer.ValueMember = nameof(LookupItem.Id);
                cmbCustomer.SelectedIndex = list.Count > 0 ? 0 : -1;
            }
            catch (Exception ex) { MessageBox.Show("فشل تحميل العملاء:\n" + ex.Message); }
        }

        private async Task LoadBranchLinksAsync()
        {
            _loading = true;
            try
            {
                // Updated to use the correct endpoint that we will add to your Controller
                var data = await _api.GetAsync<List<BranchLinkDto>>("api/branches/links") ?? new List<BranchLinkDto>();
                var table = new DataTable();
                table.Columns.Add("BranchID", typeof(long));
                table.Columns.Add("CustomerID", typeof(long));
                table.Columns.Add("CustomerName", typeof(string));
                table.Columns.Add("BranchName", typeof(string));
                foreach (var item in data) table.Rows.Add(item.BranchID, item.CustomerID, item.CustomerName, item.BranchName);
                dgvBranchLinks.DataSource = table;
                dgvBranchLinks.ClearSelection();
                btnDeleteBranch.Enabled = false;
            }
            catch (Exception ex) { MessageBox.Show("فشل تحميل الفروع:\n" + ex.Message); }
            finally { _loading = false; }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadCustomersAsync();
            await LoadBranchLinksAsync();
        }



        private async void cmbCustomer_SelectedValueChanged(object sender, EventArgs e)
        {
            if (cmbCustomer.SelectedValue != null)
            {
                // This re-fetches branches every time you pick a different customer
                await LoadBranchLinksAsync();
            }
        }
        private async void btnSaveBranch_Click(object sender, EventArgs e)
        {
            if (string.IsNullOrWhiteSpace(txtBranchName.Text) || cmbCustomer.SelectedValue == null)
            {
                MessageBox.Show("يرجى إدخال اسم الفرع واختيار العميل.");
                return;
            }

            var dto = new CreateBranchDto { CustomerId = Convert.ToInt64(cmbCustomer.SelectedValue), BranchName = txtBranchName.Text.Trim() };
            try
            {
                var response = await _api.PostAsync("api/branches", dto);
                if (response.IsSuccessStatusCode)
                {
                    txtBranchName.Clear();

                    // Refresh local data
                    await LoadBranchLinksAsync();

                    // Notify other open forms to refresh their branch lists
                    NotifyOpenFormsToRefreshBranches();

                    MessageBox.Show("تم الحفظ بنجاح!");
                }
                else
                {
                    MessageBox.Show("فشل الحفظ: " + await response.Content.ReadAsStringAsync());
                }
            }
            catch (Exception ex) { MessageBox.Show(ex.Message); }
        }


        private void NotifyOpenFormsToRefreshBranches()
        {
            // Check if we have a valid, open ticket form
            if (AssociatedTicketForm != null && !AssociatedTicketForm.IsDisposed)
            {
                // Safely ask the form for its current customer ID
                var cid = AssociatedTicketForm.CurrentCustomerId;

                // Tell it to reload
                _ = AssociatedTicketForm.LoadBranchesAsync(cid);
            }
        }

        private async void btnDeleteBranch_Click(object sender, EventArgs e)
        {
            if (dgvBranchLinks.CurrentRow == null) return;
            long branchId = Convert.ToInt64(dgvBranchLinks.CurrentRow.Cells["BranchID"].Value);

            var confirm = MessageBox.Show("هل أنت متأكد من حذف هذا الفرع؟", "تأكيد", MessageBoxButtons.YesNo);
            if (confirm != DialogResult.Yes) return;

            try
            {
                // Corrected to use DELETE instead of POST
                var response = await _api.DeleteAsync($"api/branches/{branchId}");
                if (response.IsSuccessStatusCode) await LoadBranchLinksAsync();
                else MessageBox.Show("تعذر الحذف.");
            }
            catch (Exception ex) { MessageBox.Show("فشل الحذف:\n" + ex.Message); }
        }

        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f) { f.RightToLeft = RightToLeft.Yes; f.RightToLeftLayout = true; }
            try
            {
                switch (root)
                {
                    case Label lbl: lbl.ForeColor = Color.Black; lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold); lbl.TextAlign = ContentAlignment.MiddleRight; break;
                    case KryptonLabel kl: kl.StateCommon.ShortText.Color1 = Color.Black; kl.StateCommon.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold); break;
                    case DataGridView dgv: dgv.RightToLeft = RightToLeft.Yes; break;
                }
            }
            catch { }
            foreach (Control child in root.Controls) ApplyArabicStyling(child);
        }
    }


    
}