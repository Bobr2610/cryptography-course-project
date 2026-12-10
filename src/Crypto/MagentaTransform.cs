namespace Course.Crypto;

internal static class MagentaTransform
{
    private static readonly byte[] F = BuildSubstitution();

    internal static byte[] BuildSubstitution()
    {
        var table = new byte[256];
        int value = 1;
        for (int i = 0; i < 255; i++)
        {
            table[i] = (byte)value;
            value <<= 1;
            if (value >= 256) value ^= 0x165;
        }
        return table;
    }

    // One P permutation combines the eight pairs from opposite halves.
    internal static void Permute(ReadOnlySpan<byte> source, Span<byte> result)
    {
        for (int i = 0; i < 8; i++)
        {
            byte x = source[i], y = source[i + 8];
            result[2 * i] = F[x ^ F[y]];
            result[2 * i + 1] = F[y ^ F[x]];
        }
    }

    internal static void TransformT(Span<byte> block)
    {
        Span<byte> temp = stackalloc byte[16];
        for (int i = 0; i < 2; i++)
        {
            Permute(block, temp);
            Permute(temp, block);
        }
    }

    // E(3) from equations 6–7, applied to right || round key.
    internal static void ApplyRound(ReadOnlySpan<byte> input, Span<byte> left)
    {
        Span<byte> state = stackalloc byte[16];
        input.CopyTo(state);
        Span<byte> next = stackalloc byte[16];
        for (int step = 0; step < 3; step++)
        {
            TransformT(state);
            for (int i = 0; i < 8; i++)
            {
                next[i] = (byte)(input[i] ^ state[2 * i]);
                next[8 + i] = (byte)(input[8 + i] ^ state[2 * i + 1]);
            }
            if (step < 2) next.CopyTo(state);
        }
        for (int i = 0; i < 8; i++) left[i] ^= state[2 * i];
    }
}

