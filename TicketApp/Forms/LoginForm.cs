using Krypton.Toolkit;
using System;
using System.Drawing;
using System.Net.Http.Json;
using System.Windows.Forms;
using TicketApp.Data;
using TicketApp.Client;
using TicketApp.Server.Dtos; // Ensure this matches where you pasted your DTOs

namespace TicketApp
{
    public partial class LoginForm : KryptonForm
    {
        // Initialize your API Client
        private readonly ApiClient _api = new ApiClient();

        public LoginForm()
        {
            InitializeComponent();
            ApplyArabicStyling(this);
        }

        private void textBox1_TextChanged(object sender, EventArgs e) { }
        private void LoginForm_Load(object sender, EventArgs e) { }

        private void btnTogglePassword_Click(object sender, EventArgs e)
        {
            txtPassword.UseSystemPasswordChar = !txtPassword.UseSystemPasswordChar;
        }

        private async void btnLogin_Click(object sender, EventArgs e)
        {
            string username = (txtUsername.Text ?? "").Trim();
            string password = (txtPassword.Text ?? "").Trim();

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                MessageBox.Show("من فضلك أدخل اسم المستخدم وكلمة المرور");
                return;
            }

            // Send the raw password. The API handles the hashing securely!
            var loginReq = new LoginRequestDto
            {
                Username = username,
                Password = password
            };

            try
            {
                var response = await _api.PostAsync("api/auth/login", loginReq);

                if (!response.IsSuccessStatusCode)
                {
                    MessageBox.Show("Invalid username or password");
                    return;
                }

                var data = await response.Content.ReadFromJsonAsync<LoginResponseDto>();
                if (data == null) return;

                // Set session data
                UserSession.UserId = (int)data.UserID;
                UserSession.Username = data.Username;
                UserSession.Role = data.Role;
                UserSession.Token = data.Token;

                // ROUTING
                if (string.Equals(data.Role, "Supervisor", StringComparison.OrdinalIgnoreCase))
                {
                    Hide();
                    using (var f = new TicketApp.Forms.SupervisorDashboardForm())
                        f.ShowDialog(this);
                    Show();
                    return;
                }

                if (string.Equals(data.Role, "Inventory", StringComparison.OrdinalIgnoreCase))
                {
                    Hide();
                    using (var f = new TicketApp.Forms.InventoryHomeForm())
                        f.ShowDialog(this);
                    Show();
                    return;
                }

                if (string.Equals(data.Role, "Workshop", StringComparison.OrdinalIgnoreCase))
                {
                    Hide();
                    using (var f = new TicketApp.Forms.WorkshopTicketsForm())
                        f.ShowDialog(this);
                    Show();
                    return;
                }

                // Default Admin
                Hide();
                var m = new MainForm();
                m.FormClosed += (s, args) => this.Show();   // show login again if main closes
                m.Show();
            }
            catch (Exception ex)
            {
                MessageBox.Show("فشل الاتصال بالخادم:\n" + ex.Message);
            }
        }

        // =====================================================
        // ARABIC UI STYLING (RTL + bold black labels/headers)
        // =====================================================
        private static void ApplyArabicStyling(Control root)
        {
            if (root is Form f)
            {
                f.RightToLeft = RightToLeft.Yes;
                f.RightToLeftLayout = true;
            }

            try
            {
                switch (root)
                {
                    case Label lbl:
                        lbl.ForeColor = Color.Black;
                        lbl.Font = new Font(lbl.Font.FontFamily, lbl.Font.Size, FontStyle.Bold);
                        lbl.TextAlign = ContentAlignment.MiddleRight;
                        break;

                    case KryptonLabel kl:
                        {
                            kl.StateCommon.ShortText.Color1 = Color.Black;

                            var baseFont = kl.StateCommon.ShortText.Font
                                           ?? new Font("Segoe UI", 10F, FontStyle.Regular);

                            kl.StateCommon.ShortText.Font =
                                new Font(baseFont.FontFamily, baseFont.Size, FontStyle.Bold);

                            kl.StateCommon.ShortText.TextH = PaletteRelativeAlign.Far;
                            kl.StateCommon.ShortText.TextV = PaletteRelativeAlign.Center;
                            break;
                        }

                    case GroupBox gb:
                        gb.ForeColor = Color.Black;
                        gb.Font = new Font(gb.Font.FontFamily, gb.Font.Size, FontStyle.Bold);
                        break;

                    case DataGridView dgv:
                        dgv.RightToLeft = RightToLeft.Yes;
                        dgv.EnableHeadersVisualStyles = false;
                        dgv.ColumnHeadersDefaultCellStyle.ForeColor = Color.Black;
                        dgv.ColumnHeadersDefaultCellStyle.BackColor = Color.White;
                        dgv.ColumnHeadersDefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
                        dgv.DefaultCellStyle.ForeColor = Color.Black;
                        dgv.DefaultCellStyle.Font = new Font("Segoe UI", 10F, FontStyle.Regular);
                        dgv.RowHeadersDefaultCellStyle.ForeColor = Color.Black;
                        dgv.RowHeadersDefaultCellStyle.BackColor = Color.White;
                        break;

                    case KryptonGroupBox kgb:
                        {
                            kgb.RightToLeft = RightToLeft.Yes;
                            kgb.StateCommon.Content.ShortText.Color1 = Color.Black;

                            var capFont = kgb.StateCommon.Content.ShortText.Font
                                          ?? new Font("Segoe UI", 10F, FontStyle.Regular);

                            kgb.StateCommon.Content.ShortText.Font =
                                new Font(capFont.FontFamily, capFont.Size, FontStyle.Bold);
                            break;
                        }
                }
            }
            catch { }

            foreach (Control child in root.Controls)
                ApplyArabicStyling(child);
        }
    }
}