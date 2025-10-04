using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;
using SWF = System.Windows.Forms;
using System.Threading.Tasks;

namespace GostGammaApp
{
    static class Program
    {
        [STAThread]
        static void Main()
        {
            SWF.Application.EnableVisualStyles();
            SWF.Application.SetCompatibleTextRenderingDefault(false);
            SWF.Application.Run(new MainForm());
        }
    }

    public class MainForm : SWF.Form
    {
        private SWF.TextBox txtInputFile;
        private SWF.Button btnBrowseIn;
        private SWF.TextBox txtOutputFile;
        private SWF.Button btnBrowseOut;
        private SWF.TextBox txtKey;
        private SWF.TextBox txtIV;
        private SWF.Button btnEncrypt;
        private SWF.Button btnDecrypt;
        private SWF.ProgressBar progressBar;
        private SWF.Label lblStatus;

        private SWF.Button btnGenKey;
        private SWF.Button btnViewContent;
        private SWF.RichTextBox rtbInputContent;
        private SWF.RichTextBox rtbOutputContent;
        private SWF.TextBox txtLog;
        private SWF.Button btnClearLog;
        private SWF.Button btnSaveInputChanges;
        private SWF.Button btnSaveOutputChanges;

        public MainForm()
        {
            Text = "GOST 28147-89 — гаммирование (файлы)";
            Width = 1100;
            Height = 760;
            StartPosition = SWF.FormStartPosition.CenterScreen;

            InitializeComponents();
        }

        private void InitializeComponents()
        {
            var lblIn = new SWF.Label() { Left = 10, Top = 15, Text = "Входной файл:", AutoSize = true };
            txtInputFile = new SWF.TextBox() { Left = 110, Top = 12, Width = 520 };
            btnBrowseIn = new SWF.Button() { Left = 640, Top = 10, Text = "Обзор" };
            btnBrowseIn.Click += (s, e) => { using var ofd = new SWF.OpenFileDialog(); if (ofd.ShowDialog() == SWF.DialogResult.OK) txtInputFile.Text = ofd.FileName; };

            var lblOut = new SWF.Label() { Left = 10, Top = 50, Text = "Выходной файл:", AutoSize = true };
            txtOutputFile = new SWF.TextBox() { Left = 110, Top = 47, Width = 520 };
            btnBrowseOut = new SWF.Button() { Left = 640, Top = 45, Text = "Обзор" };
            btnBrowseOut.Click += (s, e) => { using var sfd = new SWF.SaveFileDialog(); if (sfd.ShowDialog() == SWF.DialogResult.OK) txtOutputFile.Text = sfd.FileName; };

            var lblKey = new SWF.Label() { Left = 10, Top = 90, Text = "Ключ (HEX, 64 hex):", AutoSize = true };
            txtKey = new SWF.TextBox() { Left = 150, Top = 87, Width = 480 };
            try { txtKey.PlaceholderText = "пример: 0123456789ABCDEF... (64 hex-симв.)"; } catch { }

            btnGenKey = new SWF.Button() { Left = 640, Top = 85, Width = 140, Text = "Сгенерировать ключ" };
            btnGenKey.Click += BtnGenKey_Click;

            var lblIV = new SWF.Label() { Left = 10, Top = 130, Text = "IV (HEX, 16 hex):", AutoSize = true };
            txtIV = new SWF.TextBox() { Left = 150, Top = 127, Width = 200 };
            try { txtIV.PlaceholderText = "пример: 0123456789ABCDEF"; } catch { }

            btnViewContent = new SWF.Button() { Left = 370, Top = 125, Width = 200, Text = "Показать содержимое (вход/выход)" };
            btnViewContent.Click += async (s, e) => await ShowBothPreviewsAsync();

            btnEncrypt = new SWF.Button() { Left = 110, Top = 170, Width = 140, Text = "Зашифровать" };
            btnDecrypt = new SWF.Button() { Left = 270, Top = 170, Width = 140, Text = "Расшифровать" };

            progressBar = new SWF.ProgressBar() { Left = 10, Top = 210, Width = 1060, Height = 22 };
            lblStatus = new SWF.Label() { Left = 10, Top = 240, Width = 1060, Height = 22, Text = string.Empty };

            var lblInputPreview = new SWF.Label() { Left = 10, Top = 270, Text = "Содержимое входного файла (редактируемое при текстовом формате):", AutoSize = true };
            rtbInputContent = new SWF.RichTextBox() { Left = 10, Top = 290, Width = 520, Height = 300, ReadOnly = true, WordWrap = false, ScrollBars = SWF.RichTextBoxScrollBars.Both };

            var lblOutputPreview = new SWF.Label() { Left = 540, Top = 270, Text = "Содержимое выходного файла (редактируемое при текстовом формате):", AutoSize = true };
            rtbOutputContent = new SWF.RichTextBox() { Left = 540, Top = 290, Width = 530, Height = 300, ReadOnly = true, WordWrap = false, ScrollBars = SWF.RichTextBoxScrollBars.Both };

            btnSaveInputChanges = new SWF.Button() { Left = 10, Top = 600, Width = 220, Text = "Сохранить изменения во входном файле" };
            btnSaveOutputChanges = new SWF.Button() { Left = 250, Top = 600, Width = 220, Text = "Сохранить изменения в выходном файле" };
            btnSaveInputChanges.Click += async (s, e) => await SavePreviewChangesAsync(isInput: true);
            btnSaveOutputChanges.Click += async (s, e) => await SavePreviewChangesAsync(isInput: false);

            txtLog = new SWF.TextBox() { Left = 10, Top = 640, Width = 940, Height = 70, Multiline = true, ReadOnly = true, ScrollBars = SWF.ScrollBars.Vertical };
            btnClearLog = new SWF.Button() { Left = 960, Top = 640, Width = 120, Height = 30, Text = "Очистить лог" };
            btnClearLog.Click += (s, e) => txtLog.Clear();

            btnEncrypt.Click += BtnEncrypt_Click;
            btnDecrypt.Click += BtnDecrypt_Click;

            Controls.AddRange(new SWF.Control[] {
                lblIn, txtInputFile, btnBrowseIn, lblOut, txtOutputFile, btnBrowseOut,
                lblKey, txtKey, btnGenKey, lblIV, txtIV, btnViewContent, btnEncrypt, btnDecrypt,
                progressBar, lblStatus, lblInputPreview, rtbInputContent, lblOutputPreview, rtbOutputContent,
                btnSaveInputChanges, btnSaveOutputChanges, txtLog, btnClearLog
            });
        }

