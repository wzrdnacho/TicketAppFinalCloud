using System;
using System.Collections.Generic;
using System.Drawing;
using System.Threading.Tasks;
using System.Windows.Forms;
using Krypton.Toolkit;
using TicketApp.Client;
using TicketApp.Server.Dtos;

namespace TicketApp.Forms
{
    public class SupervisorApprovalsForm : KryptonForm
    {
        private readonly ApiClient _api = new ApiClient();

        private readonly DataGridView dgv = new DataGridView();
        private readonly TextBox txtDetails = new TextBox();
        private readonly TextBox txtNoteTech = new TextBox();
        private readonly TextBox txtNoteFin = new TextBox();

        private readonly KryptonButton btnTechApprove = new KryptonButton();
        private readonly KryptonButton btnTechReject = new KryptonButton();
        private readonly KryptonButton btnFinApprove = new KryptonButton();
        private readonly KryptonButton btnFinReject = new KryptonButton();

        private long? _selectedTicket = null;

        public SupervisorApprovalsForm()
        {
            Text = "Supervisor - Approvals";
            Width = 1200;
            Height = 750;
            StartPosition = FormStartPosition.CenterScreen;

            PaletteMode = PaletteMode.Microsoft365Blue;
            StateCommon.Back.Color1 = Color.FromArgb(245, 247, 250);
            StateCommon.Back.Color2 = Color.FromArgb(245, 247, 250);

            var split = new SplitContainer
            {
                Dock = DockStyle.Fill,
                FixedPanel = FixedPanel.Panel2,
                Panel1MinSize = 0,
                Panel2MinSize = 0,
                SplitterWidth = 6
            };
            Controls.Add(split);

            Resize += (s, e) => FitSplit(split);
            FitSplit(split);

            // Left grid
            dgv.Dock = DockStyle.Fill;
            dgv.ReadOnly = true;
            dgv.AllowUserToAddRows = false;
            dgv.AllowUserToDeleteRows = false;
            dgv.AllowUserToResizeRows = false;
            dgv.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            dgv.MultiSelect = false;
            dgv.RowHeadersVisible = false;
            dgv.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            dgv.ScrollBars = ScrollBars.Vertical;
            dgv.BackgroundColor = Color.White;
            dgv.BorderStyle = BorderStyle.FixedSingle;
            dgv.CellBorderStyle = DataGridViewCellBorderStyle.Single;
            dgv.GridColor = Color.FromArgb(160, 160, 160);
            dgv.ColumnHeadersVisible = true;
            dgv.EnableHeadersVisualStyles = false;
            dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
            dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
            dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
            dgv.ColumnHeadersDefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleCenter;
            dgv.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            dgv.ColumnHeadersHeight = 42;
            dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
            dgv.DefaultCellStyle.Alignment = DataGridViewContentAlignment.MiddleLeft;
            dgv.RowTemplate.Height = 32;
            dgv.DataError += (s, e) => { e.ThrowException = false; };
            dgv.SelectionChanged += (s, e) => LoadSelected();

            // Build columns so we can map easily
            dgv.AutoGenerateColumns = false;
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "TicketNumber", DataPropertyName = "TicketNumber", HeaderText = "Ticket#", FillWeight = 10 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "CallDate", DataPropertyName = "CallDate", HeaderText = "Date" });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Customer", DataPropertyName = "CustomerName", HeaderText = "Customer", FillWeight = 18 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Branch", DataPropertyName = "BranchName", HeaderText = "Branch", FillWeight = 15 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "NeedsSpare", DataPropertyName = "NeedsSpare", HeaderText = "Spare?", FillWeight = 10 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "TechApproval", DataPropertyName = "TechApprovalStatus", HeaderText = "Tech", FillWeight = 12 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "FinApproval", DataPropertyName = "FinApprovalStatus", HeaderText = "Fin", FillWeight = 12 });
            dgv.Columns.Add(new DataGridViewTextBoxColumn { Name = "Overall", DataPropertyName = "ApprovalState", HeaderText = "Overall", FillWeight = 12 });

            split.Panel1.Controls.Add(dgv);

            var right = new Panel { Dock = DockStyle.Fill, Padding = new Padding(12) };
            split.Panel2.Controls.Add(right);

            var rightLayout = new TableLayoutPanel { Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 7 };
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 150));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 88));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 92));
            rightLayout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            right.Controls.Add(rightLayout);

            txtDetails.Multiline = true;
            txtDetails.ReadOnly = true;
            txtDetails.ScrollBars = ScrollBars.Vertical;
            txtDetails.Dock = DockStyle.Fill;

            var lblTech = new Label { Text = "Technical Note", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            txtNoteTech.Multiline = true; txtNoteTech.Dock = DockStyle.Fill; txtNoteTech.ScrollBars = ScrollBars.Vertical;

            var lblFin = new Label { Text = "Financial Note", Dock = DockStyle.Fill, TextAlign = ContentAlignment.MiddleLeft };
            txtNoteFin.Multiline = true; txtNoteFin.Dock = DockStyle.Fill; txtNoteFin.ScrollBars = ScrollBars.Vertical;

            btnTechApprove.Text = "Approve Technical";
            btnTechReject.Text = "Reject Technical";
            btnFinApprove.Text = "Approve Financial";
            btnFinReject.Text = "Reject Financial";

            btnTechApprove.Click += async (s, e) => await DecideAsync("Tech", "Approved");
            btnTechReject.Click += async (s, e) => await DecideAsync("Tech", "Rejected");
            btnFinApprove.Click += async (s, e) => await DecideAsync("Fin", "Approved");
            btnFinReject.Click += async (s, e) => await DecideAsync("Fin", "Rejected");

            var buttonsLayout = new TableLayoutPanel { Dock = DockStyle.Top, ColumnCount = 2, RowCount = 2, Margin = new Padding(0), Padding = new Padding(0, 8, 0, 0) };
            buttonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttonsLayout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
            buttonsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
            buttonsLayout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));

            foreach (var b in new[] { btnTechApprove, btnTechReject, btnFinApprove, btnFinReject })
            {
                b.Dock = DockStyle.Fill;
                b.Margin = new Padding(4);
            }

            buttonsLayout.Controls.Add(btnTechApprove, 0, 0);
            buttonsLayout.Controls.Add(btnTechReject, 1, 0);
            buttonsLayout.Controls.Add(btnFinApprove, 0, 1);
            buttonsLayout.Controls.Add(btnFinReject, 1, 1);

            rightLayout.Controls.Add(txtDetails, 0, 0);
            rightLayout.Controls.Add(lblTech, 0, 1);
            rightLayout.Controls.Add(txtNoteTech, 0, 2);
            rightLayout.Controls.Add(lblFin, 0, 3);
            rightLayout.Controls.Add(txtNoteFin, 0, 4);
            rightLayout.Controls.Add(buttonsLayout, 0, 5);
            rightLayout.Controls.Add(new Panel { Dock = DockStyle.Fill }, 0, 6);

            Shown += async (s, e) => await LoadQueueAsync();
        }

        private void FitSplit(SplitContainer split)
        {
            if (split == null || split.IsDisposed) return;

            int desiredRightWidth = 340;
            int availableWidth = split.ClientSize.Width - split.SplitterWidth;
            if (availableWidth <= 0) return;

            int splitterDistance = availableWidth - desiredRightWidth;
            splitterDistance = Math.Max(split.Panel1MinSize, splitterDistance);
            splitterDistance = Math.Min(splitterDistance, availableWidth - split.Panel2MinSize);

            if (splitterDistance > 0 && splitterDistance < availableWidth)
                split.SplitterDistance = splitterDistance;
        }

        private async Task LoadQueueAsync()
        {
            try
            {
                var queue = await _api.GetAsync<List<SupervisorApprovalQueueItemDto>>("api/supervisor/approvals") ?? new List<SupervisorApprovalQueueItemDto>();

                dgv.SuspendLayout();
                dgv.DataSource = queue;
                ApplyQueueRowColors();
                dgv.ResumeLayout();

                if (dgv.Rows.Count > 0)
                {
                    dgv.ClearSelection();
                    dgv.Rows[0].Selected = true;
                    dgv.CurrentCell = dgv.Rows[0].Cells[0];
                    LoadSelected();
                }
                else
                {
                    _selectedTicket = null;
                    txtDetails.Text = "";
                    btnTechApprove.Enabled = false;
                    btnTechReject.Enabled = false;
                    btnFinApprove.Enabled = false;
                    btnFinReject.Enabled = false;
                }
            }
            catch (Exception ex)
            {
                MessageBox.Show("Failed to load queue:\n" + ex.Message);
            }
        }

        private void ApplyQueueRowColors()
        {
            foreach (DataGridViewRow row in dgv.Rows)
            {
                if (row.IsNewRow) continue;

                var tech = row.Cells["TechApproval"]?.Value?.ToString() ?? string.Empty;
                var fin = row.Cells["FinApproval"]?.Value?.ToString() ?? string.Empty;

                if (string.Equals(tech, "Approved", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fin, "Approved", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.LightGreen;
                    continue;
                }

                if (string.Equals(tech, "Rejected", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(fin, "Rejected", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.MistyRose;
                    continue;
                }

                if (string.Equals(tech, "Pending", StringComparison.OrdinalIgnoreCase) &&
                    string.Equals(fin, "Pending", StringComparison.OrdinalIgnoreCase))
                {
                    row.DefaultCellStyle.BackColor = Color.LightGoldenrodYellow;
                    continue;
                }

                row.DefaultCellStyle.BackColor = Color.LightYellow;
            }
        }

        private void LoadSelected()
        {
            if (dgv.CurrentRow == null) return;
            if (dgv.CurrentRow.DataBoundItem is not SupervisorApprovalQueueItemDto item) return;

            _selectedTicket = item.TicketNumber;

            txtDetails.Text =
                $"Ticket: {item.TicketNumber}\r\n" +
                $"Customer: {item.CustomerName}\r\n" +
                $"Branch: {item.BranchName}\r\n" +
                $"Issue: {item.Issue}\r\n" +
                $"Equipment: {item.Equipment}\r\n" +
                $"SpareParts: {item.SpareParts}\r\n" +
                $"TechApproval: {item.TechApprovalStatus}\r\n" +
                $"FinApproval: {item.FinApprovalStatus}";

           

            btnTechApprove.Enabled = true;
            btnTechReject.Enabled = true;
            btnFinApprove.Enabled = true;
            btnFinReject.Enabled = true;
        }

        private async Task DecideAsync(string type, string status)
        {
            if (_selectedTicket == null) return;

            var note = type == "Tech" ? txtNoteTech.Text.Trim() : txtNoteFin.Text.Trim();
            var dto = new ApprovalDecisionDto { Status = status, Note = note };

            try
            {
                string endpoint = type == "Tech"
                    ? $"api/supervisor/approvals/{_selectedTicket.Value}/tech"
                    : $"api/supervisor/approvals/{_selectedTicket.Value}/fin";

                var response = await _api.PostAsync(endpoint, dto);

                if (response.IsSuccessStatusCode)
                    await LoadQueueAsync();
                else
                    MessageBox.Show("فشل تسجيل القرار.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل تسجيل القرار:\n" + ex.Message);
            }
        }
    }
}