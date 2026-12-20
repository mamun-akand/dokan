import 'dart:convert';

import 'package:shared_preferences/shared_preferences.dart';

/// The last reply of every GET the app made, kept on the phone so a screen can paint before the
/// network answers. Raw JSON in, raw JSON out; the providers parse it the same way they parse a
/// live reply. Bounded: the oldest entries go when the total passes [maxBytes].
class ReadCache {
  ReadCache(this._prefs) {
    final raw = _prefs.getString(_indexKey);
    if (raw != null) {
      final index = jsonDecode(raw) as Map<String, dynamic>;
      for (final entry in index.entries) {
        final meta = entry.value as Map<String, dynamic>;
        _index[entry.key] = _Meta(fetchedAt: meta['t'] as int, size: meta['s'] as int);
      }
    }
  }

  static const _indexKey = 'rc_index';
  static const _prefix = 'rc:';

  /// A reply younger than this is served without asking the server again.
  static const fresh = Duration(seconds: 15);

  static const maxBytes = 1500 * 1024;

  final SharedPreferences _prefs;
  final Map<String, _Meta> _index = {};

  /// The cached reply for [key], or null. [CacheEntry.isFresh] says whether it is worth refreshing.
  CacheEntry? peek(String key) {
    final meta = _index[key];
    if (meta == null) return null;
    final raw = _prefs.getString(_prefix + key);
    if (raw == null) return null;
    return CacheEntry(jsonDecode(raw), DateTime.fromMillisecondsSinceEpoch(meta.fetchedAt));
  }

  bool has(String key) => _index.containsKey(key);

  Future<void> put(String key, dynamic raw) async {
    final encoded = jsonEncode(raw);
    _index[key] = _Meta(fetchedAt: DateTime.now().millisecondsSinceEpoch, size: encoded.length);
    await _prefs.setString(_prefix + key, encoded);
    await _trim();
    await _saveIndex();
  }

  /// Seeds an entry only when nothing newer is there (the catalog shipped inside the app).
  Future<void> seed(String key, dynamic raw) async {
    if (_index.containsKey(key)) return;
    final encoded = jsonEncode(raw);
    _index[key] = _Meta(fetchedAt: 0, size: encoded.length);
    await _prefs.setString(_prefix + key, encoded);
    await _saveIndex();
  }

  /// A push notification brought an order as a list row: put it into every cached order list and
  /// detail under [scope] right now, and leave those entries stale so the next read also refreshes.
  Future<void> applyOrder(String scope, Map<String, dynamic> summary) async {
    final headerId = summary['headerId'];
    if (headerId is! int) return;
    final status = summary['status'];

    for (final key in _index.keys.toList()) {
      if (!key.startsWith('$scope/api/orders')) continue;
      final raw = _prefs.getString(_prefix + key);
      if (raw == null) continue;
      final decoded = jsonDecode(raw);
      final path = key.substring(scope.length);

      if (path == '/api/orders/$headerId' && decoded is Map<String, dynamic>) {
        decoded['status'] = status;
        decoded['statusName'] = summary['statusName'];
        decoded['paymentStatus'] = summary['paymentStatus'];
        await _putStale(key, decoded);
        continue;
      }

      if (decoded is! Map<String, dynamic> || decoded['items'] is! List) continue;
      final items = List<dynamic>.from(decoded['items'] as List);
      final query = Uri.splitQueryString(path.contains('?') ? path.substring(path.indexOf('?') + 1) : '');
      final statusFilter = int.tryParse(query['status'] ?? '');
      final firstPage = (query['pageNumber'] ?? '1') == '1';
      final belongs = statusFilter == null || statusFilter == status;
      final at = items.indexWhere((e) => e is Map && e['headerId'] == headerId);

      var total = (decoded['totalCount'] as num?)?.toInt() ?? items.length;
      if (at >= 0) {
        if (belongs) {
          items[at] = {...items[at] as Map, ...summary};
        } else {
          items.removeAt(at);
          total = total > 0 ? total - 1 : 0;
        }
      } else if (belongs && firstPage) {
        items.insert(0, summary);
        total += 1;
      } else {
        continue;
      }
      decoded['items'] = items;
      decoded['totalCount'] = total;
      await _putStale(key, decoded);
    }
  }

  Future<void> _putStale(String key, dynamic raw) async {
    final encoded = jsonEncode(raw);
    _index[key] = _Meta(fetchedAt: 0, size: encoded.length);
    await _prefs.setString(_prefix + key, encoded);
    await _saveIndex();
  }

  /// Marks every entry whose key starts with [prefix] as stale, so the next read refreshes it.
  void expire(String prefix) {
    for (final entry in _index.entries) {
      if (entry.key.startsWith(prefix)) entry.value.fetchedAt = 0;
    }
  }

  /// Drops every entry whose key starts with [prefix] (a signed-out user's private lists).
  Future<void> remove(String prefix) async {
    final gone = _index.keys.where((k) => k.startsWith(prefix)).toList();
    for (final key in gone) {
      _index.remove(key);
      await _prefs.remove(_prefix + key);
    }
    await _saveIndex();
  }

  Future<void> _trim() async {
    var total = _index.values.fold(0, (sum, m) => sum + m.size);
    if (total <= maxBytes) return;
    final oldestFirst = _index.entries.toList()..sort((a, b) => a.value.fetchedAt.compareTo(b.value.fetchedAt));
    for (final entry in oldestFirst) {
      if (total <= maxBytes) break;
      total -= entry.value.size;
      _index.remove(entry.key);
      await _prefs.remove(_prefix + entry.key);
    }
  }

  Future<void> _saveIndex() => _prefs.setString(
        _indexKey,
        jsonEncode({for (final e in _index.entries) e.key: {'t': e.value.fetchedAt, 's': e.value.size}}),
      );
}

class CacheEntry {
  const CacheEntry(this.raw, this.fetchedAt);

  final dynamic raw;
  final DateTime fetchedAt;

  bool get isFresh => DateTime.now().difference(fetchedAt) < ReadCache.fresh;
}

class _Meta {
  _Meta({required this.fetchedAt, required this.size});

  int fetchedAt;
  final int size;
}
