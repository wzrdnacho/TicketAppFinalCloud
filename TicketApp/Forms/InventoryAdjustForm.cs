using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    public partial class InventoryAdjustForm : KryptonForm
    {
        // IN / OUT / ADJUST
        public string Type { get; private set; } = "IN";
        public decimal Qty => decimal.TryParse(txtQty.Text.Trim(), out var v) ? v : 0;
        public long? RefTicketNumber => long.TryParse(txtTicket.Text.Trim(), out var t) ? t : (long?)null;
        public string Note => txtNote.Text.Trim();

        public InventoryAdjustForm()
        {
            InitializeComponent();

            PaletteMode = PaletteMode.Microsoft365Blue;
            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            // default
            rbIn.Checked = true;
        }

        private void btnOk_Click(object sender, EventArgs e)
        {
            Type = rbIn.Checked ? "IN" : rbOut.Checked ? "OUT" : "ADJUST";

            if (Qty <= 0)
            {
                MessageBox.Show("أدخل كمية صحيحة");
                return;
            }

            DialogResult = DialogResult.OK;
            Close();
        }

        private void btnCancel_Click(object sender, EventArgs e)
        {
            DialogResult = DialogResult.Cancel;
            Close();
        }
    }
}