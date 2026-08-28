using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class BranchForm
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            SuspendLayout();

                        RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;
Text = "الفروع";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(980, 620);
            MinimumSize = new Size(850, 520);
            Font = new Font("Segoe UI", 9.75F);

            var main = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(14),
                BackColor = Color.FromArgb(245, 247, 250)
            };

            // ===== ADD CARD =====
            var grpAdd = new KryptonGroupBox
            {
                Dock = DockStyle.Top,
                Height = 150,
                Text = "إضافة / ربط فرع",
                Padding = new Padding(12)
            };
            grpAdd.StateCommon.Back.Color1 = Color.White;
            grpAdd.StateCommon.Border.Rounding = 10;
            grpAdd.Panel.Padding = new Padding(14);

            var lblCustomer = new Label { Text = "العميل", AutoSize = true, Margin = new Padding(0, 8, 10, 0) };
            var lblBranch = new Label { Text = "اسم الفرع", AutoSize = true, Margin = new Padding(0, 8, 10, 0) };

            cmbCustomer = new KryptonComboBox
            {
                Width = 260,
                DropDownStyle = ComboBoxStyle.DropDownList
            };

            txtBranchName = new KryptonTextBox
            {
                Width = 320
            };

            btnSaveBranch = new KryptonButton
            {
                Width = 160,
                Height = 38,
                Text = "حفظ / ربط"
            };
            btnSaveBranch.Click += btnSaveBranch_Click;

            btnRefresh = new KryptonButton
            {
                Width = 130,
                Height = 38,
                Text = "تحديث"
            };
            btnRefresh.Click += btnRefresh_Click;

            btnDeleteBranch = new KryptonButton
            {
                Width = 160,
                Height = 38,
                Text = "حذف المحدد",
                Enabled = false
            };
            btnDeleteBranch.Click += btnDeleteBranch_Click;

            var addFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = true,
                AutoScroll = true
            };

            addFlow.Controls.Add(lblCustomer);
            addFlow.Controls.Add(cmbCustomer);
            addFlow.Controls.Add(lblBranch);
            addFlow.Controls.Add(txtBranchName);
            addFlow.Controls.Add(btnSaveBranch);
            addFlow.Controls.Add(btnRefresh);
            addFlow.Controls.Add(btnDeleteBranch);

            grpAdd.Panel.Controls.Add(addFlow);

            // ===== LIST CARD =====
            var grpList = new KryptonGroupBox
            {
                Dock = DockStyle.Fill,
                Text = "روابط العميل ↔ الفرع",
                Padding = new Padding(12)
            };
            grpList.StateCommon.Back.Color1 = Color.White;
            grpList.StateCommon.Border.Rounding = 10;
            grpList.Panel.Padding = new Padding(14);

            dgvBranchLinks = new DataGridView { Dock = DockStyle.Fill };
            grpList.Panel.Controls.Add(dgvBranchLinks);

            main.Controls.Add(grpList);
            main.Controls.Add(grpAdd);

            Controls.Add(main);

            ResumeLayout(false);
        }
        #endregion

        private KryptonComboBox cmbCustomer;
        private KryptonTextBox txtBranchName;
        private KryptonButton btnSaveBranch;
        private KryptonButton btnRefresh;
        private KryptonButton btnDeleteBranch;

        private DataGridView dgvBranchLinks;
    }
}