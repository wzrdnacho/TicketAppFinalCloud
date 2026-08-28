using Krypton.Toolkit;
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;

namespace TicketApp.Forms
{
    public partial class InventoryHomeForm : KryptonForm
    {
        private readonly Dictionary<string, Form> _hosted = new Dictionary<string, Form>();

        public InventoryHomeForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            Shown += (s, e) => EnsureTabLoaded(tabInventory);
            tabMain.SelectedIndexChanged += (s, e) =>
            {
                if (tabMain.SelectedTab != null)
                    EnsureTabLoaded(tabMain.SelectedTab);

                if (tabMain.SelectedTab == tabInventory &&
                    _hosted.TryGetValue(tabInventory.Name, out var hostedInventory) &&
                    hostedInventory is Inventory inv)
                {
                    _ = inv.RefreshAfterExternalMovementAsync();
                }

                if (tabMain.SelectedTab == tabRequests &&
                    _hosted.TryGetValue(tabRequests.Name, out var hostedRequests) &&
                    hostedRequests is InventoryRequestsForm req)
                {
                    req.TriggerImmediateRefresh();
                }
            };
        }

        public void TriggerRequestsRefresh()
        {
            EnsureTabLoaded(tabRequests);

            if (_hosted.TryGetValue(tabRequests.Name, out var hosted) && hosted is InventoryRequestsForm req)
                req.TriggerImmediateRefresh();
        }

        private void EnsureTabLoaded(TabPage tab)
        {
            if (tab == null) return;
            if (_hosted.ContainsKey(tab.Name)) return;

            Form? f = null;

            if (tab == tabInventory) f = new Inventory();
            else if (tab == tabRequests) f = new InventoryRequestsForm();
            else if (tab == tabJobOrders) f = new JobOrderListForm();
            else if (tab == tabWarehouseMovements) f = new InventoryWarehouseMovementsForm();

            if (f == null) return;

            HostFormInTab(f, tab);
            _hosted[tab.Name] = f;
        }

        private void HostFormInTab(Form f, TabPage tab)
        {
            f.TopLevel = false;
            f.FormBorderStyle = FormBorderStyle.None;
            f.Dock = DockStyle.Fill;
            f.BackColor = Color.White;

            tab.Controls.Clear();
            tab.Controls.Add(f);
            f.Show();
        }
    }
}