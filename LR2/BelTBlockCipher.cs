using System;
using System.Security.Cryptography;

namespace STBEncryptionApp
{
    public class BelTBlockCipher : IBlockCipher128
    {
        private readonly byte[] key256;
        private Aes aes; // placeholder implementation using AES-128-ECB (for testing modes)

        public BelTBlockCipher(byte[] key256)
        {
            if (key256 == null || key256.Length != 32) throw new ArgumentException("Key must be 32 bytes (256 bits).");
            this.key256 = (byte[])key256.Clone();

            // Placeholder: use AES-128-ECB with first 16 bytes as key for block operations.
            aes = Aes.Create();
            aes.Mode = CipherMode.ECB;
            aes.Padding = PaddingMode.None;
            aes.KeySize = 128;
            byte[] aesKey = new byte[16];
            Array.Copy(this.key256, 0, aesKey, 0, 16);
            aes.Key = aesKey;
        }

        public byte[] EncryptBlock(byte[] input16)
        {
            if (input16 == null || input16.Length != 16) throw new ArgumentException("Block must be 16 bytes.");
            using var enc = aes.CreateEncryptor();
            return enc.TransformFinalBlock(input16, 0, 16);
        }

        public byte[] DecryptBlock(byte[] input16)
        {
            if (input16 == null || input16.Length != 16) throw new ArgumentException("Block must be 16 bytes.");
            using var dec = aes.CreateDecryptor();
            return dec.TransformFinalBlock(input16, 0, 16);
        }

        public void Dispose()
        {
            if (aes != null) { aes.Dispose(); aes = null; }
        }
    }
}
