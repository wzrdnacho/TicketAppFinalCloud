using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp
{
    partial class MainForm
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

            // =========================
            // FORM 
            // =========================

            

            Text = "لوحة التحكم";
            StartPosition = FormStartPosition.CenterScreen;
            WindowState = FormWindowState.Maximized;

            Font = new Font("Segoe UI", 10F);
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;



            // =========================
            // TAB CONTROL
            // =========================
            tabMain = new TabControl
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            tabNewTicket = new TabPage("ticket جديد") { Name = "tabNewTicket" };
            tabTicketsList = new TabPage("قائمة tickets") { Name = "tabTicketsList" };
            tabJobOrders = new TabPage("أمر شغل") { Name = "tabJobOrders" };
            tabOrdersList = new TabPage("قائمة أوامر الشغل") { Name = "tabOrdersList" };
            tabCustomerDashboard = new TabPage("Customer Dashboard") { Name = "tabCustomerDashboard" };
            tabConfigs = new TabPage("التكوينات") { Name = "tabConfigs" };

            // give all pages consistent padding/background
            foreach (TabPage tp in new[] { tabNewTicket, tabTicketsList, tabJobOrders, tabOrdersList, tabCustomerDashboard, tabConfigs })
            {
                tp.BackColor = Color.FromArgb(245, 247, 250);
                tp.Padding = new Padding(10);
            }

            tabMain.TabPages.Add(tabNewTicket);
            tabMain.TabPages.Add(tabTicketsList);
            tabMain.TabPages.Add(tabJobOrders);
            tabMain.TabPages.Add(tabOrdersList);
            tabMain.TabPages.Add(tabCustomerDashboard);
            tabMain.TabPages.Add(tabConfigs);

            // =========================
            // CONFIGS TAB CONTENT
            // =========================
            var cfgWrap = new Panel
            {
                Dock = DockStyle.Top,
                Height = 220,
                BackColor = Color.Transparent,
                Padding = new Padding(10)
            };

            var cfgTitle = new Label
            {
                Text = "التكوينات",
                Dock = DockStyle.Top,
                Height = 40,
                Font = new Font("Segoe UI", 14F, FontStyle.Bold),
                TextAlign = ContentAlignment.MiddleRight
            };

            var cfgButtons = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 150,
                ColumnCount = 3,
                RowCount = 1
            };
            cfgButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            cfgButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));
            cfgButtons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 33.33F));

            btnTechnicians = MakeTabButton("الفنيين", "إدارة الفنيين");
            btnCustomers = MakeTabButton("العملاء", "إدارة العملاء");
            btnBranches = MakeTabButton("الفروع", "إدارة الفروع");

            cfgButtons.Controls.Add(btnTechnicians, 0, 0);
            cfgButtons.Controls.Add(btnCustomers, 1, 0);
            cfgButtons.Controls.Add(btnBranches, 2, 0);

            cfgWrap.Controls.Add(cfgButtons);
            cfgWrap.Controls.Add(cfgTitle);

            tabConfigs.Controls.Add(cfgWrap);

            // =========================
            // ADD CONTROLS
            // =========================
            Controls.Add(tabMain);
              

            ResumeLayout(false);
        }

        private KryptonButton MakeTabButton(string title, string subtitle)
        {
            var b = new KryptonButton
            {
                Dock = DockStyle.Fill,
                Margin = new Padding(10),
                Height = 80
            };

            b.Values.Text = title;
            b.Values.ExtraText = subtitle;

            b.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 12F, FontStyle.Bold);
            b.StateCommon.Content.ShortText.Color1 = Color.Black;

            b.StateCommon.Content.LongText.Font = new Font("Segoe UI", 9.5F);
            b.StateCommon.Content.LongText.Color1 = Color.Black;

            b.StateCommon.Back.Color1 = Color.White;
            b.StateCommon.Back.Color2 = Color.White;

            b.StateCommon.Border.DrawBorders = PaletteDrawBorders.All;
            b.StateCommon.Border.Rounding = 12f;
            b.StateCommon.Border.Color1 = Color.FromArgb(220, 220, 220);

            b.StateTracking.Back.Color1 = Color.FromArgb(248, 249, 252);
            b.StateTracking.Back.Color2 = Color.FromArgb(248, 249, 252);

            return b;
        }
        #endregion

        private TabControl tabMain;

        private TabPage tabNewTicket;
        private TabPage tabTicketsList;
        private TabPage tabJobOrders;
        private TabPage tabOrdersList;
        private TabPage tabCustomerDashboard;
        private TabPage tabConfigs;

        private KryptonButton btnTechnicians;
        private KryptonButton btnCustomers;
        private KryptonButton btnBranches;
    }
}