        private void Log(string message)
        {
            if (InvokeRequired)
            {
                Invoke(new Action(() => Log(message)));
                return;
            }
            string timestamp = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            txtLog.AppendText($"[{timestamp}] {message}{Environment.NewLine}");
        }

        private void BtnGenKey_Click(object sender, EventArgs e)
        {
            try
            {
                byte[] key = new byte[32];
                byte[] iv = new byte[8];
                RandomNumberGenerator.Fill(key);
                RandomNumberGenerator.Fill(iv);
                txtKey.Text = BytesToHex(key);
                txtIV.Text = BytesToHex(iv);
                Log("Сгенерированы новый ключ и IV.");
            }
            catch (Exception ex)
            {
                Log("Ошибка при генерации ключа: " + ex.Message);
                SWF.MessageBox.Show("Ошибка при генерации ключа: " + ex.Message);
            }
        }

        private async Task ShowBothPreviewsAsync()
        {
            try
            {
                await LoadPreviewAsync(isInput: true);
                await LoadPreviewAsync(isInput: false);
            }
            catch (Exception ex)
            {
                Log("Ошибка при показе превью: " + ex.Message + "\n" + ex.StackTrace);
                SWF.MessageBox.Show("Ошибка при показе превью: " + ex.Message);
            }
        }

