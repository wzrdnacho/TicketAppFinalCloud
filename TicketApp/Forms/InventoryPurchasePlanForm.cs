using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Printing;
using System.Linq;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
// removed: using TicketApp.Server.Models; // server DTOs may not be referenced

namespace TicketApp.Forms
{
    public partial class InventoryPurchasePlanForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        private List<PurchasePlanDto> _allRows = new List<PurchasePlanDto>();
        private readonly List<PurchasePlanDto> _printRows = new List<PurchasePlanDto>();
        private int _printIndex = 0;
        private bool _printShortageOnly = false;

        public InventoryPurchasePlanForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            ConfigureGrid();

            btnRefresh.Click += async (s, e) => await LoadPurchasePlanAsync();
            chkShortageOnly.CheckedChanged += (s, e) => ApplyGridFilter();
            btnPrintAll.Click += (s, e) => PrintPurchasePlan(false);
            btnPrintShortage.Click += (s, e) => PrintPurchasePlan(true);
            btnClose.Click += (s, e) => Close();

            Shown += async (s, e) => await LoadPurchasePlanAsync();
        }

        private void ConfigureGrid()
        {
            dgvPlan.AutoGenerateColumns = false;
            dgvPlan.Columns.Clear();
            dgvPlan.AllowUserToAddRows = false;
            dgvPlan.AllowUserToDeleteRows = false;
            dgvPlan.AllowUserToResizeRows = false;
            dgvPlan.ReadOnly = true;
            dgvPlan.RowHeadersVisible = false;
            dgvPlan.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvPlan.MultiSelect = false;
            dgvPlan.BackgroundColor = Color.White;
            dgvPlan.BorderStyle = BorderStyle.FixedSingle;
            dgvPlan.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgvPlan.GridColor = Color.FromArgb(160, 160, 160);
            dgvPlan.RightToLeft = RightToLeft.Yes;
            dgvPlan.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvPlan.EnableHeadersVisualStyles = false;

            // Header Styling (Now supports wrapping for long text)
            dgvPlan.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvPlan.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvPlan.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvPlan.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvPlan.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
            dgvPlan.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.EnableResizing;
            dgvPlan.ColumnHeadersHeight = 55; // Slightly taller to allow stacking

            dgvPlan.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dgvPlan.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleRight;
            dgvPlan.RowTemplate.Height = 32;

            // Define columns with optimized weights and Center alignment for numbers
            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItemID", HeaderText = "ItemID", Visible = false, ReadOnly = true });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colItemName", HeaderText = "قطعة الغيار", FillWeight = 22, ReadOnly = true });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStock", HeaderText = "الرصيد الحالي", FillWeight = 11, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRequested", HeaderText = "إجمالي المطلوب", FillWeight = 12, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colShortage", HeaderText = "العدد الناقص", FillWeight = 10, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colExtra", HeaderText = "المتاح بعد الطلبات", FillWeight = 14, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTickets", HeaderText = "التذاكر المرتبطة", FillWeight = 19, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });

            dgvPlan.Columns.Add(new DataGridViewTextBoxColumn { Name = "colRecommendation", HeaderText = "القرار", FillWeight = 12, ReadOnly = true, DefaultCellStyle = new DataGridViewCellStyle { Alignment = DataGridViewContentAlignment.MiddleCenter } });
        }

        private async Task LoadPurchasePlanAsync()
        {
            try
            {
                // The API handles all the complex joining logic now
                _allRows = await _api.GetAsync<List<PurchasePlanDto>>("api/inventory/purchase-plan") ?? new List<PurchasePlanDto>();
                ApplyGridFilter();
            }
            catch (Exception ex)
            {
                MessageBox.Show("حدث خطأ أثناء تحميل قائمة الشراء:\n" + ex.Message, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void ApplyGridFilter()
        {
            dgvPlan.Rows.Clear();

            IEnumerable<PurchasePlanDto> rows = _allRows;

            // Recreating the "NotInInventory" logic based on Recommendation string
            if (chkShortageOnly.Checked)
                rows = rows.Where(r => r.Shortage > 0 || r.Recommendation == "غير موجود بالمخزن");

            foreach (var row in rows)
            {
                int idx = dgvPlan.Rows.Add(
                    row.ItemID,
                    row.ItemName,
                    FormatQty(row.Stock),
                    FormatQty(row.Requested),
                    FormatQty(row.Shortage),
                    FormatQty(row.ExtraAvailable),
                    row.Tickets,
                    row.Recommendation);

                bool notInInventory = row.Recommendation == "غير موجود بالمخزن";

                dgvPlan.Rows[idx].DefaultCellStyle.BackColor = notInInventory
                    ? Color.MistyRose
                    : row.Shortage > 0
                        ? Color.LightYellow
                        : row.Requested > 0
                            ? Color.LightGreen
                            : Color.White;
            }

            dgvPlan.ClearSelection();
            dgvPlan.CurrentCell = null;
            UpdateSummaryLabels();
        }

        private void UpdateSummaryLabels()
        {
            int totalItems = _allRows.Count;
            int shortageItems = _allRows.Count(r => r.Shortage > 0 || r.Recommendation == "غير موجود بالمخزن");
            double totalShortage = _allRows.Sum(r => r.Shortage);
            int visibleRows = dgvPlan.Rows.Cast<DataGridViewRow>().Count(r => !r.IsNewRow);

            lblSummary.Text = $"الأصناف: {totalItems}   |   المعروض حالياً: {visibleRows}   |   أصناف تحتاج شراء: {shortageItems}   |   إجمالي النواقص: {FormatQty(totalShortage)}";
        }

        private static string FormatQty(double value)
        {
            if (Math.Abs(value - Math.Round(value)) < 0.0001)
                return Math.Round(value).ToString("0");

            return value.ToString("0.##");
        }

        private void PrintPurchasePlan(bool shortageOnly)
        {
            _printShortageOnly = shortageOnly;
            _printRows.Clear();
            _printRows.AddRange(shortageOnly
                ? _allRows.Where(r => r.Shortage > 0 || r.Recommendation == "غير موجود بالمخزن")
                : _allRows);

            if (_printRows.Count == 0)
            {
                MessageBox.Show("لا توجد بيانات للطباعة.", "طباعة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            _printIndex = 0;

            using var pd = new PrintDocument();
            pd.DocumentName = shortageOnly ? "Inventory Purchase Shortage" : "Inventory Purchase Plan";
            pd.PrintPage += PrintPage;

            using var preview = new PrintPreviewDialog
            {
                Document = pd,
                Width = 1100,
                Height = 800
            };

            preview.ShowDialog(this);
        }

        private void PrintPage(object? sender, PrintPageEventArgs e)
        {
            var g = e.Graphics;
            var bounds = e.MarginBounds;

            using var titleFont = new Font("Segoe UI", 16, FontStyle.Bold);
            using var headerFont = new Font("Segoe UI", 10, FontStyle.Bold);
            using var cellFont = new Font("Segoe UI", 9);
            using var smallFont = new Font("Segoe UI", 8);

            int y = bounds.Top;

            string title = _printShortageOnly ? "قائمة شراء قطع الغيار - النواقص فقط" : "قائمة شراء قطع الغيار";
            g.DrawString(title, titleFont, Brushes.Black, bounds.Left, y);
            y += (int)titleFont.GetHeight(g) + 8;

            g.DrawString($"تاريخ الطباعة: {DateTime.Now:yyyy-MM-dd HH:mm}", smallFont, Brushes.Black, bounds.Left, y);
            y += (int)smallFont.GetHeight(g) + 10;

            int colNoW = 35;
            int colItemW = (int)(bounds.Width * 0.24);
            int colStockW = (int)(bounds.Width * 0.10);
            int colReqW = (int)(bounds.Width * 0.12);
            int colShortW = (int)(bounds.Width * 0.10);
            int colExtraW = (int)(bounds.Width * 0.12);
            int colTicketsW = (int)(bounds.Width * 0.17);
            int colDecisionW = bounds.Width - colNoW - colItemW - colStockW - colReqW - colShortW - colExtraW - colTicketsW;

            int xNo = bounds.Left;
            int xItem = xNo + colNoW;
            int xStock = xItem + colItemW;
            int xReq = xStock + colStockW;
            int xShort = xReq + colReqW;
            int xExtra = xShort + colShortW;
            int xTickets = xExtra + colExtraW;
            int xDecision = xTickets + colTicketsW;

            int headerH = (int)cellFont.GetHeight(g) + 14;
            g.FillRectangle(Brushes.Gainsboro, bounds.Left, y, bounds.Width, headerH);
            g.DrawRectangle(Pens.Black, bounds.Left, y, bounds.Width, headerH);

            DrawCell(g, "#", headerFont, Brushes.Black, new Rectangle(xNo + 4, y + 5, colNoW - 8, headerH - 8));
            DrawCell(g, "قطعة الغيار", headerFont, Brushes.Black, new Rectangle(xItem + 4, y + 5, colItemW - 8, headerH - 8));
            DrawCell(g, "الرصيد", headerFont, Brushes.Black, new Rectangle(xStock + 4, y + 5, colStockW - 8, headerH - 8));
            DrawCell(g, "المطلوب", headerFont, Brushes.Black, new Rectangle(xReq + 4, y + 5, colReqW - 8, headerH - 8));
            DrawCell(g, "النقص", headerFont, Brushes.Black, new Rectangle(xShort + 4, y + 5, colShortW - 8, headerH - 8));
            DrawCell(g, "المتاح", headerFont, Brushes.Black, new Rectangle(xExtra + 4, y + 5, colExtraW - 8, headerH - 8));
            DrawCell(g, "التذاكر", headerFont, Brushes.Black, new Rectangle(xTickets + 4, y + 5, colTicketsW - 8, headerH - 8));
            DrawCell(g, "القرار", headerFont, Brushes.Black, new Rectangle(xDecision + 4, y + 5, colDecisionW - 8, headerH - 8));

            y += headerH;

            int lineNo = _printIndex + 1;
            while (_printIndex < _printRows.Count)
            {
                var row = _printRows[_printIndex];

                int hItem = MeasureWrappedHeight(g, row.ItemName, cellFont, colItemW);
                int hTickets = MeasureWrappedHeight(g, row.Tickets, cellFont, colTicketsW);
                int hDecision = MeasureWrappedHeight(g, row.Recommendation, cellFont, colDecisionW);
                int rowHeight = Math.Max(30, Math.Max(hItem, Math.Max(hTickets, hDecision)) + 12);

                if (y + rowHeight > bounds.Bottom)
                {
                    e.HasMorePages = true;
                    return;
                }

                g.DrawRectangle(Pens.Black, bounds.Left, y, bounds.Width, rowHeight);
                g.DrawLine(Pens.Black, xItem, y, xItem, y + rowHeight);
                g.DrawLine(Pens.Black, xStock, y, xStock, y + rowHeight);
                g.DrawLine(Pens.Black, xReq, y, xReq, y + rowHeight);
                g.DrawLine(Pens.Black, xShort, y, xShort, y + rowHeight);
                g.DrawLine(Pens.Black, xExtra, y, xExtra, y + rowHeight);
                g.DrawLine(Pens.Black, xTickets, y, xTickets, y + rowHeight);
                g.DrawLine(Pens.Black, xDecision, y, xDecision, y + rowHeight);

                DrawCell(g, lineNo.ToString(), cellFont, Brushes.Black, new Rectangle(xNo + 4, y + 6, colNoW - 8, rowHeight - 10));
                DrawCell(g, row.ItemName, cellFont, Brushes.Black, new Rectangle(xItem + 4, y + 6, colItemW - 8, rowHeight - 10));
                DrawCell(g, FormatQty(row.Stock), cellFont, Brushes.Black, new Rectangle(xStock + 4, y + 6, colStockW - 8, rowHeight - 10));
                DrawCell(g, FormatQty(row.Requested), cellFont, Brushes.Black, new Rectangle(xReq + 4, y + 6, colReqW - 8, rowHeight - 10));
                DrawCell(g, FormatQty(row.Shortage), cellFont, Brushes.Black, new Rectangle(xShort + 4, y + 6, colShortW - 8, rowHeight - 10));
                DrawCell(g, FormatQty(row.ExtraAvailable), cellFont, Brushes.Black, new Rectangle(xExtra + 4, y + 6, colExtraW - 8, rowHeight - 10));
                DrawCell(g, row.Tickets, cellFont, Brushes.Black, new Rectangle(xTickets + 4, y + 6, colTicketsW - 8, rowHeight - 10));
                DrawCell(g, row.Recommendation, cellFont, Brushes.Black, new Rectangle(xDecision + 4, y + 6, colDecisionW - 8, rowHeight - 10));

                y += rowHeight;
                _printIndex++;
                lineNo++;
            }

            e.HasMorePages = false;
        }

        private static int MeasureWrappedHeight(Graphics g, string text, Font font, int width)
        {
            if (string.IsNullOrWhiteSpace(text)) return (int)font.GetHeight(g);
            var sz = g.MeasureString(text, font, Math.Max(20, width - 8));
            return (int)Math.Ceiling(sz.Height);
        }

        private static void DrawCell(Graphics g, string text, Font font, Brush brush, Rectangle rect)
        {
            using var sf = new StringFormat
            {
                Trimming = StringTrimming.Word,
                FormatFlags = StringFormatFlags.LineLimit,
                Alignment = StringAlignment.Center,
                LineAlignment = StringAlignment.Center
            };

            g.DrawString(text ?? string.Empty, font, brush, rect, sf);
        }
    }

    // Local DTO so this form compiles if server DTOs are not referenced.
    // Remove these and use the shared DTOs if available.
    public class PurchasePlanDto
    {
        public long ItemID { get; set; }
        public string ItemName { get; set; } = string.Empty;
        public double Stock { get; set; }
        public double Requested { get; set; }
        public double Shortage { get; set; }
        public double ExtraAvailable { get; set; }
        public string Tickets { get; set; } = string.Empty;
        public string Recommendation { get; set; } = string.Empty;
    }
}