using System;
using System.Linq;
using System.Numerics;
using System.Security.Cryptography;

namespace LR3
{
    public static class Rabin
    {
        private static readonly RandomNumberGenerator rng = RandomNumberGenerator.Create();

        public static BigInteger RandomBigInteger(int bitLength)
        {
            if (bitLength < 2) throw new ArgumentException("bitLength >= 2");
            int byteLen = (bitLength + 7) / 8;
            byte[] b = new byte[byteLen];
            rng.GetBytes(b);
            int extraBits = byteLen * 8 - bitLength;
            b[byteLen - 1] &= (byte)(0xFF >> extraBits);
            b[byteLen - 1] |= (byte)(1 << (7 - extraBits));
            return new BigInteger(b.Concat(new byte[] { 0 }).ToArray());
        }

        public static bool IsProbablePrime(BigInteger n, int k = 40)
        {
            if (n < 2) return false;
            if (n % 2 == 0) return n == 2;
            BigInteger d = n - 1;
            int s = 0;
            while (d % 2 == 0) { d /= 2; s++; }
            for (int i = 0; i < k; i++)
            {
                BigInteger a = RandomBetween(2, n - 2);
                BigInteger x = BigInteger.ModPow(a, d, n);
                if (x == 1 || x == n - 1) continue;
                bool cont = false;
                for (int r = 1; r < s; r++)
                {
                    x = BigInteger.ModPow(x, 2, n);
                    if (x == n - 1) { cont = true; break; }
                }
                if (cont) continue;
                return false;
            }
            return true;
        }

        public static BigInteger RandomBetween(BigInteger lo, BigInteger hi)
        {
            if (lo > hi) throw new ArgumentException("lo > hi");
            BigInteger range = hi - lo + 1;
            int bits = (int)range.GetBitLength();
            BigInteger r;
            do { r = RandomBitsNonNegative(bits); } while (r >= range || r < 0);
            return lo + r;
        }

        private static BigInteger RandomBitsNonNegative(int bits)
        {
            if (bits <= 0) return BigInteger.Zero;
            int bytes = (bits + 7) / 8;
            byte[] b = new byte[bytes];
            rng.GetBytes(b);
            int extra = bytes * 8 - bits;
            b[bytes - 1] &= (byte)(0xFF >> extra);
            return new BigInteger(b.Concat(new byte[] { 0 }).ToArray());
        }

        public static BigInteger GeneratePrime(int bits)
        {
            const int MAX_ATTEMPTS = 1000000;
            int attempts = 0;
            while (true)
            {
                if (++attempts > MAX_ATTEMPTS)
                    throw new Exception("Too many attempts to generate a prime. Try different bit size or check RNG.");

                BigInteger p = RandomBigInteger(bits);
                if (p % 2 == 0) p += 1;
                int mod4 = (int)(p % 4);
                if (mod4 == 1) p += 2;
                while (!IsProbablePrime(p))
                {
                    p += 4;
                    if (++attempts > MAX_ATTEMPTS)
                        throw new Exception("Too many attempts to find probable prime.");
                }
                if (p % 4 == 3) return p;
            }
        }

        public static (BigInteger x, BigInteger y, BigInteger d) Egcd(BigInteger a, BigInteger b)
        {
            if (b == 0) return (1, 0, a);
            var (x1, y1, d) = Egcd(b, a % b);
            return (y1, x1 - (a / b) * y1, d);
        }

        public static byte[] ToBytesUnsigned(BigInteger v)
        {
            if (v == 0) return new byte[1] { 0 };
            byte[] tmp = v.ToByteArray();
            if (tmp[tmp.Length - 1] == 0) Array.Resize(ref tmp, tmp.Length - 1);
            return tmp.Reverse().ToArray();
        }

        public static BigInteger FromBytesUnsigned(byte[] b)
        {
            byte[] tmp = new byte[b.Length + 1];
            Array.Copy(b.Reverse().ToArray(), tmp, b.Length);
            return new BigInteger(tmp);
        }

        public static (BigInteger n, BigInteger p, BigInteger q) GenerateKeys(int bits)
        {
            int half = bits / 2;
            BigInteger p = GeneratePrime(half);
            BigInteger q;
            do { q = GeneratePrime(half); } while (q == p);
            BigInteger n = p * q;
            return (n, p, q);
        }

        public static BigInteger EncryptBlock(byte[] block, BigInteger n)
        {
            byte[] padded = new byte[block.Length + 1];
            Array.Copy(block, padded, block.Length);
            padded[padded.Length - 1] = 0xFF;
            BigInteger m = FromBytesUnsigned(padded);
            if (m >= n) throw new ArgumentException("Padded block >= modulus n; choose smaller block size");
            return BigInteger.ModPow(m, 2, n);
        }

        public static byte[] DecryptBlock(BigInteger c, BigInteger p, BigInteger q)
        {
            BigInteger mp = BigInteger.ModPow(c, (p + 1) / 4, p);
            BigInteger mq = BigInteger.ModPow(c, (q + 1) / 4, q);
            var (yp, yq, _) = Egcd(p, q);
            yp = (yp % q + q) % q;
            yq = (yq % p + p) % p;
            BigInteger n = p * q;
            BigInteger r1 = (yp * p * mq + yq * q * mp) % n;
            if (r1 < 0) r1 += n;
            BigInteger r2 = n - r1;
            BigInteger r3 = (yp * p * mq - yq * q * mp) % n;
            if (r3 < 0) r3 += n;
            BigInteger r4 = n - r3;
            BigInteger[] roots = new BigInteger[] { r1, r2, r3, r4 };
            foreach (var r in roots)
            {
                byte[] b = ToBytesUnsigned(r);
                if (b.Length >= 1 && b[b.Length - 1] == 0xFF)
                {
                    if (b.Length == 1) return Array.Empty<byte>();
                    byte[] outb = new byte[b.Length - 1];
                    Array.Copy(b, 0, outb, 0, b.Length - 1);
                    return outb;
                }
            }
            throw new Exception("Cannot determine correct plaintext among 4 roots (marker not found)");
        }
    }

    public static class BigIntegerExtensions
    {
        public static int GetBitLength(this BigInteger v)
        {
            if (v == 0) return 1;
            BigInteger t = v < 0 ? -v : v;
            int bits = 0;
            while (t > 0) { bits++; t >>= 1; }
            return bits;
        }
    }
}
