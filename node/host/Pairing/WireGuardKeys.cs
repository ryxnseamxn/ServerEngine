using System.Numerics;
using System.Security.Cryptography;

namespace NodeHost.Pairing;

/// <summary>
/// WireGuard keys are X25519 (RFC 7748), which .NET doesn't provide. Only the public key is derived here, once per
/// pairing, so the plain Montgomery ladder over BigInteger is fast enough and its timing doesn't matter.
/// </summary>
public static class WireGuardKeys
{
    static readonly BigInteger P = BigInteger.Pow(2, 255) - 19;
    static readonly BigInteger A24 = 121665;

    /// <summary>A new key pair, both base64 as WireGuard writes them.</summary>
    public static (string PrivateKey, string PublicKey) Generate()
    {
        var privateKey = RandomNumberGenerator.GetBytes(32);
        Clamp(privateKey);
        return (Convert.ToBase64String(privateKey), Convert.ToBase64String(PublicKey(privateKey)));
    }

    public static byte[] PublicKey(byte[] privateKey)
    {
        var basePoint = new byte[32];
        basePoint[0] = 9;
        return ScalarMult(privateKey, basePoint);
    }

    static void Clamp(byte[] k)
    {
        k[0] &= 248;
        k[31] &= 127;
        k[31] |= 64;
    }

    static byte[] ScalarMult(byte[] scalar, byte[] point)
    {
        var k = (byte[])scalar.Clone();
        Clamp(k);
        var kn = new BigInteger(k, isUnsigned: true);
        var u = (byte[])point.Clone();
        u[31] &= 127;
        var x1 = new BigInteger(u, isUnsigned: true);

        BigInteger x2 = 1, z2 = 0, x3 = x1, z3 = 1;
        bool swap = false;
        for (int t = 254; t >= 0; t--)
        {
            bool bit = !(kn >> t).IsEven;
            if (swap ^ bit) { (x2, x3) = (x3, x2); (z2, z3) = (z3, z2); }
            swap = bit;

            var a = Mod(x2 + z2); var aa = Mod(a * a);
            var b = Mod(x2 - z2); var bb = Mod(b * b);
            var e = Mod(aa - bb);
            var c = Mod(x3 + z3); var d = Mod(x3 - z3);
            var da = Mod(d * a); var cb = Mod(c * b);
            x3 = Mod((da + cb) * (da + cb));
            z3 = Mod(x1 * Mod((da - cb) * (da - cb)));
            x2 = Mod(aa * bb);
            z2 = Mod(e * (aa + A24 * e));
        }
        if (swap) { x2 = x3; z2 = z3; }

        var result = Mod(x2 * BigInteger.ModPow(z2, P - 2, P)).ToByteArray(isUnsigned: true);
        var output = new byte[32];
        result.CopyTo(output, 0);
        return output;
    }

    static BigInteger Mod(BigInteger x) => ((x % P) + P) % P;
}
