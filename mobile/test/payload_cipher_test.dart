import 'dart:convert';

import 'package:ecommerce_saas/core/payload_cipher.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  const key = 'integration-test-payload-key-do-not-use-anywhere-else-0123456789';

  test('a sealed body opens again with the same key and not with another', () async {
    final cipher = PayloadCipher(key);
    final plain = jsonEncode({'accountCode': 'NGS', 'name': 'নোয়াখালী স্টোর'});

    final sealed = await cipher.encrypt(plain);
    expect(sealed, isNot(contains('NGS')));
    expect(await cipher.decrypt(sealed), plain);

    expect(() => PayloadCipher('some-other-key-of-at-least-thirty-two-chars').decrypt(sealed), throwsA(anything));
  });

  test('a body sealed by the API opens on the phone', () async {
    // Produced by ECommerceSaaS.Shared.Security.PayloadCipher (see PayloadCipherTests in the .NET unit tests).
    const sealedByApi = 'wK26S7DIt7a8bQyxJBbqWP8XApSJQVytclgit/rnvLcmxB8wcjHsnvzXyyX47RlNLILR15zicXxicvoR/zixFKkQb4wZ/2pi0xor';
    expect(await PayloadCipher(key).decrypt(sealedByApi), '{"success":true,"message":"hello from the api"}');
  });
}
