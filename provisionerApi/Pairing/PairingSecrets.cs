using System.Security.Cryptography;
using System.Text;

namespace ProvisionerApi.Pairing;

/// <summary>Codes and tokens for pairing. Only hashes of the long secrets are stored.</summary>
public static class PairingSecrets
{
    // RFC 8628 suggests consonants only: no ambiguous characters, no accidental words.
    const string UserCodeAlphabet = "BCDFGHJKLMNPQRSTVWXZ";

    /// <summary>A long random secret (device code, agent token), base64url.</summary>
    public static string NewToken() => Base64Url(RandomNumberGenerator.GetBytes(32));

    /// <summary>A code the owner types or follows a link with: XXXX-XXXX, 20^8 combinations.</summary>
    public static string NewUserCode()
    {
        var chars = RandomNumberGenerator.GetItems(UserCodeAlphabet.AsSpan(), 8);
        return $"{new string(chars[..4])}-{new string(chars[4..])}";
    }

    public static string Hash(string secret) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(secret)));

    public static string NormalizeUserCode(string code) =>
        code.Trim().ToUpperInvariant().Replace("-", "") is { Length: 8 } c ? $"{c[..4]}-{c[4..]}" : code;

    public static bool IsWireGuardKey(string key)
    {
        var bytes = new byte[32];
        return Convert.TryFromBase64String(key, bytes, out int written) && written == 32;
    }

    static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');
}
