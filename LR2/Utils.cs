using System;
using System.Text;
using System.Security.Cryptography;

namespace STBEncryptionApp
{
    public static class Utils
    {
        public static byte[] HexToBytes(string hex)
        {
            if (string.IsNullOrWhiteSpace(hex)) return null;
            hex = hex.Trim();
            if (hex.StartsWith("0x", StringComparison.OrdinalIgnoreCase)) hex = hex.Substring(2);
            if (hex.Length % 2 != 0) return null;
            try
            {
                byte[] res = new byte[hex.Length / 2];
                for (int i = 0; i < res.Length; i++) res[i] = Convert.ToByte(hex.Substring(i * 2, 2), 16);
                return res;
            }
            catch { return null; }
        }

        public static string BytesToHex(byte[] data)
        {
            if (data == null) return string.Empty;
            StringBuilder sb = new StringBuilder(data.Length * 2);
            foreach (byte b in data) sb.AppendFormat("{0:x2}", b);
            return sb.ToString();
        }

        // Криптографически стойкая генерация случайных байт
        public static byte[] GenerateRandomBytes(int length)
        {
            if (length <= 0) throw new ArgumentOutOfRangeException(nameof(length));
            byte[] b = new byte[length];
            RandomNumberGenerator.Fill(b);
            return b;
        }
    }
}
//b1a78dac32ac6f8d40f21893c6fd8165e7d2177701ffe44435141ddf02bdf620
//698d15a30d341094b03f9341aa5feedd