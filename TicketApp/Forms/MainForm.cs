using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Forms;

namespace TicketApp
{
    public partial class MainForm : KryptonForm
    {
        private readonly Dictionary<string, Form> _hosted = new Dictionary<string, Form>();

        public MainForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            Shown += (s, e) => EnsureTabLoaded(tabNewTicket);

            tabMain.SelectedIndexChanged += (s, e) =>
            {
                if (tabMain.SelectedTab != null)
                    EnsureTabLoaded(tabMain.SelectedTab);
            };

            // Config buttons
            btnTechnicians.Click += (s, e) => { using var f = new TechnicianForm(); f.ShowDialog(this); };
            btnCustomers.Click += (s, e) => { using var f = new CustomerForm(); f.ShowDialog(this); };
            btnBranches.Click += (s, e) => { using var f = new BranchForm(); f.ShowDialog(this); };
        }

        // ✅ Called from TicketForm + CustomerDashboard
        public void NavigateToTicketsList(long? customerId = null, string? statusText = null, long? branchId = null, long? technicianId = null, long? highlightTicketNo = null)
        {
            EnsureTabLoaded(tabTicketsList);
            tabMain.SelectedTab = tabTicketsList;

            // Schedule the refresh after the tab switch to avoid layout/timing races.
            BeginInvoke(new Action(() =>
            {
                if (_hosted.TryGetValue(tabTicketsList.Name, out var f) && f is TicketListForm list)
                {
                    try
                    {
                        list.OpenTicketsTabAndRefresh(
                            customerId: customerId,
                            statusText: statusText,
                            branchId: branchId,
                            technicianId: technicianId,
                            highlightTicketNo: highlightTicketNo
                        );
                    }
                    catch { }
                }
            }));
        }

        private void EnsureTabLoaded(TabPage tab)
        {
            if (tab == null) return;

            if (tab == tabConfigs) return;
            if (_hosted.ContainsKey(tab.Name)) return;

            Form? f = null;

            if (tab == tabNewTicket) f = new TicketForm();
            else if (tab == tabTicketsList) f = new TicketListForm();
            else if (tab == tabJobOrders) f = new JobOrderForm();
            else if (tab == tabOrdersList) f = new JobOrderListForm();
            else if (tab == tabCustomerDashboard) f = new CustomerDashboardForm();

            if (f == null) return;

            HostFormInTab(f, tab);
            _hosted[tab.Name] = f;

            // ✅ special: when TicketForm is hosted, don't close; switch tab instead
            if (f is TicketForm tf)
            {
                tf.HostedInTabs = true;
                tf.TicketSaved += (ticketNo) =>
                {
                    NavigateToTicketsList(highlightTicketNo: ticketNo);
                };
            }

            // ✅ special: let dashboard navigate instead of opening windows
            if (f is CustomerDashboardForm dash)
            {
                dash.HostedInTabs = true;
                dash.NavigateToTicketsListRequested += (customerId, status) =>
                {
                    NavigateToTicketsList(customerId: customerId, statusText: status);
                };
            }
        }

        private void HostFormInTab(Form f, TabPage tab)
        {
            f.TopLevel = false;
            f.FormBorderStyle = FormBorderStyle.None;
            f.Dock = DockStyle.Fill;
            f.BackColor = Color.White;

            tab.Controls.Clear();
            tab.Controls.Add(f);

            // ✅ remove “اغلاق” buttons everywhere automatically
            HideCloseButtons(f);

            f.Show();
        }

        private void HideCloseButtons(Control root)
        {
            foreach (Control c in root.Controls)
            {
                if (c is Button b)
                {
                    var t = (b.Text ?? "").Trim();
                    if (t.Contains("اغلاق") || t.Contains("إغلاق") || t.Equals("Close", StringComparison.OrdinalIgnoreCase))
                        b.Visible = false;
                }
                else if (c is KryptonButton kb)
                {
                    var t = (kb.Text ?? kb.Values?.Text ?? "").Trim();
                    if (t.Contains("اغلاق") || t.Contains("إغلاق") || t.Equals("Close", StringComparison.OrdinalIgnoreCase))
                        kb.Visible = false;
                }

                if (c.HasChildren)
                    HideCloseButtons(c);
            }
        }
    }
}