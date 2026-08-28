using Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Net.Http.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicketApp.Client; // Using your API Client namespace

namespace TicketApp.Forms
{
    public partial class JobOrderForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        private const long AllLookupId = 0;
        private const string AllBranchesText = "كل الفروع";
        private const string AllCustomersText = "كل العملاء";

        public sealed class LookupItem
        {
            public long Id { get; set; }
            public string Name { get; set; } = string.Empty;
            public LookupItem() { }
            public LookupItem(long id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }

        private bool _loadingCombos = false;
        private bool _loadingGridChecks = false;

        private long? _jobOrderId = null;

        // Print state
        private List<JobOrderPrintLineDto> _printLines = new();
        private int _printIndex = 0;

        private readonly string[] FilterOptions =
        {
            "الكل",
            "عطل جديد",
            "قيد الإنتظار",
            "انتظار قطع غيار",
            "إنتظار موافقة العميل",
            "جاري العمل",
            "ملغى",
            "تم الإصلاح",
            "قطع الغيار جاهزة"
        };

        public JobOrderForm()
        {
            InitializeComponent();

            ApplyArabicStyling(this);

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureTicketsGrid();

            cmbBranch.SelectedValueChanged += async (s, e) => await cmbBranch_SelectedValueChangedAsync();
            cmbCustomer.SelectedValueChanged += async (s, e) => await cmbCustomer_SelectedValueChangedAsync();

            cmbStatusFilter.Items.Clear();
            cmbStatusFilter.Items.AddRange(FilterOptions);
            cmbStatusFilter.SelectedIndex = 0;
            cmbStatusFilter.SelectedValueChanged += async (s, e) =>
            {
                if (_loadingCombos) return;
                await ReloadTicketsAsync();
            };

            _ = LoadAllBranchesAsync();
        }

        public JobOrderForm(long jobOrderId) : this()
        {
            _jobOrderId = jobOrderId;
            _ = LoadJobOrderForEditAsync();
        }

        private void ConfigureTicketsGrid()
        {
            dgvTickets.AutoGenerateColumns = false;
            dgvTickets.Columns.Clear();
            dgvTickets.AllowUserToAddRows = false;
            dgvTickets.AllowUserToDeleteRows = false;
            dgvTickets.AllowUserToResizeRows = false;
            dgvTickets.RowHeadersVisible = false;
            dgvTickets.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTickets.MultiSelect = false;
            dgvTickets.BackgroundColor = Color.White;
            dgvTickets.BorderStyle = BorderStyle.FixedSingle;
            dgvTickets.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvTickets.GridColor = Color.FromArgb(160, 160, 160);
            dgvTickets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTickets.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgvTickets.ColumnHeadersHeight = 28;
            dgvTickets.RowTemplate.Height = 26;
            dgvTickets.EnableHeadersVisualStyles = false;
            dgvTickets.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvTickets.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvTickets.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvTickets.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            var colSel = new DataGridViewCheckBoxColumn { Name = "colSel", HeaderText = "", Width = 40, AutoSizeMode = DataGridViewAutoSizeColumnMode.None };
            var colTicket = new DataGridViewTextBoxColumn { Name = "colTicket", DataPropertyName = "TicketNumber", HeaderText = "ticket #", FillWeight = 12, ReadOnly = true };
            var colCustomer = new DataGridViewTextBoxColumn { Name = "colCustomer", DataPropertyName = "CustomerName", HeaderText = "العميل", FillWeight = 18, ReadOnly = true };
            var colEquip = new DataGridViewTextBoxColumn { Name = "colEquip", DataPropertyName = "Equipment", HeaderText = "المعده", FillWeight = 25, ReadOnly = true };
            var colIssue = new DataGridViewTextBoxColumn { Name = "colIssue", DataPropertyName = "Issue", HeaderText = "وصف العطل", FillWeight = 30, ReadOnly = true };
            var colSpare = new DataGridViewTextBoxColumn { Name = "colSpare", DataPropertyName = "SpareParts", HeaderText = "قطع الغيار", FillWeight = 15, ReadOnly = true };

            dgvTickets.Columns.AddRange(new DataGridViewColumn[] { colSel, colTicket, colCustomer, colEquip, colIssue, colSpare });

            dgvTickets.CurrentCellDirtyStateChanged += (s, e) =>
            {
                if (dgvTickets.IsCurrentCellDirty)
                    dgvTickets.CommitEdit(DataGridViewDataErrorContexts.Commit);
            };

            dgvTickets.CellValueChanged += (s, e) =>
            {
                if (_loadingGridChecks) return;
                if (e.RowIndex < 0) return;
                if (dgvTickets.Columns[e.ColumnIndex].Name != "colSel") return;
                UpdateSelectAllStateFromRows();
            };
        }

