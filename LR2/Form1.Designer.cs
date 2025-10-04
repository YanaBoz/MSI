using System;
using System.Drawing;
using System.Windows.Forms;

namespace STBEncryptionApp
{
    partial class MainForm1
    {
        private System.ComponentModel.IContainer components = null;
        private TextBox txtInput;
        private TextBox txtOutput;
        private TextBox txtLog;
        private Button btnOpenFile;
        private Button btnEncrypt;
        private Button btnDecrypt;
        private ComboBox comboMode;
        private Label lblInput;
        private Label lblOutput;
        private Label lblLog;
        private Label lblMode;
        private TextBox txtInputFile;
        private TextBox txtOutputFile;
        private Button btnBrowseInput;
        private Button btnBrowseOutput;
        private Label lblInputFile;
        private Label lblOutputFile;
        private Button btnSaveInput;
        private Button btnSaveOutput;
        private Button btnViewBinary;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null)) components.Dispose();
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            txtInput = new TextBox();
            txtOutput = new TextBox();
            txtLog = new TextBox();
            btnOpenFile = new Button();
            btnEncrypt = new Button();
            btnDecrypt = new Button();
            comboMode = new ComboBox();
            lblInput = new Label();
            lblOutput = new Label();
            lblLog = new Label();
            lblMode = new Label();
            txtInputFile = new TextBox();
            txtOutputFile = new TextBox();
            btnBrowseInput = new Button();
            btnBrowseOutput = new Button();
            lblInputFile = new Label();
            lblOutputFile = new Label();
            btnSaveInput = new Button();
            btnSaveOutput = new Button();
            btnViewBinary = new Button();
            SuspendLayout();
            // 
            // txtInput
            // 
            txtInput.Location = new Point(15, 143);
            txtInput.Multiline = true;
            txtInput.Name = "txtInput";
            txtInput.ScrollBars = ScrollBars.Vertical;
            txtInput.Size = new Size(450, 100);
            txtInput.TabIndex = 6;
            // 
            // txtOutput
            // 
            txtOutput.Location = new Point(15, 272);
            txtOutput.Multiline = true;
            txtOutput.Name = "txtOutput";
            txtOutput.ScrollBars = ScrollBars.Vertical;
            txtOutput.Size = new Size(450, 100);
            txtOutput.TabIndex = 7;
            // 
            // txtLog
            // 
            txtLog.Location = new Point(61, 390);
            txtLog.Multiline = true;
            txtLog.Name = "txtLog";
            txtLog.ReadOnly = true;
            txtLog.ScrollBars = ScrollBars.Vertical;
            txtLog.Size = new Size(303, 100);
            txtLog.TabIndex = 8;
            // 
            // btnOpenFile
            // 
            btnOpenFile.Location = new Point(480, 156);
            btnOpenFile.Name = "btnOpenFile";
            btnOpenFile.Size = new Size(100, 25);
            btnOpenFile.TabIndex = 9;
            btnOpenFile.Text = "Загрузить";
            btnOpenFile.Click += btnOpenFile_Click;
            // 
            // btnEncrypt
            // 
            btnEncrypt.Location = new Point(480, 187);
            btnEncrypt.Name = "btnEncrypt";
            btnEncrypt.Size = new Size(100, 25);
            btnEncrypt.TabIndex = 11;
            btnEncrypt.Text = "Шифровать";
            btnEncrypt.Click += btnEncrypt_Click;
            // 
            // btnDecrypt
            // 
            btnDecrypt.Location = new Point(480, 316);
            btnDecrypt.Name = "btnDecrypt";
            btnDecrypt.Size = new Size(100, 25);
            btnDecrypt.TabIndex = 12;
            btnDecrypt.Text = "Дешифровать";
            btnDecrypt.Click += btnDecrypt_Click;
            // 
            // comboMode
            // 
            comboMode.DropDownStyle = ComboBoxStyle.DropDownList;
            comboMode.Items.AddRange(new object[] { "CBC", "CFB", "OFB" });
            comboMode.Location = new Point(480, 52);
            comboMode.Name = "comboMode";
            comboMode.Size = new Size(100, 23);
            comboMode.TabIndex = 13;
            // 
            // lblInput
            // 
            lblInput.Location = new Point(12, 117);
            lblInput.Name = "lblInput";
            lblInput.Size = new Size(100, 23);
            lblInput.TabIndex = 14;
            lblInput.Text = "Исходный текст";
            // 
            // lblOutput
            // 
            lblOutput.Location = new Point(15, 246);
            lblOutput.Name = "lblOutput";
            lblOutput.Size = new Size(100, 23);
            lblOutput.TabIndex = 15;
            lblOutput.Text = "Результат";
            // 
            // lblLog
            // 
            lblLog.Location = new Point(15, 390);
            lblLog.Name = "lblLog";
            lblLog.Size = new Size(100, 23);
            lblLog.TabIndex = 16;
            lblLog.Text = "Логи";
            // 
            // lblMode
            // 
            lblMode.Location = new Point(480, 35);
            lblMode.Name = "lblMode";
            lblMode.Size = new Size(100, 23);
            lblMode.TabIndex = 17;
            lblMode.Text = "Режим";
            // 
            // txtInputFile
            // 
            txtInputFile.Location = new Point(15, 35);
            txtInputFile.Name = "txtInputFile";
            txtInputFile.ReadOnly = true;
            txtInputFile.Size = new Size(350, 23);
            txtInputFile.TabIndex = 0;
            // 
            // txtOutputFile
            // 
            txtOutputFile.Location = new Point(14, 83);
            txtOutputFile.Name = "txtOutputFile";
            txtOutputFile.Size = new Size(350, 23);
            txtOutputFile.TabIndex = 1;
            // 
            // btnBrowseInput
            // 
            btnBrowseInput.Location = new Point(370, 35);
            btnBrowseInput.Name = "btnBrowseInput";
            btnBrowseInput.Size = new Size(95, 23);
            btnBrowseInput.TabIndex = 2;
            btnBrowseInput.Text = "Обзор...";
            btnBrowseInput.Click += btnBrowseInput_Click;
            // 
            // btnBrowseOutput
            // 
            btnBrowseOutput.Location = new Point(370, 83);
            btnBrowseOutput.Name = "btnBrowseOutput";
            btnBrowseOutput.Size = new Size(95, 23);
            btnBrowseOutput.TabIndex = 3;
            btnBrowseOutput.Text = "Обзор...";
            btnBrowseOutput.Click += btnBrowseOutput_Click;
            // 
            // lblInputFile
            // 
            lblInputFile.Location = new Point(12, 15);
            lblInputFile.Name = "lblInputFile";
            lblInputFile.Size = new Size(100, 23);
            lblInputFile.TabIndex = 4;
            lblInputFile.Text = "Входной файл:";
            // 
            // lblOutputFile
            // 
            lblOutputFile.Location = new Point(12, 57);
            lblOutputFile.Name = "lblOutputFile";
            lblOutputFile.Size = new Size(100, 23);
            lblOutputFile.TabIndex = 5;
            lblOutputFile.Text = "Выходной файл:";
            // 
            // btnSaveInput
            // 
            btnSaveInput.BackColor = Color.DarkCyan;
            btnSaveInput.Location = new Point(480, 218);
            btnSaveInput.Name = "btnSaveInput";
            btnSaveInput.Size = new Size(100, 25);
            btnSaveInput.TabIndex = 18;
            btnSaveInput.Text = "Сохранить";
            btnSaveInput.UseVisualStyleBackColor = false;
            btnSaveInput.Click += btnSaveInput_Click;
            // 
            // btnSaveOutput
            // 
            btnSaveOutput.BackColor = Color.DarkCyan;
            btnSaveOutput.Location = new Point(480, 347);
            btnSaveOutput.Name = "btnSaveOutput";
            btnSaveOutput.Size = new Size(100, 25);
            btnSaveOutput.TabIndex = 19;
            btnSaveOutput.Text = "Сохранить";
            btnSaveOutput.UseVisualStyleBackColor = false;
            btnSaveOutput.Click += btnSaveOutput_Click;
            // 
            // btnViewBinary
            // 
            btnViewBinary.BackColor = Color.MediumSeaGreen;
            btnViewBinary.Location = new Point(480, 285);
            btnViewBinary.Name = "btnViewBinary";
            btnViewBinary.Size = new Size(100, 25);
            btnViewBinary.TabIndex = 20;
            btnViewBinary.Text = "Просмотр";
            btnViewBinary.UseVisualStyleBackColor = false;
            btnViewBinary.Click += btnViewBinary_Click;
            // 
            // MainForm1
            // 
            ClientSize = new Size(600, 500);
            Controls.Add(txtInputFile);
            Controls.Add(txtOutputFile);
            Controls.Add(btnBrowseInput);
            Controls.Add(btnBrowseOutput);
            Controls.Add(lblInputFile);
            Controls.Add(lblOutputFile);
            Controls.Add(txtInput);
            Controls.Add(txtOutput);
            Controls.Add(txtLog);
            Controls.Add(btnOpenFile);
            Controls.Add(btnEncrypt);
            Controls.Add(btnDecrypt);
            Controls.Add(comboMode);
            Controls.Add(lblInput);
            Controls.Add(lblOutput);
            Controls.Add(lblLog);
            Controls.Add(lblMode);
            Controls.Add(btnSaveInput);
            Controls.Add(btnSaveOutput);
            Controls.Add(btnViewBinary);
            Name = "MainForm1";
            Text = "STB 34.101.31-2011 Шифрование";
            ResumeLayout(false);
            PerformLayout();
        }
    }
}
