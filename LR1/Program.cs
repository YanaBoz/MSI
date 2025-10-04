using System;
using System.IO;
using System.Security.Cryptography;

namespace GOST2814789
{
    public class GOST28147_89 : SymmetricAlgorithm
    {
        private static readonly byte[] Sbox =
        {
            0x4, 0xA, 0x9, 0x2, 0xD, 0x8, 0x0, 0xE, 0x6, 0xB, 0x1, 0xC, 0x7, 0xF, 0x5, 0x3,
            0xE, 0xB, 0x4, 0xC, 0x6, 0xD, 0xF, 0xA, 0x2, 0x3, 0x8, 0x1, 0x0, 0x7, 0x5, 0x9,
            0x5, 0x8, 0x1, 0xD, 0xA, 0x3, 0x4, 0x2, 0xE, 0xF, 0xC, 0x7, 0x6, 0x0, 0x9, 0xB,
            0x7, 0xD, 0xA, 0x1, 0x0, 0x8, 0x9, 0xF, 0xE, 0x4, 0x6, 0xC, 0xB, 0x2, 0x5, 0x3,
            0x6, 0xC, 0x7, 0x1, 0x5, 0xF, 0xD, 0x8, 0x4, 0xA, 0x9, 0xE, 0x0, 0x3, 0xB, 0x2,
            0x4, 0xB, 0xA, 0x0, 0x7, 0x2, 0x1, 0xD, 0x3, 0x6, 0x8, 0x5, 0x9, 0xC, 0xF, 0xE,
            0xD, 0xB, 0x4, 0x1, 0x3, 0xF, 0x5, 0x9, 0x0, 0xA, 0xE, 0x7, 0x6, 0x8, 0x2, 0xC,
            0x1, 0xF, 0xD, 0x0, 0x5, 0x7, 0xA, 0x4, 0x9, 0x2, 0x3, 0xE, 0x6, 0xB, 0x8, 0xC
        };

        private uint[] key;

        public GOST28147_89()
        {
            // Устанавливаем размеры через базовый конструктор
            KeySizeValue = 256;
            BlockSizeValue = 64;
            FeedbackSizeValue = 64;

            // Генерируем ключ и IV
            GenerateKey();
            GenerateIV();
        }

        public GOST28147_89(byte[] key) : this()
        {
            if (key == null)
                throw new ArgumentNullException(nameof(key));
            if (key.Length != 32)
                throw new ArgumentException("Key must be 256 bits (32 bytes)");

            this.key = new uint[8];
            for (int i = 0; i < 8; i++)
            {
                this.key[i] = BitConverter.ToUInt32(key, i * 4);
            }

            KeyValue = key;
        }

        public override void GenerateIV()
        {
            IVValue = new byte[8]; // 64 бита для GOST
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(IVValue);
            }
        }

        public override void GenerateKey()
        {
            KeyValue = new byte[32]; // 256 битов для GOST
            using (var rng = RandomNumberGenerator.Create())
            {
                rng.GetBytes(KeyValue);
            }

            this.key = new uint[8];
            for (int i = 0; i < 8; i++)
            {
                this.key[i] = BitConverter.ToUInt32(KeyValue, i * 4);
            }
        }

        public override ICryptoTransform CreateEncryptor(byte[] rgbKey, byte[] rgbIV)
        {
            return new GOSTTransform(rgbKey, rgbIV, true);
        }

        public override ICryptoTransform CreateDecryptor(byte[] rgbKey, byte[] rgbIV)
        {
            return new GOSTTransform(rgbKey, rgbIV, false);
        }

        private uint F(uint data, uint subkey)
        {
            uint temp = (data + subkey) % uint.MaxValue;
            uint result = 0;

            for (int i = 0; i < 8; i++)
            {
                byte sboxValue = Sbox[i * 16 + ((temp >> (4 * i)) & 0x0F)];
                result |= (uint)(sboxValue << (4 * i));
            }

            return (result << 11) | (result >> 21);
        }

        private void EncryptBlock(byte[] input, int inputOffset, byte[] output, int outputOffset)
        {
            uint n1 = BitConverter.ToUInt32(input, inputOffset);
            uint n2 = BitConverter.ToUInt32(input, inputOffset + 4);

            for (int round = 0; round < 32; round++)
            {
                uint keyIndex = (round < 24) ? (uint)(round % 8) : (uint)(7 - (round % 8));
                uint roundKey = key[keyIndex];

                uint fResult = F(n1, roundKey);
                n2 ^= fResult;

                if (round < 31)
                {
                    uint temp = n1;
                    n1 = n2;
                    n2 = temp;
                }
            }

            Array.Copy(BitConverter.GetBytes(n1), 0, output, outputOffset, 4);
            Array.Copy(BitConverter.GetBytes(n2), 0, output, outputOffset + 4, 4);
        }

        private void DecryptBlock(byte[] input, int inputOffset, byte[] output, int outputOffset)
        {
            uint n1 = BitConverter.ToUInt32(input, inputOffset);
            uint n2 = BitConverter.ToUInt32(input, inputOffset + 4);

            for (int round = 0; round < 32; round++)
            {
                uint keyIndex = (round < 8) ? (uint)(round % 8) : (uint)(7 - (round % 8));
                uint roundKey = key[keyIndex];

                uint fResult = F(n1, roundKey);
                n2 ^= fResult;

                if (round < 31)
                {
                    uint temp = n1;
                    n1 = n2;
                    n2 = temp;
                }
            }

            Array.Copy(BitConverter.GetBytes(n1), 0, output, outputOffset, 4);
            Array.Copy(BitConverter.GetBytes(n2), 0, output, outputOffset + 4, 4);
        }

