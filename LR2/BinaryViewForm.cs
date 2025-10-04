using System.Windows.Forms;
using System.Drawing;

namespace STBEncryptionApp
{
    public class BinaryViewForm : Form
    {
        private TabControl tabControl;
        private TextBox txtHex;
        private TextBox txtBase64;
        private TextBox txtText;

        public BinaryViewForm(string hexView, string base64View, string textView)
        {
            InitializeComponent();
            txtHex.Text = hexView;
            txtBase64.Text = base64View;
            txtText.Text = textView;
            this.Text = "Просмотр бинарного файла";
            this.Size = new Size(600, 400);
        }

        private void InitializeComponent()
        {
            this.tabControl = new TabControl();
            this.txtHex = new TextBox();
            this.txtBase64 = new TextBox();
            this.txtText = new TextBox();

            TabPage hexTab = new TabPage("HEX");
            txtHex.Multiline = true;
            txtHex.ScrollBars = ScrollBars.Both;
            txtHex.Dock = DockStyle.Fill;
            txtHex.Font = new System.Drawing.Font("Courier New", 9);
            hexTab.Controls.Add(txtHex);

            TabPage base64Tab = new TabPage("Base64");
            txtBase64.Multiline = true;
            txtBase64.ScrollBars = ScrollBars.Both;
            txtBase64.Dock = DockStyle.Fill;
            base64Tab.Controls.Add(txtBase64);

            TabPage textTab = new TabPage("Text");
            txtText.Multiline = true;
            txtText.ScrollBars = ScrollBars.Both;
            txtText.Dock = DockStyle.Fill;
            textTab.Controls.Add(txtText);

            tabControl.Dock = DockStyle.Fill;
            tabControl.TabPages.Add(hexTab);
            tabControl.TabPages.Add(base64Tab);
            tabControl.TabPages.Add(textTab);

            this.Controls.Add(tabControl);
        }
    }
}
