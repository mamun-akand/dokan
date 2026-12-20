/// What the server's scan engine says a scanned pack is (GET /api/items/scan/{code}).
class ItemScan {
  ItemScan({required this.status, required this.barcode, this.item, this.reference, this.candidates = const [], this.draft});

  /// exists | match | reference | unknown
  final String status;

  /// The barcode to save on the item, in its standard form.
  final String barcode;

  final ScanItem? item;
  final ScanReference? reference;
  final List<ScanItem> candidates;
  final ItemDraft? draft;

  factory ItemScan.fromJson(Map<String, dynamic> j) => ItemScan(
        status: j['status'] as String,
        barcode: j['barcode'] as String,
        item: j['item'] == null ? null : ScanItem.fromJson(j['item'] as Map<String, dynamic>),
        reference: j['reference'] == null ? null : ScanReference.fromJson(j['reference'] as Map<String, dynamic>),
        candidates: ((j['candidates'] as List?) ?? const [])
            .map((c) => ScanItem.fromJson((c as Map<String, dynamic>)['item'] as Map<String, dynamic>))
            .toList(),
        draft: j['draft'] == null ? null : ItemDraft.fromJson(j['draft'] as Map<String, dynamic>),
      );
}

class ScanItem {
  ScanItem({required this.itemId, required this.name, this.nameBn, required this.code, this.brandName, this.imageUrl, required this.isActive});

  final int itemId;
  final String name;
  final String? nameBn;
  final String code;
  final String? brandName;
  final String? imageUrl;
  final bool isActive;

  factory ScanItem.fromJson(Map<String, dynamic> j) => ScanItem(
        itemId: j['itemId'] as int,
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        code: j['code'] as String,
        brandName: j['brandName'] as String?,
        imageUrl: j['primaryImageUrl'] as String?,
        isActive: j['isActive'] as bool? ?? true,
      );
}

class ScanReference {
  ScanReference({required this.name, this.source = 'reference', this.size, this.minorCategoryName, this.mrp, this.otherNames = const []});

  final String name;

  /// Whose name it is: reference (the list), or the product database that knew the pack when the list did not.
  final String source;
  final String? size;
  final String? minorCategoryName;
  final double? mrp;
  final List<String> otherNames;

  factory ScanReference.fromJson(Map<String, dynamic> j) => ScanReference(
        name: j['name'] as String,
        source: j['source'] as String? ?? 'reference',
        size: j['size'] as String?,
        minorCategoryName: j['minorCategoryName'] as String?,
        mrp: (j['mrp'] as num?)?.toDouble(),
        otherNames: ((j['otherNames'] as List?) ?? const []).cast<String>(),
      );
}

/// A new item filled in from the reference list, for staff to check and edit before saving.
class ItemDraft {
  ItemDraft({required this.name, this.nameBn, this.categoryId, this.brandId, this.unitId, required this.mrp, required this.sellingPrice, required this.barcode, this.imageUrl, this.source, this.sourceKey});

  final String name;
  final String? nameBn;
  final int? categoryId;
  final int? brandId;
  final int? unitId;
  final double mrp;
  final double sellingPrice;
  final String barcode;

  /// A product database's picture of the pack; copied into the shop's own store when the item is saved.
  final String? imageUrl;

  /// The reference list's own name for the pack, shown so staff can see where the draft came from.
  final String? source;

  /// Where the draft came from (reference, openfoodfacts, ...), for the note above the form.
  final String? sourceKey;

  factory ItemDraft.fromJson(Map<String, dynamic> j) => ItemDraft(
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        categoryId: j['categoryId'] as int?,
        brandId: j['brandId'] as int?,
        unitId: j['unitId'] as int?,
        mrp: (j['mrp'] as num?)?.toDouble() ?? 0,
        sellingPrice: (j['sellingPrice'] as num?)?.toDouble() ?? 0,
        barcode: j['barcode'] as String,
        imageUrl: j['imageUrl'] as String?,
      );

  ItemDraft from(String source, {String? sourceKey}) => ItemDraft(
        name: name,
        nameBn: nameBn,
        categoryId: categoryId,
        brandId: brandId,
        unitId: unitId,
        mrp: mrp,
        sellingPrice: sellingPrice,
        barcode: barcode,
        imageUrl: imageUrl,
        source: source,
        sourceKey: sourceKey,
      );
}
