using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class InventoryPurchasePlanForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
                components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            SuspendLayout();

            Font = new Font("Segoe UI", 10F);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1300, 760);
            MinimumSize = new Size(1100, 650);
            Text = "قائمة شراء قطع الغيار";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            dgvPlan = new DataGridView();
            lblTitle = new Label();
            lblSummary = new Label();
            chkShortageOnly = new CheckBox();
            btnRefresh = new KryptonButton();
            btnPrintAll = new KryptonButton();
            btnPrintShortage = new KryptonButton();
            btnClose = new KryptonButton();

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Padding = new Padding(12),
                RightToLeft = RightToLeft.Yes,
                BackColor = Color.FromArgb(245, 247, 250)
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 74));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 58));

            var topRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            topRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            topRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 34));

            lblTitle.Text = "قائمة شراء قطع الغيار";
            lblTitle.Dock = DockStyle.Fill;
            lblTitle.TextAlign = ContentAlignment.MiddleRight;
            lblTitle.ForeColor = Color.Black;
            lblTitle.Font = new Font("Segoe UI", 14F, FontStyle.Bold);
            lblTitle.Margin = new Padding(0);

            lblSummary.Text = "";
            lblSummary.Dock = DockStyle.Fill;
            lblSummary.TextAlign = ContentAlignment.MiddleRight;
            lblSummary.ForeColor = Color.Black;
            lblSummary.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            lblSummary.Margin = new Padding(0);

            topRoot.Controls.Add(lblTitle, 0, 0);
            topRoot.Controls.Add(lblSummary, 0, 1);

            dgvPlan.Dock = DockStyle.Fill;
            dgvPlan.Margin = new Padding(0, 8, 0, 8);

            var bottomBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Margin = new Padding(0),
                Padding = new Padding(0, 8, 0, 0),
                RightToLeft = RightToLeft.Yes
            };

            chkShortageOnly.Text = "عرض النواقص فقط";
            chkShortageOnly.AutoSize = true;
            chkShortageOnly.ForeColor = Color.Black;
            chkShortageOnly.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            chkShortageOnly.Margin = new Padding(12, 8, 8, 0);

            void StyleButton(KryptonButton b, string text, int width)
            {
                b.Text = text;
                b.Width = width;
                b.Height = 38;
                b.Margin = new Padding(6, 0, 0, 0);
                b.StateCommon.Content.ShortText.Color1 = Color.White;
                b.StateCommon.Content.ShortText.Color2 = Color.White;
                b.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            }

            StyleButton(btnRefresh, "تحديث", 110);
            StyleButton(btnPrintAll, "طباعة الكل", 130);
            StyleButton(btnPrintShortage, "طباعة النواقص", 150);
            StyleButton(btnClose, "إغلاق", 110);

            bottomBar.Controls.Add(btnClose);
            bottomBar.Controls.Add(btnPrintShortage);
            bottomBar.Controls.Add(btnPrintAll);
            bottomBar.Controls.Add(btnRefresh);
            bottomBar.Controls.Add(chkShortageOnly);

            root.Controls.Add(topRoot, 0, 0);
            root.Controls.Add(dgvPlan, 0, 1);
            root.Controls.Add(bottomBar, 0, 2);

            Controls.Add(root);

            ResumeLayout(false);
        }
        #endregion

        private DataGridView dgvPlan;
        private Label lblTitle;
        private Label lblSummary;
        private CheckBox chkShortageOnly;
        private KryptonButton btnRefresh;
        private KryptonButton btnPrintAll;
        private KryptonButton btnPrintShortage;
        private KryptonButton btnClose;
    }
}
