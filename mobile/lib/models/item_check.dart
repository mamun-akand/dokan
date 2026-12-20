/// Every source's word on an item (POST /api/items/check): the reference list, other Dokan shops and the
/// free product databases, side by side - how sure they are, what they suggest, what looks wrong.
class ItemCheck {
  ItemCheck({
    this.barcode,
    required this.barcodeValid,
    this.originName,
    this.originNameBn,
    required this.confidence,
    this.suggested,
    this.sources = const [],
    this.findings = const [],
  });

  final String? barcode;
  final bool barcodeValid;

  /// Where the barcode number was issued ("Bangladesh"), from its first digits.
  final String? originName;
  final String? originNameBn;

  /// high | medium | low | none
  final String confidence;

  final CheckSuggestion? suggested;
  final List<CheckSource> sources;
  final List<CheckFinding> findings;

  bool get hasError => findings.any((f) => f.severity == 'error');
  bool get hasWarning => findings.any((f) => f.severity == 'warn');
  CheckFinding? get verified => findings.where((f) => f.code == 'verified').firstOrNull;

  factory ItemCheck.fromJson(Map<String, dynamic> j) => ItemCheck(
        barcode: j['barcode'] as String?,
        barcodeValid: j['barcodeValid'] as bool? ?? false,
        originName: j['originName'] as String?,
        originNameBn: j['originNameBn'] as String?,
        confidence: j['confidence'] as String? ?? 'none',
        suggested: j['suggested'] == null ? null : CheckSuggestion.fromJson(j['suggested'] as Map<String, dynamic>),
        sources: ((j['sources'] as List?) ?? const []).map((s) => CheckSource.fromJson(s as Map<String, dynamic>)).toList(),
        findings: ((j['findings'] as List?) ?? const []).map((f) => CheckFinding.fromJson(f as Map<String, dynamic>)).toList(),
      );
}

class CheckSuggestion {
  CheckSuggestion({required this.name, this.size, this.brandName, this.brandId, this.imageUrl});

  final String name;
  final String? size;
  final String? brandName;
  final int? brandId;
  final String? imageUrl;

  factory CheckSuggestion.fromJson(Map<String, dynamic> j) => CheckSuggestion(
        name: j['name'] as String,
        size: j['size'] as String?,
        brandName: j['brandName'] as String?,
        brandId: j['brandId'] as int?,
        imageUrl: j['imageUrl'] as String?,
      );
}

class CheckSource {
  CheckSource({required this.source, required this.name, this.brand, this.size, this.imageUrl, required this.agrees});

  /// reference | shops | openfoodfacts | openbeautyfacts | openproductsfacts | upcitemdb
  final String source;
  final String name;
  final String? brand;
  final String? size;
  final String? imageUrl;
  final bool agrees;

  factory CheckSource.fromJson(Map<String, dynamic> j) => CheckSource(
        source: j['source'] as String,
        name: j['name'] as String,
        brand: j['brand'] as String?,
        size: j['size'] as String?,
        imageUrl: j['imageUrl'] as String?,
        agrees: j['agrees'] as bool? ?? false,
      );
}

/// One thing the check found. The code picks the sentence; value and suggestion fill it in.
class CheckFinding {
  CheckFinding({required this.code, required this.severity, this.value, this.suggestion, this.brandId, this.count});

  final String code;

  /// ok | info | warn | error
  final String severity;
  final String? value;
  final String? suggestion;
  final int? brandId;
  final int? count;

  factory CheckFinding.fromJson(Map<String, dynamic> j) => CheckFinding(
        code: j['code'] as String,
        severity: j['severity'] as String? ?? 'info',
        value: j['value'] as String?,
        suggestion: j['suggestion'] as String?,
        brandId: j['brandId'] as int?,
        count: j['count'] as int?,
      );
}
