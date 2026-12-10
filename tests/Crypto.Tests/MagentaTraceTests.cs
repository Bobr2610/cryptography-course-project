using System.Numerics;
using Course.Crypto;
using NUnit.Framework;

public class MagentaTraceTests
{
    [Test]
    public void SubstitutionEqualsPolynomialRemainders()
    {
        var table = MagentaTransform.BuildSubstitution();
        for (int exponent = 0; exponent < 255; exponent++)
        {
            BigInteger polynomial = BigInteger.One << exponent;
            for (int degree = exponent; degree >= 8; degree--)
                if ((polynomial & (BigInteger.One << degree)) != 0)
                    polynomial ^= new BigInteger(0x165) << (degree - 8);
            Assert.That(table[exponent], Is.EqualTo((byte)polynomial));
        }
        Assert.That(table[255], Is.Zero);
    }

    [Test]
    public void MatchesPaperEquationsForAscendingBytes()
    {
        // Independent trace from polynomial division and equations 1–7.
        var input = Convert.FromHexString("000102030405060708090a0b0c0d0e0f");
        var permutation = new byte[16];
        MagentaTransform.Permute(input, permutation);
        Assert.That(Convert.ToHexStringLower(permutation), Is.EqualTo("ffcac68776c96c080de3054b1632e5e7"));
        var state = input.ToArray();
        MagentaTransform.TransformT(state);
        Assert.That(Convert.ToHexStringLower(state), Is.EqualTo("1facd99192c452795564aaf57d0fc5b9"));
        var round = new byte[8];
        MagentaTransform.ApplyRound(input, round);
        Assert.That(Convert.ToHexStringLower(round), Is.EqualTo("de3604bbb3ef4fcf"));
    }
}
