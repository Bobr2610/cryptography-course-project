namespace Course.Crypto;

public static class CbcTransform
{
    public static void Apply(IBlockCipher cipher, Span<byte> data, Span<byte> previous, bool decrypt)
    {
        int size = cipher.BlockSize;
        if (previous.Length != size || data.Length % size != 0)
            throw new InvalidDataException("Invalid block boundary.");
        Span<byte> saved = stackalloc byte[size];
        for (int offset = 0; offset < data.Length; offset += size)
        {
            var block = data.Slice(offset, size);
            if (decrypt)
            {
                block.CopyTo(saved);
                cipher.Decrypt(block);
                Xor(block, previous);
                saved.CopyTo(previous);
            }
            else
            {
                Xor(block, previous);
                cipher.Encrypt(block);
                block.CopyTo(previous);
            }
        }
    }

    private static void Xor(Span<byte> block, ReadOnlySpan<byte> mask)
    {
        for (int i = 0; i < block.Length; i++) block[i] ^= mask[i];
    }
}
