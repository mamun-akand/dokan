import 'dart:convert';
import 'dart:typed_data';

import 'package:cryptography/cryptography.dart';

/// Seals API bodies with AES-256-GCM under the key the API also holds (`--dart-define=PAYLOAD_KEY=...`).
/// Wire format matches the API's PayloadCipher: base64( nonce[12] + ciphertext + tag[16] ).
class PayloadCipher {
  PayloadCipher(String secret) : _secret = secret;

  static const headerName = 'X-Payload-Encryption';
  static const version = 'v1';
  static const _nonceBytes = 12;
  static const _tagBytes = 16;

  final String _secret;
  final AesGcm _aes = AesGcm.with256bits(nonceLength: _nonceBytes);
  SecretKey? _key;

  // The passphrase is hashed to exactly 32 bytes, same as the API does.
  Future<SecretKey> _keyFor() async {
    final cached = _key;
    if (cached != null) return cached;
    final hash = await Sha256().hash(utf8.encode(_secret));
    return _key = SecretKey(hash.bytes);
  }

  Future<String> encrypt(String plaintext) async {
    final box = await _aes.encrypt(utf8.encode(plaintext), secretKey: await _keyFor());
    final sealed = Uint8List(box.nonce.length + box.cipherText.length + box.mac.bytes.length)
      ..setAll(0, box.nonce)
      ..setAll(box.nonce.length, box.cipherText)
      ..setAll(box.nonce.length + box.cipherText.length, box.mac.bytes);
    return base64Encode(sealed);
  }

  Future<String> decrypt(String sealedBase64) async {
    final sealed = base64Decode(sealedBase64);
    if (sealed.length < _nonceBytes + _tagBytes) {
      throw const FormatException('Sealed payload is too short');
    }
    final box = SecretBox(
      sealed.sublist(_nonceBytes, sealed.length - _tagBytes),
      nonce: sealed.sublist(0, _nonceBytes),
      mac: Mac(sealed.sublist(sealed.length - _tagBytes)),
    );
    final plain = await _aes.decrypt(box, secretKey: await _keyFor());
    return utf8.decode(plain);
  }
}
