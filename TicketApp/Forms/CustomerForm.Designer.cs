using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class CustomerForm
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
// ===== FORM =====
            Text = "العملاء";
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(980, 620);
            MinimumSize = new Size(850, 520);
            Font = new Font("Segoe UI", 9.75F);

            // ===== ROOT =====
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
                Height = 120,
                Text = "إضافة عميل",
                Padding = new Padding(12)
            };
            grpAdd.StateCommon.Back.Color1 = Color.White;
            grpAdd.StateCommon.Border.Rounding = 10;
            grpAdd.Panel.Padding = new Padding(14);

            var lblName = new Label
            {
                Text = "اسم العميل",
                AutoSize = true,
                Margin = new Padding(0, 8, 10, 0)
            };

            txtCustomerName = new KryptonTextBox
            {
                Width = 420
            };

            btnSaveCustomer = new KryptonButton
            {
                Width = 160,
                Height = 38,
                Text = "حفظ"
            };
            btnSaveCustomer.Click += btnSaveCustomer_Click;

            btnRefresh = new KryptonButton
            {
                Width = 130,
                Height = 38,
                Text = "تحديث"
            };
            btnRefresh.Click += btnRefresh_Click;

            btnDeleteCustomer = new KryptonButton
            {
                Width = 160,
                Height = 38,
                Text = "حذف المحدد",
                Enabled = false
            };
            btnDeleteCustomer.Click += btnDeleteCustomer_Click;

            var addFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false,
                AutoScroll = true
            };

            addFlow.Controls.Add(lblName);
            addFlow.Controls.Add(txtCustomerName);
            addFlow.Controls.Add(btnSaveCustomer);
            addFlow.Controls.Add(btnRefresh);
            addFlow.Controls.Add(btnDeleteCustomer);

            grpAdd.Panel.Controls.Add(addFlow);

            // ===== LIST CARD =====
            var grpList = new KryptonGroupBox
            {
                Dock = DockStyle.Fill,
                Text = "قائمة العملاء",
                Padding = new Padding(12)
            };
            grpList.StateCommon.Back.Color1 = Color.White;
            grpList.StateCommon.Border.Rounding = 10;
            grpList.Panel.Padding = new Padding(14);

            dgvCustomers = new DataGridView
            {
                Dock = DockStyle.Fill
            };
            dgvCustomers.SelectionChanged += dgvCustomers_SelectionChanged;

            grpList.Panel.Controls.Add(dgvCustomers);

            // ===== BUILD =====
            main.Controls.Add(grpList);
            main.Controls.Add(grpAdd);

            Controls.Add(main);

            ResumeLayout(false);
        }
        #endregion

        private KryptonTextBox txtCustomerName;
        private KryptonButton btnSaveCustomer;
        private KryptonButton btnRefresh;
        private KryptonButton btnDeleteCustomer;

        private DataGridView dgvCustomers;
    }
}