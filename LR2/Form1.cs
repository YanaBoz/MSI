using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Windows.Forms;

namespace STBEncryptionApp
{
    public partial class MainForm1 : Form
    {
        private byte[] loadedBytes = null;
        private string loadedPath = null;

        public MainForm1()
        {
            InitializeComponent();
            comboMode.SelectedIndex = 1; // CFB по умолчанию
        }

        private void btnBrowseInput_Click(object sender, EventArgs e)
        {
            using OpenFileDialog ofd = new OpenFileDialog() { Filter = "All files|*.*" };
            if (ofd.ShowDialog() == DialogResult.OK)
            {
                txtInputFile.Text = ofd.FileName;
            }
        }

        private void btnBrowseOutput_Click(object sender, EventArgs e)
        {
            using SaveFileDialog sfd = new SaveFileDialog() { Filter = "All files|*.*" };
            if (sfd.ShowDialog() == DialogResult.OK)
            {
                txtOutputFile.Text = sfd.FileName;
            }
        }

        private void btnOpenFile_Click(object sender, EventArgs e)
        {
            try
            {
                string path = txtInputFile.Text;
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    MessageBox.Show("Укажите корректный входной файл.");
                    return;
                }
                loadedBytes = File.ReadAllBytes(path);
                loadedPath = path;
                try
                {
                    txtInput.Text = Encoding.UTF8.GetString(loadedBytes);
                }
                catch
                {
                    txtInput.Text = $"(Файл загружен, но не является UTF-8 текстом; {loadedBytes.Length} байт)";
                }
                Log($"Загружен: {path} ({loadedBytes.Length} байт)");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка загрузки: " + ex.Message);
            }
        }

        private void btnSaveInput_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtOutputFile.Text))
                {
                    MessageBox.Show("Укажите путь для сохранения в поле 'Выходной файл'.");
                    return;
                }
                File.WriteAllText(txtOutputFile.Text, txtInput.Text, Encoding.UTF8);
                Log($"Сохранён исходный текст в {txtOutputFile.Text}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void btnSaveOutput_Click(object sender, EventArgs e)
        {
            try
            {
                if (string.IsNullOrWhiteSpace(txtOutputFile.Text))
                {
                    MessageBox.Show("Укажите путь для сохранения в поле 'Выходной файл'.");
                    return;
                }
                File.WriteAllText(txtOutputFile.Text, txtOutput.Text, Encoding.UTF8);
                Log($"Сохранён результат в {txtOutputFile.Text}");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка сохранения: " + ex.Message);
            }
        }

        private void btnViewBinary_Click(object sender, EventArgs e)
        {
            if (loadedBytes == null)
            {
                MessageBox.Show("Сначала загрузите файл.");
                return;
            }
            string hex = Utils.BytesToHex(loadedBytes);
            string b64 = Convert.ToBase64String(loadedBytes);
            string textView;
            try { textView = Encoding.UTF8.GetString(loadedBytes); }
            catch { textView = "(не текст UTF-8)"; }

            using BinaryViewForm bv = new BinaryViewForm(hex, b64, textView);
            bv.ShowDialog();
        }

        private void btnEncrypt_Click(object sender, EventArgs e)
        {
            try
            {
                if (loadedBytes == null)
                {
                    MessageBox.Show("Сначала загрузите входной файл.");
                    return;
                }

                using KeyIvForm kif = new KeyIvForm();
                if (kif.ShowDialog() != DialogResult.OK) return;
                byte[] key = kif.KeyBytes;
                byte[] iv = kif.IVBytes;

                if (key == null || key.Length != 32) { MessageBox.Show("Ключ должен быть 32 байта (256 бит)."); return; }
                if (iv == null || iv.Length != 16) { MessageBox.Show("IV должен быть 16 байт (128 бит)."); return; }

                string mode = comboMode.SelectedItem?.ToString() ?? "CFB";

                byte[] result;
                using (var bel = new BelTBlockCipher(key))
                {
                    switch (mode)
                    {
                        case "CBC":
                            result = CipherModes.EncryptCBC(bel, iv, loadedBytes);
                            break;
                        case "CFB":
                            result = CipherModes.EncryptCFB(bel, iv, loadedBytes);
                            break;
                        case "OFB":
                            result = CipherModes.EncryptOFB(bel, iv, loadedBytes);
                            break;
                        default:
                            throw new InvalidOperationException("Неизвестный режим.");
                    }
                }

                txtOutput.Text = Convert.ToBase64String(result);
                Log($"Шифрование ({mode}) выполнено. Результат: {result.Length} байт. Отображается в base64.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при шифровании: " + ex.Message);
                Log("Ошибка шифрования: " + ex.Message);
            }
        }

        private void btnDecrypt_Click(object sender, EventArgs e)
        {
            try
            {
                byte[] ciphertext = null;
                if (!string.IsNullOrWhiteSpace(txtOutput.Text))
                {
                    try
                    {
                        ciphertext = Convert.FromBase64String(txtOutput.Text.Trim());
                    }
                    catch { /* ignore */ }
                }

                if (ciphertext == null)
                {
                    if (string.IsNullOrWhiteSpace(txtInputFile.Text) || !File.Exists(txtInputFile.Text))
                    {
                        MessageBox.Show("Укажите файл с шифртекстом (или вставьте base64 в поле 'Результат').");
                        return;
                    }
                    ciphertext = File.ReadAllBytes(txtInputFile.Text);
                }

                using KeyIvForm kif = new KeyIvForm();
                if (kif.ShowDialog() != DialogResult.OK) return;
                byte[] key = kif.KeyBytes;
                byte[] iv = kif.IVBytes;
                if (key == null || key.Length != 32) { MessageBox.Show("Ключ должен быть 32 байта (256 бит)."); return; }
                if (iv == null || iv.Length != 16) { MessageBox.Show("IV должен быть 16 байт (128 бит)."); return; }

                string mode = comboMode.SelectedItem?.ToString() ?? "CFB";

                byte[] plain;
                using (var bel = new BelTBlockCipher(key))
                {
                    switch (mode)
                    {
                        case "CBC":
                            plain = CipherModes.DecryptCBC(bel, iv, ciphertext);
                            break;
                        case "CFB":
                            plain = CipherModes.DecryptCFB(bel, iv, ciphertext);
                            break;
                        case "OFB":
                            plain = CipherModes.DecryptOFB(bel, iv, ciphertext);
                            break;
                        default:
                            throw new InvalidOperationException("Неизвестный режим.");
                    }
                }

                try
                {
                    txtOutput.Text = Encoding.UTF8.GetString(plain);
                }
                catch
                {
                    txtOutput.Text = "(декодирование в UTF-8 не удалось) " + Utils.BytesToHex(plain);
                }

                Log($"Дешифрование ({mode}) выполнено. Результат: {plain.Length} байт.");
            }
            catch (Exception ex)
            {
                MessageBox.Show("Ошибка при дешифровании: " + ex.Message);
                Log("Ошибка дешифрования: " + ex.Message);
            }
        }

        private void Log(string msg)
        {
            txtLog.AppendText($"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] {msg}{Environment.NewLine}");
        }
    }
}