        private long? GetSelectedBranchId() => cmbBranch.SelectedItem is LookupItem li && li.Id > AllLookupId ? li.Id : null;
        private string? GetSelectedBranchName() => cmbBranch.SelectedItem is LookupItem li ? li.Name : null;
        private bool IsAllBranchesSelected() => cmbBranch.SelectedItem is LookupItem li && li.Id == AllLookupId;
        private long? GetSelectedCustomerId() => cmbCustomer.SelectedItem is LookupItem li && li.Id > AllLookupId ? li.Id : null;

        private async Task LoadAllBranchesAsync()
        {
            _loadingCombos = true;
            try
            {
                var branches = new List<LookupItem> { new LookupItem(AllLookupId, AllBranchesText) };

                // THE FIX: Removed the failing "/lookup" route and mapped from the standard BranchDto
                var data = await _api.GetAsync<List<TicketApp.Server.Dtos.BranchDto>>("api/branches") ?? new();
                foreach (var b in data)
                {
                    branches.Add(new LookupItem(b.BranchID, b.BranchName));
                }

                cmbBranch.DataSource = branches;
                cmbBranch.DisplayMember = nameof(LookupItem.Name);
                cmbBranch.ValueMember = nameof(LookupItem.Id);
                cmbBranch.SelectedIndex = branches.Count > 0 ? 0 : -1;

                cmbCustomer.DataSource = null;
            }
            finally
            {
                _loadingCombos = false;
                await BranchChangedReloadAsync();
            }
        }

        private async Task LoadCustomersForBranchNameAsync(string branchName)
        {
            _loadingCombos = true;
            try
            {
                var customers = new List<LookupItem> { new LookupItem(AllLookupId, AllCustomersText) };

                // THE FIX: Removed the failing "/lookup" route and mapped from the standard CustomerDto
                var data = await _api.GetAsync<List<TicketApp.Server.Dtos.CustomerDto>>("api/customers") ?? new();
                foreach (var c in data)
                {
                    customers.Add(new LookupItem(c.CustomerID, c.CustomerName));
                }

                cmbCustomer.DataSource = customers;
                cmbCustomer.DisplayMember = nameof(LookupItem.Name);
                cmbCustomer.ValueMember = nameof(LookupItem.Id);
                cmbCustomer.SelectedIndex = customers.Count > 0 ? 0 : -1;
            }
            finally
            {
                _loadingCombos = false;
            }
        }

        private async Task cmbBranch_SelectedValueChangedAsync()
        {
            if (_loadingCombos) return;
            await BranchChangedReloadAsync();
        }

        private async Task BranchChangedReloadAsync()
        {
            var bn = GetSelectedBranchName();
            if (string.IsNullOrWhiteSpace(bn))
            {
                dgvTickets.DataSource = null;
                cmbCustomer.DataSource = null;
                return;
            }

            await LoadCustomersForBranchNameAsync(bn);
            await ReloadTicketsAsync();
        }

        private async Task cmbCustomer_SelectedValueChangedAsync()
        {
            if (_loadingCombos) return;
            await ReloadTicketsAsync();
        }

