namespace TicketApp.Forms
{
    partial class TicketForm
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
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1280, 850);
            MinimumSize = new Size(1200, 780);
            Text = "تيكت";
            StateCommon.Back.Color1 = Color.White;
            StateCommon.Back.Color2 = Color.White;
            BackColor = Color.White;

            dtCallDate = new DateTimePicker();
            dtStart = new DateTimePicker();
            dtEnd = new DateTimePicker();

            cmbCustomer = new Krypton.Toolkit.KryptonComboBox();
            cmbBranch = new Krypton.Toolkit.KryptonComboBox();
            cmbStatus = new Krypton.Toolkit.KryptonComboBox();

            txtIssue = new Krypton.Toolkit.KryptonTextBox();
            txtIssuer = new Krypton.Toolkit.KryptonTextBox();
            txtEquipment = new Krypton.Toolkit.KryptonTextBox();
            txtSpareParts = new Krypton.Toolkit.KryptonTextBox();
            txtFixDescription = new Krypton.Toolkit.KryptonTextBox();
            txtRemarks = new Krypton.Toolkit.KryptonTextBox();
            txtFirstTimeFixReason = new Krypton.Toolkit.KryptonTextBox();

            lblPartStatus = new Krypton.Toolkit.KryptonLabel();
            txtInventoryNote = new Krypton.Toolkit.KryptonTextBox();

            chkFirstTimeFix = new Krypton.Toolkit.KryptonCheckBox();
            chkSendToWorkshop = new Krypton.Toolkit.KryptonCheckBox();
            chkSendToMaintenance = new Krypton.Toolkit.KryptonCheckBox();
            chkNeedsReview = new Krypton.Toolkit.KryptonCheckBox();

            btnSave = new Krypton.Toolkit.KryptonButton();
            btnSelectTechs = new Krypton.Toolkit.KryptonButton();
            btnAddImage = new Krypton.Toolkit.KryptonButton();

            pnlTechs = new Panel();
            dgvTechs = new DataGridView();

            flpImages = new FlowLayoutPanel();
            openFileDialog1 = new OpenFileDialog();

            scrollPanelMain = new Panel
            {
                Dock = DockStyle.Fill,
                AutoScroll = false,
                Padding = new Padding(12),
                BackColor = Color.White
            };

            // =====================================================
            // ATTACHMENTS (TOP) - thumbnails LEFT of add button ✅
            // =====================================================
            var grpAttachments = CreateGroup("الصور", 115);

            // Button
            btnAddImage.Text = "+ إضافة صورة";
            btnAddImage.Width = 120;
            btnAddImage.Height = 30;
            btnAddImage.Click += btnAddImage_Click;

            // Thumbnails flow
            flpImages.Dock = DockStyle.Fill;
            flpImages.AutoScroll = true;
            flpImages.WrapContents = false;                 // one row
            flpImages.FlowDirection = FlowDirection.RightToLeft; // start next to the button (RTL)
            flpImages.Padding = new Padding(8, 6, 8, 6);
            flpImages.Margin = new Padding(0);
            flpImages.BackColor = Color.Transparent;

            // Layout: [thumbnails][button]
            var attachBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                Padding = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            attachBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));  // thumbnails take all space
            attachBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F)); // button fixed width
            attachBar.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            // Host for button (to center it vertically)
            var btnHost = new Panel { Dock = DockStyle.Fill };
            btnAddImage.Anchor = AnchorStyles.Top | AnchorStyles.Right;
            btnAddImage.Location = new Point(btnHost.Width - btnAddImage.Width - 4, 6);
            btnHost.Resize += (s, e) =>
            {
                btnAddImage.Left = btnHost.Width - btnAddImage.Width - 4;
                btnAddImage.Top = 6;
            };
            btnHost.Controls.Add(btnAddImage);

            attachBar.Controls.Add(flpImages, 0, 0);
            attachBar.Controls.Add(btnHost, 1, 0);

            grpAttachments.Panel.Controls.Add(attachBar); 



            var grpHeader = CreateGroup(" بيانات التيكت", 125);

            var headerLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 5,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));
            headerLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 25F));

            headerLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            headerLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));

            AddHeader(headerLayout, 0, "تاريخ البلاغ", dtCallDate);
            AddHeader(headerLayout, 1, "العميل", cmbCustomer);
            AddHeader(headerLayout, 2, "الفرع", cmbBranch);

            txtEquipment.Multiline = true;
            txtIssuer.Multiline = true;

            AddHeader(headerLayout, 3, "المعده", txtEquipment);
            AddHeader(headerLayout, 4, "مبلغ العطل", txtIssuer);

            grpHeader.Panel.Controls.Add(headerLayout);

            var grpIssueSpare = CreateGroup("وصف العطل و قطع الغيار", 160);

            var issueSpareLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            issueSpareLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            issueSpareLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            issueSpareLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            issueSpareLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            txtIssue.Multiline = true;
            txtIssue.Dock = DockStyle.Fill;
            txtIssue.ScrollBars = ScrollBars.Vertical;
            txtIssue.MinimumSize = new Size(0, 72);
            txtIssue.MaximumSize = new Size(0, 72);

            txtSpareParts.Multiline = true;
            txtSpareParts.Dock = DockStyle.Fill;
            txtSpareParts.ScrollBars = ScrollBars.Vertical;
            txtSpareParts.MinimumSize = new Size(0, 72);
            txtSpareParts.MaximumSize = new Size(0, 72);

            issueSpareLayout.Controls.Add(MakeLabel("وصف العطل"), 0, 0);
            issueSpareLayout.Controls.Add(MakeLabel("قطع الغيار"), 1, 0);
            issueSpareLayout.Controls.Add(txtIssue, 0, 1);
            // host panel to hold the spare-parts comment textbox and the picker button side-by-side
            pnlSpareHost = new Panel { Dock = DockStyle.Fill, RightToLeft = RightToLeft.Yes };
            txtSpareParts.Dock = DockStyle.Fill;
            pnlSpareHost.Controls.Add(txtSpareParts);
            issueSpareLayout.Controls.Add(pnlSpareHost, 1, 1);

            grpIssueSpare.Panel.Controls.Add(issueSpareLayout);

            var grpDetails = CreateGroup("تفاصيل", 115);

            var detailsLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            detailsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));

            detailsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailsLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            btnSelectTechs.Text = "اختيار الفنيين";
            btnSelectTechs.Height = 32;
            btnSelectTechs.Width = 160;
            btnSelectTechs.Click += btnSelectTechs_Click;
            btnSelectTechs.Anchor = AnchorStyles.Left;
            btnSelectTechs.Dock = DockStyle.None;

            cmbStatus.Dock = DockStyle.Fill;

            detailsLayout.Controls.Add(MakeLabel("الحالة"), 0, 0);
            detailsLayout.Controls.Add(cmbStatus, 1, 0);
            detailsLayout.Controls.Add(MakeLabel("الفنيين"), 2, 0);

            var techBtnHost = new Panel { Dock = DockStyle.Fill };
            techBtnHost.Controls.Add(btnSelectTechs);
            btnSelectTechs.Location = new Point(0, 0);
            detailsLayout.Controls.Add(techBtnHost, 3, 0);

            lblPartStatus.Text = "حالة قطع الغيار: -";
            lblPartStatus.StateCommon.ShortText.Color1 = Color.Black;

            txtInventoryNote.ReadOnly = true;
            txtInventoryNote.Multiline = false;
            txtInventoryNote.Dock = DockStyle.Fill;
            txtInventoryNote.Height = 28;

            var invLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0, 6, 0, 0),
                Padding = new Padding(0)
            };
            invLayout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            invLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            invLayout.Controls.Add(lblPartStatus, 0, 0);
            invLayout.Controls.Add(txtInventoryNote, 1, 0);

            detailsLayout.Controls.Add(invLayout, 0, 1);
            detailsLayout.SetColumnSpan(invLayout, 4);

            grpDetails.Panel.Controls.Add(detailsLayout);

            var grpFix = CreateGroup(" وصف الاعمال و الملحوظات ", 185);

            var fixLayout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };

            fixLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 55));
            fixLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 45));
            fixLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            fixLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            fixLayout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            txtFixDescription.Multiline = true;
            txtFixDescription.Dock = DockStyle.Fill;
            txtFixDescription.ScrollBars = ScrollBars.Vertical;
            txtFixDescription.MinimumSize = new Size(0, 72);
            txtFixDescription.MaximumSize = new Size(0, 72);

            txtRemarks.Multiline = true;
            txtRemarks.Dock = DockStyle.Fill;
            txtRemarks.ScrollBars = ScrollBars.Vertical;
            txtRemarks.MinimumSize = new Size(0, 72);
            txtRemarks.MaximumSize = new Size(0, 72);

            fixLayout.Controls.Add(MakeLabel("وصف الاعمال"), 0, 0);
            fixLayout.Controls.Add(MakeLabel("ملحوظات"), 1, 0);
            fixLayout.Controls.Add(txtFixDescription, 0, 1);
            fixLayout.Controls.Add(txtRemarks, 1, 1);

            var timePanel = new FlowLayoutPanel { AutoSize = true, Margin = new Padding(0, 4, 0, 0) };
            dtStart.Width = 170;
            dtEnd.Width = 170;

            timePanel.Controls.Add(MakeLabel("تاريخ بدايه الإصلاح"));
            timePanel.Controls.Add(dtStart);
            timePanel.Controls.Add(MakeLabel("تاريخ تمام الإصلاح"));
            timePanel.Controls.Add(dtEnd);

            fixLayout.Controls.Add(timePanel, 0, 2);
            fixLayout.SetColumnSpan(timePanel, 2);

            grpFix.Panel.Controls.Add(fixLayout);

            var grpResolution = CreateGroup("", 105);

            chkFirstTimeFix.Text = "إصلاح من أول مرة";
            chkFirstTimeFix.Checked = true;
            chkFirstTimeFix.CheckedChanged += chkFirstTimeFix_CheckedChanged;

            chkSendToWorkshop.Text = "ارسال لل ورشة";
            chkSendToMaintenance.Text = "تصنيع";
            chkNeedsReview.Text = "للمراجعة";

            chkFirstTimeFix.StateCommon.ShortText.Color1 = Color.Black;
            chkSendToWorkshop.StateCommon.ShortText.Color1 = Color.Black;
            chkSendToMaintenance.StateCommon.ShortText.Color1 = Color.Black;
            chkNeedsReview.StateCommon.ShortText.Color1 = Color.Black;

            txtFirstTimeFixReason.Width = 420;
            txtFirstTimeFixReason.Enabled = false;

            var resLayout = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                Padding = new Padding(0),
                Margin = new Padding(0)
            };

            resLayout.Controls.Add(chkFirstTimeFix);
            resLayout.Controls.Add(MakeLabel("إذا لا، فلماذا؟"));
            resLayout.Controls.Add(txtFirstTimeFixReason);
            resLayout.Controls.Add(chkSendToWorkshop);
            resLayout.Controls.Add(chkSendToMaintenance);
            resLayout.Controls.Add(chkNeedsReview);

            grpResolution.Panel.Controls.Add(resLayout);

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 60 };

            btnSave.Text = "حفظ";
            btnSave.Width = 140;
            btnSave.Height = 42;
            btnSave.Anchor = AnchorStyles.Bottom | AnchorStyles.Right;
            btnSave.Click += btnSave_Click;

            bottom.Controls.Add(btnSave);
            bottom.Resize += (s, e) =>
                btnSave.Left = bottom.Width - btnSave.Width - 20;

            // =====================================================
            // TECH PANEL (FLOATING)
            // =====================================================
            pnlTechs.Size = new Size(520, 260);     // nicer shape
            pnlTechs.Visible = false;
            pnlTechs.BorderStyle = BorderStyle.FixedSingle;

            // initial location is not important; code positions it near button
            pnlTechs.Location = new Point(20, 200);

            dgvTechs.Dock = DockStyle.Fill;
            dgvTechs.BackgroundColor = Color.White;
            dgvTechs.BorderStyle = BorderStyle.None;

            pnlTechs.Controls.Add(dgvTechs);

            scrollPanelMain.Controls.Add(grpResolution);
            scrollPanelMain.Controls.Add(grpFix);
            scrollPanelMain.Controls.Add(grpDetails);
            scrollPanelMain.Controls.Add(grpIssueSpare);
            scrollPanelMain.Controls.Add(grpHeader);
            scrollPanelMain.Controls.Add(grpAttachments);

            Controls.Add(scrollPanelMain);
            Controls.Add(bottom);
            Controls.Add(pnlTechs);

            openFileDialog1.Filter = "Image Files|*.jpg;*.png;*.bmp";
            openFileDialog1.Title = "Select Ticket Image";
            openFileDialog1.Multiselect = true; // ✅ allow multiple images

            ResumeLayout(false);
        }

        private Krypton.Toolkit.KryptonGroupBox CreateGroup(string text, int height)
        {
            var g = new Krypton.Toolkit.KryptonGroupBox
            {
                Text = text,
                Height = height,
                Dock = DockStyle.Top,
                Padding = new Padding(8),
                Margin = new Padding(0, 0, 0, 10)
            };

            g.StateCommon.Border.Rounding = 6;
            g.StateCommon.Back.Color1 = Color.White;

            g.StateCommon.Content.ShortText.Color1 = Color.Black;
            g.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);

            return g;
        }

        // designer-only host for spare controls
        private System.Windows.Forms.Panel pnlSpareHost;

        private static Label MakeLabel(string text) =>
            new Label { Text = text, AutoSize = true, Margin = new Padding(0, 0, 6, 4) };

        private static void AddHeader(TableLayoutPanel t, int col, string label, Control ctrl)
        {
            t.Controls.Add(MakeLabel(label), col, 0);
            ctrl.Dock = DockStyle.Fill;
            t.Controls.Add(ctrl, col, 1);
        }

        #endregion

        private Panel scrollPanelMain;

        private DateTimePicker dtCallDate, dtStart, dtEnd;
        private Krypton.Toolkit.KryptonComboBox cmbCustomer, cmbBranch, cmbStatus;
        private Krypton.Toolkit.KryptonTextBox txtIssue, txtIssuer, txtEquipment, txtSpareParts, txtFixDescription, txtRemarks, txtFirstTimeFixReason;

        private Krypton.Toolkit.KryptonLabel lblPartStatus;
        private Krypton.Toolkit.KryptonTextBox txtInventoryNote;

        private Krypton.Toolkit.KryptonCheckBox chkFirstTimeFix, chkSendToWorkshop, chkSendToMaintenance, chkNeedsReview;
        private Krypton.Toolkit.KryptonButton btnSave, btnSelectTechs, btnAddImage;

        private Panel pnlTechs;
        private DataGridView dgvTechs;

        private FlowLayoutPanel flpImages;
        private OpenFileDialog openFileDialog1;
    }
}