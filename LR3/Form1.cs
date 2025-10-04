using System;
using System.IO;
using System.Numerics;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows.Forms;

namespace LR3
{
    public partial class MainForm1 : Form
    {
        public MainForm1()
        {
            InitializeComponent();
        }

        private void Log(string s)
        {
            txtStatus.AppendText($"[{DateTime.Now:HH:mm:ss}] {s}\r\n");
        }

        #region Events

        private void BtnBrowsePub_Click(object sender, EventArgs e)
        {
            using var dlg = new SaveFileDialog { Filter = "JSON files|*.json|All files|*.*", FileName = "public.json" };
            if (dlg.ShowDialog() == DialogResult.OK) txtPubPath.Text = dlg.FileName;
        }

        private void BtnBrowsePriv_Click(object sender, EventArgs e)
        {
            using var dlg = new SaveFileDialog { Filter = "JSON files|*.json|All files|*.*", FileName = "private.json" };
            if (dlg.ShowDialog() == DialogResult.OK) txtPrivPath.Text = dlg.FileName;
        }

        private void BtnBrowseInput_Click(object sender, EventArgs e)
        {
            using var dlg = new OpenFileDialog { Filter = "All files|*.*" };
            if (dlg.ShowDialog() == DialogResult.OK) txtInputPath.Text = dlg.FileName;
        }

        private void BtnBrowseOutput_Click(object sender, EventArgs e)
        {
            using var dlg = new SaveFileDialog { Filter = "All files|*.*", FileName = "output.bin" };
            if (dlg.ShowDialog() == DialogResult.OK) txtOutputPath.Text = dlg.FileName;
        }

        // Асинхронная генерация ключей (не блокирует UI)
        private async void BtnGenKeys_Click(object sender, EventArgs e)
        {
            try
            {
                int bits = (int)nudBits.Value;

                if (string.IsNullOrWhiteSpace(txtPubPath.Text) || string.IsNullOrWhiteSpace(txtPrivPath.Text))
                {
                    Log("Error: укажите пути для публичного и приватного ключей в полях Public/Private.");
                    return;
                }

                btnGenKeys.Enabled = false;
                Log($"Starting generation of {bits}-bit keypair...");

                (BigInteger n, BigInteger p, BigInteger q) keys;
                try
                {
                    keys = await Task.Run(() => Rabin.GenerateKeys(bits));
                }
                catch (Exception ex)
                {
                    Log("Error during key generation: " + ex.Message);
                    return;
                }
                var (n, p, q) = keys;

                var pub = new RabinKeyPair { n = Utils.ToHex(n), p = null, q = null };
                var priv = new RabinKeyPair { n = Utils.ToHex(n), p = Utils.ToHex(p), q = Utils.ToHex(q) };
                File.WriteAllText(txtPubPath.Text, JsonSerializer.Serialize(pub, new JsonSerializerOptions { WriteIndented = true }));
                File.WriteAllText(txtPrivPath.Text, JsonSerializer.Serialize(priv, new JsonSerializerOptions { WriteIndented = true }));
                Log($"Keys saved: public={txtPubPath.Text}, private={txtPrivPath.Text}");
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
            }
            finally
            {
                btnGenKeys.Enabled = true;
            }
        }

        private void BtnEncrypt_Click(object sender, EventArgs e)
        {
            try
            {
                using var ofd = new OpenFileDialog { Filter = "All files|*.*" };
                if (ofd.ShowDialog() != DialogResult.OK) return;
                string infile = ofd.FileName;

                using var ofdPub = new OpenFileDialog { Filter = "JSON files|*.json|All files|*.*" };
                if (ofdPub.ShowDialog() != DialogResult.OK) return;
                string pubFile = ofdPub.FileName;

                using var sfd = new SaveFileDialog { Filter = "Cipher files|*.bin|All files|*.*", FileName = Path.GetFileNameWithoutExtension(infile) + ".enc" };
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string outfile = sfd.FileName;

                var pub = JsonSerializer.Deserialize<RabinKeyPair>(File.ReadAllText(pubFile));
                if (pub == null || string.IsNullOrWhiteSpace(pub.n)) throw new Exception("Invalid public key file");
                BigInteger n = Utils.FromHex(pub.n);
                Log($"Encrypting {Path.GetFileName(infile)} -> {Path.GetFileName(outfile)}");
                EncryptFile(infile, outfile, n);
                Log("Encryption finished.");
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
            }
        }

