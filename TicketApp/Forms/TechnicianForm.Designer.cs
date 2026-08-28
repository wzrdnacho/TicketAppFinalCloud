namespace TicketApp.Forms
{
    partial class TechnicianForm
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
            // controls (created only — NO layout here)
            panelMain = new Panel();

            grpAdd = new Krypton.Toolkit.KryptonGroupBox();
            grpList = new Krypton.Toolkit.KryptonGroupBox();

            flowAdd = new FlowLayoutPanel();

            lblName = new Label();
            txtTechnicianName = new TextBox();
            chkActive = new CheckBox();
            btnSaveTech = new Krypton.Toolkit.KryptonButton();
            btnRefresh = new Krypton.Toolkit.KryptonButton();
            btnDeleteTech = new Krypton.Toolkit.KryptonButton();

            dgvTechs = new DataGridView();
            colId = new DataGridViewTextBoxColumn();
            colName = new DataGridViewTextBoxColumn();
            colActive = new DataGridViewCheckBoxColumn();

            SuspendLayout();

                        RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;
// Form basics
            AutoScaleDimensions = new SizeF(10F, 25F);
            AutoScaleMode = AutoScaleMode.Font;
            ClientSize = new Size(980, 620);
            MinimumSize = new Size(850, 520);
            StartPosition = FormStartPosition.CenterParent;
            Text = "الفنيين";
            Font = new Font("Segoe UI", 9.75F);

            ResumeLayout(false);
        }

        #endregion

        private Panel panelMain;
        private Krypton.Toolkit.KryptonGroupBox grpAdd;
        private Krypton.Toolkit.KryptonGroupBox grpList;
        private FlowLayoutPanel flowAdd;

        private Label lblName;
        private TextBox txtTechnicianName;
        private CheckBox chkActive;
        private Krypton.Toolkit.KryptonButton btnSaveTech;
        private Krypton.Toolkit.KryptonButton btnRefresh;
        private Krypton.Toolkit.KryptonButton btnDeleteTech;

        private DataGridView dgvTechs;
        private DataGridViewTextBoxColumn colId;
        private DataGridViewTextBoxColumn colName;
        private DataGridViewCheckBoxColumn colActive;
    }
}