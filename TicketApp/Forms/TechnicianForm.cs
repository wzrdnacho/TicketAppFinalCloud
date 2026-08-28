using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public partial class TechnicianForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();
        private bool _isLoadingGrid = false;

        public TechnicianForm()
        {
            InitializeComponent();
            ApplyArabicStyling(this);
            BuildLayout();

            PaletteMode = PaletteMode.Microsoft365Blue;

            dgvTechs.CurrentCellDirtyStateChanged += dgvTechs_CurrentCellDirtyStateChanged;
            dgvTechs.CellValueChanged += async (s, e) => await dgvTechs_CellValueChangedAsync(s, e);
            dgvTechs.DataError += dgvTechs_DataError;

            _ = LoadTechniciansAsync();
        }

        private async Task LoadTechniciansAsync()
        {
            _isLoadingGrid = true;
            try
            {
                var data = await _api.GetAsync<List<TechnicianDto>>("api/technicians") ?? new List<TechnicianDto>();

                var table = new DataTable();
                table.Columns.Add("TechnicianID", typeof(long));
                table.Columns.Add("TechnicianName", typeof(string));
                table.Columns.Add("IsActive", typeof(int));

                foreach (var tech in data)
                {
                    table.Rows.Add(tech.TechnicianID, tech.TechnicianName, tech.IsActive ? 1 : 0);
                }

                dgvTechs.DataSource = table;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل الفنيين:\n" + ex.Message);
            }
            finally
            {
                _isLoadingGrid = false;
            }
        }

        private async void btnSaveTech_Click(object sender, EventArgs e)
        {
            ValidateChildren();
            this.ActiveControl = null;

            if (string.IsNullOrWhiteSpace(txtTechnicianName.Text))
            {
                MessageBox.Show(this, "أدخل اسم الفني", "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Information);
                txtTechnicianName.Focus();
                return;
            }

            // Using the correct DTO for creating a new record
            var dto = new CreateTechnicianDto
            {
                TechnicianName = txtTechnicianName.Text.Trim(),
                IsActive = chkActive.Checked
            };

            try
            {
                var response = await _api.PostAsync("api/technicians", dto);
                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show(this, "الفني موجود بالفعل أو حدث خطأ:\n" + err, "مكرر", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                txtTechnicianName.Clear();
                chkActive.Checked = true;
                txtTechnicianName.Focus();

                // 1. Refresh the local grid in THIS form
                await LoadTechniciansAsync();

                // 2. THE CRITICAL FIX: Notify the TicketForm to refresh its grid too
                NotifyOpenFormsToRefreshTechnicians();
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل الحفظ:\n" + ex.Message);
            }
        }

        private void NotifyOpenFormsToRefreshTechnicians()
        {
            foreach (Form openForm in Application.OpenForms)
            {
                // Find any open TicketForm
                if (openForm is TicketForm tf)
                {
                    // Safely invoke the refresh method on the UI thread
                    tf.Invoke(new Action(async () => {
                        await tf.LoadTechniciansIntoGridAsync();
                    }));
                }
            }
        }

        private async void btnRefresh_Click(object sender, EventArgs e)
        {
            await LoadTechniciansAsync();
        }

        private async void btnDeleteTech_Click(object sender, EventArgs e)
        {
            if (dgvTechs.CurrentRow == null) return;

            long techId = Convert.ToInt64(dgvTechs.CurrentRow.Cells["TechnicianID"].Value);
            string name = Convert.ToString(dgvTechs.CurrentRow.Cells["TechnicianName"].Value) ?? "";

            var confirm = MessageBox.Show(this, $"حذف فني: {name}?\n\nلا يمكن التراجع عن هذا.", "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

            if (confirm != DialogResult.Yes) return;

            try
            {
                var response = await _api.PostAsync($"api/technicians/delete/{techId}", new { });
                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show(this, $"لا يمكن حذف '{name}'.\nقد يكون مرتبطاً بتذاكر.", "تعذر الحذف", MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }

                await LoadTechniciansAsync();
            }
            catch (Exception ex)
            {
                MessageBox.Show("Delete failed:\n" + ex.Message);
            }
        }

        private void dgvTechs_CurrentCellDirtyStateChanged(object? sender, EventArgs e)
        {
            if (dgvTechs.IsCurrentCellDirty)
                dgvTechs.CommitEdit(DataGridViewDataErrorContexts.Commit);
        }

        private async Task dgvTechs_CellValueChangedAsync(object? sender, DataGridViewCellEventArgs e)
        {
            if (_isLoadingGrid) return;
            if (e.RowIndex < 0) return;

            var colName = dgvTechs.Columns[e.ColumnIndex].Name;
            if (colName != "IsActive") return;

            var row = dgvTechs.Rows[e.RowIndex];
            long techId = Convert.ToInt64(row.Cells["TechnicianID"].Value);

            int isActive = 0;
            var v = row.Cells["IsActive"].Value;
            if (v is bool b) isActive = b ? 1 : 0;
            else if (v == null || v == DBNull.Value) isActive = 0;
            else isActive = Convert.ToInt32(v);

            try
            {
                var dto = new { IsActive = isActive == 1 };
                await _api.PostAsync($"api/technicians/{techId}/status", dto);
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحديث الحالة:\n" + ex.Message);
            }
        }

        private void dgvTechs_DataError(object? sender, DataGridViewDataErrorEventArgs e)
        {
            e.ThrowException = false;
        }

        private void BuildLayout()
        {
            Controls.Clear();

            panelMain.Dock = DockStyle.Fill;
            panelMain.Padding = new Padding(14);
            panelMain.BackColor = Color.FromArgb(245, 247, 250);

            grpAdd.Dock = DockStyle.Top;
            grpAdd.Height = 140;
            grpAdd.Text = "Add Technician";
            grpAdd.StateCommon.Back.Color1 = Color.White;
            grpAdd.StateCommon.Border.Rounding = 10;
            grpAdd.Panel.Padding = new Padding(14);

            flowAdd.Dock = DockStyle.Fill;
            flowAdd.FlowDirection = FlowDirection.LeftToRight;
            flowAdd.WrapContents = false;
            flowAdd.AutoScroll = true;

            lblName.AutoSize = true;
            lblName.Text = "Technician Name";
            lblName.Margin = new Padding(0, 8, 10, 0);

            txtTechnicianName.Width = 420;
            txtTechnicianName.Margin = new Padding(0, 4, 14, 0);

            chkActive.AutoSize = true;
            chkActive.Text = "Active";
            chkActive.Checked = true;
            chkActive.Margin = new Padding(0, 8, 14, 0);

            btnSaveTech.Size = new Size(170, 38);
            btnSaveTech.Values.Text = "Save Technician";
            btnSaveTech.Margin = new Padding(0, 2, 10, 0);
            btnSaveTech.Click -= btnSaveTech_Click;
            btnSaveTech.Click += btnSaveTech_Click;

            btnRefresh.Size = new Size(150, 38);
            btnRefresh.Values.Text = "Refresh";
            btnRefresh.Margin = new Padding(0, 2, 10, 0);
            btnRefresh.Click -= btnRefresh_Click;
            btnRefresh.Click += btnRefresh_Click;

            btnDeleteTech.Size = new Size(160, 38);
            btnDeleteTech.Values.Text = "Delete Selected";
            btnDeleteTech.Margin = new Padding(0, 2, 0, 0);
            btnDeleteTech.Click -= btnDeleteTech_Click;
            btnDeleteTech.Click += btnDeleteTech_Click;

            flowAdd.Controls.Clear();
            flowAdd.Controls.Add(lblName);
            flowAdd.Controls.Add(txtTechnicianName);
            flowAdd.Controls.Add(chkActive);
            flowAdd.Controls.Add(btnSaveTech);
            flowAdd.Controls.Add(btnRefresh);
            flowAdd.Controls.Add(btnDeleteTech);

            grpAdd.Panel.Controls.Clear();
            grpAdd.Panel.Controls.Add(flowAdd);

            grpList.Dock = DockStyle.Fill;
            grpList.Text = "Current Technicians (uncheck Active to hide from tickets)";
            grpList.StateCommon.Back.Color1 = Color.White;
            grpList.StateCommon.Border.Rounding = 10;
            grpList.Panel.Padding = new Padding(14);

            dgvTechs.Dock = DockStyle.Fill;
            dgvTechs.AllowUserToAddRows = false;
            dgvTechs.AllowUserToDeleteRows = false;
            dgvTechs.MultiSelect = false;
            dgvTechs.RowHeadersVisible = false;
            dgvTechs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTechs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTechs.BackgroundColor = Color.White;
            dgvTechs.BorderStyle = BorderStyle.FixedSingle;

            if (dgvTechs.Columns.Count == 0)
            {
                colId.Name = "TechnicianID";
                colId.DataPropertyName = "TechnicianID";
                colId.Visible = false;

                colName.Name = "TechnicianName";
                colName.DataPropertyName = "TechnicianName";
                colName.HeaderText = "الفني";
                colName.ReadOnly = true;

                colActive.Name = "IsActive";
                colActive.DataPropertyName = "IsActive";
                colActive.HeaderText = "Active";
                colActive.TrueValue = 1;
                colActive.FalseValue = 0;
                colActive.FillWeight = 20;

                dgvTechs.Columns.AddRange(new DataGridViewColumn[] { colId, colName, colActive });
            }

            grpList.Panel.Controls.Clear();
            grpList.Panel.Controls.Add(dgvTechs);

            panelMain.Controls.Clear();
            panelMain.Controls.Add(grpList);
            panelMain.Controls.Add(grpAdd);

            Controls.Add(panelMain);
        }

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
                        kl.StateCommon.ShortText.Color1 = Color.Black;
                        var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular);
                        kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold);
                        kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far;
                        kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center;
                        break;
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
                        kgb.RightToLeft = RightToLeft.Yes;
                        kgb.StateCommon.Content.ShortText.Color1 = Color.Black;
                        var capFont = kgb.StateCommon.Content.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular);
                        kgb.StateCommon.Content.ShortText.Font = new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold);
                        break;
                }
            }
            catch { }

            foreach (Control child in root.Controls)
                ApplyArabicStyling(child);
        }
    }

    public class TechnicianDto
    {
        public long TechnicianID { get; set; }
        public string TechnicianName { get; set; } = string.Empty;
        public bool IsActive { get; set; }
    }
}