        private void BtnDecrypt_Click(object sender, EventArgs e)
        {
            try
            {
                using var ofd = new OpenFileDialog { Filter = "Cipher files|*.bin|All files|*.*" };
                if (ofd.ShowDialog() != DialogResult.OK) return;
                string infile = ofd.FileName;

                using var ofdPriv = new OpenFileDialog { Filter = "JSON files|*.json|All files|*.*" };
                if (ofdPriv.ShowDialog() != DialogResult.OK) return;
                string privFile = ofdPriv.FileName;

                using var sfd = new SaveFileDialog { Filter = "All files|*.*", FileName = Path.GetFileNameWithoutExtension(infile) + ".dec" };
                if (sfd.ShowDialog() != DialogResult.OK) return;
                string outfile = sfd.FileName;

                var priv = JsonSerializer.Deserialize<RabinKeyPair>(File.ReadAllText(privFile));
                if (priv == null || string.IsNullOrWhiteSpace(priv.p) || string.IsNullOrWhiteSpace(priv.q)) throw new Exception("Invalid private key file");
                BigInteger p = Utils.FromHex(priv.p);
                BigInteger q = Utils.FromHex(priv.q);

                Log($"Decrypting {Path.GetFileName(infile)} -> {Path.GetFileName(outfile)}");

                // Простая валидация заголовка - чтобы не пытаться дешифровать обычный текстовый файл
                using (var br = new BinaryReader(File.Open(infile, FileMode.Open)))
                {
                    long remaining = br.BaseStream.Length - br.BaseStream.Position;
                    if (remaining < 8) throw new Exception("Invalid cipher file (too short).");
                    int blockSize = br.ReadInt32();
                    int nlen = br.ReadInt32();
                    if (blockSize <= 0 || blockSize > 1_000_000) throw new Exception("Invalid cipher file: block size looks incorrect.");
                    if (nlen <= 0 || nlen > 1_000_000) throw new Exception("Invalid cipher file: modulus length looks incorrect.");
                }

                DecryptFile(infile, outfile, p, q);
                Log("Decryption finished.");
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
            }
        }

        // AutoRun: создаёт все выходные файлы автоматически в Desktop\RabinOutput
        private async void BtnAutoRun_Click(object sender, EventArgs e)
        {
            try
            {
                string inputFile = "Privet.txt";
                if (!File.Exists(inputFile))
                {
                    File.WriteAllText(inputFile, "Test message for Rabin encryption!");
                    Log("Created test file: " + inputFile);
                }

                string baseDir = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "RabinOutput");
                Directory.CreateDirectory(baseDir);

                string pubFile = Path.Combine(baseDir, "public.json");
                string privFile = Path.Combine(baseDir, "private.json");
                string encFile = Path.Combine(baseDir, "encrypted.bin");
                string decFile = Path.Combine(baseDir, "decrypted.txt");

                Log("Generating keys...");
                btnGenKeys.Enabled = false;
                (BigInteger n, BigInteger p, BigInteger q) keys;
                try
                {
                    keys = await Task.Run(() => Rabin.GenerateKeys((int)nudBits.Value));
                }
                catch (Exception ex)
                {
                    Log("Error during key generation: " + ex.Message);
                    btnGenKeys.Enabled = true;
                    return;
                }
                var (n, p, q) = keys;
                File.WriteAllText(pubFile, JsonSerializer.Serialize(new RabinKeyPair { n = Utils.ToHex(n), p = null, q = null }, new JsonSerializerOptions { WriteIndented = true }));
                File.WriteAllText(privFile, JsonSerializer.Serialize(new RabinKeyPair { n = Utils.ToHex(n), p = Utils.ToHex(p), q = Utils.ToHex(q) }, new JsonSerializerOptions { WriteIndented = true }));
                Log("Keys generated.");

                Log("Encrypting file...");
                EncryptFile(inputFile, encFile, n);
                Log("Encryption finished: " + encFile);

                Log("Decrypting file...");
                DecryptFile(encFile, decFile, p, q);
                Log("Decryption finished: " + decFile);

                btnGenKeys.Enabled = true;
                MessageBox.Show("All files created in: " + baseDir);
            }
            catch (Exception ex)
            {
                Log("Error: " + ex.Message);
                btnGenKeys.Enabled = true;
            }
        }

        #endregion

        #region File encryption/decryption

