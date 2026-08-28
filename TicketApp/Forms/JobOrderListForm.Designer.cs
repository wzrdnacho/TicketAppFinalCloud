using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class JobOrderListForm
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
            Text = "قائمة أوامر الشغل";

            cmbStatusFilter = new KryptonComboBox();
            dgvOrders = new DataGridView();
            
            btnRefresh = new KryptonButton();

            // ===== Top bar =====
            var top = new Panel { Dock = DockStyle.Top, Height = 70, Padding = new Padding(16) };

            var lblFilter = new Label
            {
                Text = "الحالة",
                AutoSize = true,
                Margin = new Padding(0, 8, 10, 0)
            };

            cmbStatusFilter.Width = 220;
            cmbStatusFilter.DropDownStyle = ComboBoxStyle.DropDownList;

            btnRefresh.Text = "تحديث";
            btnRefresh.Width = 120;
            btnRefresh.Height = 36;
            

            var leftFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Left,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            leftFlow.Controls.Add(lblFilter);
            leftFlow.Controls.Add(cmbStatusFilter);
            leftFlow.Controls.Add(btnRefresh);

            top.Controls.Add(leftFlow);

            // ===== Grid =====
            dgvOrders.Dock = DockStyle.Fill;
            dgvOrders.BackgroundColor = Color.White;
            dgvOrders.AllowUserToAddRows = false;
            dgvOrders.AllowUserToDeleteRows = false;
            dgvOrders.ReadOnly = true;
            dgvOrders.RowHeadersVisible = false;
            dgvOrders.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvOrders.MultiSelect = false;
            dgvOrders.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;

            // ===== Bottom bar =====
            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 70, Padding = new Padding(16) };


            var btnFlow = new FlowLayoutPanel
            {
                Dock = DockStyle.Right,
                AutoSize = true,
                FlowDirection = FlowDirection.LeftToRight,
                WrapContents = false
            };
            

            bottom.Controls.Add(btnFlow);

            Controls.Add(dgvOrders);
            Controls.Add(top);
            Controls.Add(bottom);

            ResumeLayout(false);
        }
        #endregion

        private KryptonComboBox cmbStatusFilter;
        private DataGridView dgvOrders;
        
        private KryptonButton btnRefresh;
    }
}