using System.Runtime.InteropServices.JavaScript;
using System.Runtime.Versioning;
using Course.Crypto;

public partial class Program
{
    public static void Main() { }

    [SupportedOSPlatform("browser")]
    [JSExport]
    public static byte[] Transform(int suite, byte[] key, byte[] iv, byte[] data, bool decrypt)
    {
        if (key.Length != CipherProfiles.KeySize(checked((byte)suite)))
            throw new ArgumentException("Invalid key size.");
        var cipher = CipherProfiles.Create((byte)suite, key);
        CbcTransform.Apply(cipher, data, iv, decrypt);
        return data;
    }
}
