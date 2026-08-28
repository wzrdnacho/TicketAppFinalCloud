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
    public partial class WorkshopTicketsForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();
        private readonly System.Windows.Forms.Timer _autoRefreshTimer = new System.Windows.Forms.Timer();
        private DateTime _lastRefresh = DateTime.MinValue;
        private bool _loading = false;

        public WorkshopTicketsForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            dgvWorkshop.AutoGenerateColumns = false;
            dgvWorkshop.DataError += (s, e) => { e.ThrowException = false; };

            BuildColumns();

            btnRefresh.Click += async (s, e) => await LoadWorkshopTicketsAsync();
            btnRequestEdit.Click += async (s, e) => await RequestEditForSelectedTicketAsync();

            txtSearch.TextChanged += (s, e) =>
            {
                if (_loading) return;
                ApplyFilter();
            };

            dgvWorkshop.CellDoubleClick += async (s, e) =>
            {
                if (e.RowIndex < 0) return;
                await RequestEditForSelectedTicketAsync();
            };

            _autoRefreshTimer.Interval = 15000;
            _autoRefreshTimer.Tick += async (s, e) =>
            {
                if (_loading) return;
                if (!Visible) return;
                if (ActiveControl == txtSearch) return;
                if ((DateTime.Now - _lastRefresh).TotalSeconds < 10) return;
                await LoadWorkshopTicketsAsync();
            };

            Shown += (s, e) => _autoRefreshTimer.Start();
            FormClosing += (s, e) => _autoRefreshTimer.Stop();

            _ = LoadWorkshopTicketsAsync();
        }

        private void BuildColumns()
        {
            dgvWorkshop.Columns.Clear();
            dgvWorkshop.AllowUserToResizeColumns = false;
            dgvWorkshop.AllowUserToResizeRows = false;
            dgvWorkshop.RowHeadersVisible = false;
            dgvWorkshop.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            dgvWorkshop.Columns.Add(MakeTextCol("TicketNumber", "رقم التذكرة", 8, 90));
            dgvWorkshop.Columns.Add(MakeTextCol("CallDate", "تاريخ البلاغ", 10, 110));
            dgvWorkshop.Columns.Add(MakeTextCol("CustomerName", "العميل", 12, 120));
            dgvWorkshop.Columns.Add(MakeTextCol("BranchName", "الفرع", 10, 110));
            dgvWorkshop.Columns.Add(MakeTextCol("Equipment", "المعدة", 12, 120));
            dgvWorkshop.Columns.Add(MakeTextCol("Issue", "وصف العطل", 20, 160));
            dgvWorkshop.Columns.Add(MakeTextCol("SpareParts", "قطع الغيار", 16, 140));
            dgvWorkshop.Columns.Add(MakeTextCol("Status", "الحالة", 12, 120));
        }

        private DataGridViewTextBoxColumn MakeTextCol(string prop, string header, float fillWeight, int minWidth)
        {
            return new DataGridViewTextBoxColumn
            {
                Name = prop,
                DataPropertyName = prop,
                HeaderText = header,
                ReadOnly = true,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill,
                FillWeight = fillWeight,
                MinimumWidth = minWidth,
                Resizable = DataGridViewTriState.False
            };
        }

        private async Task LoadWorkshopTicketsAsync()
        {
            _loading = true;
            try
            {
                var data = await _api.GetAsync<List<TicketListItemDto>>("api/workshop/tickets") ?? new List<TicketListItemDto>();

                var dt = new DataTable();
                dt.Columns.Add("TicketNumber", typeof(long));
                dt.Columns.Add("CallDate", typeof(DateTime));
                dt.Columns.Add("CustomerName", typeof(string));
                dt.Columns.Add("BranchName", typeof(string));
                dt.Columns.Add("Equipment", typeof(string));
                dt.Columns.Add("Issue", typeof(string));
                dt.Columns.Add("SpareParts", typeof(string));
                dt.Columns.Add("Status", typeof(string));

                foreach (var t in data)
                {
                    dt.Rows.Add(t.TicketNumber, t.CallDate, t.CustomerName, t.BranchName, t.Equipment, t.Issue, t.SpareParts, t.Status);
                }

                dgvWorkshop.DataSource = dt;
                ApplyFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل تذاكر الورشة:\n" + ex.Message);
            }
            finally
            {
                _loading = false;
                _lastRefresh = DateTime.Now;
            }
        }

        private void ApplyFilter()
        {
            if (dgvWorkshop.DataSource is not DataTable dt) return;

            string q = (txtSearch.Text ?? "").Trim().Replace("'", "''");
            if (string.IsNullOrWhiteSpace(q))
            {
                dt.DefaultView.RowFilter = "";
                return;
            }

            dt.DefaultView.RowFilter =
                $"Convert([TicketNumber], 'System.String') LIKE '%{q}%'" +
                $" OR [CustomerName] LIKE '%{q}%'" +
                $" OR [BranchName] LIKE '%{q}%'" +
                $" OR [Equipment] LIKE '%{q}%'" +
                $" OR [Issue] LIKE '%{q}%'" +
                $" OR [SpareParts] LIKE '%{q}%'" +
                $" OR [Status] LIKE '%{q}%'";
        }

        private long? GetSelectedTicketNumber()
        {
            if (dgvWorkshop.CurrentRow == null) return null;
            var v = dgvWorkshop.CurrentRow.Cells["TicketNumber"]?.Value;
            if (v == null) return null;
            if (!long.TryParse(v.ToString(), out var no)) return null;
            return no;
        }

        private async Task RequestEditForSelectedTicketAsync()
        {
            var ticketNo = GetSelectedTicketNumber();
            if (ticketNo == null) return;

            var remark = PromptRemark(this, "طلب تعديل للإدارة", "اكتب ملاحظة / سبب طلب التعديل (اختياري):");
            if (remark == null) return;

            try
            {
                var dto = new WorkshopEditRequestDto { Remark = remark };
                var response = await _api.PostAsync($"api/workshop/tickets/{ticketNo.Value}/request-edit", dto);

                if (response.IsSuccessStatusCode)
                    MessageBox.Show("تم إرسال طلب التعديل إلى الإدارة.");
                else
                    MessageBox.Show("فشل إرسال الطلب.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل إرسال الطلب:\n" + ex.Message);
            }
        }

        private static string? PromptRemark(IWin32Window owner, string title, string caption)
        {
            using var f = new Form
            {
                Text = title,
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                ClientSize = new Size(520, 220),
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true
            };

            var lbl = new Label { Text = caption, Dock = DockStyle.Top, Height = 36, TextAlign = ContentAlignment.MiddleRight, Font = new Font("Segoe UI", 10F, FontStyle.Bold) };
            var txt = new TextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Segoe UI", 10F) };
            var pnlButtons = new Panel { Dock = DockStyle.Bottom, Height = 44 };

            var btnOk = new Button { Text = "إرسال", DialogResult = DialogResult.OK, Width = 110, Height = 30, Left = 10, Top = 7 };
            var btnCancel = new Button { Text = "إلغاء", DialogResult = DialogResult.Cancel, Width = 110, Height = 30, Left = 130, Top = 7 };

            btnOk.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            btnCancel.Anchor = AnchorStyles.Right | AnchorStyles.Bottom;
            btnCancel.Left = f.ClientSize.Width - btnCancel.Width - 10;
            btnOk.Left = btnCancel.Left - btnOk.Width - 10;

            pnlButtons.Controls.Add(btnOk);
            pnlButtons.Controls.Add(btnCancel);

            f.Controls.Add(txt);
            f.Controls.Add(pnlButtons);
            f.Controls.Add(lbl);

            f.AcceptButton = btnOk;
            f.CancelButton = btnCancel;

            var result = f.ShowDialog(owner);
            if (result != DialogResult.OK) return null;

            return (txt.Text ?? "").Trim();
        }
    }

    public class WorkshopEditRequestDto
    {
        public string Remark { get; set; } = string.Empty;
    }
}