        public byte[] GammaEncrypt(byte[] data, byte[] iv)
        {
            if (iv.Length != 8)
                throw new ArgumentException("IV must be 64 bits (8 bytes)");

            byte[] result = new byte[data.Length];
            byte[] gamma = new byte[8];
            Array.Copy(iv, gamma, 8);

            int blocksCount = data.Length / 8;
            int remainder = data.Length % 8;

            for (int i = 0; i < blocksCount; i++)
            {
                EncryptBlock(gamma, 0, gamma, 0);

                for (int j = 0; j < 8; j++)
                {
                    result[i * 8 + j] = (byte)(data[i * 8 + j] ^ gamma[j]);
                }
            }

            if (remainder > 0)
            {
                EncryptBlock(gamma, 0, gamma, 0);

                for (int j = 0; j < remainder; j++)
                {
                    result[blocksCount * 8 + j] = (byte)(data[blocksCount * 8 + j] ^ gamma[j]);
                }
            }

            return result;
        }

        public byte[] GammaDecrypt(byte[] data, byte[] iv)
        {
            return GammaEncrypt(data, iv);
        }

        private class GOSTTransform : ICryptoTransform
        {
            private readonly GOST28147_89 gost;
            private readonly byte[] iv;
            private readonly bool encrypt;

            public GOSTTransform(byte[] key, byte[] iv, bool encrypt)
            {
                this.gost = new GOST28147_89(key);
                this.iv = iv ?? throw new ArgumentNullException(nameof(iv));
                this.encrypt = encrypt;
            }

            public bool CanReuseTransform => false;
            public bool CanTransformMultipleBlocks => true;
            public int InputBlockSize => 8;
            public int OutputBlockSize => 8;

            public int TransformBlock(byte[] inputBuffer, int inputOffset, int inputCount, byte[] outputBuffer, int outputOffset)
            {
                byte[] block = new byte[inputCount];
                Array.Copy(inputBuffer, inputOffset, block, 0, inputCount);

                byte[] result;
                if (encrypt)
                    result = gost.GammaEncrypt(block, iv);
                else
                    result = gost.GammaDecrypt(block, iv);

                Array.Copy(result, 0, outputBuffer, outputOffset, result.Length);
                return result.Length;
            }

            public byte[] TransformFinalBlock(byte[] inputBuffer, int inputOffset, int inputCount)
            {
                byte[] block = new byte[inputCount];
                Array.Copy(inputBuffer, inputOffset, block, 0, inputCount);

                if (encrypt)
                    return gost.GammaEncrypt(block, iv);
                else
                    return gost.GammaDecrypt(block, iv);
            }

            public void Dispose()
            {
                // Очистка не требуется
            }
        }

        public void EncryptFile(string inputFile, string outputFile, byte[] key, byte[] iv)
        {
            using (var inputStream = File.OpenRead(inputFile))
            using (var outputStream = File.Create(outputFile))
            using (var transform = CreateEncryptor(key, iv))
            using (var cryptoStream = new CryptoStream(outputStream, transform, CryptoStreamMode.Write))
            {
                inputStream.CopyTo(cryptoStream);
            }
        }

        public void DecryptFile(string inputFile, string outputFile, byte[] key, byte[] iv)
        {
            using (var inputStream = File.OpenRead(inputFile))
            using (var outputStream = File.Create(outputFile))
            using (var transform = CreateDecryptor(key, iv))
            using (var cryptoStream = new CryptoStream(inputStream, transform, CryptoStreamMode.Read))
            {
                cryptoStream.CopyTo(outputStream);
            }
        }
    }

    class Program
    {
        static void Main(string[] args)
        {
            try
            {
                using (var gost = new GOST28147_89())
                {
                    string originalFile = "test.txt";
                    string encryptedFile = "test.encrypted";
                    string decryptedFile = "test.decrypted";

                    // Создаем тестовый файл, если его нет
                    if (!File.Exists(originalFile))
                    {
                        File.WriteAllText(originalFile, "Hello, GOST 28147-89! This is a test message.");
                    }

                    Console.WriteLine($"Key: {BitConverter.ToString(gost.Key)}");
                    Console.WriteLine($"IV: {BitConverter.ToString(gost.IV)}");

                    // Шифрование
                    gost.EncryptFile(originalFile, encryptedFile, gost.Key, gost.IV);

                    // Дешифрование
                    gost.DecryptFile(encryptedFile, decryptedFile, gost.Key, gost.IV);

                    Console.WriteLine("Encryption and decryption completed successfully!");
                    Console.WriteLine($"Original: {File.ReadAllText(originalFile)}");
                    Console.WriteLine($"Decrypted: {File.ReadAllText(decryptedFile)}");
                    Console.WriteLine($"Files match: {File.ReadAllText(originalFile) == File.ReadAllText(decryptedFile)}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"Error: {ex.Message}");
                Console.WriteLine($"Stack trace: {ex.StackTrace}");
            }
        }
    }
}