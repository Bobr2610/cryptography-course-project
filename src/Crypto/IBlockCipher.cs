namespace Course.Crypto;

public interface IBlockCipher
{
    int BlockSize { get; }
    void Encrypt(Span<byte> block);
    void Decrypt(Span<byte> block);
}
