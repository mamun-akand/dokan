using System.Security.Cryptography;
using ECommerceSaaS.Shared.Security;

namespace ECommerceSaaS.UnitTests;

public sealed class PayloadCipherTests
{
    private const string Key = "integration-test-payload-key-do-not-use-anywhere-else-0123456789";

    [Fact]
    public void A_sealed_body_opens_again_with_the_same_key_and_not_with_another()
    {
        var cipher = new PayloadCipher(Key);
        const string plain = """{"accountCode":"NGS","name":"নোয়াখালী স্টোর"}""";

        var sealedBody = cipher.Encrypt(plain);

        Assert.DoesNotContain("NGS", sealedBody);
        Assert.Equal(plain, cipher.Decrypt(sealedBody));
        Assert.NotEqual(sealedBody, cipher.Encrypt(plain)); // fresh nonce every time

        Assert.ThrowsAny<CryptographicException>(() => new PayloadCipher("some-other-key-of-at-least-thirty-two-chars").Decrypt(sealedBody));
        Assert.ThrowsAny<CryptographicException>(() => cipher.Decrypt("bm90LXNlYWxlZA=="));
        Assert.ThrowsAny<CryptographicException>(() => cipher.Decrypt("not base64"));
    }

    [Fact]
    public void A_body_sealed_by_the_phone_opens_on_the_api()
    {
        // Produced by mobile/lib/core/payload_cipher.dart (see mobile/test/payload_cipher_test.dart).
        const string sealedByPhone = "YxzIdYD2gHiFPVuOoqt3HMtGDY6iD6Uav0y8jRk2mhpTXuaivn5RdiUcRrqBcer7Oxx9gvMqHnzXMvOcm10X+/eKsuUgeLKVfuKaVpM=";

        Assert.Equal("""{"success":true,"message":"hello from the phone"}""", new PayloadCipher(Key).Decrypt(sealedByPhone));
    }
}
