using Krypton.Toolkit;
using System.Drawing;
using System.Windows.Forms;

namespace TicketApp.Forms
{
    partial class WorkshopTicketsForm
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
            StartPosition = FormStartPosition.CenterScreen;
            Text = "الورشة - التذاكر المرسلة";
            ClientSize = new Size(1300, 780);
            MinimumSize = new Size(1100, 650);

            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(12),
                BackColor = Color.FromArgb(245, 247, 250),
                RightToLeft = RightToLeft.Yes
            };
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };

            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 85F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 560F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 10F));

            var lblSearch = new Label
            {
                Text = "بحث:",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold),
                ForeColor = Color.Black
            };

            txtSearch = new KryptonTextBox { Dock = DockStyle.Fill };
            txtSearch.CueHint.CueHintText = "رقم التذكرة / العميل / الفرع / وصف العطل / المعدة / قطع الغيار...";

            btnRequestEdit = new KryptonButton { Text = "طلب تعديل", Dock = DockStyle.Fill };
            btnRefresh = new KryptonButton { Text = "تحديث", Dock = DockStyle.Fill };

            top.Controls.Add(lblSearch, 0, 0);
            top.Controls.Add(txtSearch, 1, 0);
            top.Controls.Add(new Panel(), 2, 0);
            top.Controls.Add(btnRequestEdit, 3, 0);
            top.Controls.Add(btnRefresh, 4, 0);
            top.Controls.Add(new Panel(), 5, 0);

            dgvWorkshop = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RightToLeft = RightToLeft.Yes,

                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,

                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,

                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill
            };

            dgvWorkshop.EnableHeadersVisualStyles = false;
            dgvWorkshop.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgvWorkshop.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvWorkshop.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgvWorkshop.DefaultCellStyle.Font = new Font("Segoe UI", 9.75F);
            dgvWorkshop.DefaultCellStyle.ForeColor = Color.Black;

            root.Controls.Add(top, 0, 0);
            root.Controls.Add(dgvWorkshop, 0, 1);

            Controls.Add(root);

            ResumeLayout(false);
        }
        #endregion

        private DataGridView dgvWorkshop;
        private KryptonTextBox txtSearch;
        private KryptonButton btnRefresh;
        private KryptonButton btnRequestEdit;
    }
}