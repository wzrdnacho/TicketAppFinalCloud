using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class InventoryRequestsForm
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

            Font = new Font("Segoe UI", 9.75F);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1400, 800);
            MinimumSize = new Size(1200, 700);
            Text = "المخزن - طلبات قطع الغيار";
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            dgvRequests = new DataGridView();
            cmbFilter = new KryptonComboBox();
            dgvRequestedParts = new DataGridView();

            btnAvail = new KryptonButton();
            btnPartial = new KryptonButton();
            btnNotAvail = new KryptonButton();
            btnOnOrder = new KryptonButton();

            lblIssueHint = new Label();
            btnIssueSelected = new KryptonButton();

            btnSave = new KryptonButton();
            btnRefresh = new KryptonButton();
            btnPurchasePlan = new KryptonButton();

            splitMain = new SplitContainer
            {
                Orientation = Orientation.Vertical,
                SplitterWidth = 6,
                FixedPanel = FixedPanel.Panel2,
                Panel2MinSize = 0,
                Panel1MinSize = 0,
                Size = new Size(1400, 800),
                SplitterDistance = 980,
                Dock = DockStyle.Fill,
                RightToLeft = RightToLeft.Yes
            };

            var leftLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12),
                RightToLeft = RightToLeft.Yes
            };
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            leftLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var topBar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0),
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };

            var lblFilter = new Label
            {
                Text = "فلتر:",
                AutoSize = true,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                Margin = new Padding(8, 10, 0, 0)
            };

            cmbFilter.Width = 220;
            cmbFilter.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbFilter.Margin = new Padding(12, 6, 0, 0);

            btnRefresh.Text = "تحديث";
            btnRefresh.Width = 120;
            btnRefresh.Height = 32;
            btnRefresh.Margin = new Padding(0, 6, 0, 0);
            btnRefresh.StateCommon.Content.ShortText.Color1 = Color.White;
            btnRefresh.StateCommon.Content.ShortText.Color2 = Color.White;
            btnRefresh.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            btnPurchasePlan.Text = "قائمة الشراء";
            btnPurchasePlan.Width = 140;
            btnPurchasePlan.Height = 32;
            btnPurchasePlan.Margin = new Padding(8, 6, 0, 0);
            btnPurchasePlan.StateCommon.Content.ShortText.Color1 = Color.White;
            btnPurchasePlan.StateCommon.Content.ShortText.Color2 = Color.White;
            btnPurchasePlan.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            topBar.Controls.Add(btnRefresh);
            topBar.Controls.Add(btnPurchasePlan);
            topBar.Controls.Add(cmbFilter);
            topBar.Controls.Add(lblFilter);

            dgvRequests.Dock = DockStyle.Fill;
            dgvRequests.BackgroundColor = Color.White;
            dgvRequests.ReadOnly = true;
            dgvRequests.AllowUserToAddRows = false;
            dgvRequests.AllowUserToDeleteRows = false;
            dgvRequests.RowHeadersVisible = false;
            dgvRequests.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRequests.MultiSelect = false;
            dgvRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRequests.BorderStyle = BorderStyle.FixedSingle;
            dgvRequests.RightToLeft = RightToLeft.Yes;

            leftLayout.Controls.Add(topBar, 0, 0);
            leftLayout.Controls.Add(dgvRequests, 0, 1);
            splitMain.Panel1.Controls.Add(leftLayout);

            var rightRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12),
                RightToLeft = RightToLeft.Yes
            };
            rightRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            rightRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 64));

            var title = new Label
            {
                Text = "إدارة الطلب",
                Dock = DockStyle.Fill,
                AutoSize = false,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                Margin = new Padding(0, 0, 0, 10),
                TextAlign = ContentAlignment.MiddleRight
            };

            var content = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            content.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 62));
            content.RowStyles.Add(new RowStyle(SizeType.Percent, 38));

            Label MakeLbl(string text) => new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                AutoSize = false,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0),
                Padding = new Padding(0, 0, 0, 2)
            };

            void StyleBig(KryptonButton b, string text)
            {
                b.Text = text;
                b.Dock = DockStyle.Fill;
                b.Margin = new Padding(2);
                b.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                b.StateCommon.Content.ShortText.Color1 = Color.Black;
                b.StateCommon.Content.ShortText.Color2 = Color.Black;
            }

            StyleBig(btnAvail, "✅ متوفر بالكامل");
            StyleBig(btnPartial, "⚠️ متوفر جزئياً");
            StyleBig(btnNotAvail, "❌ غير متوفر");
            StyleBig(btnOnOrder, "🕒 تحت الطلب");

            var lblRequested = MakeLbl("القطع المطلوبة:");

            dgvRequestedParts.Dock = DockStyle.Fill;
            dgvRequestedParts.BackgroundColor = Color.White;
            dgvRequestedParts.AllowUserToAddRows = false;
            dgvRequestedParts.AllowUserToDeleteRows = false;
            dgvRequestedParts.RowHeadersVisible = false;
            dgvRequestedParts.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvRequestedParts.MultiSelect = false;
            dgvRequestedParts.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvRequestedParts.EnableHeadersVisualStyles = false;
            dgvRequestedParts.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvRequestedParts.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvRequestedParts.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvRequestedParts.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);

            var issueWrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            issueWrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            issueWrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 52));
            issueWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblIssue = MakeLbl("الصرف من المخزن:");

            btnIssueSelected.Text = "صرف الأصناف المحددة";
            btnIssueSelected.Dock = DockStyle.Fill;
            btnIssueSelected.Height = 42;
            btnIssueSelected.Margin = new Padding(0, 0, 0, 8);
            btnIssueSelected.StateCommon.Content.ShortText.Color1 = Color.White;
            btnIssueSelected.StateCommon.Content.ShortText.Color2 = Color.White;
            btnIssueSelected.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            lblIssueHint.Dock = DockStyle.Fill;
            lblIssueHint.TextAlign = ContentAlignment.TopRight;
            lblIssueHint.ForeColor = Color.Black;
            lblIssueHint.Font = new Font("Segoe UI", 9.5F);
            lblIssueHint.Text = "اختر التذكرة ثم حدد الأصناف المطلوب صرفها من الجدول.";

            issueWrap.Controls.Add(lblIssue, 0, 0);
            issueWrap.Controls.Add(btnIssueSelected, 0, 1);
            issueWrap.Controls.Add(lblIssueHint, 0, 2);

            content.Controls.Add(lblRequested, 0, 0);
            content.Controls.Add(dgvRequestedParts, 0, 1);
            content.Controls.Add(issueWrap, 0, 2);

            var topWrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(0),
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            topWrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            topWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            topWrap.Controls.Add(title, 0, 0);
            topWrap.Controls.Add(content, 0, 1);

            btnSave.Text = "حفظ";
            btnSave.Width = 120;
            btnSave.Height = 40;


            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Padding = new Padding(0),
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            rightRoot.Controls.Add(topWrap, 0, 0);
            rightRoot.Controls.Add(btnFlow, 0, 1);
            splitMain.Panel2.Controls.Add(rightRoot);

            Controls.Add(splitMain);
            ResumeLayout(false);
        }
        #endregion

        private SplitContainer splitMain;
        private DataGridView dgvRequests;
        private KryptonComboBox cmbFilter;
        private DataGridView dgvRequestedParts;

        private KryptonButton btnAvail;
        private KryptonButton btnPartial;
        private KryptonButton btnNotAvail;
        private KryptonButton btnOnOrder;

        private Label lblIssueHint;
        private KryptonButton btnIssueSelected;

        private KryptonButton btnSave;
        private KryptonButton btnRefresh;
        private KryptonButton btnPurchasePlan;
    }
}