        private async Task LoadPreviewAsync(bool isInput)
        {
            string path = isInput ? txtInputFile.Text : txtOutputFile.Text;
            SWF.RichTextBox rtb = isInput ? rtbInputContent : rtbOutputContent;
            SWF.Button saveBtn = isInput ? btnSaveInputChanges : btnSaveOutputChanges;

            rtb.Clear();
            saveBtn.Enabled = false;
            if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
            {
                Log((isInput ? "Входной" : "Выходной") + " файл не указан или не найден: " + path);
                rtb.Text = "Файл не найден.";
                rtb.ReadOnly = true;
                return;
            }

            const int maxBytes = 1024 * 1024;

            int attempts = 4;
            for (int attempt = 1; attempt <= attempts; attempt++)
            {
                try
                {
                    using (var fs = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite))
                    {
                        int toRead = (int)Math.Min(maxBytes, fs.Length);
                        byte[] buf = new byte[toRead];
                        int read = await fs.ReadAsync(buf, 0, toRead);

                        bool likelyText = IsLikelyText(buf, read);
                        if (likelyText)
                        {
                            string text = Encoding.UTF8.GetString(buf, 0, read);
                            rtb.Text = text;
                            rtb.ReadOnly = false;
                            saveBtn.Enabled = true;
                            Log($"Показан файл '{path}' как текст (первые {read} байт). Полный размер: {fs.Length} байт.");
                        }
                        else
                        {
                            rtb.Text = BytesToHex(buf, read, group: 16);
                            rtb.ReadOnly = true;
                            saveBtn.Enabled = false;
                            Log($"Показан файл '{path}' в HEX (первые {read} байт, похоже на бинарный). Полный размер: {fs.Length} байт.");
                        }

                        if (fs.Length > maxBytes) rtb.AppendText($"{Environment.NewLine}{Environment.NewLine}--- Превью ограничено {maxBytes} байт ---");
                    }

                    return;
                }
                catch (IOException ioex)
                {
                    Log($"Попытка {attempt}/{attempts}: файл '{path}' занят другим процессом: {ioex.Message}");
                    if (attempt == attempts)
                    {
                        rtb.Text = "Не удалось открыть файл для предпросмотра — он занят другим процессом.";
                        rtb.ReadOnly = true;
                        saveBtn.Enabled = false;
                        return;
                    }
                    await Task.Delay(150 * attempt);
                }
                catch (Exception ex)
                {
                    Log("Ошибка при загрузке превью: " + ex.Message + "\n" + ex.StackTrace);
                    rtb.Text = "Ошибка при загрузке превью: " + ex.Message;
                    rtb.ReadOnly = true;
                    saveBtn.Enabled = false;
                    return;
                }
            }
        }