        private async Task ReloadTicketsAsync()
        {
            var bn = GetSelectedBranchName();
            bool allBranches = IsAllBranchesSelected();

            if (!allBranches && string.IsNullOrWhiteSpace(bn))
            {
                dgvTickets.DataSource = null;
                return;
            }

            long customerId = GetSelectedCustomerId() ?? 0;
            await LoadTicketsAsync(allBranches ? null : bn, customerId);
        }

        private async Task LoadTicketsAsync(string? branchName, long customerId)
        {
            string filter = cmbStatusFilter.Text ?? "الكل";

            string endpoint = $"api/joborders/candidates?status={Uri.EscapeDataString(filter)}";
            if (!string.IsNullOrWhiteSpace(branchName)) endpoint += $"&branchName={Uri.EscapeDataString(branchName)}";
            if (customerId > 0) endpoint += $"&customerId={customerId}";

            try
            {
                var candidates = await _api.GetAsync<List<JobOrderCandidateDto>>(endpoint) ?? new List<JobOrderCandidateDto>();

                dgvTickets.Rows.Clear();
                foreach (var c in candidates)
                {
                    dgvTickets.Rows.Add(false, c.TicketNumber, c.CustomerName, c.Equipment, c.Issue, c.SpareParts);
                }

                _loadingGridChecks = true;
                chkSelectAll.Checked = false;
                _loadingGridChecks = false;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل التذاكر:\n" + ex.Message);
            }
        }

        private void chkSelectAll_CheckedChanged(object? sender, EventArgs e)
        {
            if (_loadingGridChecks) return;

            _loadingGridChecks = true;
            bool target = chkSelectAll.Checked;
            foreach (DataGridViewRow row in dgvTickets.Rows)
                row.Cells["colSel"].Value = target;
            _loadingGridChecks = false;
        }

        private void UpdateSelectAllStateFromRows()
        {
            _loadingGridChecks = true;
            if (dgvTickets.Rows.Count == 0)
            {
                chkSelectAll.Checked = false;
                _loadingGridChecks = false;
                return;
            }

            bool all = true, any = false;
            foreach (DataGridViewRow row in dgvTickets.Rows)
            {
                bool sel = Convert.ToBoolean(row.Cells["colSel"].Value ?? false);
                if (sel) any = true; else all = false;
            }

            chkSelectAll.Checked = all && any;
            _loadingGridChecks = false;
        }

        private List<long> GetSelectedTickets()
        {
            var list = new List<long>();
            foreach (DataGridViewRow row in dgvTickets.Rows)
            {
                bool sel = Convert.ToBoolean(row.Cells["colSel"].Value ?? false);
                if (sel) list.Add(Convert.ToInt64(row.Cells["colTicket"].Value));
            }
            return list;
        }