        // Формат файла: [int32 blockSize][int32 nLength][nBytes] { per-block: [int32 cLen][cBytes] }
        private void EncryptFile(string inFile, string outFile, BigInteger n)
        {
            byte[] data = File.ReadAllBytes(inFile);
            int nbits = (int)n.GetBitLength();
            int maxBlockBytes = (nbits - 8) / 8;
            if (maxBlockBytes <= 0) throw new Exception("Modulus too small for encryption; increase key size.");
            using var bw = new BinaryWriter(File.Open(outFile, FileMode.Create));
            bw.Write((Int32)maxBlockBytes);
            byte[] nbytes = Rabin.ToBytesUnsigned(n);
            bw.Write((Int32)nbytes.Length);
            bw.Write(nbytes);

            for (int pos = 0; pos < data.Length; pos += maxBlockBytes)
            {
                int len = Math.Min(maxBlockBytes, data.Length - pos);
                byte[] block = new byte[len]; Array.Copy(data, pos, block, 0, len);
                BigInteger c = Rabin.EncryptBlock(block, n);
                byte[] cbytes = Rabin.ToBytesUnsigned(c);
                bw.Write((Int32)cbytes.Length);
                bw.Write(cbytes);
            }
        }

        private void DecryptFile(string inFile, string outFile, BigInteger p, BigInteger q)
        {
            using var br = new BinaryReader(File.Open(inFile, FileMode.Open));
            int blockSize = br.ReadInt32();
            int nlen = br.ReadInt32();

            if (nlen <= 0 || nlen > 1_000_000) throw new Exception("Invalid modulus length in cipher file.");
            byte[] nbytes = br.ReadBytes(nlen);
            if (nbytes.Length != nlen) throw new Exception("Unexpected end of file while reading modulus.");

            BigInteger n = Rabin.FromBytesUnsigned(nbytes);
            using var ms = new MemoryStream();
            while (br.BaseStream.Position < br.BaseStream.Length)
            {
                // Безопасное чтение длины блока
                if (br.BaseStream.Length - br.BaseStream.Position < 4) throw new Exception("Invalid cipher file: unexpected end while reading block length.");
                int clen = br.ReadInt32();
                if (clen < 0 || clen > br.BaseStream.Length - br.BaseStream.Position) throw new Exception("Invalid cipher block length.");
                byte[] cbytes = br.ReadBytes(clen);
                if (cbytes.Length != clen) throw new Exception("Invalid cipher file: unexpected end while reading block data.");
                BigInteger c = Rabin.FromBytesUnsigned(cbytes);

                byte[] plain = Rabin.DecryptBlock(c, p, q);
                if (plain != null && plain.Length > 0)
                    ms.Write(plain, 0, plain.Length);
            }
            File.WriteAllBytes(outFile, ms.ToArray());
        }

        #endregion

        #region Designer (InitializeComponent)

        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.Label lblBits;
        private System.Windows.Forms.NumericUpDown nudBits;
        private System.Windows.Forms.Button btnGenKeys;
        private System.Windows.Forms.TextBox txtPubPath;
        private System.Windows.Forms.Button btnBrowsePub;
        private System.Windows.Forms.TextBox txtPrivPath;
        private System.Windows.Forms.Button btnBrowsePriv;
        private System.Windows.Forms.Button btnEncrypt;
        private System.Windows.Forms.Button btnDecrypt;
        private System.Windows.Forms.TextBox txtStatus;

        private System.Windows.Forms.TextBox txtInputPath;
        private System.Windows.Forms.Button btnBrowseInput;
        private System.Windows.Forms.TextBox txtOutputPath;
        private System.Windows.Forms.Button btnBrowseOutput;
        private System.Windows.Forms.Label lblInput;
        private System.Windows.Forms.Label lblOutput;

        // Новая кнопка AutoRun
        private System.Windows.Forms.Button btnAutoRun;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();

            this.lblBits = new System.Windows.Forms.Label();
            this.nudBits = new System.Windows.Forms.NumericUpDown();
            this.btnGenKeys = new System.Windows.Forms.Button();
            this.txtPubPath = new System.Windows.Forms.TextBox();
            this.btnBrowsePub = new System.Windows.Forms.Button();
            this.txtPrivPath = new System.Windows.Forms.TextBox();
            this.btnBrowsePriv = new System.Windows.Forms.Button();
            this.btnEncrypt = new System.Windows.Forms.Button();
            this.btnDecrypt = new System.Windows.Forms.Button();
            this.txtStatus = new System.Windows.Forms.TextBox();

            this.txtInputPath = new System.Windows.Forms.TextBox();
            this.btnBrowseInput = new System.Windows.Forms.Button();
            this.txtOutputPath = new System.Windows.Forms.TextBox();
            this.btnBrowseOutput = new System.Windows.Forms.Button();
            this.lblInput = new System.Windows.Forms.Label();
            this.lblOutput = new System.Windows.Forms.Label();

