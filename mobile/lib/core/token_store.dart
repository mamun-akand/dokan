import 'package:shared_preferences/shared_preferences.dart';

class TokenStore {
  TokenStore(this._prefs);

  static const _accessTokenKey = 'access_token';
  static const _refreshTokenKey = 'refresh_token';
  static const _branchKey = 'active_branch_id';
  static const _shopCodeKey = 'last_shop_code';
  static const _languageKey = 'language';
  static const _serverKey = 'api_base_url';
  static const _basketKey = 'guest_basket';
  static const _pushKey = 'push_enabled';
  static const _soundKey = 'order_sound';
  static const _skippedUpdateKey = 'update_skipped_build';
  static const _userIdKey = 'user_id';
  static const _ringSetupKey = 'ring_setup_shown';
  static const _bagSideKey = 'bag_on_left';
  static const _bagHeightKey = 'bag_height';

  final SharedPreferences _prefs;

  String? get accessToken => _prefs.getString(_accessTokenKey);

  String? get refreshToken => _prefs.getString(_refreshTokenKey);

  int? get activeBranchId => _prefs.getInt(_branchKey);

  String? get lastShopCode => _prefs.getString(_shopCodeKey);

  String? get languageCode => _prefs.getString(_languageKey);

  String? get serverUrl => _prefs.getString(_serverKey);

  bool get hasSession => (accessToken ?? '').isNotEmpty;

  int? get userId => _prefs.getInt(_userIdKey);

  /// Where this phone's owner last parked the cart bag: which edge, and how far down it (0 is the
  /// top of the free space, 1 the bottom). It opens on the right, a little below the middle.
  bool get bagOnLeft => _prefs.getBool(_bagSideKey) ?? false;

  double get bagHeight => _prefs.getDouble(_bagHeightKey) ?? 0.55;

  Future<void> saveBagSpot({required bool onLeft, required double height}) async {
    await _prefs.setBool(_bagSideKey, onLeft);
    await _prefs.setDouble(_bagHeightKey, height);
  }

  bool get ringSetupShown => _prefs.getBool(_ringSetupKey) ?? false;

  Future<void> saveRingSetupShown() => _prefs.setBool(_ringSetupKey, true);

  Future<void> saveUserId(int userId) => _prefs.setInt(_userIdKey, userId);

  String? get guestBasket => _prefs.getString(_basketKey);

  Future<void> saveGuestBasket(String? json) => json == null ? _prefs.remove(_basketKey) : _prefs.setString(_basketKey, json);

  bool? get pushEnabled => _prefs.getBool(_pushKey);

  Future<void> savePushEnabled(bool enabled) => _prefs.setBool(_pushKey, enabled);

  String get orderSound => _prefs.getString(_soundKey) ?? 'chime';

  Future<void> saveOrderSound(String name) => _prefs.setString(_soundKey, name);

  int get skippedUpdateBuild => _prefs.getInt(_skippedUpdateKey) ?? 0;

  Future<void> saveSkippedUpdateBuild(int build) => _prefs.setInt(_skippedUpdateKey, build);

  Future<void> saveTokens({required String accessToken, required String refreshToken}) async {
    await _prefs.setString(_accessTokenKey, accessToken);
    await _prefs.setString(_refreshTokenKey, refreshToken);
  }

  Future<void> saveActiveBranch(int branchId) => _prefs.setInt(_branchKey, branchId);

  Future<void> saveShopCode(String shopCode) => _prefs.setString(_shopCodeKey, shopCode);

  Future<void> saveLanguage(String languageCode) => _prefs.setString(_languageKey, languageCode);

  Future<void> saveServerUrl(String? url) => url == null || url.isEmpty ? _prefs.remove(_serverKey) : _prefs.setString(_serverKey, url);

  Future<void> clear() async {
    await _prefs.remove(_accessTokenKey);
    await _prefs.remove(_refreshTokenKey);
    await _prefs.remove(_branchKey);
    await _prefs.remove(_userIdKey);
  }
}
