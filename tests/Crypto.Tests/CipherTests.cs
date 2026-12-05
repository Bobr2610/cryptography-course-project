using Course.Crypto;
using NUnit.Framework;

public class CipherTests
{
    // MAGENTA submission vectors, transcribed at
    // https://hawkynt.github.io/Cipher/docs/algorithms/block-ciphers/magenta.html
    // RC5-32/12/16 examples from Rivest, RC5.pdf, p. 12, little-endian words.
    [TestCase(1,"fffefdfcfbfaf9f8f7f6f5f4f3f2f1f0","000102030405060708090a0b0c0d0e0f","0909105491f0ef3d363eae828a504e2b")]
    [TestCase(2,"800000000000000000000000000000000000000000000000","00000000000000000000000000000000","588ebee01ddf366998f50d3ff58beaec")]
    [TestCase(3,"8000000000000000000000000000000000000000000000000000000000000000","00000000000000000000000000000000","9a199e39c2df1f1c17cea243f8e5147e")]
    [TestCase(4,"00000000000000000000000000000000","0000000000000000","21a5dbee154b8f6d")]
    [TestCase(4,"915f4619be41b2516355a50110a9ce91","21a5dbee154b8f6d","f7c013ac5b2b8952")]
    public void MatchesPublishedBlock(int suite, string key, string plain, string encrypted)
    {
        var cipher = CipherProfiles.Create((byte)suite, Convert.FromHexString(key));
        var input = Convert.FromHexString(plain);
        cipher.Encrypt(input);
        Assert.That(input, Is.EqualTo(Convert.FromHexString(encrypted)));
        var output = Convert.FromHexString(encrypted);
        cipher.Decrypt(output);
        Assert.That(output, Is.EqualTo(Convert.FromHexString(plain)));
    }
}