        private async void btnCreate_Click(object sender, EventArgs e)
        {
            var bid = GetSelectedBranchId();
            var bn = GetSelectedBranchName();

            if (bid == null || string.IsNullOrWhiteSpace(bn))
            {
                MessageBox.Show("من فضلك اختر الفرع.");
                return;
            }

            var selected = GetSelectedTickets();
            if (selected.Count == 0)
            {
                MessageBox.Show("من فضلك اختر ticket واحدة على الأقل.");
                return;
            }

            var dto = new SaveJobOrderDto
            {
                JobOrderID = _jobOrderId,
                BranchID = bid.Value,
                CustomerID = GetSelectedCustomerId() ?? 0,
                Notes = txtNotes.Text.Trim(),
                TicketNumbers = selected
            };

            try
            {
                var response = await _api.PostAsync("api/joborders", dto);
                if (!response.IsSuccessStatusCode)
                {
                    string error = await response.Content.ReadAsStringAsync();
                    MessageBox.Show(this, "حدث خطأ:\n" + error, "تنبيه", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }

                var result = await response.Content.ReadFromJsonAsync<JobOrderDto>();
                if (result != null)
                {
                    _jobOrderId = result.JobOrderID;
                    btnPrint.Enabled = true;
                    btnWhatsApp.Enabled = true;
                    MessageBox.Show($"Job Order #{_jobOrderId} saved.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Save failed:\n" + ex.Message);
            }
        }

        private async Task LoadJobOrderForEditAsync()
        {
            if (_jobOrderId == null) return;
            _loadingCombos = true;

            try
            {
                var jobOrder = await _api.GetAsync<JobOrderDto>($"api/joborders/{_jobOrderId.Value}");
                if (jobOrder == null) return;

                txtNotes.Text = jobOrder.Notes;

                for (int i = 0; i < cmbBranch.Items.Count; i++)
                {
                    if (cmbBranch.Items[i] is LookupItem li && li.Id == jobOrder.BranchID)
                    {
                        cmbBranch.SelectedIndex = i;
                        break;
                    }
                }

                _loadingCombos = false;
                await BranchChangedReloadAsync();

                _loadingGridChecks = true;
                foreach (DataGridViewRow row in dgvTickets.Rows)
                {
                    long t = Convert.ToInt64(row.Cells["colTicket"].Value);
                    row.Cells["colSel"].Value = jobOrder.TicketNumbers.Contains(t);
                }
                _loadingGridChecks = false;

                UpdateSelectAllStateFromRows();
                btnPrint.Enabled = true;
                btnWhatsApp.Enabled = true;
                Text = $"Edit Job Order #{_jobOrderId}";
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load Job Order:\n" + ex.Message);
            }
        }

        private async void btnPrint_Click(object sender, EventArgs e)
        {
            if (_jobOrderId == null)
            {
                MessageBox.Show("يجب حفظ أمر الشغل أولاً.");
                return;
            }

            try
            {
                _printLines = await _api.GetAsync<List<JobOrderPrintLineDto>>($"api/joborders/{_jobOrderId.Value}/print-details") ?? new();

                if (_printLines.Count == 0)
                {
                    MessageBox.Show("لا يوجد بيانات للطباعة.");
                    return;
                }

                _printIndex = 0;
                string branchName = cmbBranch.Text;

                using var pd = new PrintDocument();
                pd.DocumentName = $"Job Order #{_jobOrderId}";
                pd.PrintPage += (s, ev) => PrintPage(ev, branchName);

                // THE FIX: Use the modern Windows Print Dialog instead of the buggy Preview Dialog
                using var printDialog = new PrintDialog();
                printDialog.Document = pd;
                printDialog.UseEXDialog = true; // Forces the modern Windows 10/11 print screen

                // This allows you to choose your printer OR select "Microsoft Print to PDF"
                if (printDialog.ShowDialog(this) == DialogResult.OK)
                {
                    pd.Print();
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشلت الطباعة:\n" + ex.Message);
            }
        }

        private async void btnWhatsApp_Click(object? sender, EventArgs e)
        {
            if (_jobOrderId == null)
            {
                MessageBox.Show("يجب حفظ أمر الشغل أولاً.");
                return;
            }

            try
            {
                // Fetch the exact same formatted lines used for printing
                var lines = await _api.GetAsync<List<JobOrderPrintLineDto>>($"api/joborders/{_jobOrderId.Value}/print-details") ?? new();

                if (lines.Count == 0)
                {
                    MessageBox.Show("لا يوجد بيانات للإرسال.");
                    return;
                }

                var sb = new System.Text.StringBuilder();
                sb.AppendLine($"*أمر شغل رقم:* {_jobOrderId.Value}");
                sb.AppendLine($"*الفرع:* {cmbBranch.Text}");

                if (!string.IsNullOrWhiteSpace(txtNotes.Text))
                {
                    sb.AppendLine($"*ملاحظات:* {txtNotes.Text}");
                }
                sb.AppendLine("------------------------");

                for (int i = 0; i < lines.Count; i++)
                {
                    sb.AppendLine($"*{i + 1}. العميل:* {lines[i].Customer}");
                    sb.AppendLine($"*المعدة:* {lines[i].Equipment}");
                    sb.AppendLine($"*العطل:* {lines[i].Issue}");

                    if (!string.IsNullOrWhiteSpace(lines[i].SpareParts))
                    {
                        sb.AppendLine($"*قطع الغيار:* {lines[i].SpareParts}");
                    }
                    sb.AppendLine(); // Empty line between tickets
                }

                // Encode the text so it can safely be sent through a URL
                string text = Uri.EscapeDataString(sb.ToString());

                // This specific wa.me link forces the local WhatsApp app to open
                string url = $"https://wa.me/?text={text}";

                System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
                {
                    FileName = url,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل إرسال واتساب:\n" + ex.Message);
            }
        }



        private void PrintPage(PrintPageEventArgs e, string branch)
        {
            var g = e.Graphics;
            var bounds = e.MarginBounds;

            using var titleFont = new Font("Segoe UI", 16, FontStyle.Bold);
            using var headerFont = new Font("Segoe UI", 11, FontStyle.Bold);
            using var cellFont = new Font("Segoe UI", 10);

            int y = bounds.Top;
            g.DrawString($"JOB ORDER #{_jobOrderId}", titleFont, Brushes.Black, bounds.Left, y);
            y += (int)titleFont.GetHeight(g) + 8;
            g.DrawString($"Branch: {branch}", headerFont, Brushes.Black, bounds.Left, y);
            y += (int)headerFont.GetHeight(g) + 10;

            int colNoW = 35;
            int colCustW = (int)(bounds.Width * 0.18);
            int colEquipW = (int)(bounds.Width * 0.25);
            int colIssueW = (int)(bounds.Width * 0.37);
            int colSpareW = bounds.Width - colNoW - colCustW - colEquipW - colIssueW;

            int xNo = bounds.Left, xCust = xNo + colNoW, xEquip = xCust + colCustW, xIssue = xEquip + colEquipW, xSpare = xIssue + colIssueW;

            int headerH = (int)cellFont.GetHeight(g) + 10;
            g.FillRectangle(Brushes.Gainsboro, bounds.Left, y, bounds.Width, headerH);
            g.DrawRectangle(Pens.Black, bounds.Left, y, bounds.Width, headerH);

            g.DrawString("#", headerFont, Brushes.Black, xNo + 6, y + 4);
            g.DrawString("Customer", headerFont, Brushes.Black, xCust + 6, y + 4);
            g.DrawString("Equipment", headerFont, Brushes.Black, xEquip + 6, y + 4);
            g.DrawString("Issue", headerFont, Brushes.Black, xIssue + 6, y + 4);
            g.DrawString("Spare Parts", headerFont, Brushes.Black, xSpare + 6, y + 4);

            y += headerH;
            int lineNo = _printIndex + 1;
            int lineH = (int)Math.Ceiling(cellFont.GetHeight(g));
            int max3LinesH = (lineH * 3) + 2;

            while (_printIndex < _printLines.Count)
            {
                var line = _printLines[_printIndex];
                int hCust = MeasureWrappedHeight(g, line.Customer, cellFont, colCustW);
                int hEquip = Math.Min(MeasureWrappedHeight(g, line.Equipment, cellFont, colEquipW), max3LinesH);
                int hIssue = MeasureWrappedHeight(g, line.Issue, cellFont, colIssueW);
                int hSpare = Math.Min(MeasureWrappedHeight(g, line.SpareParts, cellFont, colSpareW), max3LinesH);

                int rowHeight = Math.Max(28, Math.Max(hCust, Math.Max(hEquip, Math.Max(hIssue, hSpare))) + 10);

                if (y + rowHeight > bounds.Bottom) { e.HasMorePages = true; return; }

                g.DrawRectangle(Pens.Black, bounds.Left, y, bounds.Width, rowHeight);
                g.DrawLine(Pens.Black, xCust, y, xCust, y + rowHeight);
                g.DrawLine(Pens.Black, xEquip, y, xEquip, y + rowHeight);
                g.DrawLine(Pens.Black, xIssue, y, xIssue, y + rowHeight);
                g.DrawLine(Pens.Black, xSpare, y, xSpare, y + rowHeight);

                g.DrawString(lineNo.ToString(), cellFont, Brushes.Black, xNo + 6, y + 6);
                DrawWrapped(g, line.Customer, cellFont, Brushes.Black, new Rectangle(xCust + 6, y + 6, colCustW - 12, rowHeight - 12));
                DrawWrappedMaxLines(g, line.Equipment, cellFont, Brushes.Black, new Rectangle(xEquip + 6, y + 6, colEquipW - 12, rowHeight - 12), 3);
                DrawWrapped(g, line.Issue, cellFont, Brushes.Black, new Rectangle(xIssue + 6, y + 6, colIssueW - 12, rowHeight - 12));
                DrawWrappedMaxLines(g, line.SpareParts, cellFont, Brushes.Black, new Rectangle(xSpare + 6, y + 6, colSpareW - 12, rowHeight - 12), 3);

                y += rowHeight;
                _printIndex++;
                lineNo++;
            }
            e.HasMorePages = false;
        }

        private static int MeasureWrappedHeight(Graphics g, string text, Font font, int width) => (int)Math.Ceiling(g.MeasureString(text ?? "", font, width).Height);
        private static void DrawWrapped(Graphics g, string text, Font font, Brush brush, Rectangle rect) => g.DrawString(text ?? "", font, brush, rect, new StringFormat { Trimming = StringTrimming.Word, FormatFlags = StringFormatFlags.LineLimit });
        private static void DrawWrappedMaxLines(Graphics g, string text, Font font, Brush brush, Rectangle rect, int maxLines)
        {
            int maxH = ((int)Math.Ceiling(font.GetHeight(g)) * maxLines) + 2;
            g.DrawString(text ?? "", font, brush, new Rectangle(rect.X, rect.Y, rect.Width, Math.Min(rect.Height, maxH)), new StringFormat { Trimming = StringTrimming.EllipsisWord, FormatFlags = StringFormatFlags.LineLimit });
        }

        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f) { f.RightToLeft = RightToLeft.Yes; f.RightToLeftLayout = true; }
            try
            {
                switch (root)
                {
                    case Label lbl: lbl.ForeColor = Color.Black; lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold); lbl.TextAlign = ContentAlignment.MiddleRight; break;
                    case KryptonLabel kl: kl.StateCommon.ShortText.Color1 = Color.Black; var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold); kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far; kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center; break;
                    case GroupBox gb: gb.ForeColor = Color.Black; gb.Font = new Font(gb.Font.FontFamily, gb.Font.Size, FontStyle.Bold); break;
                    case DataGridView dgv: dgv.RightToLeft = RightToLeft.Yes; dgv.EnableHeadersVisualStyles = false; dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White; dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold); dgv.DefaultCellStyle.ForeColor = Color.Black; dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular); dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.RowHeadersDefaultCellStyle.BackColor = Color.White; break;
                    case KryptonGroupBox kgb: kgb.RightToLeft = RightToLeft.Yes; kgb.StateCommon.Content.ShortText.Color1 = Color.Black; var capFont = kgb.StateCommon.Content.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kgb.StateCommon.Content.ShortText.Font = new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold); break;
                }
            }
            catch { }
            foreach (Control child in root.Controls) ApplyArabicStyling(child);
        }
    }

    // ==========================================
    // DTO Classes
    // ==========================================
    public class JobOrderCandidateDto
    {
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string SpareParts { get; set; } = string.Empty;
    }

    public class SaveJobOrderDto
    {
        public long? JobOrderID { get; set; }
        public long BranchID { get; set; }
        public long CustomerID { get; set; }
        public string Notes { get; set; } = string.Empty;
        public List<long> TicketNumbers { get; set; } = new List<long>();
    }

    public class JobOrderDto
    {
        public long JobOrderID { get; set; }
        public long BranchID { get; set; }
        public long CustomerID { get; set; }
        public string Notes { get; set; } = string.Empty;
        public List<long> TicketNumbers { get; set; } = new List<long>();
    }

    public class JobOrderPrintLineDto
    {
        public string Customer { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string SpareParts { get; set; } = string.Empty;
    }
}