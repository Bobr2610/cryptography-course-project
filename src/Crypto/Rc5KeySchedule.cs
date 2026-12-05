using System.Buffers.Binary;
using System.Numerics;

namespace Course.Crypto;

internal static class Rc5KeySchedule
{
    internal const int Rounds = 12;

    internal static uint[] Expand(ReadOnlySpan<byte> key)
    {
        if (key.Length != 16) throw new ArgumentException("Expected 16 bytes.");
        var words = new uint[4];
        for (int i = 0; i < words.Length; i++)
            words[i] = BinaryPrimitives.ReadUInt32LittleEndian(key[(4 * i)..]);

        var schedule = new uint[2 * (Rounds + 1)];
        schedule[0] = 0xB7E15163;
        for (int i = 1; i < schedule.Length; i++)
            schedule[i] = unchecked(schedule[i - 1] + 0x9E3779B9);

        uint a = 0, b = 0;
        for (int step = 0; step < 3 * schedule.Length; step++)
        {
            int i = step % schedule.Length, j = step % words.Length;
            a = schedule[i] = BitOperations.RotateLeft(unchecked(schedule[i] + a + b), 3);
            b = words[j] = BitOperations.RotateLeft(unchecked(words[j] + a + b), (int)(a + b));
        }
        return schedule;
    }
}
