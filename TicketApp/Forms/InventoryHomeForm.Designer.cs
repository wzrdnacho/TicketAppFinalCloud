using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    partial class InventoryHomeForm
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

            Font = new Font("Segoe UI", 10F);
            StartPosition = FormStartPosition.CenterScreen;
            ClientSize = new Size(1100, 700);
            MinimumSize = new Size(900, 600);
            WindowState = FormWindowState.Maximized;
            Text = "المخزن";
            RightToLeft = RightToLeft.No;
            RightToLeftLayout = false;

            var root = new Panel
            {
                Dock = DockStyle.Fill,
                Padding = new Padding(18),
                BackColor = Color.FromArgb(245, 247, 250)
            };

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(18),
                Margin = new Padding(0)
            };
            card.Paint += (s, e) =>
            {
                using var pen = new Pen(Color.FromArgb(220, 220, 220));
                var r = card.ClientRectangle;
                r.Width -= 1;
                r.Height -= 1;
                e.Graphics.DrawRectangle(pen, r);
            };

            tabMain = new TabControl
            {
                Name = "tabMain",
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 11F, FontStyle.Bold)
            };

            tabInventory = new TabPage("Inventory System") { Name = "tabInventory" };
            tabRequests = new TabPage("Spare Parts Requests") { Name = "tabRequests" };
            tabJobOrders = new TabPage("قائمة أوامر الشغل") { Name = "tabJobOrders" };
            tabWarehouseMovements = new TabPage("سجل حركات المخزن") { Name = "tabWarehouseMovements" };

            foreach (TabPage tp in new[] { tabInventory, tabRequests, tabJobOrders, tabWarehouseMovements })
            {
                tp.BackColor = Color.FromArgb(245, 247, 250);
                tp.Padding = new Padding(8);
            }

            tabMain.TabPages.Add(tabInventory);
            tabMain.TabPages.Add(tabRequests);
            tabMain.TabPages.Add(tabJobOrders);
            tabMain.TabPages.Add(tabWarehouseMovements);

            card.Controls.Add(tabMain);
            root.Controls.Add(card);
            Controls.Add(root);

            ResumeLayout(false);
        }
        #endregion

        private TabControl tabMain;
        private TabPage tabInventory;
        private TabPage tabRequests;
        private TabPage tabJobOrders;
        private TabPage tabWarehouseMovements;
    }
}