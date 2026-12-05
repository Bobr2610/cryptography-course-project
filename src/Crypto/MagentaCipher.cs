namespace Course.Crypto;

public sealed class MagentaCipher(byte[] key) : IBlockCipher
{
    private readonly byte[] material = (byte[])key.Clone();
    private readonly int[] schedule = key.Length switch
    {
        16 => [0, 0, 1, 1, 0, 0],
        24 => [0, 1, 2, 2, 1, 0],
        32 => [0, 1, 2, 3, 3, 2, 1, 0],
        _ => throw new ArgumentException("Expected 16, 24 or 32 bytes.")
    };
    public int BlockSize => 16;

    public void Encrypt(Span<byte> block)
    {
        if (block.Length != BlockSize) throw new ArgumentException("Expected one MAGENTA block.");
        Span<byte> input = stackalloc byte[16];
        foreach (int index in schedule)
        {
            block[8..].CopyTo(input);
            material.AsSpan(8 * index, 8).CopyTo(input[8..]);
            MagentaTransform.ApplyRound(input, block[..8]);
            Swap(block);
        }
    }

    public void Decrypt(Span<byte> block)
    {
        if (block.Length != BlockSize) throw new ArgumentException("Expected one MAGENTA block.");
        Swap(block);
        Encrypt(block);
        Swap(block);
    }

    private static void Swap(Span<byte> block)
    {
        for (int i = 0; i < 8; i++)
            (block[i], block[i + 8]) = (block[i + 8], block[i]);
    }
}