            this.btnAutoRun = new System.Windows.Forms.Button();

            ((System.ComponentModel.ISupportInitialize)(this.nudBits)).BeginInit();
            this.SuspendLayout();

            // 
            // lblBits
            // 
            this.lblBits.AutoSize = true;
            this.lblBits.Location = new System.Drawing.Point(12, 14);
            this.lblBits.Name = "lblBits";
            this.lblBits.Size = new System.Drawing.Size(50, 15);
            this.lblBits.TabIndex = 0;
            this.lblBits.Text = "Key bits:";

            // 
            // nudBits
            // 
            this.nudBits.Location = new System.Drawing.Point(80, 10);
            this.nudBits.Minimum = 512;
            this.nudBits.Maximum = 8192;
            this.nudBits.Value = 2048;
            this.nudBits.Name = "nudBits";
            this.nudBits.Size = new System.Drawing.Size(100, 23);
            this.nudBits.TabIndex = 1;

            // 
            // btnGenKeys
            // 
            this.btnGenKeys.Location = new System.Drawing.Point(200, 8);
            this.btnGenKeys.Name = "btnGenKeys";
            this.btnGenKeys.Size = new System.Drawing.Size(140, 26);
            this.btnGenKeys.TabIndex = 2;
            this.btnGenKeys.Text = "Generate Keys";
            this.btnGenKeys.UseVisualStyleBackColor = true;
            this.btnGenKeys.Click += new System.EventHandler(this.BtnGenKeys_Click);

