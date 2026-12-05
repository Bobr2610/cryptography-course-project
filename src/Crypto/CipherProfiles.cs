namespace Course.Crypto;

public static class CipherProfiles
{
    public static int KeySize(byte suite) => suite switch
    {
        1 or 4 => 16,
        2 => 24,
        3 => 32,
        _ => throw new InvalidDataException("Unknown cipher profile.")
    };

    public static IBlockCipher Create(byte suite, byte[] key) =>
        suite == 4 ? new Rc5Cipher(key) : new MagentaCipher(key);
}
