class Product {
  Product({
    required this.itemId,
    required this.name,
    required this.nameBn,
    required this.code,
    required this.categoryName,
    required this.categoryNameBn,
    required this.brandName,
    required this.brandNameBn,
    required this.unitShortName,
    required this.unitShortNameBn,
    required this.shortDescription,
    required this.shortDescriptionBn,
    required this.imageUrl,
    required this.price,
    required this.mrp,
    required this.hasVariant,
    required this.isSellableOnline,
    required this.isActive,
    this.hasBarcode = false,
  });

  final int itemId;
  final String name;
  final String? nameBn;
  final String code;
  final String? categoryName;
  final String? categoryNameBn;
  final String? brandName;
  final String? brandNameBn;
  final String? unitShortName;
  final String? unitShortNameBn;
  final String? shortDescription;
  final String? shortDescriptionBn;
  final String? imageUrl;
  final double price;
  final double mrp;
  final bool hasVariant;
  final bool isSellableOnline;
  final bool isActive;

  /// Staff lists: the item (or a variant) carries a barcode.
  final bool hasBarcode;

  bool get hasSaving => mrp > price && price > 0;

  int get discountPercent => hasSaving ? (((mrp - price) / mrp) * 100).round() : 0;

  /// The same item switched on or off.
  Product withActive(bool active) => Product(
        itemId: itemId,
        name: name,
        nameBn: nameBn,
        code: code,
        categoryName: categoryName,
        categoryNameBn: categoryNameBn,
        brandName: brandName,
        brandNameBn: brandNameBn,
        unitShortName: unitShortName,
        unitShortNameBn: unitShortNameBn,
        shortDescription: shortDescription,
        shortDescriptionBn: shortDescriptionBn,
        imageUrl: imageUrl,
        price: price,
        mrp: mrp,
        hasVariant: hasVariant,
        isSellableOnline: isSellableOnline,
        isActive: active,
        hasBarcode: hasBarcode,
      );

  factory Product.fromJson(Map<String, dynamic> json) => Product(
        itemId: json['itemId'] as int,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        code: json['code'] as String,
        categoryName: json['categoryName'] as String?,
        categoryNameBn: json['categoryNameBn'] as String?,
        brandName: json['brandName'] as String?,
        brandNameBn: json['brandNameBn'] as String?,
        unitShortName: json['unitShortName'] as String?,
        unitShortNameBn: json['unitShortNameBn'] as String?,
        shortDescription: json['shortDescription'] as String?,
        shortDescriptionBn: json['shortDescriptionBn'] as String?,
        imageUrl: json['primaryImageUrl'] as String?,
        price: (json['price'] as num).toDouble(),
        mrp: (json['mrp'] as num).toDouble(),
        hasVariant: json['hasVariant'] as bool? ?? false,
        isSellableOnline: json['isSellableOnline'] as bool? ?? true,
        isActive: json['isActive'] as bool? ?? true,
        hasBarcode: json['hasBarcode'] as bool? ?? false,
      );
}

class ProductDetail {
  ProductDetail({
    required this.product,
    required this.description,
    required this.descriptionBn,
    required this.priceSource,
    required this.variants,
    required this.images,
    this.barcode,
  });

  final Product product;
  final String? description;
  final String? descriptionBn;

  final String priceSource;
  final List<ProductVariant> variants;
  final List<String> images;

  /// Only the shop sees this: a shopper's reply comes back with it blanked out.
  final String? barcode;

  factory ProductDetail.fromJson(Map<String, dynamic> json) => ProductDetail(
        product: Product.fromJson(json['item'] as Map<String, dynamic>),
        description: json['description'] as String?,
        descriptionBn: json['descriptionBn'] as String?,
        priceSource: json['priceSource'] as String? ?? 'Item',
        barcode: json['barcode'] as String?,
        variants: (json['variants'] as List? ?? const [])
            .map((e) => ProductVariant.fromJson(e as Map<String, dynamic>))
            .toList(),
        images: (json['images'] as List? ?? const [])
            .map((e) => (e as Map<String, dynamic>)['imageUrl'] as String)
            .toList(),
      );
}

class ProductVariant {
  ProductVariant({
    required this.variantId,
    required this.name,
    required this.nameBn,
    required this.price,
    required this.isActive,
  });

  final int variantId;
  final String name;
  final String? nameBn;
  final double price;
  final bool isActive;

  factory ProductVariant.fromJson(Map<String, dynamic> json) => ProductVariant(
        variantId: json['variantId'] as int,
        name: json['variantName'] as String,
        nameBn: json['variantNameBn'] as String?,
        price: (json['price'] as num).toDouble(),
        isActive: json['isActive'] as bool? ?? true,
      );
}

class Category {
  Category({
    required this.categoryId,
    required this.parentCategoryId,
    required this.name,
    required this.nameBn,
    required this.imageUrl,
    this.slug,
    this.isActive = true,
    this.isShared = false,
  });

  final int categoryId;
  final int parentCategoryId;
  final String name;
  final String? nameBn;
  final String? imageUrl;
  final String? slug;

  final bool isActive;

  final bool isShared;

  bool get isRoot => parentCategoryId == 0;

  factory Category.fromJson(Map<String, dynamic> json) => Category(
        categoryId: json['categoryId'] as int,
        parentCategoryId: json['parentCategoryId'] as int? ?? 0,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        imageUrl: json['imageUrl'] as String?,
        slug: json['slug'] as String?,
        isActive: json['isActive'] as bool? ?? true,
        isShared: json['isShared'] as bool? ?? false,
      );
}
