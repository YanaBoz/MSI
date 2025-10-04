using System;
using System.Numerics;

namespace LR3
{
    public static class Utils
    {
        public static string ToHex(BigInteger v) => BitConverter.ToString(Rabin.ToBytesUnsigned(v)).Replace("-", "");

        public static BigInteger FromHex(string hex)
        {
            if (hex == null) throw new ArgumentNullException(nameof(hex));
            if (hex.Length % 2 == 1) hex = "0" + hex;
            byte[] b = new byte[hex.Length / 2];
            for (int i = 0; i < b.Length; i++) b[i] = Convert.ToByte(hex.Substring(2 * i, 2), 16);
            return Rabin.FromBytesUnsigned(b);
        }
    }
}
