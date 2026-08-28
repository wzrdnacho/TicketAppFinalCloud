namespace TicketApp.Forms
{
    partial class JobOrderForm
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

            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;
            Font = new Font("Segoe UI", 9.75F);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(1100, 750);
            MinimumSize = new Size(1000, 700);
            Text = "امر شغل";

            cmbCustomer = new Krypton.Toolkit.KryptonComboBox();
            cmbBranch = new Krypton.Toolkit.KryptonComboBox();
            cmbStatusFilter = new Krypton.Toolkit.KryptonComboBox();
            txtNotes = new Krypton.Toolkit.KryptonTextBox();

            dgvTickets = new DataGridView();

            chkSelectAll = new Krypton.Toolkit.KryptonCheckBox();

            btnCreate = new Krypton.Toolkit.KryptonButton();
            btnPrint = new Krypton.Toolkit.KryptonButton();
            btnWhatsApp = new Krypton.Toolkit.KryptonButton(); // <-- New Button

            // Top panel
            var top = new Panel { Dock = DockStyle.Top, Height = 140, Padding = new Padding(16) };

            var gridTop = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 6,
                RowCount = 2
            };

            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 40));
            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            gridTop.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20));

            gridTop.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            gridTop.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            var lblBranch = new Label { Text = "الفرع", AutoSize = true, Margin = new Padding(0, 0, 8, 6) };
            var lblCustomer = new Label { Text = "العميل", AutoSize = true, Margin = new Padding(0, 0, 8, 6) };
            var lblFilter = new Label { Text = "الحالة", AutoSize = true, Margin = new Padding(0, 0, 8, 6) };
            var lblNotes = new Label { Text = "ملاحظات", AutoSize = true, Margin = new Padding(0, 0, 8, 6) };

            cmbBranch.Dock = DockStyle.Fill;
            cmbCustomer.Dock = DockStyle.Fill;
            cmbStatusFilter.Dock = DockStyle.Fill;

            txtNotes.Dock = DockStyle.Fill;
            txtNotes.Multiline = true;
            txtNotes.Height = 40;

            gridTop.Controls.Add(lblBranch, 0, 0);
            gridTop.Controls.Add(cmbBranch, 1, 0);
            gridTop.Controls.Add(lblCustomer, 2, 0);
            gridTop.Controls.Add(cmbCustomer, 3, 0);
            gridTop.Controls.Add(lblFilter, 4, 0);
            gridTop.Controls.Add(cmbStatusFilter, 5, 0);

            gridTop.Controls.Add(lblNotes, 0, 1);
            gridTop.Controls.Add(txtNotes, 1, 1);
            gridTop.SetColumnSpan(txtNotes, 5);

            top.Controls.Add(gridTop);

            // Tickets grid
            dgvTickets.Dock = DockStyle.Fill;
            dgvTickets.BackgroundColor = Color.White;
            dgvTickets.AllowUserToAddRows = false;
            dgvTickets.AllowUserToDeleteRows = false;
            dgvTickets.ReadOnly = false;
            dgvTickets.RowHeadersVisible = false;
            dgvTickets.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTickets.MultiSelect = false;
            dgvTickets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // Grid header bar
            var gridBar = new Panel { Dock = DockStyle.Top, Height = 28, Padding = new Padding(16, 8, 16, 6) };

            chkSelectAll.Text = "تحديد الكل";
            chkSelectAll.StateCommon.ShortText.Color1 = Color.Black;
            chkSelectAll.CheckedChanged += chkSelectAll_CheckedChanged;

            gridBar.Controls.Add(chkSelectAll);

            // Bottom bar
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(16) };

            btnCreate.Text = "إنشاء أمر شغل";
            btnCreate.Width = 180;
            btnCreate.Height = 40;
            btnCreate.Click += btnCreate_Click;

            btnPrint.Text = "طباعة";
            btnPrint.Width = 120;
            btnPrint.Height = 40;
            btnPrint.Enabled = false;
            btnPrint.Click += btnPrint_Click;

            // Setup WhatsApp Button
            btnWhatsApp.Text = "إرسال واتساب";
            btnWhatsApp.Width = 120;
            btnWhatsApp.Height = 40;
            btnWhatsApp.Enabled = false;
            btnWhatsApp.Click += btnWhatsApp_Click;

            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            btnFlow.Controls.Add(btnCreate);
            btnFlow.Controls.Add(btnPrint);
            btnFlow.Controls.Add(btnWhatsApp); // <-- Added to the panel

            bottom.Controls.Add(btnFlow);

            Controls.Add(dgvTickets);
            Controls.Add(gridBar);
            Controls.Add(top);
            Controls.Add(bottom);

            ResumeLayout(false);
        }
        #endregion

        private Krypton.Toolkit.KryptonComboBox cmbCustomer;
        private Krypton.Toolkit.KryptonComboBox cmbBranch;
        private Krypton.Toolkit.KryptonComboBox cmbStatusFilter;
        private Krypton.Toolkit.KryptonTextBox txtNotes;

        private DataGridView dgvTickets;

        private Krypton.Toolkit.KryptonCheckBox chkSelectAll;

        private Krypton.Toolkit.KryptonButton btnCreate;
        private Krypton.Toolkit.KryptonButton btnPrint;
        private Krypton.Toolkit.KryptonButton btnWhatsApp; // <-- Added field declaration
    }
}