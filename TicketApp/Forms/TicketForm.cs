using Krypton.Toolkit;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public partial class TicketForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public long? CurrentCustomerId => GetComboId(cmbCustomer);
        private long? _ticketNumber = null;
        private bool _isLoadingCustomers = false;
        private bool _isLoadingTicket = false;
        private bool _justSavedTicket = false;

        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool HostedInTabs { get; set; } = false;
        public event Action<long>? TicketSaved;

        private bool _loadingTechGrid = false;

        private const int MaxTechs = 10;
        private static readonly string[] RoleOptions = new[] { "كشف", "تصليح", "الاتنين" };

        private IMessageFilter? _outsideClickFilter;

        private sealed class LookupItem
        {
            public long Id { get; }
            public string Name { get; }
            public LookupItem(long id, string name) { Id = id; Name = name; }
            public override string ToString() => Name;
        }

        public TicketForm()
        {
            InitializeComponent();
            
            ApplyArabicStyling(this);
            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            cmbCustomer.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbBranch.DropDownStyle = ComboBoxStyle.DropDownList;
            cmbStatus.DropDownStyle = ComboBoxStyle.DropDownList;

            cmbCustomer.SelectedValueChanged += cmbCustomer_SelectedValueChanged;

            dtStart.ShowCheckBox = true;
            dtEnd.ShowCheckBox = true;
            
            dtStart.Checked = false;
            dtEnd.Checked = false;

            chkSendToWorkshop.CheckedChanged += chkSendToWorkshop_CheckedChanged;
            chkSendToMaintenance.CheckedChanged += chkSendToMaintenance_CheckedChanged;
            chkNeedsReview.CheckedChanged += chkNeedsReview_CheckedChanged;

            ConfigureTechGrid();

            LoadStatusList();
            _ = LoadCustomersAsync();
            _ = LoadTechniciansIntoGridAsync();

            InitSparePartPicker();

            this.Shown += (s, e) =>
            {
                EnsureDefaultSelection(cmbCustomer);
                var cid = GetComboId(cmbCustomer);
                _ = LoadBranchesAsync(cid);
                EnsureDefaultSelection(cmbBranch);
            };

            // reset when hosted in tabs and becomes visible so new ticket UX is clean
            this.VisibleChanged += TicketForm_VisibleChanged;

            _outsideClickFilter = new OutsideClickMessageFilter(this);
            Application.AddMessageFilter(_outsideClickFilter);

            FormClosing += (s, e) => { if (_outsideClickFilter != null) Application.RemoveMessageFilter(_outsideClickFilter); };
        }

        private void TicketForm_VisibleChanged(object? sender, EventArgs e)
        {
            try
            {
                if (!HostedInTabs) return;
                // Only clear the form if we just saved a ticket (creating a seamless new ticket UX)
                // Don't clear when just switching tabs (to preserve unsaved progress)
                if (this.Visible && _ticketNumber == null && _justSavedTicket)
                {
                    ClearForNewTicket();
                    _justSavedTicket = false;
                }
            }
            catch { }
        }

        public TicketForm(int ticketNumber) : this((long)ticketNumber) { }
        public TicketForm(long ticketNumber) : this()
        {
            _ticketNumber = ticketNumber;
            _ = LoadTicketForEditAsync();
        }

        private sealed class SpareLine { public long? PartId { get; set; } public string PartName { get; set; } = ""; public double Quantity { get; set; } = 1; public bool IsManual => !PartId.HasValue; }
        private readonly List<SpareLine> _spareLines = new List<SpareLine>();

        private Panel? _pnlSparePicker;
        private KryptonButton? _btnOpenSparePicker;
        private Panel? _pnlSparePopup;
        private DataGridView? _dgvSparePick;
        private KryptonButton? _btnSpareApply;
        private KryptonButton? _btnSpareCancel;

        private const int DefaultSpareQty = 1;

        private void InitSparePartPicker()
        {
            try
            {
                if (txtSpareParts == null) return;
                _pnlSparePicker = new Panel { Anchor = txtSpareParts.Anchor, BorderStyle = BorderStyle.None };

                try
                {
                    if (pnlSpareHost != null)
                    {
                        _pnlSparePicker.Parent = pnlSpareHost;
                        _pnlSparePicker.Dock = DockStyle.Right;
                        _pnlSparePicker.Width = Math.Max(220, pnlSpareHost.Width / 4);
                    }
                    else if (txtSpareParts.Parent != null)
                    {
                        _pnlSparePicker.Parent = txtSpareParts.Parent;
                        if (txtSpareParts.Dock == DockStyle.Fill) txtSpareParts.Dock = DockStyle.None;
                        _pnlSparePicker.Location = new Point(txtSpareParts.Right + 8, txtSpareParts.Top);
                        _pnlSparePicker.Size = new Size(Math.Max(220, txtSpareParts.Width / 3), txtSpareParts.Height);
                    }
                }
                catch { _pnlSparePicker.Parent = txtSpareParts.Parent; _pnlSparePicker.Location = txtSpareParts.Location; _pnlSparePicker.Size = txtSpareParts.Size; }

                _btnOpenSparePicker = new KryptonButton { Text = "اختيار قطع الغيار", Width = 140, Height = txtSpareParts.Height, Left = 0, Top = 0 };
                _btnOpenSparePicker.Click += async (s, e) => await ShowSparePopupAsync();
                try { _btnOpenSparePicker.Size = btnSelectTechs.Size; } catch { }
                _pnlSparePicker.Controls.Add(_btnOpenSparePicker);
                _pnlSparePicker.BringToFront();
                txtSpareParts.BringToFront();
                BuildSparePopupPanel();
            }
            catch { }
        }

        private void BuildSparePopupPanel()
        {
            if (_pnlSparePicker == null) return;
            _pnlSparePopup = new Panel { Parent = this, Visible = false, BorderStyle = BorderStyle.FixedSingle, Width = 760, Height = 360 };
            _pnlSparePopup.BringToFront();

            _dgvSparePick = new DataGridView { Dock = DockStyle.Fill, AllowUserToAddRows = false, AllowUserToDeleteRows = false, AllowUserToResizeRows = false, RowHeadersVisible = false, MultiSelect = false, SelectionMode = DataGridViewSelectionMode.FullRowSelect, AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill, EditMode = DataGridViewEditMode.EditOnEnter, EnableHeadersVisualStyles = false };
            _dgvSparePick.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing; _dgvSparePick.ColumnHeadersHeight = 34; _dgvSparePick.RowTemplate.Height = 30; _dgvSparePick.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter; _dgvSparePick.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;

            _dgvSparePick.Columns.Clear();
            var colSel = new DataGridViewCheckBoxColumn { Name = "colSel", HeaderText = "✓", FillWeight = 10, TrueValue = true, FalseValue = false };
            var colId = new DataGridViewTextBoxColumn { Name = "colId", Visible = false };
            var colName = new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "قطعة الغيار", FillWeight = 60, ReadOnly = true, DefaultCellStyle = { Alignment = DataGridViewContentAlignment.MiddleRight } };
            var colAvail = new DataGridViewTextBoxColumn { Name = "colAvail", HeaderText = "المتاح", FillWeight = 15, ReadOnly = true };
            var colQty = new DataGridViewTextBoxColumn { Name = "colQty", HeaderText = "الكمية", FillWeight = 15 };
            _dgvSparePick.Columns.AddRange(colSel, colId, colName, colAvail, colQty);

            _dgvSparePick.CurrentCellDirtyStateChanged += (s, e) => { if (_dgvSparePick.IsCurrentCellDirty) _dgvSparePick.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            _dgvSparePick.CellContentClick += (s, e) => { if (e.RowIndex < 0) return; if (_dgvSparePick.Columns[e.ColumnIndex].Name != "colSel") return; _dgvSparePick.CommitEdit(DataGridViewDataErrorContexts.Commit); var row = _dgvSparePick.Rows[e.RowIndex]; bool sel = Convert.ToBoolean(row.Cells["colSel"].Value ?? false); if (sel) { var raw = Convert.ToString(row.Cells["colQty"].Value); if (string.IsNullOrWhiteSpace(raw) || raw == "0") row.Cells["colQty"].Value = DefaultSpareQty; _dgvSparePick.CurrentCell = row.Cells["colQty"]; _dgvSparePick.BeginEdit(true); } };
            _dgvSparePick.CellValidating += (s, e) => { if (e.RowIndex < 0) return; if (_dgvSparePick.Columns[e.ColumnIndex].Name != "colQty") return; var row = _dgvSparePick.Rows[e.RowIndex]; bool selected = Convert.ToBoolean(row.Cells["colSel"].Value ?? false); if (!selected) return; string txt = Convert.ToString(row.Cells["colQty"].EditedFormattedValue) ?? ""; txt = txt.Trim(); if (!double.TryParse(txt, out var q) || q <= 0) { e.Cancel = true; MessageBox.Show("من فضلك أدخل كمية صحيحة (رقم أكبر من صفر)."); } };
            _dgvSparePick.KeyDown += (s, e) => { if (e.KeyCode != Keys.Enter) return; if (_dgvSparePick.CurrentCell == null) return; if (_dgvSparePick.Columns[_dgvSparePick.CurrentCell.ColumnIndex].Name != "colQty") return; e.SuppressKeyPress = true; e.Handled = true; try { _dgvSparePick.EndEdit(); } catch { } };

            var bottom = new Panel { Dock = DockStyle.Bottom, Height = 44 };
            _btnSpareApply = new KryptonButton { Text = "تم", Width = 90, Height = 30, Left = 10, Top = 7 };
            _btnSpareCancel = new KryptonButton { Text = "إلغاء", Width = 90, Height = 30, Left = _btnSpareApply.Right + 8, Top = 7 };
            _btnSpareApply.Click += (s, e) => ApplySpareSelectionFromGrid(); _btnSpareCancel.Click += (s, e) => HideSparePopup(); bottom.Controls.Add(_btnSpareApply); bottom.Controls.Add(_btnSpareCancel);
            _pnlSparePopup.Controls.Add(_dgvSparePick); _pnlSparePopup.Controls.Add(bottom);
        }

        private async Task ShowSparePopupAsync()
        {
            if (_pnlSparePopup == null || _dgvSparePick == null || _pnlSparePicker == null || _btnOpenSparePicker == null) return;
            var pScreen = _btnOpenSparePicker.PointToScreen(Point.Empty);
            var pClient = this.PointToClient(pScreen);
            int x = pClient.X; int y = pClient.Y + _btnOpenSparePicker.Height + 4; int margin = 10;
            if (x + _pnlSparePopup.Width > this.ClientSize.Width - margin) x = this.ClientSize.Width - _pnlSparePopup.Width - margin; if (x < margin) x = margin;
            if (y + _pnlSparePopup.Height > this.ClientSize.Height - margin) y = this.ClientSize.Height - _pnlSparePopup.Height - margin; if (y < margin) y = margin;
            _pnlSparePopup.Left = x; _pnlSparePopup.Top = y; _pnlSparePopup.BringToFront(); _pnlSparePopup.Visible = true;
            await LoadInventoryItemsIntoSpareGridAsync();
        }

        private void HideSparePopup() { try { if (_dgvSparePick != null) { _dgvSparePick.CancelEdit(); _dgvSparePick.ClearSelection(); _dgvSparePick.CurrentCell = null; } } catch { } if (_pnlSparePopup != null) _pnlSparePopup.Visible = false; }

        private async Task LoadInventoryItemsIntoSpareGridAsync()
        {
            if (_dgvSparePick == null) return;
            _dgvSparePick.Rows.Clear();

            try
            {
                // THE FIX: Hit the new Allocated Stock endpoint!
                // We pass the current _ticketNumber so the server doesn't accidentally subtract 
                // the parts you are actively working on right now!
                string url = "api/tickets/available-parts";
                if (_ticketNumber.HasValue)
                {
                    url += $"?excludeTicketId={_ticketNumber.Value}";
                }

                var items = await _api.GetAsync<List<InventoryItemDto>>(url) ?? new List<InventoryItemDto>();

                foreach (var item in items)
                {
                    if (!item.IsActive) continue;

                    bool selected = _spareLines.Any(x => x.PartId == item.ItemID);
                    double qty = selected ? _spareLines.First(x => x.PartId == item.ItemID).Quantity : 0;

                    int row = _dgvSparePick.Rows.Add();
                    _dgvSparePick.Rows[row].Cells["colSel"].Value = selected;
                    _dgvSparePick.Rows[row].Cells["colId"].Value = item.ItemID;
                    _dgvSparePick.Rows[row].Cells["colName"].Value = item.ItemName;

                    // item.Qty here now perfectly represents Physical Stock MINUS Pending Requests
                    _dgvSparePick.Rows[row].Cells["colAvail"].Value = item.Qty;
                    _dgvSparePick.Rows[row].Cells["colQty"].Value = qty;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل أصناف المخزن:\n" + ex.Message);
            }
        }

        private void ApplySpareSelectionFromGrid()
        {
            if (_dgvSparePick == null) return;
            try { if (_dgvSparePick.IsCurrentCellInEditMode) _dgvSparePick.EndEdit(); } catch { return; }

            var manual = _spareLines.Where(x => x.IsManual).ToList();
            _spareLines.Clear();
            _spareLines.AddRange(manual);

            foreach (DataGridViewRow row in _dgvSparePick.Rows)
            {
                bool sel = Convert.ToBoolean(row.Cells["colSel"].Value ?? false);
                if (!sel) continue;
                long id = Convert.ToInt64(row.Cells["colId"].Value);
                string name = Convert.ToString(row.Cells["colName"].Value) ?? "";
                double qty = 1;
                var raw = Convert.ToString(row.Cells["colQty"].Value) ?? "1";
                double.TryParse(raw, out qty);
                if (qty <= 0) qty = 1;
                _spareLines.Add(new SpareLine { PartId = id, PartName = name, Quantity = qty });
            }

            // We NO LONGER overwrite txtSpareParts.Text here!
            HideSparePopup();
        }

        private string GetSavedSpareSummary()
        {
            try
            {
                var formattedParts = new List<string>();
                var basePartNames = new List<string>();

                foreach (var s in _spareLines)
                {
                    if (string.IsNullOrWhiteSpace(s.PartName)) continue;
                    var qty = Math.Max(1, (int)Math.Round(s.Quantity));

                    formattedParts.Add(qty > 1 ? $"{s.PartName} × {qty}" : s.PartName);
                    basePartNames.Add(s.PartName.Trim());
                }

                string partsSummary = formattedParts.Count == 0 ? string.Empty : string.Join(", ", formattedParts);
                string currentText = (txtSpareParts?.Text ?? string.Empty).Trim();

                // 1. If grid is empty, keep whatever the user manually typed
                if (formattedParts.Count == 0) return currentText;

                // 2. If the textbox exactly matches the grid summary, no manual notes exist
                if (currentText == partsSummary) return partsSummary;

                // 3. THE EXORCIST: Strip out the old duplicated ghost parts from the textbox
                var manualNotes = new List<string>();
                var textSegments = currentText.Split(new[] { " | " }, StringSplitOptions.RemoveEmptyEntries);

                foreach (var segment in textSegments)
                {
                    var segTrimmed = segment.Trim();
                    if (string.IsNullOrWhiteSpace(segTrimmed) || segTrimmed == partsSummary) continue;

                    bool isJustOldParts = true;
                    var oldParts = segTrimmed.Split(new[] { ',' }, StringSplitOptions.RemoveEmptyEntries);

                    foreach (var op in oldParts)
                    {
                        string opClean = op.Trim();
                        // Strip the quantity multiplier to check the base name
                        int crossIndex = opClean.LastIndexOf(" × ");
                        if (crossIndex > 0) opClean = opClean.Substring(0, crossIndex).Trim();

                        // If the text isn't in our known grid items, it must be a manual note!
                        if (!basePartNames.Contains(opClean) && !formattedParts.Contains(op.Trim()))
                        {
                            isJustOldParts = false;
                            break;
                        }
                    }

                    if (!isJustOldParts) manualNotes.Add(segTrimmed);
                }

                string manualComment = string.Join(" | ", manualNotes);

                if (!string.IsNullOrWhiteSpace(partsSummary) && !string.IsNullOrWhiteSpace(manualComment))
                    return partsSummary + " | " + manualComment;

                return partsSummary;
            }
            catch
            {
                return (txtSpareParts?.Text ?? string.Empty).Trim();
            }
        }

        private long? GetSelectedSpareItemId() { var first = _spareLines.FirstOrDefault(x => x.PartId.HasValue); return first?.PartId; }
        private string GetSelectedSpareItemName() { var first = _spareLines.FirstOrDefault(x => x.PartId.HasValue); return first?.PartName ?? string.Empty; }
        private string GetSpareComment() => (txtSpareParts?.Text ?? string.Empty).Trim();
        private int GetSpareQty() { var first = _spareLines.FirstOrDefault(x => x.PartId.HasValue); if (first == null) return 1; return (int)Math.Max(1, Math.Round(first.Quantity)); }

        // Tech panel toggle handler (designer uses this)
        private void btnSelectTechs_Click(object? sender, EventArgs e) { if (pnlTechs.Visible) HideTechPanel(); else ShowTechPanel(); }

        // Images handlers (designer expects btnAddImage_Click)
        private async void btnAddImage_Click(object? sender, EventArgs e) { await btnAddImage_Click_HandlerAsync(); }
        private async Task btnAddImage_Click_HandlerAsync()
        {
            if (!await EnsureTicketExistsForImagesAsync()) return;

            // THE FIX: Define a fresh OpenFileDialog here so it never depends on the designer 
            // and explicitly binds to THIS window so it doesn't accidentally open in the background!
            using var ofd = new OpenFileDialog
            {
                Multiselect = true,
                Filter = "Image Files|*.jpg;*.jpeg;*.png;*.bmp;*.gif"
            };

            if (ofd.ShowDialog(this) != DialogResult.OK) return;

            foreach (string file in ofd.FileNames)
            {
                try
                {
                    var imageUrl = await UploadImageAsync(file);
                    if (!string.IsNullOrWhiteSpace(imageUrl)) await AddThumbnailAsync(imageUrl);
                }
                catch (Exception ex) { MessageBox.Show("فشل رفع الصورة:\n" + ex.Message); }
            }
        }

        // helper to extract ticket id from several possible response shapes
        private static async Task<long?> ExtractCreatedTicketIdAsync(HttpResponseMessage response)
        {
            try
            {
                var s = await response.Content.ReadAsStringAsync();
                if (string.IsNullOrWhiteSpace(s)) return null;

                using var doc = JsonDocument.Parse(s);
                var root = doc.RootElement;

                string[] candidates = new[] { "ticketNumber", "ticketnumber", "ticketId", "id", "Id", "ID" };
                foreach (var name in candidates)
                {
                    if (root.TryGetProperty(name, out var p))
                    {
                        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var v)) return v;
                        if (p.ValueKind == JsonValueKind.String && long.TryParse(p.GetString(), out var v2)) return v2;
                    }
                }

                // also search nested properties (e.g., { data: { id: 123 } })
                foreach (var prop in root.EnumerateObject())
                {
                    if (prop.Value.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var name in candidates)
                        {
                            if (prop.Value.TryGetProperty(name, out var p))
                            {
                                if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var v)) return v;
                                if (p.ValueKind == JsonValueKind.String && long.TryParse(p.GetString(), out var v2)) return v2;
                            }
                        }
                    }
                }

                return null;
            }
            catch { return null; }
        }

        private async Task<bool> EnsureTicketExistsForImagesAsync()
        {
            if (_ticketNumber != null) return true;

            var cid = GetComboId(cmbCustomer);
            if (cid == null) { MessageBox.Show("من فضلك اختر العميل أولاً ثم أضف الصورة."); return false; }

            var bid = GetComboId(cmbBranch);
            if (bid == null) { MessageBox.Show("من فضلك اختر الفرع أولاً ثم أضف الصورة."); return false; }

            try
            {
                // THE FIX: Use the exact same anonymous object shape as the main Save Button
                // so the API accepts it perfectly without throwing a silent 400 Bad Request!
                var ticketDto = new
                {
                    CallDate = dtCallDate.Value.ToUniversalTime(),
                    CustomerID = (int)cid.Value,
                    BranchID = (int)bid.Value,
                    Status = cmbStatus.Text ?? "عطل جديد",
                    Issuer = txtIssuer.Text ?? string.Empty,
                    Equipment = txtEquipment.Text ?? string.Empty,
                    Issue = txtIssue.Text ?? string.Empty,
                    FixDescription = txtFixDescription.Text ?? string.Empty,
                    Remarks = txtRemarks.Text ?? string.Empty,

                    SpareParts = _spareLines.Select(s => new
                    {
                        PartId = s.PartId,
                        PartName = s.PartName,
                        Quantity = (int)Math.Max(1, Math.Round(s.Quantity))
                    }).ToList(),

                    SparePartsText = txtSpareParts.Text,

                    StartTime = dtStart.Checked ? dtStart.Value.ToUniversalTime() : (DateTime?)null,
                    EndTime = dtEnd.Checked ? dtEnd.Value.ToUniversalTime() : (DateTime?)null,
                    SendToWorkshop = chkSendToWorkshop.Checked,
                    SendToMaintenance = chkSendToMaintenance.Checked,
                    NeedsReview = chkNeedsReview.Checked
                };

                var response = await _api.PostAsync("api/tickets", ticketDto);

                // ADDED ERROR HANDLING: If it fails, actually tell us why!
                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show("فشل الإنشاء التلقائي للتذكرة:\n" + err);
                    return false;
                }

                var id = await ExtractCreatedTicketIdAsync(response);
                if (id.HasValue) _ticketNumber = id.Value;

                return _ticketNumber != null;
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل إنشاء التذكرة قبل إضافة الصورة:\n" + ex.Message);
                return false;
            }
        }

        private async Task<string?> UploadImageAsync(string filePath)
        {
            if (_ticketNumber == null) return null;
            using var fs = File.OpenRead(filePath);
            using var content = new MultipartFormDataContent();
            var streamContent = new StreamContent(fs);
            streamContent.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            content.Add(streamContent, "file", Path.GetFileName(filePath));

            using var client = new HttpClient { BaseAddress = new Uri("http://localhost:5000/") };
            if (!string.IsNullOrEmpty(_api.JwtToken))
                client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _api.JwtToken);

            var response = await client.PostAsync($"api/tickets/{_ticketNumber.Value}/images", content);

            // THE FIX: Stop failing silently! Tell us exactly what the server didn't like.
            if (!response.IsSuccessStatusCode)
            {
                string serverError = await response.Content.ReadAsStringAsync();
                MessageBox.Show($"رفض الخادم الصورة (Code: {response.StatusCode}):\n{serverError}", "خطأ في الرفع");
                return null;
            }

            string jsonResponse = await response.Content.ReadAsStringAsync();

            try
            {
                using var doc = System.Text.Json.JsonDocument.Parse(jsonResponse);
                var result = doc.RootElement;

                // Check for multiple common property names just in case the API uses a different one
                if (result.TryGetProperty("imageUrl", out var imgProp) ||
                    result.TryGetProperty("url", out imgProp) ||
                    result.TryGetProperty("ImagePath", out imgProp))
                {
                    return imgProp.GetString();
                }

                MessageBox.Show($"تم الرفع، لكن لم يتم العثور على رابط الصورة في رد الخادم:\n{jsonResponse}", "خطأ في قراءة البيانات");
                return null;
            }
            catch
            {
                // Fallback: If the server just returned a raw string URL instead of JSON
                if (!string.IsNullOrWhiteSpace(jsonResponse) && (jsonResponse.StartsWith("http") || jsonResponse.StartsWith("/")))
                {
                    return jsonResponse.Trim('"');
                }

                MessageBox.Show($"فشل في قراءة رد الخادم:\n{jsonResponse}", "خطأ");
                return null;
            }
        }

        private async Task<Image?> DownloadImageSafelyAsync(string urlOrPath)
        {
            try
            {
                // If it's a local file path, just load it instantly
                if (File.Exists(urlOrPath)) return Image.FromFile(urlOrPath);

                // Fallback: If the server accidentally returned a relative URL, force it to absolute
                string finalUrl = urlOrPath;
                if (finalUrl.StartsWith("/"))
                {
                    finalUrl = "http://localhost:5000" + finalUrl;
                }

                using var client = new HttpClient();
                if (!string.IsNullOrEmpty(_api.JwtToken))
                    client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", _api.JwtToken);

                var response = await client.GetAsync(finalUrl);

                // THE FIX: Stop failing silently! Tell us exactly what went wrong.
                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show($"رفض الخادم إرسال الصورة.\nCode: {response.StatusCode}\nURL: {finalUrl}", "خطأ في التحميل");
                    return null;
                }

                var bytes = await response.Content.ReadAsByteArrayAsync();
                if (bytes == null || bytes.Length == 0)
                {
                    MessageBox.Show("تم استلام بيانات فارغة من الخادم.", "خطأ في التحميل");
                    return null;
                }

                var ms = new MemoryStream(bytes);
                return Image.FromStream(ms);
            }
            catch (Exception ex)
            {
                MessageBox.Show($"خطأ أثناء معالجة الصورة:\n{ex.Message}\nURL: {urlOrPath}", "خطأ");
                return null;
            }
        }

        private async Task LoadImagesAsync() { if (_ticketNumber == null) return; flpImages.Controls.Clear(); try { var urls = await _api.GetAsync<List<string>>($"api/tickets/{_ticketNumber.Value}/images"); if (urls != null) foreach (var url in urls) await AddThumbnailAsync(url); } catch { } }
        private async Task DeleteImageAsync(string url) { if (_ticketNumber == null) return; try { await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/images/delete", new { ImageUrl = url }); } catch { } }

        private async Task AddThumbnailAsync(string pathOrUrl)
        {
            var tile = new Panel { Width = 120, Height = 90, Margin = new Padding(8), BackColor = Color.White };
            tile.Paint += (s, e) => { using var pen = new Pen(Color.FromArgb(210, 210, 210)); e.Graphics.DrawRectangle(pen, 0, 0, tile.Width - 1, tile.Height - 1); };
            var pic = new PictureBox { Width = 108, Height = 70, SizeMode = PictureBoxSizeMode.Zoom, Cursor = Cursors.Hand };
            pic.Left = (tile.Width - pic.Width) / 2; pic.Top = (tile.Height - pic.Height) / 2 + 6;

            // Load the image into the thumbnail
            pic.Image = await DownloadImageSafelyAsync(pathOrUrl);

            var btnX = new Button { Text = "×", Font = new Font("Segoe UI", 10F, FontStyle.Bold), Width = 22, Height = 22, FlatStyle = FlatStyle.Flat, BackColor = Color.White, ForeColor = Color.Black, Cursor = Cursors.Hand, TabStop = false };
            btnX.FlatAppearance.BorderSize = 1; btnX.FlatAppearance.BorderColor = Color.FromArgb(200, 200, 200); btnX.Left = tile.Width - btnX.Width - 4; btnX.Top = 4;

            pic.Click += (s, e) => {
                // THE FIX 1: Don't open a blank window if the download failed or is still loading!
                if (pic.Image == null) return;

                var f = new Form { Width = 900, Height = 700, StartPosition = FormStartPosition.CenterParent };
                var pb = new PictureBox { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };

                // THE FIX 2: Reuse the exact same image the thumbnail successfully downloaded!
                // No double-downloads, no waiting, loads instantly.
                pb.Image = pic.Image;

                f.Controls.Add(pb);
                f.ShowDialog(this);

                // (We specifically DO NOT dispose the image here, because the thumbnail still needs it!)
            };

            btnX.Click += async (s, e) => {
                var ok = MessageBox.Show("حذف الصورة من التذكرة؟", "تأكيد", MessageBoxButtons.YesNo, MessageBoxIcon.Question);
                if (ok != DialogResult.Yes) return;
                try
                {
                    await DeleteImageAsync(pathOrUrl);
                    if (pic.Image != null) { pic.Image.Dispose(); pic.Image = null; }
                    flpImages.Controls.Remove(tile); tile.Dispose();
                }
                catch (Exception ex) { MessageBox.Show("فشل حذف الصورة:\n" + ex.Message); }
            };

            tile.Controls.Add(btnX); tile.Controls.Add(pic);
            tile.MouseEnter += (s, e) => tile.BackColor = Color.FromArgb(250, 250, 250);
            tile.MouseLeave += (s, e) => tile.BackColor = Color.White;
            flpImages.Controls.Add(tile);
        }

        private void chkFirstTimeFix_CheckedChanged(object? sender, EventArgs e) { txtFirstTimeFixReason.Enabled = !chkFirstTimeFix.Checked; if (!chkFirstTimeFix.Checked) txtFirstTimeFixReason.Focus(); }

        private async void chkSendToWorkshop_CheckedChanged(object? sender, EventArgs e) { if (_isLoadingTicket || _ticketNumber == null) return; try { await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/flags", new { SendToWorkshop = chkSendToWorkshop.Checked }); } catch { } }
        private async void chkSendToMaintenance_CheckedChanged(object? sender, EventArgs e) { if (_isLoadingTicket || _ticketNumber == null) return; try { await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/flags", new { SendToMaintenance = chkSendToMaintenance.Checked }); } catch { } }
        private async void chkNeedsReview_CheckedChanged(object? sender, EventArgs e) { if (_isLoadingTicket || _ticketNumber == null) return; try { await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/flags", new { NeedsReview = chkNeedsReview.Checked }); } catch { } }

        private sealed class OutsideClickMessageFilter : IMessageFilter { private readonly TicketForm _form; private const int WM_LBUTTONDOWN = 0x0201; private const int WM_RBUTTONDOWN = 0x0204; private const int WM_MBUTTONDOWN = 0x0207; public OutsideClickMessageFilter(TicketForm form) => _form = form; public bool PreFilterMessage(ref Message m) { if (!_form.IsHandleCreated) return false; bool techVisible = _form.pnlTechs.Visible; bool spareVisible = _form._pnlSparePopup != null && _form._pnlSparePopup.Visible; if (!techVisible && !spareVisible) return false; if (m.Msg == WM_LBUTTONDOWN || m.Msg == WM_RBUTTONDOWN || m.Msg == WM_MBUTTONDOWN) { Point p = Cursor.Position; if (techVisible) { var techRect = _form.pnlTechs.RectangleToScreen(_form.pnlTechs.ClientRectangle); if (techRect.Contains(p)) return false; var btnRect = _form.btnSelectTechs.RectangleToScreen(_form.btnSelectTechs.ClientRectangle); if (btnRect.Contains(p)) return false; _form.HideTechPanel(); } if (spareVisible && _form._pnlSparePopup != null && _form._btnOpenSparePicker != null) { var spareRect = _form._pnlSparePopup.RectangleToScreen(_form._pnlSparePopup.ClientRectangle); if (spareRect.Contains(p)) return false; var btnRect2 = _form._btnOpenSparePicker.RectangleToScreen(_form._btnOpenSparePicker.ClientRectangle); if (btnRect2.Contains(p)) return false; _form.HideSparePopup(); } } return false; } }

        private long? GetComboId(KryptonComboBox combo) { if (combo == null) return null; var v = combo.SelectedValue; if (v == null || v == DBNull.Value) { if (combo.SelectedItem is LookupItem li2) return li2.Id; return null; } if (v is LookupItem li) return li.Id; try { if (v is long l) return l; if (v is int i) return i; if (v is short s) return s; if (v is string str && long.TryParse(str, out var parsed)) return parsed; return Convert.ToInt64(v); } catch { if (combo.SelectedItem is LookupItem li3) return li3.Id; return null; } }
        private void EnsureDefaultSelection(KryptonComboBox combo) { if (combo.DataSource != null && combo.Items.Count > 0 && combo.SelectedIndex < 0) combo.SelectedIndex = 0; }

        private static void ApplyArabicStyling(Control root) { if (root is Form f) { f.RightToLeft = RightToLeft.Yes; f.RightToLeftLayout = true; } try { switch (root) { case Label lbl: lbl.ForeColor = Color.Black; lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold); lbl.TextAlign = ContentAlignment.MiddleRight; break; case KryptonLabel kl: kl.StateCommon.ShortText.Color1 = Color.Black; var baseFont = kl.StateCommon.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kl.StateCommon.ShortText.Font = new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold); kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far; kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center; break; case GroupBox gb: gb.ForeColor = Color.Black; gb.Font = new Font(gb.Font.FontFamily, gb.Font.Size, FontStyle.Bold); break; case DataGridView dgv: dgv.RightToLeft = RightToLeft.Yes; dgv.EnableHeadersVisualStyles = false; dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White; dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold); dgv.DefaultCellStyle.ForeColor = Color.Black; dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular); dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black; dgv.RowHeadersDefaultCellStyle.BackColor = Color.White; break; case KryptonGroupBox kgb: kgb.RightToLeft = RightToLeft.Yes; kgb.StateCommon.Content.ShortText.Color1 = Color.Black; var capFont = kgb.StateCommon.Content.ShortText.Font ?? new Font("Segoe UI", 10F, FontStyle.Regular); kgb.StateCommon.Content.ShortText.Font = new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold); break; } } catch { } foreach (Control child in root.Controls) ApplyArabicStyling(child); }
        
        // Ensure status list exists (was removed in refactor)
        private void LoadStatusList()
        {
            cmbStatus.Items.Clear();
            cmbStatus.Items.AddRange(new[] { "عطل جديد", "قيد الإنتظار", "انتظار قطع غيار", "إنتظار موافقة العميل", "جاري العمل", "ملغى", "تم الإصلاح", "قطع الغيار جاهزة" });
            if (cmbStatus.Items.Count > 0) cmbStatus.SelectedIndex = 0;
        }

        private void ConfigureTechGrid()
        {
            dgvTechs.AutoGenerateColumns = false;
            dgvTechs.AllowUserToAddRows = false;
            dgvTechs.AllowUserToDeleteRows = false;
            dgvTechs.AllowUserToResizeRows = false;
            dgvTechs.MultiSelect = false;
            dgvTechs.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgvTechs.RowHeadersVisible = false;

            dgvTechs.Columns.Clear();

            var colSel = new DataGridViewCheckBoxColumn { Name = "colSel", HeaderText = "", Width = 40, FalseValue = false, TrueValue = true };
            var colId = new DataGridViewTextBoxColumn { Name = "colId", HeaderText = "ID", Visible = false };
            var colName = new DataGridViewTextBoxColumn { Name = "colName", HeaderText = "Technician", AutoSizeMode = DataGridViewAutoSizeColumnMode.Fill, ReadOnly = true };
            var colRole = new DataGridViewComboBoxColumn { Name = "colRole", HeaderText = "Role", Width = 140, DataSource = RoleOptions };

            dgvTechs.Columns.AddRange(colSel, colId, colName, colRole);

            dgvTechs.CurrentCellDirtyStateChanged += (s, e) => { if (dgvTechs.IsCurrentCellDirty) dgvTechs.CommitEdit(DataGridViewDataErrorContexts.Commit); };
            dgvTechs.CellValueChanged += dgvTechs_CellValueChanged;
            dgvTechs.DataError += (s, e) => { e.ThrowException = false; };
        }

        private void cmbCustomer_SelectedValueChanged(object? sender, EventArgs e)
        {
            if (_isLoadingCustomers || _isLoadingTicket) return;
            if (cmbCustomer.SelectedValue == null || cmbCustomer.SelectedValue == DBNull.Value)
            {
                _ = LoadBranchesAsync(null);
                return;
            }
            _ = LoadBranchesAsync(Convert.ToInt64(cmbCustomer.SelectedValue));
        }

        // Save handler expected by designer
        private async void btnSave_Click(object? sender, EventArgs e)
        {
            ValidateChildren();
            ActiveControl = null;

            if (!chkFirstTimeFix.Checked && string.IsNullOrWhiteSpace(txtFirstTimeFixReason.Text))
            {
                MessageBox.Show("من فضلك اذكر سبب عدم الإصلاح من أول مرة.");
                return;
            }

            var custId = GetComboId(cmbCustomer);
            if (custId == null) { MessageBox.Show("من فضلك اختر العميل."); return; }
            var branchId = GetComboId(cmbBranch);
            if (branchId == null) { MessageBox.Show("من فضلك اختر الفرع."); return; }

            try
            {
                
                var ticketDto = new
                {
                    CallDate = dtCallDate.Value.ToUniversalTime(),
                    CustomerID = (int)custId.Value,
                    BranchID = (int)branchId.Value,
                    Status = cmbStatus.Text ?? "عطل جديد",
                    Issuer = txtIssuer.Text ?? string.Empty,
                    Equipment = txtEquipment.Text ?? string.Empty,
                    Issue = txtIssue.Text ?? string.Empty,
                    FixDescription = txtFixDescription.Text ?? string.Empty,
                    Remarks = txtRemarks.Text ?? string.Empty,

                    // THE FIX: An anonymous list. No class name required. The JSON serializer will handle it perfectly.
                    SpareParts = _spareLines.Select(s => new
                    {
                        PartId = s.PartId,
                        PartName = s.PartName,
                        Quantity = (int)Math.Max(1, Math.Round(s.Quantity))
                    }).ToList(),

                    SparePartsText = txtSpareParts.Text,

                    StartTime = dtStart.Checked ? dtStart.Value.ToUniversalTime() : (DateTime?)null,
                    EndTime = dtEnd.Checked ? dtEnd.Value.ToUniversalTime() : (DateTime?)null,
                    SendToWorkshop = chkSendToWorkshop.Checked,
                    SendToMaintenance = chkSendToMaintenance.Checked,
                    NeedsReview = chkNeedsReview.Checked
                };

                HttpResponseMessage response;
                if (_ticketNumber == null)
                {
                    response = await _api.PostAsync("api/tickets", ticketDto);
                    if (response.IsSuccessStatusCode)
                    {
                        var id = await ExtractCreatedTicketIdAsync(response);
                        if (id.HasValue) _ticketNumber = id.Value;
                    }
                }
                else
                {
                    response = await _api.PostAsync($"api/tickets/{_ticketNumber.Value}", ticketDto);
                }

                if (!response.IsSuccessStatusCode)
                {
                    string err = await response.Content.ReadAsStringAsync();
                    MessageBox.Show("فشل الحفظ:\n" + err);
                    return;
                }

                if (_ticketNumber != null)
                {
                    // Ensure related data is saved to the server after ticket creation
                    await SaveTechniciansWithRolesAsync();
                    await SaveTicketSparesAsync();
                    //await UpsertPartRequestAsync();
                    await LoadPartRequestStatusAsync();
                }

                var savedNo = _ticketNumber ?? 0;
                if (savedNo > 0)
                {
                    TicketSaved?.Invoke(savedNo);
                    NotifyOpenRequestScreens(savedNo);
                    NavigateHostMainToTicketsList(savedNo);
                }

                if (HostedInTabs)
                {
                    _justSavedTicket = true;
                    ClearForNewTicket();
                    return;
                }

                this.Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل الحفظ:\n" + ex.Message);
            }
        }

        private void NotifyOpenRequestScreens(long ticketNumber)
        {
            foreach (Form open in Application.OpenForms)
            {
                try
                {
                    var t = open.GetType();
                    var method = t.GetMethod("TriggerImmediateInventoryRefresh");
                    method?.Invoke(open, null);

                    var method2 = t.GetMethod("TriggerRequestsRefresh");
                    method2?.Invoke(open, null);

                    var method3 = t.GetMethod("TriggerImmediateRefresh");
                    method3?.Invoke(open, null);

                    RefreshNestedHostedScreens(open);
                }
                catch { }
            }
        }

        private void RefreshNestedHostedScreens(Control root)
        {
            foreach (Control c in root.Controls)
            {
                try
                {
                    var t = c.GetType();
                    var m1 = t.GetMethod("TriggerImmediateInventoryRefresh"); m1?.Invoke(c, null);
                    var m2 = t.GetMethod("TriggerRequestsRefresh"); m2?.Invoke(c, null);
                    var m3 = t.GetMethod("TriggerImmediateRefresh"); m3?.Invoke(c, null);
                }
                catch { }

                if (c.HasChildren)
                    RefreshNestedHostedScreens(c);
            }
        }

        private void NavigateHostMainToTicketsList(long ticketNo)
        {
            try
            {
                var main = Application.OpenForms.OfType<Form>().FirstOrDefault(f => f.GetType().Name == "MainForm");
                if (main == null) return;
                var m = main.GetType().GetMethod("NavigateToTicketsList");
                m?.Invoke(main, new object[] { ticketNo });
            }
            catch { }
        }

        private void ClearForNewTicket()
        {
            _ticketNumber = null;
            Text = "Ticket";
            dtCallDate.Value = DateTime.Now;
            dtStart.Checked = false; dtEnd.Checked = false;
            txtIssue.Text = ""; txtIssuer.Text = ""; txtEquipment.Text = ""; txtFixDescription.Text = ""; txtRemarks.Text = ""; txtSpareParts.Text = "";
            _spareLines.Clear();
            if (_numManualSpareQty != null) _numManualSpareQty.Value = 1;
            if (cmbStatus.Items.Count > 0) cmbStatus.SelectedIndex = 0;
            chkFirstTimeFix.Checked = true; txtFirstTimeFixReason.Text = ""; txtFirstTimeFixReason.Enabled = true;
            chkSendToWorkshop.Checked = false; chkSendToMaintenance.Checked = false; chkNeedsReview.Checked = false;
            if (cmbCustomer.SelectedValue != null && cmbCustomer.SelectedValue != DBNull.Value) _ = LoadBranchesAsync(Convert.ToInt64(cmbCustomer.SelectedValue)); else _ = LoadBranchesAsync(null);
            _loadingTechGrid = true;
            foreach (DataGridViewRow row in dgvTechs.Rows) { row.Cells["colSel"].Value = false; row.Cells["colRole"].Value = "تصليح"; }
            _loadingTechGrid = false;
            try { flpImages.Controls.Clear(); } catch { }
            lblPartStatus.Text = "حالة قطع الغيار: -"; txtInventoryNote.Text = ""; HideTechPanel();
        }

        // missing fields
        private NumericUpDown? _numManualSpareQty;

        // =========================
        // API-based loaders (implemented to satisfy designer references)
        // =========================
        private async Task LoadCustomersAsync()
        {
            _isLoadingCustomers = true;
            try
            {
                var list = await _api.GetAsync<List<CustomerDto>>("api/customers") ?? new List<CustomerDto>();
                var lookupList = list.Select(c => new LookupItem(c.CustomerID, c.CustomerName)).ToList();

                cmbCustomer.DataSource = lookupList;
                cmbCustomer.DisplayMember = nameof(LookupItem.Name);
                cmbCustomer.ValueMember = nameof(LookupItem.Id);

                if (lookupList.Count > 0) cmbCustomer.SelectedIndex = 0;
                else cmbCustomer.SelectedIndex = -1;
            }
            catch { }
            finally { _isLoadingCustomers = false; }
        }

        public async Task LoadTechniciansIntoGridAsync()
        {
            _loadingTechGrid = true;
            try
            {
                dgvTechs.Rows.Clear();
                var techs = await _api.GetAsync<List<TechnicianDto>>("api/technicians") ?? new List<TechnicianDto>();
                foreach (var tech in techs)
                {
                    if (tech.IsActive)
                        dgvTechs.Rows.Add(false, tech.TechnicianID, tech.TechnicianName, "تصليح");
                }
            }
            catch { }
            finally { _loadingTechGrid = false; }
        }

        public async Task LoadBranchesAsync(long? customerId)
        {
            string url = customerId.HasValue
                ? $"api/branches?customerId={customerId.Value}"
                : "api/branches";

            try
            {
                var branches = await _api.GetAsync<List<BranchDto>>(url);
                cmbBranch.DataSource = branches;
                cmbBranch.DisplayMember = nameof(BranchDto.BranchName);
                cmbBranch.ValueMember = nameof(BranchDto.BranchID);
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تحميل الفروع: " + ex.Message);
            }
        }

        private async Task LoadTicketForEditAsync()
        {
            if (_ticketNumber == null) return;
            _isLoadingTicket = true;
            try
            {
                var json = await _api.GetStringAsync($"api/tickets/{_ticketNumber.Value}");

                if (string.IsNullOrWhiteSpace(json))
                {
                    MessageBox.Show($"API returned empty data for Ticket ID: {_ticketNumber.Value}. Check your API Controller!", "Silent Failure Caught");
                    _isLoadingTicket = false;
                    return;
                }

                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;

                // --- HELPER METHODS ---
                static bool TryGetProp(JsonElement el, string name, out JsonElement p)
                {
                    if (el.ValueKind == JsonValueKind.Object)
                    {
                        foreach (var property in el.EnumerateObject())
                        {
                            if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                            {
                                p = property.Value;
                                return true;
                            }
                        }
                    }
                    p = default;
                    return false;
                }

                static string GetString(JsonElement el, string name)
                {
                    if (TryGetProp(el, name, out var p))
                    {
                        if (p.ValueKind == JsonValueKind.String) return p.GetString() ?? string.Empty;
                        return p.ToString() ?? string.Empty;
                    }
                    return string.Empty;
                }

                static bool GetBool(JsonElement el, string name)
                {
                    if (TryGetProp(el, name, out var p))
                    {
                        return p.ValueKind == JsonValueKind.True ||
                              (p.ValueKind == JsonValueKind.Number && p.GetInt32() != 0) ||
                              (p.ValueKind == JsonValueKind.String && bool.TryParse(p.GetString(), out var b) && b);
                    }
                    return false;
                }

                static DateTime? GetDate(JsonElement el, string name)
                {
                    if (TryGetProp(el, name, out var p))
                    {
                        if (p.ValueKind == JsonValueKind.String && DateTime.TryParse(p.GetString(), out var d)) return d;
                        if (p.ValueKind == JsonValueKind.Number)
                        {
                            try { return DateTimeOffset.FromUnixTimeSeconds(p.GetInt64()).DateTime; } catch { }
                        }
                    }
                    return null;
                }

                static long? GetLong(JsonElement el, string name)
                {
                    if (TryGetProp(el, name, out var p))
                    {
                        if (p.ValueKind == JsonValueKind.Number && p.TryGetInt64(out var v)) return v;
                        if (p.ValueKind == JsonValueKind.String && long.TryParse(p.GetString(), out var v2)) return v2;
                    }
                    return null;
                }
                // ------------------------------

                // populate fields
                var callDate = GetDate(root, "CallDate"); if (callDate.HasValue) dtCallDate.Value = callDate.Value.ToLocalTime();
                txtIssue.Text = GetString(root, "Issue");
                txtIssuer.Text = GetString(root, "Issuer");
                txtEquipment.Text = GetString(root, "Equipment");
                txtFixDescription.Text = GetString(root, "FixDescription");
                txtRemarks.Text = GetString(root, "Remarks");

                string fullSpareParts = GetString(root, "SpareParts");
                int pipeIdx = fullSpareParts.IndexOf(" | ");
                if (pipeIdx >= 0)
                {
                    txtSpareParts.Text = fullSpareParts.Substring(pipeIdx + 3).Trim();
                }
                else if (!fullSpareParts.Contains("×") && !fullSpareParts.Contains(","))
                {
                    txtSpareParts.Text = fullSpareParts;
                }
                else
                {
                    txtSpareParts.Text = "";
                }

                await LoadTicketSpareLinesFromApiAsync(_ticketNumber.Value);

                var savedSpares = await _api.GetAsync<List<TicketSparePartDto>>($"api/tickets/{_ticketNumber}/spares");

                _spareLines.Clear();
                if (savedSpares != null)
                {
                    foreach (var p in savedSpares)
                    {
                        _spareLines.Add(new SpareLine
                        {
                            PartId = p.PartId,
                            PartName = p.PartName,
                            Quantity = p.Quantity
                        });
                    }
                }

                var custId = GetLong(root, "CustomerID");
                var branchId = GetLong(root, "BranchID");
                if (custId.HasValue)
                {
                    cmbCustomer.SelectedValue = custId.Value;
                    await LoadBranchesAsync(custId.Value);
                }
                else await LoadBranchesAsync(null);

                if (branchId.HasValue) cmbBranch.SelectedValue = branchId.Value;

                cmbStatus.Text = string.IsNullOrWhiteSpace(GetString(root, "Status")) ? "عطل جديد" : GetString(root, "Status");

                var st = GetDate(root, "StartTime"); SetDateTimeIfExists(dtStart, st?.ToLocalTime());
                var et = GetDate(root, "EndTime"); SetDateTimeIfExists(dtEnd, et?.ToLocalTime());

                chkFirstTimeFix.Checked = GetBool(root, "IsFirstTimeFix");
                txtFirstTimeFixReason.Text = GetString(root, "FirstTimeFixReason");

                chkSendToWorkshop.Checked = GetBool(root, "SendToWorkshop");
                chkSendToMaintenance.Checked = GetBool(root, "SendToMaintenance");
                chkNeedsReview.Checked = GetBool(root, "NeedsReview");

                // THE FIX: Safely use the checkbox text, but lock it to prevent input conflicts!
                string appState = GetString(root, "ApprovalState") ?? "";

                if (appState.Equals("Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    chkNeedsReview.Text = "للمراجعة [مرفوض - تم الإلغاء]";
                    chkNeedsReview.ForeColor = Color.Red;

                    // Lock it so the admin can't override the supervisor!
                    chkNeedsReview.Enabled = false;
                }
                else if (appState.Equals("Approved", StringComparison.OrdinalIgnoreCase))
                {
                    chkNeedsReview.Text = "للمراجعة [تمت الموافقة]";
                    chkNeedsReview.ForeColor = Color.Green;

                    // Lock it!
                    chkNeedsReview.Enabled = false;
                }
                else if (chkNeedsReview.Checked)
                {
                    chkNeedsReview.Text = "للمراجعة [في انتظار المشرف...]";
                    chkNeedsReview.ForeColor = Color.Goldenrod;
                }
                else
                {
                    chkNeedsReview.Text = "للمراجعة";
                    chkNeedsReview.ForeColor = Color.Black;
                }

                await LoadTicketTechniciansWithRolesAsync();
                await LoadImagesAsync();
                await LoadPartRequestStatusAsync();

                Text = $"Edit Ticket #{_ticketNumber}";
            }
            catch (Exception ex)
            {
                MessageBox.Show($"فشل تحميل بيانات التذكرة:\n{ex.Message}", "خطأ", MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
            finally { _isLoadingTicket = false; }
        }

        private void ShowTechPanel()
        {
            try { if (pnlTechs == null) return; PositionTechPanelNearButton(); pnlTechs.Visible = true; pnlTechs.BringToFront(); }
            catch { }
        }

        private void HideTechPanel()
        {
            try { if (pnlTechs == null) return; pnlTechs.Visible = false; }
            catch { }
        }

        private void dgvTechs_CellValueChanged(object? sender, DataGridViewCellEventArgs e)
        {
            if (_loadingTechGrid) return;
            if (e.RowIndex < 0) return;

            int selColIndex = dgvTechs.Columns["colSel"].Index;
            int roleColIndex = dgvTechs.Columns["colRole"].Index;

            if (e.ColumnIndex == selColIndex)
            {
                bool isChecked = Convert.ToBoolean(dgvTechs.Rows[e.RowIndex].Cells[selColIndex].Value ?? false);

                if (isChecked)
                {
                    if (GetSelectedTechCount() > MaxTechs)
                    {
                        _loadingTechGrid = true;
                        dgvTechs.Rows[e.RowIndex].Cells[selColIndex].Value = false;
                        _loadingTechGrid = false;

                        MessageBox.Show($"يمكنك اختيار {MaxTechs} فنيين كحد أقصى.");
                        return;
                    }

                    var roleCell = dgvTechs.Rows[e.RowIndex].Cells[roleColIndex];
                    string role = Convert.ToString(roleCell.Value) ?? "";
                    if (string.IsNullOrWhiteSpace(role)) roleCell.Value = "تصليح";
                }
            }
        }

        private async Task SaveTechniciansWithRolesAsync()
        {
            if (_ticketNumber == null) return;
            var list = new List<object>();
            int order = 1;
            foreach (DataGridViewRow row in dgvTechs.Rows)
            {
                bool selected = Convert.ToBoolean(row.Cells["colSel"].Value ?? false);
                if (!selected) continue;
                long techId = Convert.ToInt64(row.Cells["colId"].Value);
                string role = Convert.ToString(row.Cells["colRole"].Value) ?? "تصليح";
                list.Add(new { TechnicianID = techId, TechOrder = order++, Role = role });
            }
            try { await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/technicians", list); } catch { }
        }

        private async Task SaveTicketSparesAsync()
        {
            if (_ticketNumber == null) return;
            try
            {
                var spares = _spareLines.Where(l => !string.IsNullOrWhiteSpace(l.PartName)).Select(l => new
                {
                    PartId = l.PartId,
                    PartName = l.PartName,
                    Quantity = l.Quantity <= 0 ? 1 : l.Quantity
                }).ToList();

                await _api.PostAsync($"api/tickets/{_ticketNumber.Value}/spares", spares);
            }
            catch { }
        }

        private async Task UpsertPartRequestAsync()
        {
            if (_ticketNumber == null) return;
            long? itemId = GetSelectedSpareItemId();
            string requested = GetSelectedSpareItemName();
            string comment = GetSpareComment();
            int reqQty = GetSpareQty();

            try
            {
                if (!itemId.HasValue || string.IsNullOrWhiteSpace(requested))
                {
                    if (string.IsNullOrWhiteSpace(comment))
                    {
                        await _api.PostAsync($"api/inventory/requests/delete/{_ticketNumber.Value}", new { });
                        lblPartStatus.Text = "حالة قطع الغيار: -"; txtInventoryNote.Text = ""; return;
                    }
                }

                var dto = new CreateTicketPartRequestDto { TicketNumber = (int)_ticketNumber.Value, ItemID = itemId.HasValue ? (int?)itemId.Value : null, RequestedQty = reqQty, RequestedText = string.IsNullOrWhiteSpace(requested) ? comment : requested, InventoryNote = comment };
                await _api.PostAsync("api/inventory/requests", dto);
            }
            catch { }
        }

        
        private async Task LoadPartRequestStatusAsync()
        {
            if (_ticketNumber == null) { lblPartStatus.Text = "حالة قطع الغيار: -"; txtInventoryNote.Text = ""; return; }
            try
            {
                var r = await _api.GetAsync<TicketPartRequestDto>($"api/inventory/requests/{_ticketNumber.Value}");
                if (r == null) { lblPartStatus.Text = "حالة قطع الغيار: -"; txtInventoryNote.Text = ""; return; }

                if (r.ItemID > 0 && !string.IsNullOrWhiteSpace(r.RequestedText))
                {
                    var existing = _spareLines.FirstOrDefault(x => x.PartId == r.ItemID);
                    if (existing == null) _spareLines.Add(new SpareLine { PartId = r.ItemID, PartName = r.RequestedText.Trim(), Quantity = r.RequestedQty });
                    else { existing.PartName = r.RequestedText.Trim(); existing.Quantity = r.RequestedQty; }
                }

                string ar = r.Status switch { "Requested" => "مطلوب من المخزن", "Available" => "متوفر", "Partial" => "جزئي", "NotAvailable" => "غير متوفر", "Issued" => "تم الصرف", _ => r.Status };
                lblPartStatus.Text = "حالة قطع الغيار: " + ar; txtInventoryNote.Text = r.InventoryNote ?? "";
            }
            catch { lblPartStatus.Text = "حالة قطع الغيار: -"; txtInventoryNote.Text = ""; }
        }

        private void SetDateTimeIfExists(DateTimePicker p, DateTime? v)
        {
            if (v.HasValue) { p.Value = v.Value; p.Checked = true; } else p.Checked = false;
        }

        private async Task LoadTicketSpareLinesFromApiAsync(long ticketNo)
        {
            try
            {
                _spareLines.Clear();

                // FIX: Ask for TicketSparePartDto, not CreateTicketPartRequestDto!
                var parts = await _api.GetAsync<List<TicketSparePartDto>>($"api/tickets/{ticketNo}/spares") ?? new List<TicketSparePartDto>();

                foreach (var p in parts)
                {
                    // FIX: Map the correct property names (PartId and PartName)
                    long? pid = p.PartId;
                    string name = p.PartName ?? "";
                    double qty = p.Quantity;

                    if (string.IsNullOrWhiteSpace(name)) continue;
                    if (qty <= 0) qty = 1;

                    _spareLines.Add(new SpareLine { PartId = pid, PartName = name, Quantity = qty });
                }
            }
            catch { }
        }

        private async Task LoadTicketTechniciansWithRolesAsync()
        {
            if (_ticketNumber == null) return;
            try
            {
                var techRoles = await _api.GetAsync<List<dynamic>>($"api/tickets/{_ticketNumber.Value}/technicians") ?? new List<dynamic>();
                var map = new Dictionary<long, string>();
                foreach (var tr in techRoles) { long techId = (long)tr.TechnicianID; string role = tr.Role?.ToString() ?? "تصليح"; map[techId] = role; }

                _loadingTechGrid = true;
                foreach (DataGridViewRow row in dgvTechs.Rows)
                {
                    long techId = Convert.ToInt64(row.Cells["colId"].Value);
                    if (map.TryGetValue(techId, out var role)) { row.Cells["colSel"].Value = true; row.Cells["colRole"].Value = role; }
                    else { row.Cells["colSel"].Value = false; row.Cells["colRole"].Value = "تصليح"; }
                }
                _loadingTechGrid = false;
            }
            catch { _loadingTechGrid = false; }
        }

        private int GetSelectedTechCount()
        {
            int c = 0; foreach (DataGridViewRow row in dgvTechs.Rows) { bool sel = Convert.ToBoolean(row.Cells["colSel"].Value ?? false); if (sel) c++; } return c;
        }

        private void PositionTechPanelNearButton()
        {
            try
            {
                if (pnlTechs == null || btnSelectTechs == null) return;
                var ptScreen = btnSelectTechs.PointToScreen(new Point(0, btnSelectTechs.Height + 6));
                var ptClient = this.PointToClient(ptScreen);
                int x = ptClient.X; int y = ptClient.Y;
                int margin = 10;
                if (x + pnlTechs.Width > ClientSize.Width - margin) x = ClientSize.Width - pnlTechs.Width - margin;
                if (x < margin) x = margin;
                if (y + pnlTechs.Height > ClientSize.Height - margin) y = ClientSize.Height - pnlTechs.Height - margin;
                if (y < margin) y = margin;
                pnlTechs.Location = new Point(x, y);
                pnlTechs.BringToFront();
            }
            catch { }
        }
    }
}