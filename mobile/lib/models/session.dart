class Session {
  Session({
    required this.user,
    required this.account,
    required this.roles,
    required this.permissions,
    required this.branches,
    required this.hasAllBranches,
    required this.activeBranchId,
  });

  final AppUser user;
  final AccountSummary account;
  final List<String> roles;
  final List<String> permissions;
  final List<BranchOption> branches;
  final bool hasAllBranches;
  final int activeBranchId;

  BranchOption? get activeBranch {
    for (final branch in branches) {
      if (branch.branchId == activeBranchId) return branch;
    }
    return null;
  }

  bool can(String permission) => permissions.contains(permission);

  bool get isCustomer => user.userType == 'Customer';

  factory Session.fromJson(Map<String, dynamic> json) => Session(
        user: AppUser.fromJson(json['user'] as Map<String, dynamic>),
        account: AccountSummary.fromJson(json['account'] as Map<String, dynamic>),
        roles: (json['roles'] as List? ?? const []).map((e) => e as String).toList(),
        permissions: (json['permissions'] as List? ?? const []).map((e) => e as String).toList(),
        branches: (json['branches'] as List? ?? const [])
            .map((e) => BranchOption.fromJson(e as Map<String, dynamic>))
            .toList(),
        hasAllBranches: json['hasAllBranches'] as bool? ?? false,
        activeBranchId: json['activeBranchId'] as int? ?? 0,
      );

  Session copyWith({int? activeBranchId}) => Session(
        user: user,
        account: account,
        roles: roles,
        permissions: permissions,
        branches: branches,
        hasAllBranches: hasAllBranches,
        activeBranchId: activeBranchId ?? this.activeBranchId,
      );
}

class AppUser {
  AppUser({required this.userId, required this.fullName, required this.email, required this.phone, required this.userType});

  final int userId;
  final String fullName;
  final String? email;
  final String? phone;
  final String userType;

  String get contact => (email ?? '').isNotEmpty ? email! : (phone ?? '');

  String get initials {
    final parts = fullName.trim().split(RegExp(r'\s+')).where((p) => p.isNotEmpty).toList();
    if (parts.isEmpty) return '?';
    if (parts.length == 1) return parts.first.characters(2);
    return '${parts.first.characters(1)}${parts.last.characters(1)}';
  }

  factory AppUser.fromJson(Map<String, dynamic> json) => AppUser(
        userId: json['userId'] as int,
        fullName: json['fullName'] as String,
        email: (json['email'] as String?)?.trim().isEmpty ?? true ? null : json['email'] as String,
        phone: json['phone'] as String?,
        userType: json['userType'] as String? ?? 'Staff',
      );
}

extension on String {
  String characters(int count) =>
      (length <= count ? this : substring(0, count)).toUpperCase();
}

class AccountSummary {
  AccountSummary({required this.accountId, required this.name, required this.nameBn, required this.currencyCode, this.phone});

  final int accountId;
  final String name;
  final String? nameBn;
  final String currencyCode;
  final String? phone;

  factory AccountSummary.fromJson(Map<String, dynamic> json) => AccountSummary(
        accountId: json['accountId'] as int,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        currencyCode: json['currencyCode'] as String? ?? '',
        phone: json['phone'] as String?,
      );
}

class BranchOption {
  BranchOption({
    required this.branchId,
    required this.name,
    required this.nameBn,
    required this.isDefault,
    this.address,
    this.city,
    this.phone,
    this.latitude,
    this.longitude,
  });

  final int branchId;
  final String name;
  final String? nameBn;
  final bool isDefault;
  final String? address;
  final String? city;
  final String? phone;
  final double? latitude;
  final double? longitude;

  /// On the map only once the owner has placed the pin.
  bool get hasLocation => latitude != null && longitude != null;

  factory BranchOption.fromJson(Map<String, dynamic> json) => BranchOption(
        branchId: json['branchId'] as int,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        isDefault: json['isDefault'] as bool? ?? false,
        address: json['address'] as String?,
        city: json['city'] as String?,
        phone: json['phone'] as String?,
        latitude: (json['latitude'] as num?)?.toDouble(),
        longitude: (json['longitude'] as num?)?.toDouble(),
      );
}

class ShopInfo {
  ShopInfo({
    required this.accountId,
    required this.code,
    required this.name,
    required this.nameBn,
    required this.currencyCode,
    required this.branches,
    required this.activeBranchId,
    required this.deliveryCharge,
    required this.freeDeliveryAbove,
    this.phone,
  });

  final int accountId;
  final String code;
  final String name;
  final String? nameBn;
  final String currencyCode;
  final String? phone;
  final List<BranchOption> branches;
  final int activeBranchId;
  final double deliveryCharge;
  final double? freeDeliveryAbove;

  factory ShopInfo.fromJson(Map<String, dynamic> json) => ShopInfo(
        accountId: json['accountId'] as int,
        code: json['code'] as String,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
        currencyCode: json['currencyCode'] as String? ?? '',
        branches: (json['branches'] as List? ?? const []).map((e) => BranchOption.fromJson(e as Map<String, dynamic>)).toList(),
        activeBranchId: json['activeBranchId'] as int? ?? 0,
        deliveryCharge: (json['deliveryCharge'] as num?)?.toDouble() ?? 0,
        freeDeliveryAbove: (json['freeDeliveryAbove'] as num?)?.toDouble(),
        phone: json['phone'] as String?,
      );
}

class Storefront {
  Storefront({required this.name, required this.nameBn, required this.branches, required this.activeBranchId, this.phone});

  final String name;
  final String? nameBn;
  /// The shop's own number - what a customer taps to call.
  final String? phone;
  final List<BranchOption> branches;
  final int activeBranchId;

  bool get canSwitch => branches.length > 1;

  BranchOption? get activeBranch {
    for (final branch in branches) {
      if (branch.branchId == activeBranchId) return branch;
    }
    return null;
  }
}

class TeamMember {
  TeamMember({
    required this.userId,
    required this.userName,
    required this.email,
    required this.phone,
    required this.fullName,
    required this.homeBranchId,
    required this.userType,
    required this.isActive,
  });

  final int userId;
  final String userName;
  final String? email;
  final String? phone;
  final String fullName;
  final int homeBranchId;
  final String userType;
  final bool isActive;

  String get contact => (email ?? '').isNotEmpty ? email! : (phone ?? userName);

  factory TeamMember.fromJson(Map<String, dynamic> json) => TeamMember(
        userId: json['userId'] as int,
        userName: json['userName'] as String,
        email: json['email'] as String?,
        phone: json['phone'] as String?,
        fullName: json['fullName'] as String,
        homeBranchId: json['homeBranchId'] as int? ?? 0,
        userType: json['userType'] as String? ?? 'Staff',
        isActive: json['isActive'] as bool? ?? true,
      );
}

class RoleOption {
  RoleOption({required this.roleId, required this.roleCode, required this.name, required this.nameBn});

  final int roleId;
  final String roleCode;
  final String name;
  final String? nameBn;

  factory RoleOption.fromJson(Map<String, dynamic> json) => RoleOption(
        roleId: json['roleId'] as int,
        roleCode: json['roleCode'] as String,
        name: json['name'] as String,
        nameBn: json['nameBn'] as String?,
      );
}
