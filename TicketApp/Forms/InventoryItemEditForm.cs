using System;
using System.Drawing;
using System.Windows.Forms;
using Krypton.Toolkit;

namespace TicketApp.Forms
{
    public partial class InventoryItemEditForm : KryptonForm
    {
        public string ItemNameValue => txtName.Text.Trim();
        public string UnitValue => "";
        public int MinLevelValue => (int)numMin.Value;
        public bool IsActiveValue => true;

        public InventoryItemEditForm(
            string itemName = "",
            string unit = "",
            int minLevel = 0,
            bool isActive = true)
        {
            InitializeComponent();

            RightToLeft = RightToLeft.Yes;
            RightToLeftLayout = true;

            txtName.Text = itemName;
            numMin.Value = Math.Max(numMin.Minimum, Math.Min(numMin.Maximum, minLevel));

            chkActive.Visible = false;
            txtUnit.Visible = false;
            chkActive.Checked = true;

            // THE FIX 1: Run the deep-search to hide the labels
            HideUnwantedLabels(this);

            btnOk.Click += (s, e) =>
            {
                if (string.IsNullOrWhiteSpace(txtName.Text))
                {
                    MessageBox.Show("اكتب اسم الصنف.");
                    return;
                }
                DialogResult = DialogResult.OK;
                Close();
            };

            btnCancel.Click += (s, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };

            FixBtn(btnOk);
            FixBtn(btnCancel);
        }

        // THE FIX 2: A recursive method that hunts down labels even if they are hiding inside panels!
        private void HideUnwantedLabels(Control parent)
        {
            foreach (Control c in parent.Controls)
            {
                if ((c is Label || c is KryptonLabel) && (c.Text.Contains("الوحدة") || c.Text.Contains("نشط")))
                {
                    c.Visible = false;
                }
                // If this control is a panel/container, search inside it too!
                if (c.HasChildren)
                {
                    HideUnwantedLabels(c);
                }
            }
        }

        private static void FixBtn(KryptonButton b)
        {
            b.StateCommon.Content.ShortText.Color1 = Color.White;
            b.StateCommon.Content.ShortText.Color2 = Color.White;
            b.StateNormal.Content.ShortText.Color1 = Color.White;
            b.StateNormal.Content.ShortText.Color2 = Color.White;
            b.StateTracking.Content.ShortText.Color1 = Color.White;
            b.StateTracking.Content.ShortText.Color2 = Color.White;
            b.StatePressed.Content.ShortText.Color1 = Color.White;
            b.StatePressed.Content.ShortText.Color2 = Color.White;
            b.StateCommon.Content.ShortText.Font = new Font("Segoe UI", 10F, FontStyle.Bold);
        }
    }
}