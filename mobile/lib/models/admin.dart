
class Brand {
  Brand({required this.brandId, required this.name, required this.nameBn, required this.isActive, this.isShared = false});

  final int brandId;
  final String name;
  final String? nameBn;
  final bool isActive;

  final bool isShared;

  factory Brand.fromJson(Map<String, dynamic> j) => Brand(
        brandId: j['brandId'] as int,
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        isActive: j['isActive'] as bool? ?? true,
        isShared: j['isShared'] as bool? ?? false,
      );
}

class Unit {
  Unit({required this.unitId, required this.name, required this.nameBn, required this.shortName, required this.shortNameBn, required this.decimalPlaces, this.isShared = false});

  final int unitId;
  final String name;
  final String? nameBn;
  final String shortName;
  final String? shortNameBn;
  final int decimalPlaces;

  final bool isShared;

  factory Unit.fromJson(Map<String, dynamic> j) => Unit(
        unitId: j['unitId'] as int,
        name: j['name'] as String,
        nameBn: j['nameBn'] as String?,
        shortName: j['shortName'] as String,
        shortNameBn: j['shortNameBn'] as String?,
        decimalPlaces: j['decimalPlaces'] as int? ?? 0,
        isShared: j['isShared'] as bool? ?? false,
      );
}

class AdminItem {
  AdminItem({
    required this.itemId,
    required this.code,
    required this.name,
    required this.nameBn,
    required this.categoryId,
    required this.brandId,
    required this.unitId,
    required this.barcode,
    required this.sku,
    required this.purchasePrice,
    required this.sellingPrice,
    required this.mrp,
    required this.taxPercentage,
    required this.isSellableOnline,
    required this.reorderLevel,
    required this.imageUrl,
    required this.description,
    required this.descriptionBn,
    required this.isActive,
  });

  final int itemId;
  final String code;
  final String name;
  final String? nameBn;
  final int categoryId;
  final int brandId;
  final int unitId;
  final String? barcode;
  final String? sku;
  final double purchasePrice;
  final double sellingPrice;
  final double mrp;
  final double taxPercentage;
  final bool isSellableOnline;
  final double reorderLevel;
  final String? imageUrl;
  final String? description;
  final String? descriptionBn;
  final bool isActive;

  factory AdminItem.fromJson(Map<String, dynamic> j) {
    final item = j['item'] as Map<String, dynamic>;
    return AdminItem(
      itemId: item['itemId'] as int,
      code: item['code'] as String,
      name: item['name'] as String,
      nameBn: item['nameBn'] as String?,
      categoryId: item['categoryId'] as int? ?? 0,
      brandId: j['brandId'] as int? ?? 0,
      unitId: j['unitId'] as int? ?? 0,
      barcode: j['barcode'] as String?,
      sku: item['sku'] as String?,
      purchasePrice: (j['purchasePrice'] as num?)?.toDouble() ?? 0,
      sellingPrice: (j['catalogPrice'] as num?)?.toDouble() ?? (item['price'] as num).toDouble(),
      mrp: (item['mrp'] as num?)?.toDouble() ?? 0,
      taxPercentage: (j['taxPercentage'] as num?)?.toDouble() ?? 0,
      isSellableOnline: item['isSellableOnline'] as bool? ?? true,
      reorderLevel: (j['reorderLevel'] as num?)?.toDouble() ?? 0,
      imageUrl: item['primaryImageUrl'] as String?,
      description: j['description'] as String?,
      descriptionBn: j['descriptionBn'] as String?,
      isActive: item['isActive'] as bool? ?? true,
    );
  }

  Map<String, dynamic> toJson() => {
        'code': code,
        'name': name,
        'nameBn': nameBn,
        'sku': sku,
        'barcode': barcode,
        'categoryId': categoryId,
        'brandId': brandId,
        'unitId': unitId,
        'description': description,
        'descriptionBn': descriptionBn,
        'purchasePrice': purchasePrice,
        'sellingPrice': sellingPrice,
        'mrp': mrp,
        'taxPercentage': taxPercentage,
        'isSellableOnline': isSellableOnline,
        'reorderLevel': reorderLevel,
        'primaryImageUrl': imageUrl,
        'isActive': isActive,
      };
}

class PriceChange {
  PriceChange({required this.branchId, required this.oldPrice, required this.newPrice, required this.oldMrp, required this.newMrp, required this.oldCost, required this.newCost, required this.source, required this.at});

  final int branchId;
  final double? oldPrice;
  final double newPrice;
  final double? oldMrp;
  final double? newMrp;
  final double? oldCost;
  final double? newCost;
  final String source;
  final DateTime at;

  bool get priceMoved => oldPrice != newPrice;
  bool get costMoved => newCost != null && oldCost != newCost;
  bool get mrpMoved => newMrp != null && oldMrp != newMrp;

  factory PriceChange.fromJson(Map<String, dynamic> j) => PriceChange(
        branchId: j['branchId'] as int? ?? 0,
        oldPrice: (j['oldSellingPrice'] as num?)?.toDouble(),
        newPrice: (j['newSellingPrice'] as num).toDouble(),
        oldMrp: (j['oldMrp'] as num?)?.toDouble(),
        newMrp: (j['newMrp'] as num?)?.toDouble(),
        oldCost: (j['oldPurchasePrice'] as num?)?.toDouble(),
        newCost: (j['newPurchasePrice'] as num?)?.toDouble(),
        source: j['source'] as String? ?? 'manual',
        at: DateTime.parse(j['changedAt'] as String).toLocal(),
      );
}

class ImportOutcome {
  ImportOutcome({required this.created, required this.updated, required this.unchanged, required this.failed, required this.stockLines, required this.errors});

  final int created;
  final int updated;
  final int unchanged;
  final int failed;
  final int stockLines;
  final List<ImportRowError> errors;

  factory ImportOutcome.fromJson(Map<String, dynamic> j) => ImportOutcome(
        created: j['created'] as int? ?? 0,
        updated: j['updated'] as int? ?? 0,
        unchanged: j['unchanged'] as int? ?? 0,
        failed: j['failed'] as int? ?? 0,
        stockLines: j['stockLines'] as int? ?? 0,
        errors: (j['errors'] as List? ?? []).map((e) => ImportRowError.fromJson(e as Map<String, dynamic>)).toList(),
      );
}

class ImportRowError {
  ImportRowError({required this.row, required this.message});

  final int row;
  final String message;

  factory ImportRowError.fromJson(Map<String, dynamic> j) => ImportRowError(row: j['row'] as int? ?? 0, message: j['message'] as String? ?? '');
}

class SetupCounts {
  const SetupCounts({required this.categories, required this.units, required this.items, required this.stocked});

  final int categories;
  final int units;
  final int items;
  final int stocked;
}
