using System.Buffers.Binary;
using System.Numerics;

namespace Course.Crypto;

public sealed class Rc5Cipher(byte[] key) : IBlockCipher
{
    private readonly uint[] schedule = Rc5KeySchedule.Expand(key);
    public int BlockSize => 8;

    public void Encrypt(Span<byte> block)
    {
        Validate(block);
        uint a = BinaryPrimitives.ReadUInt32LittleEndian(block) + schedule[0];
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(block[4..]) + schedule[1];
        for (int i = 1; i <= Rc5KeySchedule.Rounds; i++)
        {
            a = BitOperations.RotateLeft(a ^ b, (int)b) + schedule[2 * i];
            b = BitOperations.RotateLeft(b ^ a, (int)a) + schedule[2 * i + 1];
        }
        Write(block, a, b);
    }

    public void Decrypt(Span<byte> block)
    {
        Validate(block);
        uint a = BinaryPrimitives.ReadUInt32LittleEndian(block);
        uint b = BinaryPrimitives.ReadUInt32LittleEndian(block[4..]);
        for (int i = Rc5KeySchedule.Rounds; i > 0; i--)
        {
            b = BitOperations.RotateRight(b - schedule[2 * i + 1], (int)a) ^ a;
            a = BitOperations.RotateRight(a - schedule[2 * i], (int)b) ^ b;
        }
        Write(block, a - schedule[0], b - schedule[1]);
    }

    private static void Validate(Span<byte> block)
    {
        if (block.Length != 8) throw new ArgumentException("Expected one RC5 block.");
    }

    private static void Write(Span<byte> block, uint a, uint b)
    {
        BinaryPrimitives.WriteUInt32LittleEndian(block, a);
        BinaryPrimitives.WriteUInt32LittleEndian(block[4..], b);
    }
}
