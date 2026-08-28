using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class Inventory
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
            ClientSize = new Size(1400, 820);
            MinimumSize = new Size(1180, 700);
            Text = "المخزن - إدارة الأصناف";
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            var root = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(245, 247, 250)
            };
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 520F));

            var mainRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0, 0, 6, 0),
                RightToLeft = RightToLeft.Yes
            };
            mainRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 56F));
            mainRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var topBar = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 3,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360F));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 12F));
            topBar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            var btns = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                WrapContents = false,
                Margin = new Padding(0)
            };

            btnAddItem = new KryptonButton { Text = "إضافة", Width = 110, Height = 34 };
            btnEditItem = new KryptonButton { Text = "تعديل", Width = 110, Height = 34 };
            btnDeleteItem = new KryptonButton { Text = "حذف", Width = 110, Height = 34 };
            FixBtn(btnAddItem);
            FixBtn(btnEditItem);
            FixBtn(btnDeleteItem);

            btns.Controls.Add(btnAddItem);
            btns.Controls.Add(btnEditItem);
            btns.Controls.Add(btnDeleteItem);

            txtSearch = new KryptonTextBox
            {
                Name = "txtSearch",
                Dock = DockStyle.Fill
            };
            txtSearch.CueHint.CueHintText = "اكتب اسم الصنف...";

            topBar.Controls.Add(btns, 0, 0);
            topBar.Controls.Add(new Panel(), 1, 0);
            topBar.Controls.Add(txtSearch, 2, 0);

            dgvItems = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RightToLeft = RightToLeft.Yes
            };

            mainRoot.Controls.Add(topBar, 0, 0);
            mainRoot.Controls.Add(dgvItems, 0, 1);

            var sideRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            sideRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 260F));
            sideRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            grpMovement = new KryptonGroupBox
            {
                Dock = DockStyle.Fill,
                Text = "إضافة حركة",
                Padding = new Padding(8)
            };
            FixGroup(grpMovement);

            var moveRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 5,
                Padding = new Padding(6),
                RightToLeft = RightToLeft.Yes
            };
            moveRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            moveRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            moveRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            moveRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            moveRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));

            var lblSelectedFromGrid = MakeSectionLabel("يتم اختيار الصنف من الجدول");

            var typeRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            typeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            typeRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            cmbMoveType = new KryptonComboBox
            {
                Dock = DockStyle.Fill,
                DropDownStyle = ComboBoxStyle.DropDownList
            };
            typeRow.Controls.Add(MakeLbl("النوع:"), 0, 0);
            typeRow.Controls.Add(cmbMoveType, 1, 0);

            var qtyRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            qtyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 70F));
            qtyRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));

            numQty = new KryptonNumericUpDown
            {
                Dock = DockStyle.Left,
                Width = 140,
                Minimum = 0,
                Maximum = 1000000,
                DecimalPlaces = 0,
                Value = 1
            };
            qtyRow.Controls.Add(MakeLbl("الكمية:"), 0, 0);
            qtyRow.Controls.Add(numQty, 1, 0);

            var noteWrap = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            noteWrap.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            noteWrap.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            txtMoveNote = new KryptonTextBox
            {
                Dock = DockStyle.Fill,
                Multiline = true,
                ScrollBars = ScrollBars.Vertical,
                MinimumSize = new Size(0, 62)
            };
            noteWrap.Controls.Add(MakeSectionLabel("ملاحظة الحركة"), 0, 0);
            noteWrap.Controls.Add(txtMoveNote, 0, 1);

            btnAddMovement = new KryptonButton
            {
                Text = "حفظ الحركة",
                Dock = DockStyle.Fill,
                Height = 38
            };
            FixBtn(btnAddMovement);

            moveRoot.Controls.Add(lblSelectedFromGrid, 0, 0);
            moveRoot.Controls.Add(typeRow, 0, 1);
            moveRoot.Controls.Add(qtyRow, 0, 2);
            moveRoot.Controls.Add(noteWrap, 0, 3);
            moveRoot.Controls.Add(btnAddMovement, 0, 4);
            grpMovement.Panel.Controls.Add(moveRoot);

            grpHistory = new KryptonGroupBox
            {
                Dock = DockStyle.Fill,
                Text = "سجل حركات الصنف",
                Padding = new Padding(8)
            };
            FixGroup(grpHistory);

            var historyRoot = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Padding = new Padding(8),
                RightToLeft = RightToLeft.Yes
            };
            historyRoot.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            historyRoot.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            var historyFilter = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 3,
                Margin = new Padding(0),
                Padding = new Padding(0, 2, 0, 0),
                RightToLeft = RightToLeft.Yes
            };
            historyFilter.RowStyles.Add(new RowStyle(SizeType.Absolute, 26F));
            historyFilter.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            historyFilter.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));

            chkHistoryDate = new CheckBox
            {
                Text = "فلتر التاريخ",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                ForeColor = Color.Black,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                Margin = new Padding(0)
            };

            var datesRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 4,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            datesRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            datesRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            datesRow.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 42F));
            datesRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            dtHistoryFrom = new DateTimePicker
            {
                Dock = DockStyle.Fill,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today.AddDays(-30),
                Margin = new Padding(0)
            };

            dtHistoryTo = new DateTimePicker
            {
                Dock = DockStyle.Fill,
                Format = DateTimePickerFormat.Short,
                Value = DateTime.Today,
                Margin = new Padding(0)
            };

            var buttonsRow = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 2,
                RowCount = 1,
                Margin = new Padding(0),
                RightToLeft = RightToLeft.Yes
            };
            buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));
            buttonsRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50F));

            btnApplyHistoryFilter = new KryptonButton { Text = "تطبيق", Dock = DockStyle.Fill, Margin = new Padding(0, 0, 4, 0) };
            btnClearHistoryFilter = new KryptonButton { Text = "إلغاء الفلتر", Dock = DockStyle.Fill, Margin = new Padding(4, 0, 0, 0) };
            FixBtn(btnApplyHistoryFilter);
            FixBtn(btnClearHistoryFilter);

            datesRow.Controls.Add(MakeLbl("من:"), 0, 0);
            datesRow.Controls.Add(dtHistoryFrom, 1, 0);
            datesRow.Controls.Add(MakeLbl("إلى:"), 2, 0);
            datesRow.Controls.Add(dtHistoryTo, 3, 0);

            buttonsRow.Controls.Add(btnApplyHistoryFilter, 0, 0);
            buttonsRow.Controls.Add(btnClearHistoryFilter, 1, 0);

            historyFilter.Controls.Add(chkHistoryDate, 0, 0);
            historyFilter.Controls.Add(datesRow, 0, 1);
            historyFilter.Controls.Add(buttonsRow, 0, 2);

            dgvMovements = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RightToLeft = RightToLeft.Yes
            };

            historyRoot.Controls.Add(historyFilter, 0, 0);
            historyRoot.Controls.Add(dgvMovements, 0, 1);
            grpHistory.Panel.Controls.Add(historyRoot);

            sideRoot.Controls.Add(grpMovement, 0, 0);
            sideRoot.Controls.Add(grpHistory, 0, 1);

            root.Controls.Add(mainRoot, 0, 0);
            root.Controls.Add(sideRoot, 1, 0);
            Controls.Add(root);

            ResumeLayout(false);
        }

        private static Label MakeLbl(string text) => new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 10F, FontStyle.Bold),
            ForeColor = Color.Black
        };

        private static Label MakeSectionLabel(string text) => new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            Font = new Font("Segoe UI", 9.75F, FontStyle.Bold),
            ForeColor = Color.Black
        };

        private static void FixBtn(KryptonButton b)
        {
            b.StateCommon.Content.ShortText.Color1 = Color.White;
            b.StateCommon.Content.ShortText.Color2 = Color.White;
            b.StateNormal.Content.ShortText.Color1 = Color.White;
            b.StateTracking.Content.ShortText.Color1 = Color.White;
            b.StatePressed.Content.ShortText.Color1 = Color.White;
            b.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }

        private static void FixGroup(KryptonGroupBox g)
        {
            g.StateCommon.Back.Color1 = Color.White;
            g.StateCommon.Back.Color2 = Color.White;
            g.StateCommon.Border.Color1 = Color.FromArgb(200, 200, 200);
            g.StateCommon.Content.ShortText.Color1 = Color.Black;
            g.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }
        #endregion

        private DataGridView dgvItems;
        private KryptonTextBox txtSearch;
        private KryptonButton btnAddItem;
        private KryptonButton btnEditItem;
        private KryptonButton btnDeleteItem;

        private KryptonGroupBox grpMovement;
        private KryptonComboBox cmbMoveType;
        private KryptonNumericUpDown numQty;
        private KryptonTextBox txtMoveNote;
        private KryptonButton btnAddMovement;

        private KryptonGroupBox grpHistory;
        private CheckBox chkHistoryDate;
        private DateTimePicker dtHistoryFrom;
        private DateTimePicker dtHistoryTo;
        private KryptonButton btnApplyHistoryFilter;
        private KryptonButton btnClearHistoryFilter;
        private DataGridView dgvMovements;
    }
}
