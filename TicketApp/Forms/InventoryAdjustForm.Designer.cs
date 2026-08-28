using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class InventoryAdjustForm
    {
        private System.ComponentModel.IContainer components = null;

        private KryptonRadioButton rbIn;
        private KryptonRadioButton rbOut;
        private KryptonRadioButton rbAdjust;
        private KryptonTextBox txtQty;
        private KryptonTextBox txtTicket;
        private KryptonTextBox txtNote;
        private KryptonButton btnOk;
        private KryptonButton btnCancel;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        #region Windows Form Designer generated code
        private void InitializeComponent()
        {
            SuspendLayout();

            Font = new Font("Segoe UI", 10F);
            StartPosition = FormStartPosition.CenterParent;
            ClientSize = new Size(560, 420);
            Text = "حركة مخزون";
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(16),
                ColumnCount = 2,
                RowCount = 5
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150));
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 60));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 140));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            Label L(string t) => new Label
            {
                Text = t,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 10F, FontStyle.Bold)
            };

            rbIn = new KryptonRadioButton { Text = "إضافة", AutoSize = true };
            rbOut = new KryptonRadioButton { Text = "صرف", AutoSize = true };
            rbAdjust = new KryptonRadioButton { Text = "تسوية (تحديد الكمية)", AutoSize = true };

            var radios = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = true
            };
            radios.Controls.Add(rbAdjust);
            radios.Controls.Add(rbOut);
            radios.Controls.Add(rbIn);

            txtQty = new KryptonTextBox { Dock = DockStyle.Fill };
            txtTicket = new KryptonTextBox { Dock = DockStyle.Fill };
            txtNote = new KryptonTextBox { Dock = DockStyle.Fill, Multiline = true, ScrollBars = ScrollBars.Vertical };

            btnOk = new KryptonButton { Text = "موافق", Width = 120, Height = 38 };
            btnCancel = new KryptonButton { Text = "إلغاء", Width = 120, Height = 38 };

            btnOk.Click += btnOk_Click;
            btnCancel.Click += btnCancel_Click;

            layout.Controls.Add(L("نوع الحركة"), 0, 0);
            layout.Controls.Add(radios, 1, 0);

            layout.Controls.Add(L("الكمية"), 0, 1);
            layout.Controls.Add(txtQty, 1, 1);

            layout.Controls.Add(L("رقم التذكرة (اختياري)"), 0, 2);
            layout.Controls.Add(txtTicket, 1, 2);

            layout.Controls.Add(L("ملاحظة"), 0, 3);
            layout.Controls.Add(txtNote, 1, 3);

            var flow = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false
            };
            flow.Controls.Add(btnCancel);
            flow.Controls.Add(btnOk);

            layout.SetColumnSpan(flow, 2);
            layout.Controls.Add(flow, 0, 4);

            Controls.Add(layout);

            ResumeLayout(false);
        }
        #endregion
    }
}