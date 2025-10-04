using System;
using System.IO;
using System.Security.Cryptography;

namespace STBEncryptionApp
{
    public static class CipherModes
    {
        private const int BlockSize = 16;

        // PKCS#7 padding
        public static byte[] ApplyPkcs7(byte[] data)
        {
            int pad = BlockSize - (data.Length % BlockSize);
            if (pad == 0) pad = BlockSize;
            byte[] outb = new byte[data.Length + pad];
            Buffer.BlockCopy(data, 0, outb, 0, data.Length);
            for (int i = data.Length; i < outb.Length; i++) outb[i] = (byte)pad;
            return outb;
        }

        public static byte[] RemovePkcs7(byte[] data)
        {
            if (data.Length == 0 || data.Length % BlockSize != 0) throw new CryptographicException("Invalid padded data length.");
            byte pad = data[data.Length - 1];
            if (pad < 1 || pad > BlockSize) throw new CryptographicException("Invalid PKCS7 padding.");
            for (int i = data.Length - pad; i < data.Length; i++) if (data[i] != pad) throw new CryptographicException("Invalid PKCS7 padding.");
            byte[] outb = new byte[data.Length - pad];
            Buffer.BlockCopy(data, 0, outb, 0, outb.Length);
            return outb;
        }

        // CBC
        public static byte[] EncryptCBC(IBlockCipher128 cipher, byte[] iv, byte[] plaintext)
        {
            if (iv == null || iv.Length != BlockSize) throw new ArgumentException("IV must be 16 bytes.");
            byte[] data = ApplyPkcs7(plaintext);
            byte[] prev = (byte[])iv.Clone();
            using MemoryStream ms = new MemoryStream();
            for (int i = 0; i < data.Length; i += BlockSize)
            {
                byte[] block = new byte[BlockSize];
                Buffer.BlockCopy(data, i, block, 0, BlockSize);
                byte[] toEnc = Xor(block, prev);
                byte[] enc = cipher.EncryptBlock(toEnc);
                ms.Write(enc, 0, BlockSize);
                prev = enc;
            }
            return ms.ToArray();
        }

        public static byte[] DecryptCBC(IBlockCipher128 cipher, byte[] iv, byte[] ciphertext)
        {
            if (iv == null || iv.Length != BlockSize) throw new ArgumentException("IV must be 16 bytes.");
            if (ciphertext.Length % BlockSize != 0) throw new CryptographicException("Invalid ciphertext length.");
            byte[] prev = (byte[])iv.Clone();
            using MemoryStream ms = new MemoryStream();
            for (int i = 0; i < ciphertext.Length; i += BlockSize)
            {
                byte[] cblock = new byte[BlockSize];
                Buffer.BlockCopy(ciphertext, i, cblock, 0, BlockSize);
                byte[] dec = cipher.DecryptBlock(cblock);
                byte[] plain = Xor(dec, prev);
                ms.Write(plain, 0, BlockSize);
                prev = cblock;
            }
            return RemovePkcs7(ms.ToArray());
        }

        // CFB (full-block feedback)
        public static byte[] EncryptCFB(IBlockCipher128 cipher, byte[] iv, byte[] plaintext)
        {
            if (iv == null || iv.Length != BlockSize) throw new ArgumentException("IV must be 16 bytes.");
            using MemoryStream ms = new MemoryStream();
            byte[] prev = (byte[])iv.Clone();
            int pos = 0;
            while (pos < plaintext.Length)
            {
                byte[] gamma = cipher.EncryptBlock(prev);
                int take = Math.Min(BlockSize, plaintext.Length - pos);
                byte[] outb = new byte[take];
                for (int i = 0; i < take; i++) outb[i] = (byte)(gamma[i] ^ plaintext[pos + i]);
                ms.Write(outb, 0, take);
                byte[] nxtPrev = new byte[BlockSize];
                Array.Clear(nxtPrev, 0, BlockSize);
                Array.Copy(outb, 0, nxtPrev, 0, take);
                prev = nxtPrev;
                pos += take;
            }
            return ms.ToArray();
        }

        public static byte[] DecryptCFB(IBlockCipher128 cipher, byte[] iv, byte[] ciphertext)
        {
            if (iv == null || iv.Length != BlockSize) throw new ArgumentException("IV must be 16 bytes.");
            using MemoryStream ms = new MemoryStream();
            byte[] prev = (byte[])iv.Clone();
            int pos = 0;
            while (pos < ciphertext.Length)
            {
                byte[] gamma = cipher.EncryptBlock(prev);
                int take = Math.Min(BlockSize, ciphertext.Length - pos);
                byte[] outb = new byte[take];
                for (int i = 0; i < take; i++) outb[i] = (byte)(gamma[i] ^ ciphertext[pos + i]);
                ms.Write(outb, 0, take);
                byte[] nxtPrev = new byte[BlockSize];
                Array.Clear(nxtPrev, 0, BlockSize);
                Array.Copy(ciphertext, pos, nxtPrev, 0, take);
                prev = nxtPrev;
                pos += take;
            }
            return ms.ToArray();
        }

        // OFB
        public static byte[] EncryptOFB(IBlockCipher128 cipher, byte[] iv, byte[] plaintext)
        {
            if (iv == null || iv.Length != BlockSize) throw new ArgumentException("IV must be 16 bytes.");
            using MemoryStream ms = new MemoryStream();
            byte[] feedback = (byte[])iv.Clone();
            int pos = 0;
            while (pos < plaintext.Length)
            {
                feedback = cipher.EncryptBlock(feedback); // gamma
                int take = Math.Min(BlockSize, plaintext.Length - pos);
                for (int i = 0; i < take; i++)
                {
                    byte b = (byte)(plaintext[pos + i] ^ feedback[i]);
                    ms.WriteByte(b);
                }
                pos += take;
            }
            return ms.ToArray();
        }

        public static byte[] DecryptOFB(IBlockCipher128 cipher, byte[] iv, byte[] ciphertext)
        {
            return EncryptOFB(cipher, iv, ciphertext);
        }

        private static byte[] Xor(byte[] a, byte[] b)
        {
            int n = Math.Min(a.Length, b.Length);
            byte[] o = new byte[n];
            for (int i = 0; i < n; i++) o[i] = (byte)(a[i] ^ b[i]);
            return o;
        }
    }
}
//e06033f73e63ebf7708086078dec844dbe672f898248e388481b21814991ff27
//51c1bce0c66c950ffaf55c0d1719cfe1