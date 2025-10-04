using System;
using System.Drawing;
using System.Windows.Forms;

namespace STBEncryptionApp
{
    public class KeyIvForm : Form
    {
        private TextBox txtKeyHex;
        private TextBox txtIVHex;
        private Button btnOk;
        private Button btnCancel;
        private Label lblKey;
        private Label lblIV;
        private Button btnGenKey;
        private Button btnGenIV;

        public byte[] KeyBytes { get; private set; }
        public byte[] IVBytes { get; private set; }

        public KeyIvForm()
        {
            InitializeComponent();
        }

        private void InitializeComponent()
        {
            this.txtKeyHex = new TextBox() { Left = 12, Top = 30, Width = 420 };
            this.txtIVHex = new TextBox() { Left = 12, Top = 90, Width = 420 };
            this.lblKey = new Label() { Left = 12, Top = 8, Text = "Ключ (hex, 64 hex-символа = 256 бит):", Width = 420 };
            this.lblIV = new Label() { Left = 12, Top = 68, Text = "IV (hex, 32 hex-символа = 128 бит):", Width = 420 };
            this.btnOk = new Button() { Left = 260, Top = 170, Width = 80, Text = "OK" };
            this.btnCancel = new Button() { Left = 350, Top = 170, Width = 80, Text = "Отмена" };
            this.btnGenKey = new Button() { Left = 440, Top = 28, Width = 120, Text = "Сгенерировать ключ" };
            this.btnGenIV = new Button() { Left = 440, Top = 88, Width = 120, Text = "Сгенерировать IV" };

            btnOk.Click += BtnOk_Click;
            btnCancel.Click += (s, e) => this.DialogResult = DialogResult.Cancel;
            btnGenKey.Click += BtnGenKey_Click;
            btnGenIV.Click += BtnGenIV_Click;

            // Optionally pre-fill with zeros to guide user (you may remove)
            txtKeyHex.Text = new string('0', 64);
            txtIVHex.Text = new string('0', 32);

            this.Controls.Add(txtKeyHex);
            this.Controls.Add(txtIVHex);
            this.Controls.Add(lblKey);
            this.Controls.Add(lblIV);
            this.Controls.Add(btnOk);
            this.Controls.Add(btnCancel);
            this.Controls.Add(btnGenKey);
            this.Controls.Add(btnGenIV);
            this.ClientSize = new Size(580, 220);
            this.Text = "Ключ и IV";
            this.FormBorderStyle = FormBorderStyle.FixedDialog;
            this.MaximizeBox = false;
            this.MinimizeBox = false;
            this.StartPosition = FormStartPosition.CenterParent;
        }

        private void BtnGenKey_Click(object sender, EventArgs e)
        {
            byte[] key = Utils.GenerateRandomBytes(32); // 256 bits
            txtKeyHex.Text = Utils.BytesToHex(key);
        }

        private void BtnGenIV_Click(object sender, EventArgs e)
        {
            byte[] iv = Utils.GenerateRandomBytes(16); // 128 bits
            txtIVHex.Text = Utils.BytesToHex(iv);
        }

        private void BtnOk_Click(object sender, EventArgs e)
        {
            try
            {
                KeyBytes = Utils.HexToBytes(txtKeyHex.Text.Trim());
                IVBytes = Utils.HexToBytes(txtIVHex.Text.Trim());
                if (KeyBytes == null || KeyBytes.Length != 32)
                {
                    MessageBox.Show("Ключ должен быть 32 байта (64 hex-символа).");
                    return;
                }
                if (IVBytes == null || IVBytes.Length != 16)
                {
                    MessageBox.Show("IV должен быть 16 байт (32 hex-символа).");
                    return;
                }
                this.DialogResult = DialogResult.OK;
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка: " + ex.Message);
            }
        }
    }
}
