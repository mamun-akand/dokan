import 'package:ecommerce_saas/core/barcode_check.dart';
import 'package:flutter_test/flutter_test.dart';

const _product = CodeKind.product;
const _other = CodeKind.other;

void main() {
  group('check digit', () {
    test('real EAN-13, UPC-A, EAN-8 and GTIN-14 codes pass', () {
      expect(hasValidCheckDigit('4006381333931'), isTrue); // EAN-13
      expect(hasValidCheckDigit('036000291452'), isTrue); // UPC-A
      expect(hasValidCheckDigit('0036000291452'), isTrue); // the same UPC-A as EAN-13
      expect(hasValidCheckDigit('96385074'), isTrue); // EAN-8
      expect(hasValidCheckDigit('10036000291459'), isTrue); // GTIN-14
    });

    test('one wrong digit, a swapped pair, or a wrong length fails', () {
      expect(hasValidCheckDigit('4006381333932'), isFalse);
      expect(hasValidCheckDigit('4006381333391'), isFalse);
      expect(hasValidCheckDigit('036000291453'), isFalse);
      expect(hasValidCheckDigit('400638133393'), isFalse);
      expect(hasValidCheckDigit('ABC6381333931'), isFalse);
      expect(hasValidCheckDigit(''), isFalse);
    });
  });

  group('UPC-E', () {
    test('writes out every UPC-E pattern as its UPC-A', () {
      // The sixth digit picks the pattern.
      expect(upcEToUpcA('04252614'), '042100005264'); // ends in 1 (0-2)
      expect(upcEToUpcA('01234505'), '012000003455'); // ends in 0 (0-2)
      expect(upcEToUpcA('01234531'), '012300000451'); // ends in 3
      expect(upcEToUpcA('01234543'), '012340000053'); // ends in 4
      expect(upcEToUpcA('01234567'), '012345000067'); // ends in 6 (5-9)
    });

    test('is valid only when its long form checks out', () {
      expect(isValidProductCode('04252614', upcE: true), isTrue);
      expect(isValidProductCode('04252615', upcE: true), isFalse);
      expect(upcEToUpcA('24252614'), isNull); // number system must be 0 or 1
    });

    test('a UPC-E the phone already wrote out in full checks like a UPC-A', () {
      expect(isValidProductCode('042100005264', upcE: true), isTrue);
      expect(isValidProductCode('0042100005264', upcE: true), isTrue);
      expect(isValidProductCode('042100005265', upcE: true), isFalse);
    });
  });

  group('picking a code from a frame', () {
    test('the product barcode wins over a QR or label next to it', () {
      final pick = StableScan.pick(const [
        ScanCandidate('BATCH-2026-09-A17', _other),
        ScanCandidate('4006381333931', _product),
      ]);
      expect(pick?.value, '4006381333931');
      expect(pick?.kind, _product);
    });

    test('a product barcode with a wrong check digit is a misread and is skipped', () {
      expect(StableScan.pick(const [ScanCandidate('4006381333932', _product)]), isNull);
      expect(
        StableScan.pick(const [ScanCandidate('4006381333932', _product), ScanCandidate('SHOP-001', _other)])?.value,
        'SHOP-001',
      );
    });

    test('blank reads are ignored', () {
      expect(StableScan.pick(const [ScanCandidate('  ', _other)]), isNull);
    });
  });

  group('confirming over frames', () {
    test('a product barcode is accepted on its second matching frame', () {
      final scan = StableScan();
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), isNull);
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), '4006381333931');
    });

    test('a label without a check digit needs three matching frames', () {
      final scan = StableScan();
      expect(scan.feed(const [ScanCandidate('SHOP-001', _other)]), isNull);
      expect(scan.feed(const [ScanCandidate('SHOP-001', _other)]), isNull);
      expect(scan.feed(const [ScanCandidate('SHOP-001', _other)]), 'SHOP-001');
    });

    test('a different read in between starts the count again', () {
      final scan = StableScan();
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), isNull);
      expect(scan.feed(const [ScanCandidate('036000291452', _product)]), isNull);
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), isNull);
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), '4006381333931');
    });

    test('an empty or misread frame in between does not reset the count', () {
      final scan = StableScan();
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), isNull);
      expect(scan.feed(const [ScanCandidate('4006381333932', _product)]), isNull);
      expect(scan.feed(const []), isNull);
      expect(scan.feed(const [ScanCandidate('4006381333931', _product)]), '4006381333931');
    });

    test('the code comes back exactly as printed - a 12-digit UPC-A stays 12 digits', () {
      final scan = StableScan();
      scan.feed(const [ScanCandidate('036000291452', _product)]);
      expect(scan.feed(const [ScanCandidate('036000291452', _product)]), '036000291452');
    });

    test('a UPC-A the scanner reports as a 13-digit EAN comes back as its printed 12 digits', () {
      final scan = StableScan();
      scan.feed(const [ScanCandidate('0036000291452', _product)]);
      expect(scan.feed(const [ScanCandidate('0036000291452', _product)]), '036000291452');
    });

    test('an EAN-13 that does not start with 0 is left exactly as it is', () {
      expect(printedForm('8941100500015'), '8941100500015');
      expect(printedForm('4006381333931'), '4006381333931');
      expect(printedForm('036000291452'), '036000291452');
    });
  });
}
