using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Data;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public partial class TicketListForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        [Browsable(false)]
        [DesignerSerializationVisibility(System.ComponentModel.DesignerSerializationVisibility.Hidden)]
        public bool HostedInSupervisor
        {
            get => _hostedInSupervisor;
            set
            {
                _hostedInSupervisor = value;
                try { UpdateAdminButtonsVisibility(); } catch { }
            }
        }

        private void UpdateAdminButtonsVisibility()
        {
            try
            {
                var top = this.FindForm();

                if (_forcedAdminButtonsVisibleSet)
                {
                    if (btnArchiveTickets != null) btnArchiveTickets.Visible = _forcedAdminButtonsVisibleValue;
                    if (btnDeleteTicket != null) btnDeleteTicket.Visible = _forcedAdminButtonsVisibleValue;
                    return;
                }

                bool hostedInSupervisor = this.HostedInSupervisor
                                           || top is SupervisorDashboardForm
                                           || (this.Owner is SupervisorDashboardForm);

                bool showButtons = hostedInSupervisor; // Simplified for API context; handle roles on server if needed

                if (btnArchiveTickets != null) btnArchiveTickets.Visible = showButtons;
                if (btnDeleteTicket != null) btnDeleteTicket.Visible = showButtons;
            }
            catch { }
        }

        private bool _forcedAdminButtonsVisibleSet = false;
        private bool _forcedAdminButtonsVisibleValue = false;

        public void ForceAdminButtonsVisible(bool visible)
        {
            _forcedAdminButtonsVisibleSet = true;
            _forcedAdminButtonsVisibleValue = visible;
            try { UpdateAdminButtonsVisibility(); } catch { }
        }

        public void ClearForcedAdminButtonsVisibility()
        {
            _forcedAdminButtonsVisibleSet = false;
            try { UpdateAdminButtonsVisibility(); } catch { }
        }

        private bool _hostedInSupervisor = false;

        private bool _isLoadingFilters = false;
        private readonly bool _allowTicketEdit;

        private readonly System.Windows.Forms.Timer _wsTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _invTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _notifBadgeTimer = new System.Windows.Forms.Timer();
        private readonly System.Windows.Forms.Timer _mainTicketsTimer = new System.Windows.Forms.Timer();
        private int _workshopUnreadBadgeCount = 0;
        private int _inventoryUnreadBadgeCount = 0;
        private DateTime _lastWsRefresh = DateTime.MinValue;
        private DateTime _lastInvRefresh = DateTime.MinValue;
        private bool _suppressInventoryUiEvents = false;
        private DateTime _inventoryInteractionUntil = DateTime.MinValue;
        private string _lastInventorySnapshot = string.Empty;

        private long? _forcedCustomerId = null;
        private long? _forcedBranchId = null;
        private string? _forcedStatusText = null;
        private List<string>? _forcedStatusGroup = null;
        private long? _forcedTechnicianId = null;
        private bool _applyForcedFilterOnce = false;
        private bool _resetUiFiltersBeforeForcedApply = false;
        private int _ticketsLoadSeq = 0;

        private const string STATUS_GROUP_PREFIX = "__STATUS_GROUP__:";

        private class FilterItem
        {
            public long? Id { get; set; }
            public string Text { get; set; } = "";
            public override string ToString() => Text;
        }

        public TicketListForm(bool allowTicketEdit = true, bool hostedInSupervisor = false)
        {
            _allowTicketEdit = allowTicketEdit;
            InitializeComponent();

            ConfigureNotificationTabBadges();

            if (hostedInSupervisor) HostedInSupervisor = true;

            Shown += (s, e) => UpdateAdminButtonsVisibility();
            VisibleChanged += (s, e) => UpdateAdminButtonsVisibility();
            ParentChanged += (s, e) => UpdateAdminButtonsVisibility();
            HandleCreated += (s, e) => UpdateAdminButtonsVisibility();

            EnableDoubleBuffering();

            tabMain.SelectedIndexChanged += (s, e) =>
            {
                if (tabMain.SelectedTab == tabTickets)
                {
                    SafeBeginInvoke(new Action(async () =>
                    {
                        await LoadTicketsAsync();
                        EnsureTicketsGridReady();
                        ClearGridSelection();
                    }));
                }
                else if (tabMain.SelectedTab == tabWorkshopNotifications)
                {
                    SafeBeginInvoke(new Action(async () => await LoadWorkshopNotificationsAsync()));
                }
                else if (tabMain.SelectedTab == tabInventoryRequests)
                {
                    SafeBeginInvoke(new Action(async () =>
                    {
                        AdjustInventoryNotificationsLayout();
                        await LoadInventoryRequestsAsync(force: true);
                    }));
                }
            };

            tabTickets.Enter += (s, e) => SafeBeginInvoke(new Action(async () =>
            {
                await LoadTicketsAsync();
                EnsureTicketsGridReady();
                ClearGridSelection();
            }));
            tabWorkshopNotifications.Enter += (s, e) => SafeBeginInvoke(new Action(async () => await LoadWorkshopNotificationsAsync()));
            tabInventoryRequests.Enter += (s, e) => SafeBeginInvoke(new Action(async () =>
            {
                AdjustInventoryNotificationsLayout();
                await LoadInventoryRequestsAsync(force: true);
            }));

            Shown += (s, e) => SafeBeginInvoke(new Action(AdjustInventoryNotificationsLayout));
            Resize += (s, e) => AdjustInventoryNotificationsLayout();
            Layout += (s, e) => AdjustInventoryNotificationsLayout();
            tabInventoryRequests.Resize += (s, e) => SafeBeginInvoke(new Action(AdjustInventoryNotificationsLayout));
            splitInventoryRequests.SizeChanged += (s, e) => SafeBeginInvoke(new Action(AdjustInventoryNotificationsLayout));
            splitInventoryRequests.HandleCreated += (s, e) => SafeBeginInvoke(new Action(AdjustInventoryNotificationsLayout));

            _wsTimer.Interval = 2000;
            _wsTimer.Tick += async (s, e) =>
            {
                if (!Visible) return;
                if (tabMain.SelectedTab != tabWorkshopNotifications) return;
                if ((DateTime.Now - _lastWsRefresh).TotalMilliseconds < 1200) return;
                await LoadWorkshopNotificationsAsync();
            };

            _invTimer.Interval = 2000;
            _invTimer.Tick += async (s, e) =>
            {
                if (!Visible) return;
                if (tabMain.SelectedTab != tabInventoryRequests) return;
                if ((DateTime.Now - _lastInvRefresh).TotalMilliseconds < 1200) return;
                if (IsInventoryRefreshPaused()) return;
                await LoadInventoryRequestsAsync();
            };

            _notifBadgeTimer.Interval = 2500;
            _notifBadgeTimer.Tick += async (s, e) =>
            {
                if (!Visible) return;
                await RefreshNotificationBadgeCountsAsync();
            };

            _wsTimer.Start();
            _invTimer.Start();
            _notifBadgeTimer.Start();
            FormClosing += (s, e) => { _wsTimer.Stop(); _invTimer.Stop(); _notifBadgeTimer.Stop(); };

            VisibleChanged += (s, e) =>
            {
                if (!Visible) return;
                if (tabMain.SelectedTab == tabTickets)
                {
                    SafeBeginInvoke(new Action(async () =>
                    {
                        await LoadTicketsAsync();
                        EnsureTicketsGridReady();
                        ClearGridSelection();
                    }));
                }
                else if (tabMain.SelectedTab == tabWorkshopNotifications)
                {
                    SafeBeginInvoke(new Action(async () => await LoadWorkshopNotificationsAsync()));
                }
                else if (tabMain.SelectedTab == tabInventoryRequests)
                {
                    SafeBeginInvoke(new Action(async () =>
                    {
                        AdjustInventoryNotificationsLayout();
                        await LoadInventoryRequestsAsync(force: true);
                    }));
                }

                // ADD THIS BLOCK: Auto-refresh the main tickets list every 5 seconds
                _mainTicketsTimer.Interval = 5000;
                _mainTicketsTimer.Tick += async (s, e) =>
                {
                    if (!Visible || tabMain.SelectedTab != tabTickets) return;
                    if (_isLoadingFilters) return; // Don't refresh while they are clicking dropdowns
                    await LoadTicketsAsync();
                };
                _mainTicketsTimer.Start();
                FormClosing += (s, e) => { _wsTimer.Stop(); _invTimer.Stop(); _notifBadgeTimer.Stop(); _mainTicketsTimer.Stop(); };
            };

            ApplyArabicStyling(this);
            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            dgvTickets.CellDoubleClick += dgvTickets_CellDoubleClick;

            cmbFilterCustomer.SelectedValueChanged += async (s, e) => await cmbFilterCustomer_SelectedValueChangedAsync();
            cmbFilterBranch.SelectedValueChanged += async (s, e) => await FilterChangedAsync();
            cmbFilterStatus.SelectedValueChanged += async (s, e) => await FilterChangedAsync();
            cmbFilterTechnicians.SelectedValueChanged += async (s, e) => await FilterChangedAsync();
            cmbFilterTicketType.SelectedValueChanged += async (s, e) => await FilterChangedAsync();

            btnClearFilters.Click += async (s, e) => await btnClearFilters_ClickAsync();
            btnDeleteTicket.Click += async (s, e) => await btnDeleteTicket_ClickAsync();
            btnArchiveTickets.Click += async (s, e) => await btnArchiveTickets_ClickAsync();

            dgvWorkshopNotifs.DataError += (s, e) => { e.ThrowException = false; };
            dgvInventoryRequests.DataError += (s, e) => { e.ThrowException = false; };
            dgvInventoryHistory.DataError += (s, e) => { e.ThrowException = false; };
            dgvTickets.DataError += (s, e) => { e.ThrowException = false; };

            dgvInventoryRequests.SelectionChanged += async (s, e) => await dgvInventoryRequests_SelectionChangedAsync();
            dgvInventoryRequests.Scroll += dgvInventoryRequests_Scroll;
            dgvInventoryRequests.MouseDown += InventoryUi_MouseInteraction;
            dgvInventoryRequests.MouseWheel += InventoryUi_MouseInteraction;
            dgvInventoryRequests.KeyDown += InventoryUi_KeyInteraction;
            dgvInventoryHistory.MouseDown += InventoryUi_MouseInteraction;
            dgvInventoryHistory.MouseWheel += InventoryUi_MouseInteraction;
            dgvInventoryHistory.KeyDown += InventoryUi_KeyInteraction;

            btnWsRefresh.Click += async (s, e) => await LoadWorkshopNotificationsAsync();
            btnWsMarkRead.Click += async (s, e) => await MarkSelectedWorkshopNotifReadAsync();
            btnInvRefresh.Click += async (s, e) => await LoadInventoryRequestsAsync(force: true);
            btnInvMarkRead.Click += async (s, e) => await MarkSelectedInventoryThreadReadAsync();

            _ = LoadFiltersAsync();
            _ = LoadTicketsAsync();
            ClearGridSelection();
            AdjustInventoryNotificationsLayout();
            ResetInventoryHistoryView();

            if (tabMain.SelectedTab == tabWorkshopNotifications) _ = LoadWorkshopNotificationsAsync();
            if (tabMain.SelectedTab == tabInventoryRequests) _ = LoadInventoryRequestsAsync(force: true);
        }

        private void ConfigureNotificationTabBadges()
        {
            try
            {
                if (tabMain == null) return;
                tabMain.DrawMode = TabDrawMode.OwnerDrawFixed;
                tabMain.DrawItem -= tabMain_DrawItem;
                tabMain.DrawItem += tabMain_DrawItem;
                tabMain.Padding = new Point(Math.Max(tabMain.Padding.X, 18), Math.Max(tabMain.Padding.Y, 4));
            }
            catch { }
        }

        private void tabMain_DrawItem(object? sender, DrawItemEventArgs e)
        {
            if (tabMain == null || e.Index < 0 || e.Index >= tabMain.TabPages.Count) return;

            var page = tabMain.TabPages[e.Index];
            var bounds = tabMain.GetTabRect(e.Index);
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;

            Color backColor = selected ? Color.White : Color.FromArgb(245, 247, 250);
            Color borderColor = Color.FromArgb(210, 216, 224);
            Color textColor = Color.Black;

            using (var backBrush = new SolidBrush(backColor))
                e.Graphics.FillRectangle(backBrush, bounds);

            using (var borderPen = new Pen(borderColor))
                e.Graphics.DrawRectangle(borderPen, bounds.X, bounds.Y, bounds.Width - 1, bounds.Height - 1);

            int badgeCount = GetNotificationBadgeCount(page);
            string badgeText = badgeCount > 99 ? "99+" : badgeCount.ToString();

            int badgeWidth = badgeCount > 99 ? 36 : (badgeCount > 9 ? 30 : 24);
            int badgeHeight = 22;
            int badgeX = bounds.Right - badgeWidth - 6;
            int badgeY = bounds.Top + Math.Max(3, (bounds.Height - badgeHeight) / 2);

            var textBounds = new Rectangle(
                bounds.Left + 6,
                bounds.Top + 2,
                Math.Max(10, bounds.Width - (badgeCount > 0 ? badgeWidth + 16 : 12)),
                Math.Max(10, bounds.Height - 4)
            );

            TextRenderer.DrawText(
                e.Graphics,
                page.Text,
                tabMain.Font,
                textBounds,
                textColor,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.RightToLeft
            );

            if (badgeCount > 0)
            {
                var badgeRect = new Rectangle(badgeX, badgeY, badgeWidth, badgeHeight);
                using (var badgeBrush = new SolidBrush(Color.FromArgb(220, 53, 69)))
                using (var path = RoundedRect(badgeRect, 11))
                    e.Graphics.FillPath(badgeBrush, path);

                using var badgeFont = new Font(tabMain.Font.FontFamily, Math.Max(7.5f, tabMain.Font.Size - 1f), FontStyle.Bold);
                TextRenderer.DrawText(
                    e.Graphics,
                    badgeText,
                    badgeFont,
                    badgeRect,
                    Color.White,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding
                );
            }

            if ((e.State & DrawItemState.Focus) == DrawItemState.Focus)
                e.DrawFocusRectangle();
        }

        private static GraphicsPath RoundedRect(Rectangle bounds, int radius)
        {
            int diameter = radius * 2;
            var path = new GraphicsPath();
            if (diameter <= 0)
            {
                path.AddRectangle(bounds);
                path.CloseFigure();
                return path;
            }
            var arc = new Rectangle(bounds.Location, new Size(diameter, diameter));
            path.AddArc(arc, 180, 90);
            arc.X = bounds.Right - diameter;
            path.AddArc(arc, 270, 90);
            arc.Y = bounds.Bottom - diameter;
            path.AddArc(arc, 0, 90);
            arc.X = bounds.Left;
            path.AddArc(arc, 90, 90);
            path.CloseFigure();
            return path;
        }

        private int GetNotificationBadgeCount(TabPage page)
        {
            if (page == tabWorkshopNotifications) return _workshopUnreadBadgeCount;
            if (page == tabInventoryRequests) return _inventoryUnreadBadgeCount;
            return 0;
        }

        private void SetNotificationBadgeCounts(int workshopUnread, int inventoryUnread)
        {
            workshopUnread = Math.Max(0, workshopUnread);
            inventoryUnread = Math.Max(0, inventoryUnread);

            if (_workshopUnreadBadgeCount == workshopUnread && _inventoryUnreadBadgeCount == inventoryUnread)
                return;

            _workshopUnreadBadgeCount = workshopUnread;
            _inventoryUnreadBadgeCount = inventoryUnread;

            try { tabMain?.Invalidate(); } catch { }
        }

        private async Task RefreshNotificationBadgeCountsAsync()
        {
            try
            {
                int workshopUnread = await CountUnreadWorkshopNotificationsAsync();
                int inventoryUnread = await CountUnreadInventoryNotificationsAsync();
                SetNotificationBadgeCounts(workshopUnread, inventoryUnread);
            }
            catch { }
        }

        private async Task<int> CountUnreadWorkshopNotificationsAsync()
        {
            try
            {
                var unreadList = await _api.GetAsync<List<AdminNotificationDto>>("api/notifications/workshop/unread");
                return unreadList?.Count ?? 0;
            }
            catch { return 0; }
        }

        private async Task<int> CountUnreadInventoryNotificationsAsync()
        {
            try
            {
                var unreadList = await _api.GetAsync<List<AdminNotificationDto>>("api/notifications/inventory/unread");
                return unreadList?.Count ?? 0;
            }
            catch { return 0; }
        }

        private void EnableDoubleBuffering()
        {
            try
            {
                var prop = typeof(DataGridView).GetProperty("DoubleBuffered", BindingFlags.Instance | BindingFlags.NonPublic);
                if (prop == null) return;

                if (dgvTickets != null && !dgvTickets.IsDisposed) prop.SetValue(dgvTickets, true);
                if (dgvWorkshopNotifs != null && !dgvWorkshopNotifs.IsDisposed) prop.SetValue(dgvWorkshopNotifs, true);
                if (dgvInventoryRequests != null && !dgvInventoryRequests.IsDisposed) prop.SetValue(dgvInventoryRequests, true);
                if (dgvInventoryHistory != null && !dgvInventoryHistory.IsDisposed) prop.SetValue(dgvInventoryHistory, true);
            }
            catch { }
        }

        private void SafeBeginInvoke(Action action)
        {
            if (action == null || IsDisposed || !IsHandleCreated) return;
            try
            {
                if (InvokeRequired) BeginInvoke(action);
                else action();
            }
            catch { }
        }

        public async void OpenTicketsTabAndRefresh(long? customerId = null, string? statusText = null, long? branchId = null, long? technicianId = null, long? highlightTicketNo = null)
        {
            if (tabMain.SelectedTab != tabTickets)
                tabMain.SelectedTab = tabTickets;

            bool hasFilters = customerId != null || branchId != null || technicianId != null || !string.IsNullOrWhiteSpace(statusText);

            if (hasFilters)
            {
                ApplyFilter(customerId, statusText, branchId, technicianId, true);
            }
            else
            {
                await LoadTicketsAsync();
                EnsureTicketsGridReady();
                ClearGridSelection();
            }

            if (highlightTicketNo != null)
                SafeBeginInvoke(new Action(async () => await HighlightTicketAsync(highlightTicketNo.Value)));
        }

        public void ApplyFilter(long? customerId = null, string? statusText = null, long? branchId = null, long? technicianId = null, bool clearOtherFilters = true)
        {
            if (clearOtherFilters)
            {
                _forcedCustomerId = null;
                _forcedBranchId = null;
                _forcedStatusText = null;
                _forcedStatusGroup = null;
                _forcedTechnicianId = null;
                _resetUiFiltersBeforeForcedApply = true;
            }

            if (customerId != null) _forcedCustomerId = customerId;
            if (branchId != null) _forcedBranchId = branchId;
            if (!string.IsNullOrWhiteSpace(statusText))
            {
                if (statusText.StartsWith(STATUS_GROUP_PREFIX, StringComparison.Ordinal))
                {
                    _forcedStatusText = null;
                    _forcedStatusGroup = statusText.Substring(STATUS_GROUP_PREFIX.Length)
                        .Split(new[] { '|' }, StringSplitOptions.RemoveEmptyEntries)
                        .Select(x => x.Trim())
                        .Where(x => !string.IsNullOrWhiteSpace(x))
                        .ToList();
                }
                else
                {
                    string norm = NormalizeText(statusText);
                    string? mapped = null;
                    for (int i = 0; i < cmbFilterStatus.Items.Count; i++)
                    {
                        if (cmbFilterStatus.Items[i] is FilterItem fi && string.Equals(NormalizeText(fi.Text), norm, StringComparison.OrdinalIgnoreCase))
                        {
                            mapped = fi.Text;
                            break;
                        }
                    }
                    _forcedStatusText = mapped ?? statusText.Trim();
                    _forcedStatusGroup = null;
                }
            }
            if (technicianId != null) _forcedTechnicianId = technicianId;

            _applyForcedFilterOnce = true;

            if (IsHandleCreated)
                _ = ApplyForcedFiltersToUiAndReloadAsync();
        }

        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);

            if (_applyForcedFilterOnce)
                _ = ApplyForcedFiltersToUiAndReloadAsync();
            else
            {
                EnsureTicketsGridReady();
                ClearGridSelection();
            }

            if (tabMain.SelectedTab == tabWorkshopNotifications)
                _ = LoadWorkshopNotificationsAsync();
            else if (tabMain.SelectedTab == tabInventoryRequests)
            {
                AdjustInventoryNotificationsLayout();
                _ = LoadInventoryRequestsAsync(force: true);
            }
        }

        private async Task ApplyForcedFiltersToUiAndReloadAsync()
        {
            try
            {
                _isLoadingFilters = true;

                if (_resetUiFiltersBeforeForcedApply)
                {
                    if (cmbFilterCustomer.Items.Count > 0) cmbFilterCustomer.SelectedIndex = 0;
                    await LoadFilterBranchesAsync(null);
                    if (cmbFilterBranch.Items.Count > 0) cmbFilterBranch.SelectedIndex = 0;
                    if (cmbFilterStatus.Items.Count > 0) cmbFilterStatus.SelectedIndex = 0;
                    if (cmbFilterTechnicians.Items.Count > 0) cmbFilterTechnicians.SelectedIndex = 0;
                    if (cmbFilterTicketType.Items.Count > 0) cmbFilterTicketType.SelectedIndex = 0;
                }

                if (_forcedCustomerId != null)
                {
                    SelectComboById(cmbFilterCustomer, _forcedCustomerId);
                    await LoadFilterBranchesAsync(_forcedCustomerId);
                }

                if (_forcedBranchId != null)
                {
                    SelectComboById(cmbFilterBranch, _forcedBranchId);
                }
                else
                {
                    if (_forcedCustomerId != null) cmbFilterBranch.SelectedIndex = 0;
                }

                if (!string.IsNullOrWhiteSpace(_forcedStatusText))
                {
                    SelectComboByText(cmbFilterStatus, _forcedStatusText!);
                }
                else if (_forcedStatusGroup != null && _forcedStatusGroup.Count > 0)
                {
                    if (cmbFilterStatus.Items.Count > 0) cmbFilterStatus.SelectedIndex = 0;
                }

                if (_forcedTechnicianId != null)
                {
                    SelectComboById(cmbFilterTechnicians, _forcedTechnicianId);
                }

                _isLoadingFilters = false;
                _resetUiFiltersBeforeForcedApply = false;
                _applyForcedFilterOnce = false;

                await LoadTicketsAsync();
                ClearGridSelection();
            }
            catch
            {
                _isLoadingFilters = false;
                _resetUiFiltersBeforeForcedApply = false;
                _applyForcedFilterOnce = false;
                await LoadTicketsAsync();
            }
        }

        private static void SelectComboById(ComboBox cmb, long? id)
        {
            if (id == null) return;
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is FilterItem fi && fi.Id == id)
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
        }

        private static void SelectComboByText(ComboBox cmb, string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            string normTarget = NormalizeText(text);
            for (int i = 0; i < cmb.Items.Count; i++)
            {
                if (cmb.Items[i] is FilterItem fi && string.Equals(NormalizeText(fi.Text), normTarget, StringComparison.OrdinalIgnoreCase))
                {
                    cmb.SelectedIndex = i;
                    return;
                }
            }
        }

        private static string NormalizeText(string? s)
        {
            if (string.IsNullOrEmpty(s)) return string.Empty;
            return s.Trim()
                  .Replace("\u200F", string.Empty)
                  .Replace("\u200E", string.Empty)
                  .Replace("\u00A0", " ")
                  .Replace("\u0649", "\u064A")
                  .Normalize(System.Text.NormalizationForm.FormC);
        }

        private static long? SelectedId(ComboBox cmb) => (cmb.SelectedItem as FilterItem)?.Id;
        private string? SelectedStatus()
        {
            var item = cmbFilterStatus.SelectedItem as FilterItem;
            if (item?.Id == null) return null;
            return item.Text;
        }
        private long? SelectedTicketType() => (cmbFilterTicketType.SelectedItem as FilterItem)?.Id;

        private async Task LoadFiltersAsync()
        {
            _isLoadingFilters = true;

            await LoadFilterCustomersAsync();
            await LoadFilterBranchesAsync(SelectedId(cmbFilterCustomer));
            LoadFilterStatus();
            await LoadFilterTechniciansAsync();
            LoadFilterTicketTypes();

            cmbFilterCustomer.SelectedIndex = 0;
            cmbFilterBranch.SelectedIndex = 0;
            cmbFilterStatus.SelectedIndex = 0;
            cmbFilterTechnicians.SelectedIndex = 0;
            cmbFilterTicketType.SelectedIndex = 0;

            _isLoadingFilters = false;
        }

        private async Task LoadFilterCustomersAsync()
        {
            var list = new List<FilterItem> { new FilterItem { Id = null, Text = "كل العملاء" } };
            var data = await _api.GetAsync<List<CustomerDto>>("api/customers") ?? new List<CustomerDto>();
            foreach (var item in data) list.Add(new FilterItem { Id = item.CustomerID, Text = item.CustomerName });

            cmbFilterCustomer.DataSource = list;
            cmbFilterCustomer.DisplayMember = nameof(FilterItem.Text);
            cmbFilterCustomer.ValueMember = nameof(FilterItem.Id);
        }

        private async Task LoadFilterBranchesAsync(long? customerId)
        {
            var list = new List<FilterItem> { new FilterItem { Id = null, Text = "كل الفروع" } };

            // THE FIX: Removed the "/lookup" path so it perfectly matches your TicketForm logic
            string endpoint = customerId == null ? "api/branches" : $"api/branches?customerId={customerId.Value}";

            try
            {
                var data = await _api.GetAsync<List<BranchDto>>(endpoint) ?? new List<BranchDto>();
                foreach (var item in data)
                    list.Add(new FilterItem { Id = item.BranchID, Text = item.BranchName });

                cmbFilterBranch.DataSource = list;
                cmbFilterBranch.DisplayMember = nameof(FilterItem.Text);
                cmbFilterBranch.ValueMember = nameof(FilterItem.Id);
            }
            catch (Exception ex)
            {
                // Adding a safe catch block so if the API fails, the app doesn't fatally crash
                MessageBox.Show("فشل تحميل فروع الفلتر:\n" + ex.Message);
            }
        }

        private void LoadFilterStatus()
        {
            var list = new List<FilterItem>
            {
                // Renamed for clarity so the Admin knows Archives are hidden by default
                new FilterItem { Id = null, Text = "كل الحالات (النشطة)" },
                new FilterItem { Id = 1, Text = "عطل جديد" },
                new FilterItem { Id = 2, Text = "قيد الإنتظار" },
                new FilterItem { Id = 3, Text = "انتظار قطع غيار" },
                new FilterItem { Id = 4, Text = "إنتظار موافقة العميل" },
                new FilterItem { Id = 5, Text = "جاري العمل" },
                new FilterItem { Id = 6, Text = "ملغى" },
                new FilterItem { Id = 7, Text = "تم الإصلاح" },
                new FilterItem { Id = 8, Text = "قطع الغيار جاهزة" },
                
                // THE ACCESS DOOR: Add the archive status so they can view them!
                new FilterItem { Id = 9, Text = "مؤرشف" }
            };
            cmbFilterStatus.DataSource = list;
            cmbFilterStatus.DisplayMember = nameof(FilterItem.Text);
            cmbFilterStatus.ValueMember = nameof(FilterItem.Id);
        }

        private async Task LoadFilterTechniciansAsync()
        {
            var list = new List<FilterItem> { new FilterItem { Id = null, Text = "كل الفنيين" } };
            var data = await _api.GetAsync<List<TechnicianDto>>("api/technicians") ?? new List<TechnicianDto>();
            foreach (var item in data) list.Add(new FilterItem { Id = item.TechnicianID, Text = item.TechnicianName });

            cmbFilterTechnicians.DataSource = list;
            cmbFilterTechnicians.DisplayMember = nameof(FilterItem.Text);
            cmbFilterTechnicians.ValueMember = nameof(FilterItem.Id);
        }

        private void LoadFilterTicketTypes()
        {
            var list = new List<FilterItem>
            {
                new FilterItem { Id = null, Text = "الكل" },
                new FilterItem { Id = 1, Text = "اعطال" },
                new FilterItem { Id = 2, Text = "ورشة" },
                new FilterItem { Id = 3, Text = "تصنيع" },
                new FilterItem { Id = 4, Text = "للمراجعة" }
            };

            cmbFilterTicketType.DataSource = list;
            cmbFilterTicketType.DisplayMember = nameof(FilterItem.Text);
            cmbFilterTicketType.ValueMember = nameof(FilterItem.Id);
        }

        private async Task cmbFilterCustomer_SelectedValueChangedAsync()
        {
            if (_isLoadingFilters) return;
            _forcedStatusGroup = null;
            _isLoadingFilters = true;
            await LoadFilterBranchesAsync(SelectedId(cmbFilterCustomer));
            cmbFilterBranch.SelectedIndex = 0;
            _isLoadingFilters = false;

            await LoadTicketsAsync();
        }

        private async Task FilterChangedAsync()
        {
            if (_isLoadingFilters) return;
            _forcedStatusGroup = null;
            await LoadTicketsAsync();
        }

        private async Task LoadTicketsAsync()
        {
            try
            {
                var custId = SelectedId(cmbFilterCustomer);
                var branchId = SelectedId(cmbFilterBranch);
                var status = SelectedStatus();
                var statusGroup = _forcedStatusGroup == null ? null : new List<string>(_forcedStatusGroup);
                var ticketType = SelectedTicketType();
                var techId = SelectedId(cmbFilterTechnicians);
                int loadSeq = System.Threading.Interlocked.Increment(ref _ticketsLoadSeq);

                string endpoint = "api/tickets?";
                var queryParams = new List<string>();

                if (custId.HasValue) queryParams.Add($"customerId={custId.Value}");
                if (branchId.HasValue) queryParams.Add($"branchId={branchId.Value}");
                if (!string.IsNullOrWhiteSpace(status)) queryParams.Add($"status={Uri.EscapeDataString(status)}");
                if (statusGroup != null && statusGroup.Count > 0) queryParams.Add($"statusGroup={Uri.EscapeDataString(string.Join(",", statusGroup))}");
                if (ticketType.HasValue) queryParams.Add($"ticketType={ticketType.Value}");
                if (techId.HasValue) queryParams.Add($"technicianId={techId.Value}");

                endpoint += string.Join("&", queryParams);

                var tickets = await _api.GetAsync<List<TicketListItemDto>>(endpoint) ?? new List<TicketListItemDto>();

                var table = new DataTable();
                table.Columns.Add("TicketNumber", typeof(long));
                table.Columns.Add("CallDate", typeof(DateTime));
                table.Columns.Add("CustomerName", typeof(string));
                table.Columns.Add("BranchName", typeof(string));
                table.Columns.Add("Issuer", typeof(string));
                table.Columns.Add("Equipment", typeof(string));
                table.Columns.Add("Issue", typeof(string));
                table.Columns.Add("FixDescription", typeof(string));
                table.Columns.Add("SpareParts", typeof(string));
                table.Columns.Add("StartTime", typeof(string));
                table.Columns.Add("EndTime", typeof(string));
                table.Columns.Add("Status", typeof(string));
                table.Columns.Add("ApprovalState", typeof(string));

                foreach (var t in tickets)
                {
                    // Safely grab the state and force it to lowercase to prevent matching errors
                    // Safely grab the state and force it to lowercase to prevent matching errors
                    string rawState = (t.ApprovalState ?? "").ToLower();

                    string appUi = rawState switch
                    {
                        "approved" => "موافق عليه",
                        "rejected" => "مرفوض",
                        "pending" => "في الانتظار",
                        _ => ""
                    };

                    table.Rows.Add(t.TicketNumber, t.CallDate, t.CustomerName, t.BranchName, t.Issuer, t.Equipment, t.Issue, t.FixDescription, t.SpareParts, t.StartTime?.ToString("g") ?? "", t.EndTime?.ToString("g") ?? "", t.Status, appUi);
                }

                SafeBeginInvoke(new Action(() =>
                {
                    if (loadSeq != _ticketsLoadSeq) return;
                    BindTicketsTable(table);
                }));
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "Failed to load tickets:\n" + ex.Message, "LoadTickets()", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BindTicketsTable(DataTable table)
        {
            if (dgvTickets == null || dgvTickets.IsDisposed) return;

            // 1. SAVE STATE: Remember what row they clicked and where they scrolled
            long? selectedTicketNo = null;
            int scrollIndex = 0;
            try
            {
                if (dgvTickets.CurrentRow != null && dgvTickets.CurrentRow.Cells["TicketNumber"] != null)
                {
                    var val = dgvTickets.CurrentRow.Cells["TicketNumber"].Value;
                    if (val != null && long.TryParse(val.ToString(), out long parsed) && parsed > 0)
                        selectedTicketNo = parsed;
                }
                scrollIndex = dgvTickets.FirstDisplayedScrollingRowIndex;
            }
            catch { }

            dgvTickets.SuspendLayout();
            dgvTickets.DataSource = null;
            dgvTickets.Columns.Clear();
            dgvTickets.AutoGenerateColumns = true;
            dgvTickets.Visible = true;
            dgvTickets.Dock = DockStyle.Fill;
            dgvTickets.BringToFront();
            dgvTickets.DataSource = table;
            dgvTickets.ResumeLayout();

            SafeBeginInvoke(new Action(() =>
            {
                if (dgvTickets == null || dgvTickets.IsDisposed) return;
                ApplyTicketsGridSettings();
                ApplyArabicColumnHeaders_Tickets();
                ApplyTicketsFillLayout();
                ApplyRowColors();

                // 2. RESTORE STATE: Put the selection and scrollbar right back where they were!
                dgvTickets.ClearSelection();
                bool found = false;
                if (selectedTicketNo.HasValue)
                {
                    foreach (DataGridViewRow row in dgvTickets.Rows)
                    {
                        if (row.IsNewRow) continue;
                        if (row.Cells["TicketNumber"]?.Value?.ToString() == selectedTicketNo.Value.ToString())
                        {
                            row.Selected = true;
                            dgvTickets.CurrentCell = row.Cells["TicketNumber"];
                            found = true;
                            break;
                        }
                    }
                }

                // Fallback to top row if the ticket they had selected was deleted
                if (!found && dgvTickets.Rows.Count > 0)
                {
                    dgvTickets.Rows[0].Selected = true;
                    dgvTickets.CurrentCell = dgvTickets.Rows[0].Cells[0];
                }

                try
                {
                    if (scrollIndex > 0 && scrollIndex < dgvTickets.Rows.Count)
                        dgvTickets.FirstDisplayedScrollingRowIndex = scrollIndex;
                }
                catch { }

                dgvTickets.ScrollBars = ScrollBars.Vertical;
                dgvTickets.PerformLayout();
                dgvTickets.Invalidate();
                dgvTickets.Refresh();
                dgvTickets.Update();
            }));
        }

        private void ApplyTicketsGridSettings()
        {
            dgvTickets.ScrollBars = ScrollBars.Vertical;
            dgvTickets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgvTickets.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgvTickets.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
        }

        private void ApplyTicketsFillLayout()
        {
            if (dgvTickets == null || dgvTickets.Columns.Count == 0) return;
            dgvTickets.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

            void F(string col, int minWidth, float weight)
            {
                if (!dgvTickets.Columns.Contains(col)) return;
                var c = dgvTickets.Columns[col];
                c.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                c.MinimumWidth = minWidth;
                c.FillWeight = weight;
            }

            F("TicketNumber", 25, 4);
            F("CallDate", 60, 8);
            F("CustomerName", 60, 10);
            F("BranchName", 60, 9);
            F("Issuer", 55, 8);
            F("FixDescription", 60, 10);
            F("Equipment", 60, 10);
            F("Issue", 70, 12);
            F("SpareParts", 60, 10);
            F("StartTime", 45, 6);
            F("EndTime", 45, 6);
            F("Status", 60, 9);
            F("ApprovalState", 70, 9);
        }

        private void ApplyArabicColumnHeaders_Tickets()
        {
            void H(string col, string text)
            {
                if (dgvTickets.Columns.Contains(col))
                    dgvTickets.Columns[col].HeaderText = text;
            }

            H("TicketNumber", "رقم");
            H("CallDate", "تاريخ البلاغ");
            H("CustomerName", "العميل");
            H("BranchName", "الفرع");
            H("Issuer", "مبلغ العطل");
            H("Equipment", "المعدة");
            H("Issue", "وصف العطل");
            H("FixDescription", "وصف الإصلاح");
            H("SpareParts", "قطع الغيار");
            H("StartTime", "بداية");
            H("EndTime", "نهاية");
            H("Status", "الحالة");
            H("ApprovalState", "موقف المراجعة");
        }

        private void dgvTickets_CellDoubleClick(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;

            if (!_allowTicketEdit)
            {
                MessageBox.Show("غير مسموح بالتعديل من هنا.");
                return;
            }

            // CRITICAL: Ensure "TicketNumber" is the exact 'Name' of the column in your UI Designer properties.
            // If it is named differently (e.g., "colTicketNumber"), change the string below to match it exactly.
            var val = dgvTickets.Rows[e.RowIndex].Cells["TicketNumber"]?.Value;

            if (val == null || !long.TryParse(val.ToString(), out var ticketNo))
            {
                // Added a visual warning so it doesn't fail silently if the column name is wrong
                MessageBox.Show("خطأ: لم يتم العثور على رقم التذكرة في هذا الصف.");
                return;
            }

            // Open the form with the fetched ID
            using var dlg = new TicketForm(ticketNo);
            dlg.ShowDialog(this);

            // Refresh the list automatically when the edit window is closed
            _ = LoadTicketsAsync();
        }

        private void ApplyRowColors()
        {
            foreach (DataGridViewRow row in dgvTickets.Rows)
            {
                if (row.IsNewRow) continue;

                var approval = row.Cells["ApprovalState"]?.Value?.ToString();
                if (approval == "مرفوض")
                {
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
                    row.DefaultCellStyle.ForeColor = Color.Maroon;
                    continue; // Skip the regular status colors if it's rejected!
                }

                var status = row.Cells["Status"]?.Value?.ToString();
                row.DefaultCellStyle.BackColor = status switch
                {
                    "عطل جديد" => Color.Pink,
                    "قيد الإنتظار" => Color.LightYellow,
                    "انتظار قطع غيار" => Color.LightYellow,
                    "إنتظار موافقة العميل" => Color.LightYellow,
                    "جاري العمل" => Color.LightBlue,
                    "ملغى" => Color.Red,
                    "تم الإصلاح" => Color.LightGreen,
                    "قطع الغيار جاهزة" => Color.MediumPurple,
                    _ => Color.White
                };
            }
        }

        private void ClearGridSelection()
        {
            dgvTickets.ClearSelection();
            dgvTickets.CurrentCell = null;
        }

        private async Task btnClearFilters_ClickAsync()
        {
            _isLoadingFilters = true;
            if (cmbFilterCustomer.Items.Count > 0) cmbFilterCustomer.SelectedIndex = 0;
            if (cmbFilterBranch.Items.Count > 0) cmbFilterBranch.SelectedIndex = 0;
            if (cmbFilterStatus.Items.Count > 0) cmbFilterStatus.SelectedIndex = 0;
            if (cmbFilterTechnicians.Items.Count > 0) cmbFilterTechnicians.SelectedIndex = 0;
            if (cmbFilterTicketType.Items.Count > 0) cmbFilterTicketType.SelectedIndex = 0;
            _isLoadingFilters = false;

            _forcedCustomerId = null;
            _forcedBranchId = null;
            _forcedStatusText = null;
            _forcedStatusGroup = null;
            _forcedTechnicianId = null;
            _applyForcedFilterOnce = false;

            await LoadTicketsAsync();
        }

        private async Task btnDeleteTicket_ClickAsync()
        {
            if (dgvTickets.CurrentRow == null)
            {
                MessageBox.Show("اختر تذكرة أولاً.");
                return;
            }

            var val = dgvTickets.CurrentRow.Cells["TicketNumber"]?.Value;
            if (val == null || !long.TryParse(val.ToString(), out var ticketNo))
            {
                MessageBox.Show("رقم التذكرة غير صحيح.");
                return;
            }

            var confirm = MessageBox.Show(
                $"هل أنت متأكد أنك تريد حذف التذكرة رقم {ticketNo}؟\nسيتم حذف كل البيانات المرتبطة (فنيين/صور/طلبات مخزن...).",
                "تأكيد الحذف", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
            
            if (confirm != DialogResult.Yes) return;

            try
            {
                var response = await _api.PostAsync($"api/tickets/delete/{ticketNo}", new { });
                if (response.IsSuccessStatusCode)
                {
                    MessageBox.Show("تم حذف التذكرة بنجاح.");
                    await LoadTicketsAsync();
                    ClearGridSelection();
                }
                else
                {
                    MessageBox.Show("فشل الحذف. راجع الخادم.");
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل حذف التذكرة:\n" + ex.Message);
            }
        }

        private async Task btnArchiveTickets_ClickAsync()
        {
            if (!ShowArchiveRangeDialog(out var fromDate, out var toDate))
                return;

            try
            {
                _wsTimer.Stop();
                _invTimer.Stop();

                var dto = new { FromDate = fromDate, ToDate = toDate };
                var response = await _api.PostAsync("api/tickets/archive", dto);

                if (response.IsSuccessStatusCode)
                {
                    await LoadTicketsAsync();
                    ClearGridSelection();
                    MessageBox.Show(this, "تمت الأرشفة والحذف بنجاح على الخادم.", "تمت الأرشفة", MessageBoxButtons.OK, MessageBoxIcon.Information);
                }
                else
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show(this, "فشل الأرشفة:\n" + err, "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, "فشل تنفيذ الأرشفة:\n" + ex.Message, "الأرشفة", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally
            {
                _wsTimer.Start();
                _invTimer.Start();
            }
        }

        private bool ShowArchiveRangeDialog(out DateTime fromDate, out DateTime toDate)
        {
            DateTime selectedFromDate = DateTime.Today.AddMonths(-6).Date;
            DateTime selectedToDate = DateTime.Today.Date;

            using var dlg = new Form
            {
                Text = "أرشفة التذاكر",
                StartPosition = FormStartPosition.CenterParent,
                FormBorderStyle = FormBorderStyle.FixedDialog,
                MinimizeBox = false,
                MaximizeBox = false,
                ShowInTaskbar = false,
                Width = 420,
                Height = 220,
                RightToLeft = RightToLeft.Yes,
                RightToLeftLayout = true,
                Font = new Font("Segoe UI", 9.5F),
                BackColor = Color.White
            };

            var layout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2, RowCount = 4, Padding = new Padding(12) };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 38)); layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 62));
            layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100)); layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

            var lblFrom = new Label { Text = "من تاريخ البلاغ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
            var dtFrom = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = selectedFromDate };
            var lblTo = new Label { Text = "إلى تاريخ البلاغ", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleRight };
            var dtTo = new DateTimePicker { Dock = DockStyle.Fill, Format = DateTimePickerFormat.Short, Value = selectedToDate };
            var lblInfo = new Label { Dock = DockStyle.Fill, AutoSize = false, Text = "سيتم طلب الأرشفة من الخادم لنسخ وحذف التذاكر.", TextAlign = ContentAlignment.MiddleRight };

            var buttons = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 2 };
            buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50)); buttons.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            var btnCancel = new Button { Text = "إلغاء", Dock = DockStyle.Fill, DialogResult = DialogResult.Cancel };
            var btnOk = new Button { Text = "متابعة", Dock = DockStyle.Fill };

            btnOk.Click += (_, _) =>
            {
                if (dtFrom.Value.Date > dtTo.Value.Date)
                {
                    MessageBox.Show(dlg, "تاريخ البداية يجب أن يكون قبل أو يساوي تاريخ النهاية.", "الأرشفة", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                selectedFromDate = dtFrom.Value.Date;
                selectedToDate = dtTo.Value.Date;
                dlg.DialogResult = DialogResult.OK;
                dlg.Close();
            };

            buttons.Controls.Add(btnCancel, 0, 0); buttons.Controls.Add(btnOk, 1, 0);
            layout.Controls.Add(lblFrom, 0, 0); layout.Controls.Add(dtFrom, 1, 0);
            layout.Controls.Add(lblTo, 0, 1); layout.Controls.Add(dtTo, 1, 1);
            layout.Controls.Add(lblInfo, 0, 2); layout.SetColumnSpan(lblInfo, 2);
            layout.Controls.Add(buttons, 0, 3); layout.SetColumnSpan(buttons, 2);

            dlg.Controls.Add(layout); dlg.AcceptButton = btnOk; dlg.CancelButton = btnCancel;

            bool ok = dlg.ShowDialog(this) == DialogResult.OK;
            fromDate = selectedFromDate; toDate = selectedToDate;
            return ok;
        }

        public async Task HighlightTicketAsync(long ticketNo)
        {
            if (!IsHandleCreated) return;
            await LoadTicketsAsync();

            SafeBeginInvoke(new Action(() =>
            {
                if (!dgvTickets.Visible) return;
                if (dgvTickets.Rows.Count == 0) return;

                foreach (DataGridViewRow row in dgvTickets.Rows)
                {
                    if (row.IsNewRow) continue;
                    var v = row.Cells["TicketNumber"]?.Value?.ToString();
                    if (long.TryParse(v, out var n) && n == ticketNo)
                    {
                        dgvTickets.ClearSelection();
                        row.Selected = true;
                        dgvTickets.CurrentCell = row.Cells["TicketNumber"];
                        try { dgvTickets.FirstDisplayedScrollingRowIndex = Math.Max(0, row.Index); } catch { }
                        return;
                    }
                }
            }));
        }

        private async Task LoadWorkshopNotificationsAsync()
        {
            try
            {
                if (dgvWorkshopNotifs == null) return;

                var data = await _api.GetAsync<List<AdminNotificationDto>>("api/notifications/workshop");
                if (data == null) return;

                int unreadCount = data.Count(n => !n.IsRead);

                var dt = new DataTable();
                dt.Columns.Add("ID", typeof(long));
                dt.Columns.Add("التاريخ", typeof(string));
                dt.Columns.Add("رقم التذكرة", typeof(string));
                dt.Columns.Add("الطلب", typeof(string));
                dt.Columns.Add("ملاحظة الورشة", typeof(string));
                dt.Columns.Add("الحالة", typeof(string));

                foreach (var row in data)
                {
                    var msg = (row.Message ?? "").Replace("\r\n", "\n");
                    string requestText = msg, remarkText = "";

                    int idx = msg.IndexOf("ملاحظة الورشة:", StringComparison.OrdinalIgnoreCase);
                    if (idx >= 0)
                    {
                        requestText = msg.Substring(0, idx).Trim();
                        remarkText = msg.Substring(idx + "ملاحظة الورشة:".Length).Trim();
                    }
                    else
                    {
                        var lines = msg.Split('\n');
                        if (lines.Length >= 2)
                        {
                            requestText = lines[0].Trim();
                            remarkText = string.Join("\n", lines, 1, lines.Length - 1).Trim();
                        }
                    }

                    var stateUi = row.IsRead ? "مقروء" : "جديد";
                    dt.Rows.Add(row.NotificationID, row.CreatedAt.ToString("g"), row.TicketNumber?.ToString() ?? "", requestText, remarkText, stateUi);
                }

                SafeBeginInvoke(new Action(() =>
                {
                    try
                    {
                        dgvWorkshopNotifs.SuspendLayout();
                        dgvWorkshopNotifs.Columns.Clear();
                        dgvWorkshopNotifs.AutoGenerateColumns = true;
                        dgvWorkshopNotifs.DataSource = dt;
                        dgvWorkshopNotifs.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
                        dgvWorkshopNotifs.ClearSelection();
                        dgvWorkshopNotifs.CurrentCell = null;
                        _lastWsRefresh = DateTime.Now;
                        SetNotificationBadgeCounts(unreadCount, _inventoryUnreadBadgeCount);
                        dgvWorkshopNotifs.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        dgvWorkshopNotifs.ColumnHeadersDefaultCellStyle.WrapMode = DataGridViewTriState.True;
                        dgvWorkshopNotifs.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
                        dgvWorkshopNotifs.ResumeLayout();
                    }
                    catch { }
                }));
            }
            catch (Exception ex)
            {
                // THE FIX: Kill the timer on the first failure so it stops spamming pop-ups!
                _wsTimer.Stop();
                SafeBeginInvoke(new Action(() => MessageBox.Show("فشل تحميل إشعارات الورشة:\n" + ex.Message + "\n\nتم إيقاف التحديث التلقائي. اضغط 'تحديث' للمحاولة.")));
            }
        }

        private async Task MarkSelectedWorkshopNotifReadAsync()
        {
            if (dgvWorkshopNotifs.CurrentRow == null) return;
            var idCell = dgvWorkshopNotifs.CurrentRow.Cells["ID"];
            if (idCell?.Value == null) return;
            if (!long.TryParse(idCell.Value.ToString(), out var id)) return;

            try
            {
                await _api.PostAsync($"api/notifications/{id}/read", new { });
                await LoadWorkshopNotificationsAsync();
                await RefreshNotificationBadgeCountsAsync();
            }
            catch { }
        }

        private void AdjustInventoryNotificationsLayout()
        {
            try
            {
                if (splitInventoryRequests == null || splitInventoryRequests.IsDisposed) return;
                if (!splitInventoryRequests.IsHandleCreated || splitInventoryRequests.ClientSize.Height <= 0) return;

                int totalHeight = splitInventoryRequests.ClientSize.Height;
                int desiredHistoryHeight = Math.Max(170, Math.Min(240, totalHeight / 3));
                int splitterDistance = totalHeight - desiredHistoryHeight - splitInventoryRequests.SplitterWidth;

                int minDistance = Math.Max(splitInventoryRequests.Panel1MinSize, 260);
                int maxDistance = totalHeight - splitInventoryRequests.Panel2MinSize - splitInventoryRequests.SplitterWidth;

                if (maxDistance < minDistance)
                    maxDistance = minDistance;

                splitterDistance = Math.Max(minDistance, Math.Min(splitterDistance, maxDistance));

                if (splitterDistance > 0 && splitterDistance < totalHeight)
                    splitInventoryRequests.SplitterDistance = splitterDistance;
            }
            catch { }
        }

        private bool IsInventoryMessagesUiReady()
        {
            if (IsDisposed || !IsHandleCreated) return false;
            if (dgvInventoryRequests == null || dgvInventoryRequests.IsDisposed || !dgvInventoryRequests.IsHandleCreated) return false;
            if (dgvInventoryHistory == null || dgvInventoryHistory.IsDisposed || !dgvInventoryHistory.IsHandleCreated) return false;
            return true;
        }

        private void RegisterInventoryInteraction()
        {
            _inventoryInteractionUntil = DateTime.Now.AddSeconds(4);
        }

        private bool IsInventoryRefreshPaused() => DateTime.Now < _inventoryInteractionUntil;

        private void InventoryUi_MouseInteraction(object? sender, MouseEventArgs e)
        {
            if (_suppressInventoryUiEvents) return;
            RegisterInventoryInteraction();
        }

        private void InventoryUi_KeyInteraction(object? sender, KeyEventArgs e)
        {
            if (_suppressInventoryUiEvents) return;
            RegisterInventoryInteraction();
        }

        private void dgvInventoryRequests_Scroll(object? sender, ScrollEventArgs e)
        {
            if (_suppressInventoryUiEvents) return;
            RegisterInventoryInteraction();
        }

        private async Task LoadInventoryRequestsAsync(bool force = false)
        {
            try
            {
                if (!IsInventoryMessagesUiReady()) return;
                if (!force && IsInventoryRefreshPaused()) return;

                long? selectedTicket = GetSelectedInventoryTicketNumber();
                long? topVisibleTicket = null;
                try
                {
                    if (dgvInventoryRequests != null && dgvInventoryRequests.RowCount > 0 && dgvInventoryRequests.Columns.Contains("TicketNumber"))
                    {
                        int firstDisplayedRow = dgvInventoryRequests.FirstDisplayedScrollingRowIndex;
                        if (firstDisplayedRow >= 0 && firstDisplayedRow < dgvInventoryRequests.RowCount)
                        {
                            var topVal = dgvInventoryRequests.Rows[firstDisplayedRow].Cells["TicketNumber"]?.Value?.ToString();
                            if (long.TryParse(topVal, out var parsedTopTicket)) topVisibleTicket = parsedTopTicket;
                        }
                    }
                }
                catch { }

                var data = await _api.GetAsync<List<ClientTicketPartRequestDto>>("api/inventory/requests");
                if (data == null) return;

                var dt = new DataTable();
                dt.Columns.Add("TicketNumber", typeof(long));
                dt.Columns.Add("CustomerName", typeof(string));
                dt.Columns.Add("BranchName", typeof(string));
                dt.Columns.Add("RequestedText", typeof(string));
                dt.Columns.Add("StatusDb", typeof(string));
                dt.Columns.Add("InventoryNote", typeof(string));
                dt.Columns.Add("UpdatedAt", typeof(string));
                dt.Columns.Add("NotificationCount", typeof(int));
                dt.Columns.Add("LatestNotificationAt", typeof(string));
                dt.Columns.Add("LatestStockMoveAt", typeof(string));
                dt.Columns.Add("UnreadCount", typeof(int));
                dt.Columns.Add("StatusUi", typeof(string));
                dt.Columns.Add("HistoryCount", typeof(int));
                dt.Columns.Add("LastActivityAt", typeof(string));

                foreach (var r in data)
                {
                    string statusUi = r.Status switch
                    {
                        "Available" => "متوفر",
                        "Partial" => "متوفر جزئياً",
                        "NotAvailable" => "غير متوفر",
                        "Issued" => "تم الصرف",
                        _ => r.Status
                    };
                    dt.Rows.Add(r.TicketNumber, r.CustomerName, r.BranchName, r.RequestedText, r.Status, r.InventoryNote, r.UpdatedAt.ToString("g"), 0, "", "", 0, statusUi, r.HistoryCount, r.UpdatedAt.ToString("g"));
                }

                SafeBeginInvoke(new Action(async () =>
                {
                    try
                    {
                        if (!IsInventoryMessagesUiReady()) return;
                        _suppressInventoryUiEvents = true;
                        dgvInventoryRequests.SuspendLayout();
                        dgvInventoryRequests.DataSource = null;
                        dgvInventoryRequests.Columns.Clear();
                        dgvInventoryRequests.AutoGenerateColumns = true;
                        dgvInventoryRequests.DataSource = dt;

                        if (dgvInventoryRequests.Columns.Contains("TicketNumber")) dgvInventoryRequests.Columns["TicketNumber"].HeaderText = "رقم التذكرة";
                        if (dgvInventoryRequests.Columns.Contains("CustomerName")) dgvInventoryRequests.Columns["CustomerName"].HeaderText = "العميل";
                        if (dgvInventoryRequests.Columns.Contains("BranchName")) dgvInventoryRequests.Columns["BranchName"].HeaderText = "الفرع";
                        if (dgvInventoryRequests.Columns.Contains("StatusUi")) dgvInventoryRequests.Columns["StatusUi"].HeaderText = "الحالة";
                        if (dgvInventoryRequests.Columns.Contains("HistoryCount")) dgvInventoryRequests.Columns["HistoryCount"].HeaderText = "عدد الإشعارات";
                        if (dgvInventoryRequests.Columns.Contains("LastActivityAt")) dgvInventoryRequests.Columns["LastActivityAt"].HeaderText = "آخر تغيير";

                        string[] hiddenCols = { "RequestedText", "StatusDb", "InventoryNote", "UpdatedAt", "NotificationCount", "LatestNotificationAt", "LatestStockMoveAt", "UnreadCount" };
                        foreach (var col in hiddenCols)
                            if (dgvInventoryRequests.Columns.Contains(col)) dgvInventoryRequests.Columns[col].Visible = false;

                        dgvInventoryRequests.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                        dgvInventoryRequests.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.None;

                        void SetInventoryGridFill(string columnName, int minWidth, float fillWeight)
                        {
                            if (!dgvInventoryRequests.Columns.Contains(columnName)) return;
                            var col = dgvInventoryRequests.Columns[columnName];
                            col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                            col.MinimumWidth = minWidth;
                            col.FillWeight = fillWeight;
                        }

                        SetInventoryGridFill("TicketNumber", 80, 14);
                        SetInventoryGridFill("LastActivityAt", 140, 18);
                        SetInventoryGridFill("CustomerName", 150, 20);
                        SetInventoryGridFill("BranchName", 130, 18);
                        SetInventoryGridFill("StatusUi", 120, 14);
                        SetInventoryGridFill("HistoryCount", 95, 12);

                        foreach (DataGridViewRow row in dgvInventoryRequests.Rows)
                        {
                            if (row == null || row.IsNewRow) continue;
                            string statusDb = dgvInventoryRequests.Columns.Contains("StatusDb") ? (Convert.ToString(row.Cells["StatusDb"]?.Value) ?? string.Empty) : string.Empty;
                            row.DefaultCellStyle.BackColor = statusDb switch
                            {
                                "Available" => Color.LightGreen,
                                "Partial" => Color.Khaki,
                                "NotAvailable" => Color.MistyRose,
                                "OnOrder" => Color.LightSteelBlue,
                                "Issued" => Color.LightBlue,
                                "Requested" => Color.LightYellow,
                                _ => Color.White
                            };
                        }

                        RestoreInventorySelection(selectedTicket, topVisibleTicket);
                        await LoadSelectedInventoryHistoryAsync();
                        AdjustInventoryNotificationsLayout();
                        _lastInvRefresh = DateTime.Now;
                    }
                    catch { ResetInventoryHistoryView(); }
                    finally { try { if (dgvInventoryRequests != null && !dgvInventoryRequests.IsDisposed) dgvInventoryRequests.ResumeLayout(); } catch { } _suppressInventoryUiEvents = false; }
                }));
            }
            catch { ResetInventoryHistoryView(); }
        }

        private long? GetSelectedInventoryTicketNumber()
        {
            if (dgvInventoryRequests == null || dgvInventoryRequests.IsDisposed) return null;
            if (!dgvInventoryRequests.Columns.Contains("TicketNumber")) return null;
            if (dgvInventoryRequests.CurrentRow == null) return null;
            var val = dgvInventoryRequests.CurrentRow.Cells["TicketNumber"]?.Value;
            if (val == null || val == DBNull.Value) return null;
            return long.TryParse(val.ToString(), out var ticketNo) ? ticketNo : null;
        }

        private void RestoreInventorySelection(long? selectedTicket, long? topVisibleTicket)
        {
            if (dgvInventoryRequests == null || dgvInventoryRequests.IsDisposed) return;
            if (!dgvInventoryRequests.Columns.Contains("TicketNumber")) return;
            try { dgvInventoryRequests.ClearSelection(); dgvInventoryRequests.CurrentCell = null; } catch { }

            DataGridViewRow? selectedRow = null;
            DataGridViewRow? topVisibleRow = null;

            foreach (DataGridViewRow row in dgvInventoryRequests.Rows)
            {
                if (row == null || row.IsNewRow) continue;
                var val = row.Cells["TicketNumber"]?.Value?.ToString();
                if (!long.TryParse(val, out var ticketNo)) continue;

                if (selectedTicket != null && ticketNo == selectedTicket.Value && selectedRow == null) selectedRow = row;
                if (topVisibleTicket != null && ticketNo == topVisibleTicket.Value && topVisibleRow == null) topVisibleRow = row;
            }

            if (selectedRow == null && dgvInventoryRequests.Rows.Count > 0)
                selectedRow = dgvInventoryRequests.Rows.Cast<DataGridViewRow>().FirstOrDefault(r => r != null && !r.IsNewRow);

            if (selectedRow != null && selectedRow.Cells.Count > 0)
            {
                try
                {
                    selectedRow.Selected = true;
                    if (dgvInventoryRequests.Columns.Contains("TicketNumber"))
                        dgvInventoryRequests.CurrentCell = selectedRow.Cells["TicketNumber"];
                }
                catch { }
            }

            try
            {
                if (topVisibleRow != null)
                    dgvInventoryRequests.FirstDisplayedScrollingRowIndex = Math.Max(0, topVisibleRow.Index);
                else if (selectedRow != null)
                    dgvInventoryRequests.FirstDisplayedScrollingRowIndex = Math.Max(0, selectedRow.Index);
            }
            catch { }
        }

        private void ResetInventoryHistoryView()
        {
            try
            {
                if (lblInventoryHistoryTitle != null && !lblInventoryHistoryTitle.IsDisposed)
                    lblInventoryHistoryTitle.Text = "سجل الإشعارات";

                if (dgvInventoryHistory != null && !dgvInventoryHistory.IsDisposed)
                {
                    dgvInventoryHistory.DataSource = null;
                    dgvInventoryHistory.ClearSelection();
                    dgvInventoryHistory.CurrentCell = null;
                }
            }
            catch { }
        }

        private async Task LoadSelectedInventoryHistoryAsync()
        {
            if (!IsInventoryMessagesUiReady()) return;
            if (tabMain == null || tabInventoryRequests == null || tabMain.SelectedTab != tabInventoryRequests) { ResetInventoryHistoryView(); return; }

            long? ticketNo = GetSelectedInventoryTicketNumber();
            if (ticketNo == null) { ResetInventoryHistoryView(); return; }

            try
            {
                // Update the title so the Admin knows exactly what they are looking at
                if (lblInventoryHistoryTitle != null && !lblInventoryHistoryTitle.IsDisposed)
                    lblInventoryHistoryTitle.Text = $"سجل القطع المصروفة للتذكرة رقم {ticketNo.Value}";

                // Hit the new endpoint we created in the server
                var movements = await _api.GetAsync<List<InventoryMovementDto>>($"api/inventory/movements/ticket/{ticketNo.Value}");

                var dt = new DataTable();
                dt.Columns.Add("CreatedAt", typeof(string));
                dt.Columns.Add("ItemName", typeof(string));
                dt.Columns.Add("Qty", typeof(string));
                dt.Columns.Add("Details", typeof(string));

                if (movements != null && movements.Any())
                {
                    foreach (var m in movements)
                    {
                        dt.Rows.Add(m.CreatedAt.ToString("g"), m.ItemName, m.Qty.ToString(), m.Note);
                    }
                }
                else
                {
                    // Friendly fallback row if the inventory team hasn't issued anything yet
                    dt.Rows.Add("-", "-", "-", "لم يتم صرف أي قطع غيار لهذه التذكرة حتى الآن.");
                }

                if (!IsInventoryMessagesUiReady()) return;
                dgvInventoryHistory.SuspendLayout();
                dgvInventoryHistory.DataSource = null;
                dgvInventoryHistory.Columns.Clear();
                dgvInventoryHistory.AutoGenerateColumns = true;
                dgvInventoryHistory.DataSource = dt;

                // Customize columns specifically for Inventory tracking
                if (dgvInventoryHistory.Columns.Contains("CreatedAt")) dgvInventoryHistory.Columns["CreatedAt"].HeaderText = "التاريخ";
                if (dgvInventoryHistory.Columns.Contains("ItemName")) dgvInventoryHistory.Columns["ItemName"].HeaderText = "قطعة الغيار";
                if (dgvInventoryHistory.Columns.Contains("Qty")) dgvInventoryHistory.Columns["Qty"].HeaderText = "الكمية المصروفة";
                if (dgvInventoryHistory.Columns.Contains("Details")) dgvInventoryHistory.Columns["Details"].HeaderText = "تفاصيل العملية (الرد والمستلم)";

                dgvInventoryHistory.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;

                void SetInventoryHistoryGridFill(string columnName, int minWidth, float fillWeight)
                {
                    if (dgvInventoryHistory == null || dgvInventoryHistory.IsDisposed) return;
                    if (!dgvInventoryHistory.Columns.Contains(columnName)) return;
                    var col = dgvInventoryHistory.Columns[columnName];
                    if (col == null) return;
                    col.AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill;
                    col.MinimumWidth = minWidth;
                    col.FillWeight = fillWeight;
                }

                SetInventoryHistoryGridFill("CreatedAt", 140, 18);
                SetInventoryHistoryGridFill("ItemName", 150, 20);
                SetInventoryHistoryGridFill("Qty", 100, 15);
                SetInventoryHistoryGridFill("Details", 320, 47);

                dgvInventoryHistory.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
                dgvInventoryHistory.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;

                foreach (DataGridViewRow row in dgvInventoryHistory.Rows)
                {
                    if (row == null || row.IsNewRow) continue;
                    row.DefaultCellStyle.Font = new Font(dgvInventoryHistory.Font, FontStyle.Regular);
                }

                dgvInventoryHistory.ClearSelection();
                dgvInventoryHistory.CurrentCell = null;
                dgvInventoryHistory.ResumeLayout();
            }
            catch { ResetInventoryHistoryView(); }
        }

        private async Task MarkSelectedInventoryThreadReadAsync()
        {
            long? ticketNo = GetSelectedInventoryTicketNumber();
            if (ticketNo == null) { MessageBox.Show("اختر تذكرة من إشعارات المخزن أولاً."); return; }

            try
            {
                await _api.PostAsync($"api/notifications/inventory/{ticketNo.Value}/read", new { });
                await LoadInventoryRequestsAsync(force: true);
                await RefreshNotificationBadgeCountsAsync();
            }
            catch { }
        }

        private async Task dgvInventoryRequests_SelectionChangedAsync()
        {
            if (_suppressInventoryUiEvents) return;
            RegisterInventoryInteraction();
            await LoadSelectedInventoryHistoryAsync();
        }



        public void TriggerImmediateInventoryRefresh()
        {
            if (IsDisposed) return;
            _lastInvRefresh = DateTime.MinValue;
            SafeBeginInvoke(new Action(async () =>
            {
                if (IsInventoryMessagesUiReady())
                    await LoadInventoryRequestsAsync(force: true);
            }));
        }

        private void EnsureTicketsGridReady()
        {
            if (dgvTickets == null || dgvTickets.IsDisposed) return;
            if (!dgvTickets.IsHandleCreated) return;

            ApplyTicketsGridSettings();
            ApplyArabicColumnHeaders_Tickets();
            ApplyTicketsFillLayout();
            ApplyRowColors();

            dgvTickets.PerformLayout();
            dgvTickets.Invalidate();
            dgvTickets.Refresh();
        }


        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f) { f.RightToLeft = RightToLeft.Yes; f.RightToLeftLayout = true; }
            try
            {
                switch (root)
                {
                    case Label lbl: lbl.ForeColor = Color.Black; lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold); lbl.TextAlign = ContentAlignment.MiddleRight; break;
                    case KryptonLabel kl: kl.StateCommon.ShortText.Color1 = Color.Black; var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold); kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far; kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center; break;
                    case GroupBox gb: gb.ForeColor = Color.Black; gb.Font = new Font(gb.Font.FontFamily, gb.Font.Size, FontStyle.Bold); break;
                    case DataGridView dgv: dgv.RightToLeft = RightToLeft.Yes; dgv.EnableHeadersVisualStyles = false; dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White; dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold); dgv.DefaultCellStyle.ForeColor = Color.Black; dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular); dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.RowHeadersDefaultCellStyle.BackColor = Color.White; break;
                    case KryptonGroupBox kgb: kgb.RightToLeft = RightToLeft.Yes; kgb.StateCommon.Content.ShortText.Color1 = Color.Black; var capFont = kgb.StateCommon.Content.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kgb.StateCommon.Content.ShortText.Font = new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold); break;
                }
            }
            catch { }
            foreach (Control child in root.Controls) ApplyArabicStyling(child);
        }
    }

    // Local DTOs used by this form when shared server DTOs are unavailable
    public class TicketListItemDto
    {
        public long TicketNumber { get; set; }
        public DateTime CallDate { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string Issuer { get; set; } = string.Empty;
        public string Equipment { get; set; } = string.Empty;
        public string Issue { get; set; } = string.Empty;
        public string FixDescription { get; set; } = string.Empty;
        public string SpareParts { get; set; } = string.Empty;
        public DateTime? StartTime { get; set; }
        public DateTime? EndTime { get; set; }
        public string Status { get; set; } = string.Empty;

        public string? ApprovalState { get; set; }
    }

    public class ClientTicketPartRequestDto
    {
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string RequestedText { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
        public string InventoryNote { get; set; } = string.Empty;
        public DateTime UpdatedAt { get; set; }
        public int HistoryCount { get; set; }
    }
}