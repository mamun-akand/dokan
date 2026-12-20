class Branch {
  Branch({
    required this.branchId,
    required this.branchCode,
    required this.name,
    required this.nameBn,
    required this.city,
    required this.phone,
    required this.isDefault,
    required this.isActive,
    this.latitude,
    this.longitude,
  });

  final int branchId;
  final String branchCode;
  final String name;
  final String? nameBn;
  final String? city;
  final String? phone;
  final bool isDefault;
  final bool isActive;
  final double? latitude;
  final double? longitude;

  bool get hasLocation => latitude != null && longitude != null;

  factory Branch.fromJson(Map<String, dynamic> json) => Branch(
        branchId: json['branchId'] as int,
        branchCode: json['branchCode'] as String,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        city: json['city'] as String?,
        phone: json['phone'] as String?,
        isDefault: json['isDefault'] as bool? ?? false,
        isActive: json['isActive'] as bool? ?? true,
        latitude: (json['latitude'] as num?)?.toDouble(),
        longitude: (json['longitude'] as num?)?.toDouble(),
      );
}

class Warehouse {
  Warehouse({
    required this.warehouseId,
    required this.branchId,
    required this.branchName,
    required this.branchNameBn,
    required this.warehouseCode,
    required this.name,
    required this.nameBn,
    required this.city,
    required this.isDefault,
    required this.isActive,
  });

  final int warehouseId;
  final int branchId;
  final String branchName;
  final String? branchNameBn;
  final String warehouseCode;
  final String name;
  final String? nameBn;
  final String? city;
  final bool isDefault;
  final bool isActive;

  factory Warehouse.fromJson(Map<String, dynamic> json) => Warehouse(
        warehouseId: json['warehouseId'] as int,
        branchId: json['branchId'] as int,
        branchName: json['branchName'] as String? ?? '',
        branchNameBn: json['branchNameBn'] as String?,
        warehouseCode: json['warehouseCode'] as String,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        city: json['city'] as String?,
        isDefault: json['isDefault'] as bool? ?? false,
        isActive: json['isActive'] as bool? ?? true,
      );
}

class Paged<T> {
  Paged({required this.items, required this.totalCount});

  final List<T> items;
  final int totalCount;

  factory Paged.fromJson(Map<String, dynamic> json, T Function(Map<String, dynamic>) parse) => Paged(
        items: (json['items'] as List? ?? const [])
            .map((e) => parse(e as Map<String, dynamic>))
            .toList(),
        totalCount: json['totalCount'] as int? ?? 0,
      );
}
