using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp
{
    partial class LoginForm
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

            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = false;

            StartPosition = FormStartPosition.CenterScreen;
            FormBorderStyle = FormBorderStyle.FixedSingle;
            MaximizeBox = false;
            MinimizeBox = false;

            Text = "تسجيل الدخول";
            ClientSize = new Size(720, 460);
            Font = new Font("Segoe UI", 10F);

            BackColor = Color.FromArgb(245, 247, 250);

            var card = new Panel
            {
                Dock = DockStyle.Fill,
                BackColor = Color.White,
                Padding = new Padding(40),
                Margin = new Padding(0)
            };

            var main = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0),
                Padding = new Padding(0)
            };
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 35F));
            main.RowStyles.Add(new RowStyle(SizeType.Percent, 65F));

            var header = new TableLayoutPanel
            {
                Dock = DockStyle.Fill,
                ColumnCount = 1,
                RowCount = 2,
                Margin = new Padding(0)
            };
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));
            header.RowStyles.Add(new RowStyle(SizeType.Absolute, 40F));

            var lblTitle = new Label
            {
                Name = "lblTitle",
                Text = "تسجيل الدخول",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 22F, FontStyle.Bold),
                ForeColor = Color.Black
            };

            var lblHint = new Label
            {
                Name = "lblHint",
                Text = "أدخل اسم المستخدم وكلمة المرور",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleCenter,
                Font = new Font("Segoe UI", 11F, FontStyle.Regular),
                ForeColor = Color.Black
            };

            header.Controls.Add(lblTitle, 0, 0);
            header.Controls.Add(lblHint, 0, 1);

            var formArea = new TableLayoutPanel
            {
                Dock = DockStyle.Top,
                ColumnCount = 2,
                RowCount = 3,
                Padding = new Padding(0, 30, 0, 0),
                AutoSize = true
            };

            formArea.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 170F));
            formArea.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 360F));

            formArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            formArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 60F));
            formArea.RowStyles.Add(new RowStyle(SizeType.Absolute, 70F));

            label1 = new Label
            {
                Text = "اسم المستخدم",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0, 0, 12, 0)
            };

            txtUsername = new TextBox
            {
                Dock = DockStyle.Fill,
                Font = new Font("Segoe UI", 12F),
                RightToLeft = RightToLeft.No,
                TextAlign = HorizontalAlignment.Left
            };
            txtUsername.TextChanged += textBox1_TextChanged;

            label2 = new Label
            {
                Text = "كلمة المرور",
                Dock = DockStyle.Fill,
                TextAlign = ContentAlignment.MiddleRight,
                Margin = new Padding(0, 0, 12, 0)
            };

            btnTogglePassword = new ButtonSpecAny
            {
                Text = "👁",
                UniqueName = "btnTogglePassword_Login"
            };
            btnTogglePassword.Click += btnTogglePassword_Click;

            txtPassword = new KryptonTextBox
            {
                Dock = DockStyle.Fill,
                UseSystemPasswordChar = true,
                RightToLeft = RightToLeft.No,
                TextAlign = HorizontalAlignment.Left
            };
            txtPassword.StateCommon.Content.Font = new Font("Segoe UI", 12F);
            txtPassword.ButtonSpecs.Add(btnTogglePassword);

            btnLogin = new Button
            {
                Text = "تسجيل الدخول",
                Dock = DockStyle.Fill,
                Height = 48,
                Font = new Font("Segoe UI", 12F, FontStyle.Bold),
                BackColor = Color.FromArgb(30, 120, 200),
                ForeColor = Color.White,
                FlatStyle = FlatStyle.Flat,
                Margin = new Padding(0, 18, 0, 0)
            };
            btnLogin.FlatAppearance.BorderSize = 0;
            btnLogin.Click += btnLogin_Click;

            formArea.Controls.Add(label1, 0, 0);
            formArea.Controls.Add(txtUsername, 1, 0);

            formArea.Controls.Add(label2, 0, 1);
            formArea.Controls.Add(txtPassword, 1, 1);

            formArea.Controls.Add(btnLogin, 0, 2);
            formArea.SetColumnSpan(btnLogin, 2);

            main.Controls.Add(header, 0, 0);
            main.Controls.Add(formArea, 0, 1);

            card.Controls.Add(main);
            Controls.Add(card);

            AcceptButton = btnLogin;
            Load += LoginForm_Load;

            ResumeLayout(false);
        }
        #endregion

        private TextBox txtUsername;
        private Label label1;
        private Label label2;
        private KryptonTextBox txtPassword;
        private ButtonSpecAny btnTogglePassword;
        private Button btnLogin;
    }
}