            // 
            // txtPubPath
            // 
            this.txtPubPath.Location = new System.Drawing.Point(12, 50);
            this.txtPubPath.Name = "txtPubPath";
            this.txtPubPath.Size = new System.Drawing.Size(560, 23);
            this.txtPubPath.TabIndex = 3;
            this.txtPubPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "public.json");

            // 
            // btnBrowsePub
            // 
            this.btnBrowsePub.Location = new System.Drawing.Point(580, 48);
            this.btnBrowsePub.Name = "btnBrowsePub";
            this.btnBrowsePub.Size = new System.Drawing.Size(80, 26);
            this.btnBrowsePub.TabIndex = 4;
            this.btnBrowsePub.Text = "Browse...";
            this.btnBrowsePub.UseVisualStyleBackColor = true;
            this.btnBrowsePub.Click += new System.EventHandler(this.BtnBrowsePub_Click);

            // 
            // txtPrivPath
            // 
            this.txtPrivPath.Location = new System.Drawing.Point(12, 88);
            this.txtPrivPath.Name = "txtPrivPath";
            this.txtPrivPath.Size = new System.Drawing.Size(560, 23);
            this.txtPrivPath.TabIndex = 5;
            this.txtPrivPath.Text = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Desktop), "private.json");

            // 
            // btnBrowsePriv
            // 
            this.btnBrowsePriv.Location = new System.Drawing.Point(580, 86);
            this.btnBrowsePriv.Name = "btnBrowsePriv";
            this.btnBrowsePriv.Size = new System.Drawing.Size(80, 26);
            this.btnBrowsePriv.TabIndex = 6;
            this.btnBrowsePriv.Text = "Browse...";
            this.btnBrowsePriv.UseVisualStyleBackColor = true;
            this.btnBrowsePriv.Click += new System.EventHandler(this.BtnBrowsePriv_Click);

            // 
            // lblInput
            // 
            this.lblInput.AutoSize = true;
            this.lblInput.Location = new System.Drawing.Point(12, 126);
            this.lblInput.Name = "lblInput";
            this.lblInput.Size = new System.Drawing.Size(63, 15);
            this.lblInput.TabIndex = 20;
            this.lblInput.Text = "Input file:";

            // 
            // txtInputPath
            // 
            this.txtInputPath.Location = new System.Drawing.Point(80, 122);
            this.txtInputPath.Name = "txtInputPath";
            this.txtInputPath.Size = new System.Drawing.Size(492, 23);
            this.txtInputPath.TabIndex = 21;

            // 
            // btnBrowseInput
            // 
            this.btnBrowseInput.Location = new System.Drawing.Point(580, 120);
            this.btnBrowseInput.Name = "btnBrowseInput";
            this.btnBrowseInput.Size = new System.Drawing.Size(80, 26);
            this.btnBrowseInput.TabIndex = 22;
            this.btnBrowseInput.Text = "Browse...";
            this.btnBrowseInput.UseVisualStyleBackColor = true;
            this.btnBrowseInput.Click += new System.EventHandler(this.BtnBrowseInput_Click);

            // 
            // lblOutput
            // 
            this.lblOutput.AutoSize = true;
            this.lblOutput.Location = new System.Drawing.Point(12, 164);
            this.lblOutput.Name = "lblOutput";
            this.lblOutput.Size = new System.Drawing.Size(74, 15);
            this.lblOutput.TabIndex = 23;
            this.lblOutput.Text = "Output file:";

            // 
            // txtOutputPath
            // 
            this.txtOutputPath.Location = new System.Drawing.Point(80, 160);
            this.txtOutputPath.Name = "txtOutputPath";
            this.txtOutputPath.Size = new System.Drawing.Size(492, 23);
            this.txtOutputPath.TabIndex = 24;

            // 
            // btnBrowseOutput
            // 
            this.btnBrowseOutput.Location = new System.Drawing.Point(580, 158);
            this.btnBrowseOutput.Name = "btnBrowseOutput";
            this.btnBrowseOutput.Size = new System.Drawing.Size(80, 26);
            this.btnBrowseOutput.TabIndex = 25;
            this.btnBrowseOutput.Text = "Browse...";
            this.btnBrowseOutput.UseVisualStyleBackColor = true;
            this.btnBrowseOutput.Click += new System.EventHandler(this.BtnBrowseOutput_Click);

            // 
            // btnEncrypt
            // 
            this.btnEncrypt.Location = new System.Drawing.Point(12, 200);
            this.btnEncrypt.Name = "btnEncrypt";
            this.btnEncrypt.Size = new System.Drawing.Size(120, 26);
            this.btnEncrypt.TabIndex = 7;
            this.btnEncrypt.Text = "Encrypt";
            this.btnEncrypt.UseVisualStyleBackColor = true;
            this.btnEncrypt.Click += new System.EventHandler(this.BtnEncrypt_Click);

            // 
            // btnDecrypt
            // 
            this.btnDecrypt.Location = new System.Drawing.Point(140, 200);
            this.btnDecrypt.Name = "btnDecrypt";
            this.btnDecrypt.Size = new System.Drawing.Size(120, 26);
            this.btnDecrypt.TabIndex = 8;
            this.btnDecrypt.Text = "Decrypt";
            this.btnDecrypt.UseVisualStyleBackColor = true;
            this.btnDecrypt.Click += new System.EventHandler(this.BtnDecrypt_Click);

            // 
            // btnAutoRun
            // 
            this.btnAutoRun.Location = new System.Drawing.Point(280, 200);
            this.btnAutoRun.Name = "btnAutoRun";
            this.btnAutoRun.Size = new System.Drawing.Size(120, 26);
            this.btnAutoRun.TabIndex = 10;
            this.btnAutoRun.Text = "Auto Run";
            this.btnAutoRun.UseVisualStyleBackColor = true;
            this.btnAutoRun.Click += new System.EventHandler(this.BtnAutoRun_Click);

            // 
            // txtStatus
            // 
            this.txtStatus.Location = new System.Drawing.Point(12, 238);
            this.txtStatus.Multiline = true;
            this.txtStatus.Name = "txtStatus";
            this.txtStatus.ReadOnly = true;
            this.txtStatus.ScrollBars = System.Windows.Forms.ScrollBars.Vertical;
            this.txtStatus.Size = new System.Drawing.Size(700, 140);
            this.txtStatus.TabIndex = 9;

            // 
            // MainForm1
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.ClientSize = new System.Drawing.Size(760, 400);
            this.Controls.Add(this.lblBits);
            this.Controls.Add(this.nudBits);
            this.Controls.Add(this.btnGenKeys);
            this.Controls.Add(this.txtPubPath);
            this.Controls.Add(this.btnBrowsePub);
            this.Controls.Add(this.txtPrivPath);
            this.Controls.Add(this.btnBrowsePriv);

            this.Controls.Add(this.lblInput);
            this.Controls.Add(this.txtInputPath);
            this.Controls.Add(this.btnBrowseInput);
            this.Controls.Add(this.lblOutput);
            this.Controls.Add(this.txtOutputPath);
            this.Controls.Add(this.btnBrowseOutput);

            this.Controls.Add(this.btnEncrypt);
            this.Controls.Add(this.btnDecrypt);
            this.Controls.Add(this.btnAutoRun);
            this.Controls.Add(this.txtStatus);
            this.Name = "MainForm1";
            this.Text = "Rabin Crypto - Autonomous";
            ((System.ComponentModel.ISupportInitialize)(this.nudBits)).EndInit();
            this.ResumeLayout(false);
            this.PerformLayout();
        }

        #endregion
    }
}
