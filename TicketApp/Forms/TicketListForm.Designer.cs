using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class TicketListForm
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
            Text = "تيكتس";
            WindowState = FormWindowState.Normal;
            Font = new Font("Segoe UI", 9.75F);
            BackColor = Color.FromArgb(250, 250, 250);

            // Simple main container
            var mainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(10),
                BackColor = Color.FromArgb(250, 250, 250)
            };

            tabMain = new TabControl
            {
                Dock = DockStyle.Fill
            };

            tabTickets = new TabPage("التذاكر") { BackColor = Color.FromArgb(250, 250, 250) };
            tabWorkshopNotifications = new TabPage("إشعارات الورشة") { BackColor = Color.FromArgb(250, 250, 250) };
            tabInventoryRequests = new TabPage("إشعارات المخزن") { BackColor = Color.FromArgb(250, 250, 250) };

            // ==========================
            // TAB 1: TICKETS - SIMPLE AND WORKING
            // ==========================
            
            // Table layout: 80px filter + rest for grid
            var ticketsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(0)
            };
            ticketsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 80));
            ticketsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            // Filter panel using a proper column layout
            var filterPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.FromArgb(248, 249, 250),
                Padding = new Padding(10, 0, 10, 0)
            };

            var filterTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 6,
                BackColor = Color.FromArgb(248, 249, 250),
                Padding = new Padding(0)
            };
            filterTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            filterTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 18));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 16));
            filterTable.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 12));

            Label MakeLabel(string text) => new Label
            {
                Text = text,
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.BottomRight,
                Padding = new Padding(0, 0, 4, 2),
                Font = new Font("Segoe UI", 9F, FontStyle.Bold),
                ForeColor = Color.FromArgb(60, 60, 60)
            };

            cmbFilterTechnicians = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.25F), Margin = new Padding(4, 0, 4, 8) };
            cmbFilterStatus      = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.25F), Margin = new Padding(4, 0, 4, 8) };
            cmbFilterCustomer    = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.25F), Margin = new Padding(4, 0, 4, 8) };
            cmbFilterBranch      = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.25F), Margin = new Padding(4, 0, 4, 8) };
            cmbFilterTicketType  = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList, Font = new Font("Segoe UI", 9.25F), Margin = new Padding(4, 0, 4, 8) };

            // Labels - row 0
            filterTable.Controls.Add(MakeLabel("الفني"),  0, 0);
            filterTable.Controls.Add(MakeLabel("الحالة"), 1, 0);
            filterTable.Controls.Add(MakeLabel("العميل"), 2, 0);
            filterTable.Controls.Add(MakeLabel("الفرع"),  3, 0);
            filterTable.Controls.Add(MakeLabel("نوع التذكرة"), 4, 0);
            filterTable.Controls.Add(new Label(),          5, 0);

            // Comboboxes - row 1
            filterTable.Controls.Add(cmbFilterTechnicians, 0, 1);
            filterTable.Controls.Add(cmbFilterStatus,      1, 1);
            filterTable.Controls.Add(cmbFilterCustomer,    2, 1);
            filterTable.Controls.Add(cmbFilterBranch,      3, 1);
            filterTable.Controls.Add(cmbFilterTicketType,  4, 1);

            // Buttons in last column
            var btnPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 1,
                ColumnCount = 3,
                Padding = new Padding(2, 0, 2, 8),
                Margin = new Padding(0)
            };
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 34));
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            btnPanel.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33));
            btnPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            btnClearFilters = new KryptonButton { Text = "مسح",  Dock = DockStyle.Fill, Margin = new Padding(2, 0, 2, 0) };
            btnArchiveTickets = new KryptonButton { Text = "أرشفة", Dock = DockStyle.Fill, Margin = new Padding(2, 0, 2, 0) };
            btnDeleteTicket = new KryptonButton { Text = "حذف",  Dock = DockStyle.Fill, Margin = new Padding(2, 0, 2, 0) };
            btnPanel.Controls.Add(btnClearFilters, 0, 0);
            btnPanel.Controls.Add(btnArchiveTickets, 1, 0);
            btnPanel.Controls.Add(btnDeleteTicket, 2, 0);

            filterTable.Controls.Add(btnPanel, 5, 1);
            filterPanel.Controls.Add(filterTable);

            // GRID - SIMPLE WITH PROPER BOTTOM SPACE
            var gridContainer = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(10, 10, 10, 50)  // 50px bottom padding for last row
            };

            dgvTickets = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RightToLeft = RightToLeft.Yes,
                
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                MultiSelect = false,
                
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                ScrollBars = ScrollBars.Vertical,
                
                // Black grid lines
                GridColor = Color.Black,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                
                // Proper sizing
                ColumnHeadersHeight = 35,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                RowTemplate = { Height = 32 }
            };

            // Clean styling
            dgvTickets.EnableHeadersVisualStyles = false;
            dgvTickets.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
            dgvTickets.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvTickets.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            dgvTickets.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            
            dgvTickets.DefaultCellStyle.Font = new Font("Segoe UI", 9.25F);
            dgvTickets.DefaultCellStyle.ForeColor = Color.Black;
            dgvTickets.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvTickets.DefaultCellStyle.WrapMode = DataGridViewTriState.False;
            
            dgvTickets.AlternatingRowsDefaultCellStyle.BackColor = Color.FromArgb(250, 250, 250);

            gridContainer.Controls.Add(dgvTickets);

            // Add to table
            ticketsTable.Controls.Add(filterPanel, 0, 0);
            ticketsTable.Controls.Add(gridContainer, 0, 1);
            tabTickets.Controls.Add(ticketsTable);

            // ==========================
            // TAB 2: WORKSHOP NOTIFICATIONS
            // ==========================
            var wsTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(10)
            };
            wsTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            wsTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var wsButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = false
            };

            btnWsMarkRead = new KryptonButton { Text = "تمييز كمقروء", Width = 110, Height = 35, Margin = new Padding(5) };
            btnWsRefresh = new KryptonButton { Text = "تحديث", Width = 90, Height = 35, Margin = new Padding(5) };
            wsButtons.Controls.Add(btnWsMarkRead);
            wsButtons.Controls.Add(btnWsRefresh);

            dgvWorkshopNotifs = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.FixedSingle,
                RightToLeft = RightToLeft.Yes,
                ReadOnly = true,
                AllowUserToAddRows = false,
                RowHeadersVisible = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.Black,
                CellBorderStyle = DataGridViewCellBorderStyle.Single
            };

            dgvWorkshopNotifs.EnableHeadersVisualStyles = false;
            dgvWorkshopNotifs.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
            dgvWorkshopNotifs.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvWorkshopNotifs.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            dgvWorkshopNotifs.DefaultCellStyle.Font = new Font("Segoe UI", 9.25F);

            wsTable.Controls.Add(wsButtons, 0, 0);
            wsTable.Controls.Add(dgvWorkshopNotifs, 0, 1);
            tabWorkshopNotifications.Controls.Add(wsTable);

            // ==========================
            // TAB 3: INVENTORY REQUESTS
            // ==========================
            var invTable = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                Padding = new Padding(10)
            };
            invTable.RowStyles.Add(new RowStyle(SizeType.Absolute, 45));
            invTable.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            var invButtons = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill,
                FlowDirection = FlowDirection.RightToLeft,
                AutoSize = false
            };

            btnInvRefresh = new KryptonButton { Text = "تحديث", Width = 90, Height = 35, Margin = new Padding(5) };
            btnInvMarkRead = new KryptonButton { Text = "تمييز السجل كمقروء", Width = 150, Height = 35, Margin = new Padding(5) };
            invButtons.Controls.Add(btnInvMarkRead);
            invButtons.Controls.Add(btnInvRefresh);

            splitInventoryRequests = new SplitContainer
            {
                Dock = DockStyle.Fill,
                Orientation = Orientation.Horizontal,
                BorderStyle = BorderStyle.FixedSingle,
                SplitterWidth = 6,
                FixedPanel = FixedPanel.Panel2,
                IsSplitterFixed = true,
                Panel1MinSize = 0,
                Panel2MinSize = 0
            };

            dgvInventoryRequests = new DataGridView
            {
                Dock = DockStyle.Fill,
                BackgroundColor = Color.White,
                BorderStyle = BorderStyle.None,
                RightToLeft = RightToLeft.Yes,
                ReadOnly = true,
                AllowUserToAddRows = false,
                AllowUserToDeleteRows = false,
                AllowUserToResizeRows = false,
                RowHeadersVisible = false,
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.Black,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                ColumnHeadersHeight = 35,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                RowTemplate = { Height = 32 }
            };

            dgvInventoryRequests.EnableHeadersVisualStyles = false;
            dgvInventoryRequests.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
            dgvInventoryRequests.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvInventoryRequests.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.75F, FontStyle.Bold);
            dgvInventoryRequests.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvInventoryRequests.DefaultCellStyle.Font = new Font("Segoe UI", 9.25F);
            dgvInventoryRequests.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvInventoryRequests.DefaultCellStyle.WrapMode = DataGridViewTriState.False;

            var invMainPanel = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(0)
            };
            invMainPanel.Controls.Add(dgvInventoryRequests);
            splitInventoryRequests.Panel1.Controls.Add(invMainPanel);

            var invHistoryPanel = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                RowCount = 2,
                ColumnCount = 1,
                BackColor = Color.White,
                Padding = new Padding(6)
            };
            invHistoryPanel.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
            invHistoryPanel.RowStyles.Add(new RowStyle(SizeType.Percent, 100));

            lblInventoryHistoryTitle = new Label
            {
                Dock = DockStyle.Fill,
                Text = "سجل التحديثات",
                TextAlign = ContentAlignment.MiddleRight,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold),
                ForeColor = Color.FromArgb(50, 50, 50)
            };

            dgvInventoryHistory = new DataGridView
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
                MultiSelect = false,
                SelectionMode = DataGridViewSelectionMode.FullRowSelect,
                AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
                GridColor = Color.Black,
                CellBorderStyle = DataGridViewCellBorderStyle.Single,
                ColumnHeadersHeight = 32,
                ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing,
                RowTemplate = { Height = 28 }
            };

            dgvInventoryHistory.EnableHeadersVisualStyles = false;
            dgvInventoryHistory.ColumnHeadersDefaultCellStyle.BackColor = Color.FromArgb(245, 245, 245);
            dgvInventoryHistory.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgvInventoryHistory.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 9.5F, FontStyle.Bold);
            dgvInventoryHistory.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvInventoryHistory.DefaultCellStyle.Font = new Font("Segoe UI", 9.15F);
            dgvInventoryHistory.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvInventoryHistory.DefaultCellStyle.WrapMode = DataGridViewTriState.True;

            invHistoryPanel.Controls.Add(lblInventoryHistoryTitle, 0, 0);
            invHistoryPanel.Controls.Add(dgvInventoryHistory, 0, 1);
            splitInventoryRequests.Panel2.Controls.Add(invHistoryPanel);
            splitInventoryRequests.SplitterDistance = 430;

            invTable.Controls.Add(invButtons, 0, 0);
            invTable.Controls.Add(splitInventoryRequests, 0, 1);
            tabInventoryRequests.Controls.Add(invTable);

            // Add tabs
            tabMain.TabPages.Add(tabTickets);
            tabMain.TabPages.Add(tabWorkshopNotifications);
            tabMain.TabPages.Add(tabInventoryRequests);

            mainPanel.Controls.Add(tabMain);
            Controls.Add(mainPanel);

            ResumeLayout(false);
        }

        #endregion

        private TabControl tabMain;
        private TabPage tabTickets;
        private TabPage tabWorkshopNotifications;
        private TabPage tabInventoryRequests;

        private DataGridView dgvTickets;
        private ComboBox cmbFilterCustomer;
        private ComboBox cmbFilterBranch;
        private ComboBox cmbFilterStatus;
        private ComboBox cmbFilterTechnicians;
        private ComboBox cmbFilterTicketType;
        private KryptonButton btnClearFilters;
        private KryptonButton btnArchiveTickets;
        private KryptonButton btnDeleteTicket;

        private DataGridView dgvWorkshopNotifs;
        private KryptonButton btnWsRefresh;
        private KryptonButton btnWsMarkRead;

        private SplitContainer splitInventoryRequests;
        private DataGridView dgvInventoryRequests;
        private Label lblInventoryHistoryTitle;
        private DataGridView dgvInventoryHistory;
        private KryptonButton btnInvRefresh;
        private KryptonButton btnInvMarkRead;
    }
}
