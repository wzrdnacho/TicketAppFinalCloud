using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class InventoryItemEditForm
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
            ClientSize = new Size(520, 280);
            MinimumSize = new Size(520, 280);
            Text = "بيانات الصنف";

            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 4,
                Padding = new Padding(14),
                RightToLeft = RightToLeft.Yes
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var lblName = MakeLbl("اسم الصنف:");
            var lblUnit = MakeLbl("الوحدة:");
            var lblMin = MakeLbl("حد أدنى:");

            txtName = new KryptonTextBox { Dock = DockStyle.Fill };
            txtUnit = new KryptonTextBox { Dock = DockStyle.Fill };

            numMin = new NumericUpDown
            {
                Dock = DockStyle.Left,
                Width = 140,
                Minimum = 0,
                Maximum = 100000
            };

            chkActive = new KryptonCheckBox
            {
                Text = "نشط",
                Dock = DockStyle.Right
            };

            root.Controls.Add(lblName, 0, 0);
            root.Controls.Add(txtName, 1, 0);            root.Controls.Add(lblUnit, 0, 1);
            root.Controls.Add(txtUnit, 1, 1);

            root.Controls.Add(lblMin, 0, 2);
            var minWrap = new Panel { Dock = DockStyle.Fill };
            minWrap.Controls.Add(numMin);
            minWrap.Controls.Add(chkActive);
            root.Controls.Add(minWrap, 1, 2);

            btnOk = new KryptonButton { Text = "موافق", Width = 110, Height = 36 };
            btnCancel = new KryptonButton { Text = "إلغاء", Width = 110, Height = 36 };

            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            btns.Controls.Add(btnCancel);
            btns.Controls.Add(btnOk);

            root.Controls.Add(btns, 1, 3);

            Controls.Add(root);

            ResumeLayout(false);
        }

        private static Label MakeLbl(string t) => new Label
        {
            Text = t,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold)
        };
        #endregion

        private KryptonTextBox txtName;
        private KryptonTextBox txtUnit;
        private NumericUpDown numMin;
        private KryptonCheckBox chkActive;

        private KryptonButton btnOk;
        private KryptonButton btnCancel;
    }
}