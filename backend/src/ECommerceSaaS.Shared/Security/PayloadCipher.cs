using System.Security.Cryptography;
using System.Text;

namespace ECommerceSaaS.Shared.Security;

/// <summary>
/// Seals API bodies with AES-256-GCM under a key the app and the API both hold.
/// Wire format: base64( nonce[12] + ciphertext + tag[16] ). The phone app does the same in Dart.
/// </summary>
public sealed class PayloadCipher
{
    public const int NonceBytes = 12;
    public const int TagBytes = 16;

    private readonly byte[] _key;

    // Any passphrase works: it is hashed to exactly 32 bytes, so nobody has to get base64 right on both sides.
    public PayloadCipher(string secret) => _key = SHA256.HashData(Encoding.UTF8.GetBytes(secret));

    public string Encrypt(string plaintext)
    {
        var plain = Encoding.UTF8.GetBytes(plaintext);
        var sealedBytes = new byte[NonceBytes + plain.Length + TagBytes];

        var nonce = sealedBytes.AsSpan(0, NonceBytes);
        var cipher = sealedBytes.AsSpan(NonceBytes, plain.Length);
        var tag = sealedBytes.AsSpan(NonceBytes + plain.Length, TagBytes);

        RandomNumberGenerator.Fill(nonce);

        using var aes = new AesGcm(_key, TagBytes);
        aes.Encrypt(nonce, plain, cipher, tag);

        return Convert.ToBase64String(sealedBytes);
    }

    public string Decrypt(string sealedBase64)
    {
        byte[] sealedBytes;

        try
        {
            sealedBytes = Convert.FromBase64String(sealedBase64);
        }
        catch (FormatException)
        {
            throw new CryptographicException("Payload is not valid base64");
        }

        if (sealedBytes.Length < NonceBytes + TagBytes)
        {
            throw new CryptographicException("Payload is too short");
        }

        var nonce = sealedBytes.AsSpan(0, NonceBytes);
        var cipher = sealedBytes.AsSpan(NonceBytes, sealedBytes.Length - NonceBytes - TagBytes);
        var tag = sealedBytes.AsSpan(sealedBytes.Length - TagBytes, TagBytes);

        var plain = new byte[cipher.Length];

        using var aes = new AesGcm(_key, TagBytes);
        aes.Decrypt(nonce, cipher, tag, plain);

        return Encoding.UTF8.GetString(plain);
    }
}
