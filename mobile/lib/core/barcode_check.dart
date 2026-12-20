/// What a scan is allowed to return, and when.
///
/// A pack can carry several codes (the product barcode, a QR code, a batch or price label) and a
/// camera frame can misread bars, so a scan is accepted only when:
///  - it is a product barcode (EAN-13, EAN-8, UPC-A, UPC-E) whose check digit is right, or another
///    code (Code 128 - the shop's own labels) when no product barcode is in view; and
///  - the same value has been read in several frames in a row (2 for a product barcode, whose check
///    digit already guards it; 3 for anything else, which has no such guard).
library;

enum CodeKind {
  /// EAN-13, EAN-8, UPC-A, UPC-E: carries a check digit.
  product,

  /// Anything else the scanner reads (Code 128): no check digit to trust.
  other,
}

class ScanCandidate {
  const ScanCandidate(this.value, this.kind, {this.upcE = false});

  final String value;
  final CodeKind kind;

  /// A UPC-E code: its check digit belongs to the long (UPC-A) form.
  final bool upcE;
}

bool _digits(String value) => value.isNotEmpty && value.codeUnits.every((c) => c >= 0x30 && c <= 0x39);

/// The GS1 check digit (EAN-8, UPC-A, EAN-13, GTIN-14 all share it): from the right, the digits before
/// the check digit are weighted 3, 1, 3, 1...
bool hasValidCheckDigit(String value) {
  if (!_digits(value) || ![8, 12, 13, 14].contains(value.length)) return false;
  var sum = 0;
  for (var i = value.length - 2, weight = 3; i >= 0; i--, weight = 4 - weight) {
    sum += (value.codeUnitAt(i) - 0x30) * weight;
  }
  return (10 - sum % 10) % 10 == value.codeUnitAt(value.length - 1) - 0x30;
}

/// UPC-E (8 digits: number system, six digits, check digit) written out as the UPC-A it stands for.
/// Null when it is not a UPC-E shape.
String? upcEToUpcA(String upcE) {
  if (!_digits(upcE) || upcE.length != 8 || (upcE[0] != '0' && upcE[0] != '1')) return null;
  final n = upcE[0], d = upcE.substring(1, 7), c = upcE[7];
  final last = d[5];
  final body = switch (last) {
    '0' || '1' || '2' => '${d.substring(0, 2)}${last}0000${d.substring(2, 5)}',
    '3' => '${d.substring(0, 3)}00000${d.substring(3, 5)}',
    '4' => '${d.substring(0, 4)}00000${d[4]}',
    _ => '${d.substring(0, 5)}0000$last',
  };
  return '$n$body$c';
}

/// Whether a product barcode read is a real one: the right length and check digit.
bool isValidProductCode(String value, {bool upcE = false}) {
  // Some phones hand UPC-E over already written out (12 or 13 digits); those check like any other.
  if (upcE && value.length == 8) {
    final long = upcEToUpcA(value);
    return long != null && hasValidCheckDigit(long);
  }
  return hasValidCheckDigit(value);
}

/// A product barcode the way it is printed under the bars. An EAN-13 that starts with 0 is a UPC-A,
/// printed with 12 digits, but some scanners hand it over as 13; the leading 0 goes (the check digit
/// is unchanged by it).
String printedForm(String value) =>
    value.length == 13 && value.startsWith('0') && _digits(value) ? value.substring(1) : value;

/// Feeds on camera frames and answers with a code once it can be trusted.
class StableScan {
  StableScan({this.productReads = 2, this.otherReads = 3});

  final int productReads;
  final int otherReads;

  String? _last;
  int _count = 0;

  /// How many frames in a row the current code has been seen - for the "holding steady" hint.
  int get seen => _count;

  /// The code to use from one frame: a valid product barcode first, then any other code.
  /// Product barcodes that fail their check digit are misreads and never picked.
  static ScanCandidate? pick(List<ScanCandidate> frame) {
    ScanCandidate? other;
    for (final c in frame) {
      final value = c.value.trim();
      if (value.isEmpty) continue;
      if (c.kind == CodeKind.product) {
        if (isValidProductCode(value, upcE: c.upcE)) return ScanCandidate(printedForm(value), CodeKind.product, upcE: c.upcE);
      } else {
        other ??= ScanCandidate(value, CodeKind.other);
      }
    }
    return other;
  }

  /// One frame in; the accepted code out, or null while it still needs confirming.
  /// A frame with nothing usable keeps the count, so a blink of blur does not start over.
  String? feed(List<ScanCandidate> frame) {
    final best = pick(frame);
    if (best == null) return null;
    if (best.value == _last) {
      _count++;
    } else {
      _last = best.value;
      _count = 1;
    }
    final needed = best.kind == CodeKind.product ? productReads : otherReads;
    return _count >= needed ? best.value : null;
  }
}