        private async Task SavePreviewChangesAsync(bool isInput)
        {
            try
            {
                string path = isInput ? txtInputFile.Text : txtOutputFile.Text;
                SWF.RichTextBox rtb = isInput ? rtbInputContent : rtbOutputContent;

                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    SWF.MessageBox.Show("Файл не найден, невозможно сохранить.");
                    Log("Попытка сохранить: файл не найден: " + path);
                    return;
                }

                if (rtb.ReadOnly)
                {
                    SWF.MessageBox.Show("Файл не доступен для редактирования (возможно бинарный). Сохранение запрещено.");
                    Log("Попытка сохранить: файл не доступен для редактирования: " + path);
                    return;
                }

                string text = rtb.Text;

                int attempts = 4;
                for (int attempt = 1; attempt <= attempts; attempt++)
                {
                    try
                    {
                        string tempPath = path + ".tmp";
                        await File.WriteAllTextAsync(tempPath, text, Encoding.UTF8);

                        string backupPath = path + ".bak";
                        File.Replace(tempPath, path, backupPath);
                        try { if (File.Exists(backupPath)) File.Delete(backupPath); } catch { }

                        Log("Сохранены изменения в файле: " + path);
                        SWF.MessageBox.Show("Изменения сохранены.");
                        return;
                    }
                    catch (IOException ioex)
                    {
                        Log($"Попытка {attempt}/{attempts}: не удалось сохранить файл '{path}' — занят: {ioex.Message}");
                        if (attempt == attempts)
                        {
                            SWF.MessageBox.Show("Не удалось сохранить файл — он занят другим процессом.");
                            return;
                        }
                        await Task.Delay(200 * attempt);
                    }
                }
            }
            catch (Exception ex)
            {
                Log("Ошибка при сохранении: " + ex.Message + "\n" + ex.StackTrace);
                SWF.MessageBox.Show("Ошибка при сохранении: " + ex.Message);
            }
        }

        private bool IsLikelyText(byte[] buf, int length)
        {
            int textChars = 0;
            int ctrlChars = 0;
            for (int i = 0; i < length; i++)
            {
                byte b = buf[i];
                if (b >= 0x20 && b <= 0x7E) textChars++;
                else if (b == 0x09 || b == 0x0A || b == 0x0D) textChars++;
                else if (b < 0x20) ctrlChars++;
            }
            if (length == 0) return true;
            return (ctrlChars * 1.0 / length) < 0.05;
        }

        private async void BtnEncrypt_Click(object sender, EventArgs e)
        {
            await ProcessFileAsync(encrypt: true);
        }

        private async void BtnDecrypt_Click(object sender, EventArgs e)
        {
            await ProcessFileAsync(encrypt: false);
        }

        private async Task ProcessFileAsync(bool encrypt)
        {
            try
            {
                Log((encrypt ? "Запущено шифрование" : "Запущено дешифрование") + ".");
                lblStatus.Text = "Проверка параметров...";

                string inputPath;
                string outputPath;

                if (encrypt)
                {
                    inputPath = txtInputFile.Text;
                    outputPath = txtOutputFile.Text;
                    if (!File.Exists(inputPath)) { SWF.MessageBox.Show("Входной файл не найден"); Log("Ошибка: входной файл не найден."); return; }
                    if (string.IsNullOrWhiteSpace(outputPath)) { SWF.MessageBox.Show("Укажите выходной файл"); Log("Ошибка: выходной файл не указан."); return; }
                }
                else
                {
                    inputPath = txtOutputFile.Text;
                    if (string.IsNullOrWhiteSpace(inputPath) || !File.Exists(inputPath)) { SWF.MessageBox.Show("Выходной файл не найден для дешифрования"); Log("Ошибка: выходной файл не найден для дешифрования."); return; }
                    outputPath = inputPath + ".dec.tmp";
                }

                var keyBytes = HexToBytes(txtKey.Text);
                if (keyBytes == null || keyBytes.Length != 32) { SWF.MessageBox.Show("Ключ неверного формата. Ожидается 32 байта (64 hex-символа)"); Log("Ключ неверного формата."); return; }
                var ivBytes = HexToBytes(txtIV.Text);
                if (ivBytes == null || ivBytes.Length != 8) { SWF.MessageBox.Show("IV неверного формата. Ожидается 8 байт (16 hex-символов)"); Log("IV неверного формата."); return; }

                lblStatus.Text = (encrypt ? "Шифрование..." : "Дешифрование...");
                btnEncrypt.Enabled = btnDecrypt.Enabled = btnGenKey.Enabled = btnViewContent.Enabled = false;

                var gost = new Gost28147(keyBytes);
                var gamma = new GostGamma(gost, ivBytes);

                const int bufSize = 64 * 1024;

                using (var inFs = new FileStream(inputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                using (var outFs = new FileStream(outputPath, FileMode.Create, FileAccess.Write, FileShare.None))
                {
                    long total = inFs.Length;
                    long processed = 0;
                    progressBar.Value = 0;

                    byte[] buffer = new byte[bufSize];
                    int read;
                    while ((read = await inFs.ReadAsync(buffer, 0, buffer.Length)) > 0)
                    {
                        byte[] outBuf = gamma.Process(buffer, 0, read);
                        await outFs.WriteAsync(outBuf, 0, outBuf.Length);
                        processed += read;
                        if (total > 0) progressBar.Value = (int)(processed * 100 / total);
                    }
                }

                if (!encrypt)
                {
                    bool success = false;
                    int attempts = 6;

                    for (int attempt = 1; attempt <= attempts; attempt++)
                    {
                        try
                        {
                            string backupPath = inputPath + ".bak";
                            File.Replace(outputPath, inputPath, backupPath, ignoreMetadataErrors: true);
                            try { if (File.Exists(backupPath)) File.Delete(backupPath); } catch { }
                            Log($"Файл '{inputPath}' успешно расшифрован и перезаписан (File.Replace).");
                            success = true;
                            break;
                        }
                        catch (IOException ioex)
                        {
                            Log($"Попытка {attempt}/{attempts}: замена через File.Replace не удалась — {ioex.Message}");
                            try
                            {
                                using (var dest = new FileStream(inputPath, FileMode.Open, FileAccess.Write, FileShare.None))
                                {
                                    dest.SetLength(0);
                                    using (var src = new FileStream(outputPath, FileMode.Open, FileAccess.Read, FileShare.Read))
                                    {
                                        await src.CopyToAsync(dest);
                                    }
                                }
                                try { File.Delete(outputPath); } catch { }
                                Log($"Файл '{inputPath}' успешно расшифрован и перезаписан (fallback CopyTo).");
                                success = true;
                                break;
                            }
                            catch (Exception ex2)
                            {
                                Log($"Fallback запись не удалась: {ex2.Message}");
                            }
                            if (attempt < attempts) await Task.Delay(250 * attempt);
                        }
                        catch (PlatformNotSupportedException)
                        {
                            try
                            {
                                if (File.Exists(inputPath)) File.Delete(inputPath);
                                File.Move(outputPath, inputPath);
                                Log($"Файл '{inputPath}' успешно расшифрован и перезаписан (Platform fallback).");
                                success = true;
                                break;
                            }
                            catch (Exception ex3)
                            {
                                Log($"Fallback Move не удался: {ex3.Message}");
                                if (attempt < attempts) await Task.Delay(250 * attempt);
                            }
                        }
                        catch (Exception ex)
                        {
                            Log($"Неожиданная ошибка при попытке перезаписи: {ex.Message}");
                            break;
                        }
                    }

                    if (!success)
                    {
                        SWF.MessageBox.Show("Не удалось перезаписать файл. Закройте все приложения, использующие файл, и повторите операцию.");
                        Log("Не удалось перезаписать файл после нескольких попыток — файл остаётся неизменным.");
                        lblStatus.Text = "Ошибка: файл занят другим процессом.";
                        return;
                    }
                }

                lblStatus.Text = "Готово.";
                Log((encrypt ? "Файл зашифрован" : "Файл расшифрован") + $". Выход: {(encrypt ? txtOutputFile.Text : inputPath)}");

                await LoadPreviewAsync(isInput: false);

                SWF.MessageBox.Show((encrypt ? "Файл зашифрован" : "Файл расшифрован"));
            }
            catch (Exception ex)
            {
                Log("Ошибка: " + ex.Message + "\n" + ex.StackTrace);
                SWF.MessageBox.Show("Ошибка: " + ex.Message);
                lblStatus.Text = "Ошибка: " + ex.Message;
            }
            finally
            {
                btnEncrypt.Enabled = btnDecrypt.Enabled = btnGenKey.Enabled = btnViewContent.Enabled = true;
            }
        }

        private byte[] HexToBytes(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return null;
            hex = hex.Trim();
            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex.Substring(2);
            hex = hex.Replace(" ", "");
            if (hex.Length % 2 != 0) return null;
            try
            {
                byte[] b = new byte[hex.Length / 2];
                for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                return b;
            }
            catch { return null; }
        }

        private string BytesToHex(byte[] data) => BytesToHex(data, data?.Length ?? 0);
        private string BytesToHex(byte[] data, int length, int group = 0)
        {
            if (data == null) return string.Empty;
            int len = Math.Min(length, data.Length);
            var sb = new StringBuilder();
            for (int i = 0; i < len; i++)
            {
                sb.Append(data[i].ToString("X2"));
                if (group > 0 && ((i + 1) % group == 0) && (i + 1 < len)) sb.Append(' ');
            }
            return sb.ToString();
        }
    }

    public class Gost28147
    {
        private readonly uint[] _key = new uint[8];
        private readonly byte[] _sbox;
        private static readonly byte[] DefaultSbox = new byte[] {
            4,10,9,2,13,8,0,14,6,11,1,12,7,15,5,3,
            14,11,4,12,6,13,15,10,2,3,8,1,0,7,5,9,
            5,8,1,13,10,3,4,2,14,15,12,7,6,0,9,11,
            7,13,10,1,0,8,9,15,14,4,6,12,11,2,5,3,
            6,12,7,1,5,15,13,8,4,10,9,14,0,3,11,2,
            4,11,10,0,7,2,1,13,3,6,8,5,9,12,15,14,
            13,11,4,1,3,15,5,9,0,10,14,7,6,8,2,12,
            1,15,13,0,5,7,10,4,9,2,3,14,6,11,8,12
        };

        public Gost28147(byte[] key, byte[] sbox = null)
        {
            if (key == null || key.Length != 32) throw new ArgumentException("Ключ должен быть 32 байта (256 бит)");
            for (int i = 0; i < 8; i++) _key[i] = BitConverter.ToUInt32(key, i * 4);
            _sbox = sbox ?? DefaultSbox;
            if (_sbox.Length != 128) throw new ArgumentException("S-box должен содержать 8*16 = 128 байт");
        }

        public byte[] EncryptBlock(byte[] input)
        {
            if (input.Length != 8) throw new ArgumentException("Block size must be 8 bytes");
            uint n1 = BitConverter.ToUInt32(input, 0);
            uint n2 = BitConverter.ToUInt32(input, 4);

            for (int round = 0; round < 32; round++)
            {
                uint key = GetKeyForRound(round);
                uint tmp = unchecked(n1 + key);
                tmp = Substitution(tmp);
                tmp = RotateLeft11(tmp);
                uint res = n2 ^ tmp;
                n2 = n1;
                n1 = res;
            }

            byte[] outb = new byte[8];
            Array.Copy(BitConverter.GetBytes(n1), 0, outb, 0, 4);
            Array.Copy(BitConverter.GetBytes(n2), 0, outb, 4, 4);
            return outb;
        }

        public byte[] DecryptBlock(byte[] input)
        {
            if (input.Length != 8) throw new ArgumentException("Block size must be 8 bytes");
            uint n1 = BitConverter.ToUInt32(input, 0);
            uint n2 = BitConverter.ToUInt32(input, 4);

            for (int round = 0; round < 32; round++)
            {
                uint key = GetKeyForRoundDecrypt(round);
                uint tmp = unchecked(n1 + key);
                tmp = Substitution(tmp);
                tmp = RotateLeft11(tmp);
                uint res = n2 ^ tmp;
                n2 = n1;
                n1 = res;
            }

            byte[] outb = new byte[8];
            Array.Copy(BitConverter.GetBytes(n1), 0, outb, 0, 4);
            Array.Copy(BitConverter.GetBytes(n2), 0, outb, 4, 4);
            return outb;
        }

        private uint GetKeyForRound(int round)
        {
            if (round < 24) return _key[round % 8];
            else return _key[31 - round];
        }
        private uint GetKeyForRoundDecrypt(int round)
        {
            int encRound = 31 - round;
            return GetKeyForRound(encRound);
        }

        private uint Substitution(uint value)
        {
            uint res = 0;
            for (int i = 0; i < 8; i++)
            {
                int nibble = (int)((value >> (4 * i)) & 0xF);
                byte mapped = _sbox[i * 16 + nibble];
                res |= (uint)(mapped << (4 * i));
            }
            return res;
        }

        private static uint RotateLeft11(uint x) => (x << 11) | (x >> (32 - 11));
    }

    public class GostGamma
    {
        private readonly Gost28147 _gost;
        private ulong _counter;

        public GostGamma(Gost28147 gost, byte[] iv)
        {
            _gost = gost ?? throw new ArgumentNullException(nameof(gost));
            if (iv == null || iv.Length != 8) throw new ArgumentException("IV must be 8 bytes");
            _counter = BitConverter.ToUInt64(iv, 0);
        }

        public byte[] Process(byte[] buffer, int offset, int count)
        {
            byte[] outBuf = new byte[count];
            int pos = 0;
            while (pos < count)
            {
                byte[] counterBlock = BitConverter.GetBytes(_counter);
                byte[] keystream = _gost.EncryptBlock(counterBlock);
                _counter = unchecked(_counter + 1UL);

                int take = Math.Min(8, count - pos);
                for (int i = 0; i < take; i++) outBuf[pos + i] = (byte)(buffer[offset + pos + i] ^ keystream[i]);
                pos += take;
            }
            return outBuf;
        }
    }
}
