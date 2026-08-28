using System;
using System.Collections.Generic;
using System.Data;
using System.Drawing;
using System.Text;
using System.Threading.Tasks;
using System.Windows.Forms;
using System.Linq;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public class AdminNotificationsControl : UserControl
    {
        // ADDED: The proper ApiClient initialization
        private readonly ApiClient _api = new ApiClient();

        private readonly DataGridView dgv = new DataGridView();
        private readonly KryptonButton btnMarkRead = new KryptonButton();
        private readonly KryptonButton btnRefresh = new KryptonButton();

        // grouped-history details panel
        private readonly Panel pnlDetails = new Panel();
        private readonly Label lblDetailsHeader = new Label();
        private readonly Label lblDetailsHint = new Label();
        private readonly ListView lvDetails = new ListView();
        private readonly Button btnPnlMarkAllRead = new Button();
        private readonly Button btnPnlExport = new Button();
        private readonly Button btnPnlJumpTicket = new Button();
        private readonly Button btnPnlClose = new Button();

        // refresh control
        private DateTime _suspendAutoRefreshUntil = DateTime.MinValue;
        private readonly object _suspendLock = new object();
        private DateTime _lastRefresh = DateTime.MinValue;
        private DateTime _lastUserInteraction = DateTime.MinValue;
        private readonly System.Windows.Forms.Timer _delayedRefreshTimer = new System.Windows.Forms.Timer();
        private bool _refreshPending = false;
        private readonly int _minRefreshMs = 3000;
        private bool _columnsBuilt = false;
        private string _lastSnapshotSignature = string.Empty;
        private readonly Font _rowFont = new Font("Segoe UI", 9.75F, FontStyle.Regular);
        private readonly Font _rowFontBold = new Font("Segoe UI", 9.75F, FontStyle.Bold);

        public AdminNotificationsControl()
        {
            Dock = DockStyle.Fill;
            BackColor = Color.FromArgb(245, 247, 250);

            var top = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 52,
                ColumnCount = 4,
                RowCount = 1,
                Padding = new Padding(10),
                RightToLeft = RightToLeft.Yes
            };
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));
            top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 140F));

            btnMarkRead.Text = "تمييز التذكرة كمقروء";
            btnMarkRead.Dock = DockStyle.Fill;
            btnMarkRead.Click += async (s, e) => await MarkSelectedAsReadAsync();

            btnRefresh.Text = "تحديث";
            btnRefresh.Dock = DockStyle.Fill;
            btnRefresh.Click += async (s, e) => await LoadNotificationsAsync(force: true, manual: true);

            top.Controls.Add(new Panel(), 0, 0);
            top.Controls.Add(btnMarkRead, 1, 0);
            top.Controls.Add(new Panel(), 2, 0);
            top.Controls.Add(btnRefresh, 3, 0);

            ConfigureGrid();
            ConfigureDetailsPanel();

            Controls.Add(dgv);
            Controls.Add(pnlDetails);
            Controls.Add(top);

            _delayedRefreshTimer.Tick += async (s, e) =>
            {
                try
                {
                    _delayedRefreshTimer.Stop();
                    _refreshPending = false;
                    await LoadNotificationsAsync(force: true, manual: false);
                }
                catch { }
            };

            // initial load (fire and forget for constructor)
            _ = LoadNotificationsAsync(force: true, manual: true);
        }

        private void ConfigureGrid()
        {
            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.RowHeadersVisible = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.AutoSizeRowsMode = DataGridViewAutoSizeRowsMode.AllCells;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.RightToLeft = RightToLeft.Yes;
            dgv.DefaultCellStyle.SelectionBackColor = Color.FromArgb(220, 235, 255);
            dgv.DefaultCellStyle.SelectionForeColor = Color.Black;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 9.75F);
            dgv.DefaultCellStyle.ForeColor = Color.Black;
            dgv.RowTemplate.Height = 32;

            dgv.Scroll += (s, e) => RegisterUserInteraction(5);
            dgv.MouseWheel += (s, e) => RegisterUserInteraction(5);
            dgv.MouseEnter += (s, e) => RegisterUserInteraction(4);
            dgv.MouseDown += (s, e) => RegisterUserInteraction(4);
            dgv.MouseMove += (s, e) =>
            {
                if (e.Button != MouseButtons.None)
                    RegisterUserInteraction(4);
            };
            dgv.SelectionChanged += (s, e) => RegisterUserInteraction(2);
            dgv.CellFormatting += Dgv_CellFormatting;
            dgv.CellClick += async (s, e) => await Dgv_CellClickAsync(s, e);
            dgv.CellDoubleClick += async (s, e) => await Dgv_CellDoubleClickAsync(s, e);
            dgv.DataBindingComplete += (s, e) => OnDataBindingComplete();

            EnsureGridColumns();
        }

        private void ConfigureDetailsPanel()
        {
            pnlDetails.Dock = DockStyle.Bottom;
            pnlDetails.Height = 255;
            pnlDetails.Visible = false;
            pnlDetails.Padding = new Padding(8);
            pnlDetails.BackColor = Color.White;

            lblDetailsHeader.Dock = DockStyle.Top;
            lblDetailsHeader.Height = 34;
            lblDetailsHeader.TextAlign = ContentAlignment.MiddleRight;
            lblDetailsHeader.Font = new Font("Segoe UI", 10.5F, FontStyle.Bold);
            lblDetailsHeader.ForeColor = Color.Black;

            lblDetailsHint.Dock = DockStyle.Top;
            lblDetailsHint.Height = 26;
            lblDetailsHint.TextAlign = ContentAlignment.MiddleRight;
            lblDetailsHint.Font = new Font("Segoe UI", 9F, FontStyle.Regular);
            lblDetailsHint.ForeColor = Color.DimGray;
            lblDetailsHint.Text = "الصف الرئيسي يعرض ملخص آخر عدة تحديثات لنفس التذكرة، وليس إشعاراً واحداً فقط.";

            var btnRow = new FlowLayoutPanel
            {
                Dock = DockStyle.Top,
                Height = 42,
                FlowDirection = FlowDirection.RightToLeft,
                Padding = new Padding(0),
                WrapContents = false
            };

            btnPnlMarkAllRead.Text = "تمييز السجل كمقروء";
            btnPnlMarkAllRead.Width = 150;
            btnPnlMarkAllRead.Click += async (s, e) => await PnlMarkAllReadAsync();

            btnPnlExport.Text = "تصدير CSV";
            btnPnlExport.Width = 120;
            btnPnlExport.Click += async (s, e) => await PnlExportCsvAsync();

            btnPnlJumpTicket.Text = "افتح التذكرة";
            btnPnlJumpTicket.Width = 120;
            btnPnlJumpTicket.Click += (s, e) => PnlJumpToTicket();

            btnPnlClose.Text = "إغلاق";
            btnPnlClose.Width = 100;
            btnPnlClose.Click += (s, e) => CollapseDetails();

            btnRow.Controls.Add(btnPnlClose);
            btnRow.Controls.Add(btnPnlJumpTicket);
            btnRow.Controls.Add(btnPnlExport);
            btnRow.Controls.Add(btnPnlMarkAllRead);

            lvDetails.Dock = DockStyle.Fill;
            lvDetails.View = View.Details;
            lvDetails.FullRowSelect = true;
            lvDetails.GridLines = true;
            lvDetails.HideSelection = false;
            lvDetails.RightToLeftLayout = true;
            lvDetails.RightToLeft = RightToLeft.Yes;
            lvDetails.Font = new Font("Segoe UI", 9.25F);
            lvDetails.Columns.Add("الوقت", 150);
            lvDetails.Columns.Add("من", 95);
            lvDetails.Columns.Add("الصرف إلى", 120);
            lvDetails.Columns.Add("الرسالة", 480);
            lvDetails.Columns.Add("مقروء", 70);

            pnlDetails.Controls.Add(lvDetails);
            pnlDetails.Controls.Add(btnRow);
            pnlDetails.Controls.Add(lblDetailsHint);
            pnlDetails.Controls.Add(lblDetailsHeader);
        }

        private void EnsureGridColumns()
        {
            if (_columnsBuilt) return;

            dgv.AutoGenerateColumns = false;
            dgv.Columns.Clear();

            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "LatestID", DataPropertyName = "LatestID", Visible = false });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatusDb", DataPropertyName = "StatusDb", Visible = false });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colUnreadRaw", DataPropertyName = "UnreadCount", Visible = false });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colLastUpdate", DataPropertyName = "آخر تحديث", HeaderText = "آخر تحديث", FillWeight = 15, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colTicket", DataPropertyName = "رقم التذكرة", HeaderText = "رقم التذكرة", FillWeight = 10, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colCustomer", DataPropertyName = "العميل", HeaderText = "العميل", FillWeight = 14, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colBranch", DataPropertyName = "الفرع", HeaderText = "الفرع", FillWeight = 12, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colStatus", DataPropertyName = "حالة القطع", HeaderText = "حالة القطع", FillWeight = 12, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn
            {
                Name = "colLatest",
                DataPropertyName = "ملخص الإشعارات",
                HeaderText = "ملخص الإشعارات",
                FillWeight = 27,
                ReadOnly = true,
                DefaultCellStyle = new DataGridViewCellStyle
                {
                    WrapMode = DataGridViewTriState.True,
                    Alignment = DataGridViewContentAlignment.MiddleRight
                }
            });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colHistory", DataPropertyName = "السجل", HeaderText = "السجل", FillWeight = 6, ReadOnly = true });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "colUnread", DataPropertyName = "غير مقروء", HeaderText = "غير مقروء", FillWeight = 6, ReadOnly = true });

            var btnCol = new DataGridViewButtonColumn
            {
                Name = "colExpand",
                HeaderText = "التفاصيل",
                Text = "عرض السجل",
                UseColumnTextForButtonValue = true,
                FillWeight = 10,
                Width = 96,
                AutoSizeMode = DataGridViewAutoSizeColumnMode.None,
                Resizable = DataGridViewTriState.False
            };
            btnCol.MinimumWidth = 86;
            dgv.Columns.Add(btnCol);

            _columnsBuilt = true;
        }

        public async Task LoadNotificationsAsync(bool force = false, bool manual = false)
        {
            try
            {
                if (!manual)
                {
                    lock (_suspendLock)
                    {
                        if (DateTime.Now < _suspendAutoRefreshUntil)
                        {
                            QueueDelayedRefresh();
                            return;
                        }
                    }

                    if ((DateTime.Now - _lastUserInteraction).TotalMilliseconds < 1200)
                    {
                        QueueDelayedRefresh();
                        return;
                    }
                }

                if (!force && (DateTime.Now - _lastRefresh).TotalMilliseconds < _minRefreshMs)
                {
                    QueueDelayedRefresh();
                    return;
                }

                var state = CaptureGridState();
                var dt = await BuildGroupedNotificationsTableAsync();
                string snapshot = BuildSnapshotSignature(dt);

                if (!manual && string.Equals(snapshot, _lastSnapshotSignature, StringComparison.Ordinal))
                {
                    _lastRefresh = DateTime.Now;
                    return;
                }

                dgv.SuspendLayout();
                try
                {
                    EnsureGridColumns();
                    dgv.DataSource = dt;
                    ApplyRowStyles();
                    RestoreGridState(state);
                }
                finally
                {
                    dgv.ResumeLayout();
                }

                if (pnlDetails.Visible && state.DetailsTicket.HasValue)
                {
                    await LoadTimelineForTicketAsync(state.DetailsTicket.Value, preserveOpen: true);
                }

                _lastSnapshotSignature = snapshot;
                _lastRefresh = DateTime.Now;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل الإشعارات:\n" + ex.Message);
            }
        }

        private async Task<DataTable> BuildGroupedNotificationsTableAsync()
        {
            // FIXED: Using _api instead of ApiClient.Instance
            var dataList = await _api.GetAsync<List<GroupedNotificationDto>>("api/notifications/grouped") ?? new List<GroupedNotificationDto>();

            var dt = new DataTable();
            dt.Columns.Add("LatestID", typeof(long));
            dt.Columns.Add("رقم التذكرة", typeof(long));
            dt.Columns.Add("العميل", typeof(string));
            dt.Columns.Add("الفرع", typeof(string));
            dt.Columns.Add("حالة القطع", typeof(string));
            dt.Columns.Add("StatusDb", typeof(string));
            dt.Columns.Add("آخر تحديث", typeof(DateTime));
            dt.Columns.Add("ملخص الإشعارات", typeof(string));
            dt.Columns.Add("السجل", typeof(int));
            dt.Columns.Add("غير مقروء", typeof(int));
            dt.Columns.Add("UnreadCount", typeof(int));

            foreach (var item in dataList)
            {
                dt.Rows.Add(
                    item.LatestID,
                    item.TicketNumber,
                    item.CustomerName,
                    item.BranchName,
                    TranslateStatus(item.StatusDb),
                    item.StatusDb,
                    item.CreatedAt,
                    $"عدد التحديثات: {item.HistoryCount} | {item.RecentMessages}",
                    item.HistoryCount,
                    item.UnreadCount,
                    item.UnreadCount
                );
            }

            return dt;
        }

        private string TranslateStatus(string statusDb)
        {
            return statusDb switch
            {
                "Requested" => "مطلوب",
                "Available" => "متوفر",
                "Partial" => "متوفر جزئياً",
                "NotAvailable" => "غير متوفر",
                "OnOrder" => "تحت الطلب",
                "Issued" => "تم الصرف",
                _ => "—"
            };
        }

        private string BuildSnapshotSignature(DataTable dt)
        {
            if (dt.Rows.Count == 0) return string.Empty;

            var sb = new StringBuilder(dt.Rows.Count * 40);
            foreach (DataRow row in dt.Rows)
            {
                sb.Append(Convert.ToString(row["LatestID"]) ?? "")
                  .Append('|')
                  .Append(Convert.ToString(row["UnreadCount"]) ?? "")
                  .Append('|')
                  .Append(Convert.ToString(row["StatusDb"]) ?? "")
                  .Append('|')
                  .Append(Convert.ToString(row["آخر تحديث"]) ?? "")
                  .Append(';');
            }
            return sb.ToString();
        }

        private (int FirstDisplayedRow, long? SelectedTicket, long? DetailsTicket) CaptureGridState()
        {
            int firstDisplayed = -1;
            long? selectedTicket = GetTicketFromCurrentRow();
            long? detailsTicket = pnlDetails.Visible && lvDetails.Tag is long openTicket ? openTicket : null;

            try
            {
                if (dgv.Rows.Count > 0)
                    firstDisplayed = dgv.FirstDisplayedScrollingRowIndex;
            }
            catch { firstDisplayed = -1; }

            return (firstDisplayed, selectedTicket, detailsTicket);
        }

        private void RestoreGridState((int FirstDisplayedRow, long? SelectedTicket, long? DetailsTicket) state)
        {
            long? ticketToKeep = state.DetailsTicket ?? state.SelectedTicket;
            int rowIndexToSelect = FindRowIndexByTicket(ticketToKeep);

            try
            {
                dgv.ClearSelection();
                dgv.CurrentCell = null;
            }
            catch { }

            if (rowIndexToSelect >= 0)
            {
                try { dgv.Rows[rowIndexToSelect].Selected = true; } catch { }
            }

            try
            {
                if (state.FirstDisplayedRow >= 0 && dgv.Rows.Count > 0)
                {
                    int target = Math.Min(state.FirstDisplayedRow, dgv.Rows.Count - 1);
                    dgv.FirstDisplayedScrollingRowIndex = Math.Max(0, target);
                }
            }
            catch { }
        }

        private int FindRowIndexByTicket(long? ticketNo)
        {
            if (!ticketNo.HasValue || dgv.Rows.Count == 0) return -1;

            for (int i = 0; i < dgv.Rows.Count; i++)
            {
                try
                {
                    if (dgv.Rows[i].Cells["colTicket"]?.Value == null) continue;
                    if (Convert.ToInt64(dgv.Rows[i].Cells["colTicket"].Value) == ticketNo.Value)
                        return i;
                }
                catch { }
            }

            return -1;
        }

        private long? GetTicketFromCurrentRow()
        {
            try
            {
                if (dgv.CurrentRow?.Cells["colTicket"]?.Value == null) return null;
                return Convert.ToInt64(dgv.CurrentRow.Cells["colTicket"].Value);
            }
            catch
            {
                return null;
            }
        }

        private void ApplyRowStyles()
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.IsNewRow) continue;

                string statusDb = Convert.ToString(row.Cells["colStatusDb"]?.Value) ?? string.Empty;
                int unread = 0;
                try { unread = Convert.ToInt32(row.Cells["colUnreadRaw"]?.Value ?? 0); } catch { unread = 0; }

                row.DefaultCellStyle.BackColor = statusDb switch
                {
                    "Requested" => Color.LightYellow,
                    "Available" => Color.LightGreen,
                    "Partial" => Color.Khaki,
                    "NotAvailable" => Color.MistyRose,
                    "OnOrder" => Color.LightSteelBlue,
                    "Issued" => Color.LightBlue,
                    _ => Color.White
                };

                row.DefaultCellStyle.Font = unread > 0 ? _rowFontBold : _rowFont;
            }
        }

        private void QueueDelayedRefresh()
        {
            if (_refreshPending) return;

            _refreshPending = true;
            _delayedRefreshTimer.Stop();
            _delayedRefreshTimer.Interval = _minRefreshMs;
            _delayedRefreshTimer.Start();
        }

        private void Dgv_CellFormatting(object? sender, DataGridViewCellFormattingEventArgs e)
        {
            try
            {
                if (e == null || e.ColumnIndex < 0 || e.ColumnIndex >= dgv.Columns.Count) return;

                if (dgv.Columns[e.ColumnIndex].Name == "colExpand")
                {
                    int history = 0;
                    try { history = Convert.ToInt32(dgv.Rows[e.RowIndex].Cells["colHistory"]?.Value ?? 0); } catch { history = 0; }
                    e.Value = history > 0 ? $"عرض السجل ({history})" : "عرض السجل";
                    e.FormattingApplied = true;
                    return;
                }

                if (dgv.Columns[e.ColumnIndex].Name == "colUnread")
                {
                    if (int.TryParse(Convert.ToString(e.Value), out var unread))
                    {
                        e.Value = unread <= 0 ? "0" : unread.ToString();
                        e.FormattingApplied = true;
                    }
                }
            }
            catch { }
        }

        private async Task Dgv_CellClickAsync(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0 || e.ColumnIndex < 0) return;
            RegisterUserInteraction(3);

            var col = dgv.Columns[e.ColumnIndex];
            if (col == null) return;

            if (col.Name == "colExpand")
            {
                await ToggleDetailsForRowAsync(e.RowIndex);
            }
        }

        private async Task Dgv_CellDoubleClickAsync(object? sender, DataGridViewCellEventArgs e)
        {
            if (e.RowIndex < 0) return;
            RegisterUserInteraction(4);
            await ToggleDetailsForRowAsync(e.RowIndex);
        }

        private async Task ToggleDetailsForRowAsync(int rowIndex)
        {
            if (rowIndex < 0 || rowIndex >= dgv.Rows.Count) return;
            var cell = dgv.Rows[rowIndex].Cells["colTicket"];
            if (cell?.Value == null) return;
            if (!long.TryParse(cell.Value.ToString(), out var ticketNo)) return;
            await ToggleInlineDetailsAsync(ticketNo);
        }

        private async Task ToggleInlineDetailsAsync(long ticketNo)
        {
            try
            {
                if (pnlDetails.Visible && lvDetails.Tag is long currentTicket && currentTicket == ticketNo)
                {
                    CollapseDetails();
                    return;
                }

                await LoadTimelineForTicketAsync(ticketNo, preserveOpen: false);
                SuspendAutoRefreshFor(5);
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل السجل:\n" + ex.Message);
            }
        }

        private async Task LoadTimelineForTicketAsync(long ticketNo, bool preserveOpen)
        {
            lvDetails.BeginUpdate();
            try
            {
                lvDetails.Items.Clear();

                // FIXED: Using _api instead of ApiClient.Instance
                var timelineData = await _api.GetAsync<List<TimelineNotificationDto>>($"api/notifications/timeline/{ticketNo}") ?? new List<TimelineNotificationDto>();

                string customer = string.Empty;
                string branch = string.Empty;
                string status = "—";
                int unreadCount = 0;

                foreach (var item in timelineData)
                {
                    customer = item.CustomerName;
                    branch = item.BranchName;
                    status = TranslateStatus(item.StatusDb);

                    if (!item.IsRead) unreadCount++;

                    var it = new ListViewItem(item.CreatedAt.ToString("g"));
                    it.SubItems.Add(item.FromRole);
                    it.SubItems.Add(item.IssueTo);
                    it.SubItems.Add(item.Message);
                    it.SubItems.Add(item.IsRead ? "نعم" : "لا");
                    it.Tag = item.NotificationID;
                    lvDetails.Items.Add(it);
                }

                lblDetailsHeader.Text = $"التذكرة: {ticketNo} | العميل: {customer} | الفرع: {branch} | الحالة الحالية: {status} | غير مقروء: {unreadCount}";
                lvDetails.Tag = ticketNo;
                pnlDetails.Visible = true;
                pnlDetails.BringToFront();
            }
            finally
            {
                lvDetails.EndUpdate();
            }

            if (!preserveOpen)
            {
                int idx = FindRowIndexByTicket(ticketNo);
                if (idx >= 0)
                {
                    try
                    {
                        dgv.ClearSelection();
                        dgv.Rows[idx].Selected = true;
                    }
                    catch { }
                }
            }
        }

        private void CollapseDetails()
        {
            pnlDetails.Visible = false;
            lblDetailsHeader.Text = string.Empty;
            lvDetails.Items.Clear();
            lvDetails.Tag = null;
            SuspendAutoRefreshFor(2);
        }

        private async Task MarkSelectedAsReadAsync()
        {
            var ticketNo = GetTicketFromCurrentRow();
            if (!ticketNo.HasValue) return;

            try
            {
                // FIXED: Using _api instead of ApiClient.Instance
                await _api.PostAsync($"api/notifications/admin/{ticketNo.Value}/read", new { });
                await LoadNotificationsAsync(force: true, manual: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل التحديث:\n" + ex.Message);
            }
        }

        private async Task PnlMarkAllReadAsync()
        {
            if (!(lvDetails.Tag is long ticketNo)) return;
            try
            {
                // FIXED: Using _api instead of ApiClient.Instance
                await _api.PostAsync($"api/notifications/admin/{ticketNo}/read", new { });

                await LoadTimelineForTicketAsync(ticketNo, preserveOpen: true);
                await LoadNotificationsAsync(force: true, manual: true);
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحديث السجل:\n" + ex.Message);
            }
        }

        private async Task PnlExportCsvAsync()
        {
            if (!(lvDetails.Tag is long ticketNo)) return;
            try
            {
                using var sfd = new SaveFileDialog { Filter = "CSV files|*.csv", FileName = $"ticket_{ticketNo}_notifications.csv" };
                if (sfd.ShowDialog() != DialogResult.OK) return;

                using var sw = new System.IO.StreamWriter(sfd.FileName, false, Encoding.UTF8);
                sw.WriteLine("CreatedAt,FromRole,IssueTo,Message,IsRead");

                // FIXED: Using _api instead of ApiClient.Instance
                var exportData = await _api.GetAsync<List<TimelineNotificationDto>>($"api/notifications/timeline/{ticketNo}") ?? new List<TimelineNotificationDto>();

                foreach (var item in exportData)
                {
                    var parts = new[]
                    {
                        item.CreatedAt.ToString("g"),
                        item.FromRole,
                        item.IssueTo,
                        item.Message?.Replace("\"", "\"\"") ?? string.Empty,
                        item.IsRead ? "1" : "0"
                    };
                    sw.WriteLine("\"" + string.Join("\",\"", parts) + "\"");
                }
                MessageBox.Show("تم حفظ CSV بنجاح.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل التصدير:\n" + ex.Message);
            }
        }

        private void PnlJumpToTicket()
        {
            if (!(lvDetails.Tag is long ticketNo)) return;
            try
            {
                var main = Application.OpenForms.OfType<MainForm>().FirstOrDefault();
                if (main != null)
                {
                    main.NavigateToTicketsList(highlightTicketNo: ticketNo);
                }
                else
                {
                    using var f = new TicketForm(ticketNo);
                    f.ShowDialog(this);
                }

                SuspendAutoRefreshFor(3);
            }
            catch { }
        }

        private void RegisterUserInteraction(int suspendSeconds)
        {
            _lastUserInteraction = DateTime.Now;
            SuspendAutoRefreshFor(suspendSeconds);
        }

        private void SuspendAutoRefreshFor(int seconds)
        {
            try
            {
                lock (_suspendLock)
                {
                    _suspendAutoRefreshUntil = DateTime.Now.AddSeconds(seconds);
                }
            }
            catch { }
        }

        private void OnDataBindingComplete()
        {
            try
            {
                if (dgv.Columns.Contains("colExpand"))
                    dgv.Columns["colExpand"].DisplayIndex = dgv.Columns.Count - 1;
            }
            catch { }
        }
    }

    // ==========================================
    // DTO Classes 
    // ==========================================
    public class GroupedNotificationDto
    {
        public long LatestID { get; set; }
        public long TicketNumber { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string StatusDb { get; set; } = string.Empty;
        public DateTime CreatedAt { get; set; }
        public int HistoryCount { get; set; }
        public int UnreadCount { get; set; }
        public string RecentMessages { get; set; } = string.Empty;
    }

    public class TimelineNotificationDto
    {
        public long NotificationID { get; set; }
        public DateTime CreatedAt { get; set; }
        public string FromRole { get; set; } = string.Empty;
        public string IssueTo { get; set; } = string.Empty;
        public string Message { get; set; } = string.Empty;
        public bool IsRead { get; set; }
        public string CustomerName { get; set; } = string.Empty;
        public string BranchName { get; set; } = string.Empty;
        public string StatusDb { get; set; } = string.Empty;
    }
}