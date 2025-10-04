using System;

namespace STBEncryptionApp
{
    public interface IBlockCipher128 : IDisposable
    {
        byte[] EncryptBlock(byte[] input16); // 16 bytes
        byte[] DecryptBlock(byte[] input16); // 16 bytes
    }
}
