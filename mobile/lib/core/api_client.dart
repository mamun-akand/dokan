import 'dart:convert';
import 'dart:typed_data';

import 'package:dio/dio.dart';

import 'api_exception.dart';
import 'payload_cipher.dart';
import 'read_cache.dart';
import 'token_store.dart';

const apiBaseUrl = String.fromEnvironment('API_BASE_URL', defaultValue: '');

const builtInShopCode = String.fromEnvironment('SHOP_CODE', defaultValue: '');

const googleClientId = String.fromEnvironment('GOOGLE_CLIENT_ID', defaultValue: '');

// Same passphrase as the API's PayloadEncryption:Key. Empty means plain JSON, which the API still accepts.
const payloadKey = String.fromEnvironment('PAYLOAD_KEY', defaultValue: '');

/// A GET the app knows how to parse - the same description serves a live call and the cached copy.
class ApiRequest<T> {
  const ApiRequest(this.path, {this.query, required this.parse});

  final String path;
  final Map<String, dynamic>? query;
  final T Function(dynamic raw) parse;
}

/// How renewing a session went.
enum _Refresh { renewed, rejected, unavailable }

class ApiClient {
  ApiClient(this._tokens, {this.cache}) {
    _dio = Dio(BaseOptions(
      baseUrl: _tokens.serverUrl ?? apiBaseUrl,
      connectTimeout: const Duration(seconds: 15),
      receiveTimeout: const Duration(seconds: 20),
      validateStatus: (_) => true,
    ));
    if (payloadKey.isNotEmpty) {
      _dio.interceptors.add(_SealedTraffic(PayloadCipher(payloadKey)));
    }
  }

  final TokenStore _tokens;
  late final Dio _dio;

  /// Every successful GET lands here so screens can paint from the last reply first.
  final ReadCache? cache;

  /// Cache key for a GET: who is asking (user or shop, plus branch) and what for.
  String cacheKey(String path, [Map<String, dynamic>? query]) {
    final keys = (query ?? const {}).entries.where((e) => e.value != null).toList()..sort((a, b) => a.key.compareTo(b.key));
    final q = keys.map((e) => '${e.key}=${e.value}').join('&');
    return '$cacheScope$path${q.isEmpty ? '' : '?$q'}';
  }

  /// Key prefix of everything the signed-in user (or the guest) sees: user or shop, then branch.
  String get cacheScope {
    final who = _tokens.hasSession ? 'u${_tokens.userId ?? 0}' : 's${_tokens.lastShopCode ?? ''}';
    return '$who/b${_tokens.activeBranchId ?? 0}';
  }

  Future<dynamic> get(String path, {Map<String, dynamic>? query}) async {
    final data = await _send('GET', path, query: query);
    if (cache != null && data != null) await cache!.put(cacheKey(path, query), data);
    return data;
  }

  Future<T> fetch<T>(ApiRequest<T> request) async => request.parse(await get(request.path, query: request.query));

  DateTime _lastWake = DateTime.fromMillisecondsSinceEpoch(0);

  /// Tells the server an order is about to be placed, so the free-tier database resumes now rather
  /// than at "Place order". Awake hours are rationed there, so this is called only from the checkout
  /// screen - never from browsing. Fire-and-forget, at most once a minute.
  void wake() {
    if (DateTime.now().difference(_lastWake) < const Duration(minutes: 1)) return;
    _lastWake = DateTime.now();
    _dio.get<dynamic>('/health/wake', options: Options(receiveTimeout: const Duration(seconds: 90))).then((_) {}, onError: (_) {});
  }

  Future<dynamic> post(String path, {Object? body, bool authenticated = true}) =>
      _send('POST', path, body: body, authenticated: authenticated);

  Future<dynamic> put(String path, {Object? body}) => _send('PUT', path, body: body);

  Future<dynamic> delete(String path, {Object? body}) => _send('DELETE', path, body: body);

  Future<Uint8List> getBytes(String path) async {
    final response = await _dio.get<List<int>>(
      path,
      options: Options(responseType: ResponseType.bytes, headers: _headers()),
    );
    if ((response.statusCode ?? 0) >= 400 || response.data == null) {
      throw ApiException('Something went wrong (HTTP ${response.statusCode})', statusCode: response.statusCode);
    }
    return Uint8List.fromList(response.data!);
  }

  Future<dynamic> postFile(String path, {required Uint8List bytes, required String fileName}) async {
    final form = FormData.fromMap({'file': MultipartFormFile(bytes, fileName)});
    Response<dynamic> response;
    try {
      response = await _dio.post<dynamic>(path, data: form, options: Options(headers: _headers()));
    } on DioException catch (error) {
      throw ApiException(error.message ?? 'Cannot reach the server', kind: _kindOf(error));
    }
    return _unwrap(response);
  }

  Map<String, dynamic> _headers() {
    final headers = <String, dynamic>{};
    if (_tokens.hasSession) {
      headers['Authorization'] = 'Bearer ${_tokens.accessToken}';
    } else if ((_tokens.lastShopCode ?? '').isNotEmpty) {
      headers['X-Shop-Code'] = _tokens.lastShopCode;
    }
    final branchId = _tokens.activeBranchId;
    if (branchId != null && branchId > 0) headers['X-Branch-Id'] = '$branchId';
    return headers;
  }

  Future<dynamic> _send(
    String method,
    String path, {
    Object? body,
    Map<String, dynamic>? query,
    bool authenticated = true,
    bool isRetry = false,
  }) async {
    final headers = <String, dynamic>{};

    if (authenticated && _tokens.hasSession) {
      headers['Authorization'] = 'Bearer ${_tokens.accessToken}';
    } else if (authenticated) {
      final shopCode = _tokens.lastShopCode;
      if (shopCode != null && shopCode.isNotEmpty) {
        headers['X-Shop-Code'] = shopCode;
      }
    }

    final branchId = _tokens.activeBranchId;
    if (authenticated && branchId != null && branchId > 0) {
      headers['X-Branch-Id'] = '$branchId';
    }

    Response<dynamic> response;

    try {
      response = await _dio.request<dynamic>(
        path,
        data: body,
        queryParameters: query,
        options: Options(method: method, headers: headers, listFormat: ListFormat.multi),
      );
    } on DioException catch (error) {
      throw ApiException(error.message ?? 'Cannot reach the server', kind: _kindOf(error));
    }

    if (response.statusCode == 401 && authenticated && _tokens.hasSession && !isRetry) {
      switch (await _refresh()) {
        case _Refresh.renewed:
          return _send(method, path, body: body, query: query, isRetry: true);
        case _Refresh.unavailable:
          // The session may be fine - we just could not renew it right now (no signal, server waking,
          // too busy). Reported as "can't reach", which screens treat as offline, never as signed out.
          throw ApiException('Cannot reach the server', kind: ApiErrorKind.unreachable);
        case _Refresh.rejected:
          break; // The server says this session is over: the 401 goes on and the user signs in again.
      }
    }

    return _unwrap(response);
  }

  dynamic _unwrap(Response<dynamic> response) {
    final body = response.data;
    final status = response.statusCode ?? 0;

    if (body is! Map<String, dynamic>) {
      if (status >= 200 && status < 300) return null;
      throw ApiException('Something went wrong (HTTP $status)', statusCode: status);
    }

    if (body['success'] == true) {
      return body['data'];
    }

    final fieldErrors = <String, String>{};
    final errors = body['errors'];

    if (errors is List) {
      for (final entry in errors) {
        if (entry is Map && entry['field'] is String && entry['message'] is String) {
          fieldErrors[entry['field'] as String] = entry['message'] as String;
        }
      }
    }

    throw ApiException(
      body['message'] as String? ?? 'Something went wrong',
      statusCode: status,
      fieldErrors: fieldErrors,
    );
  }

  /// The refresh in flight, if any. When a session runs out, the home screen's requests all get a 401
  /// at once; they share this one refresh instead of each sending its own. A refresh token works only
  /// once, so parallel refreshes would also sign the later ones out.
  Future<_Refresh>? _refreshing;

  Future<_Refresh> _refresh() => _refreshing ??= _refreshOnce().whenComplete(() => _refreshing = null);

  Future<_Refresh> _refreshOnce() async {
    final refreshToken = _tokens.refreshToken;
    if (refreshToken == null || refreshToken.isEmpty) return _Refresh.rejected;

    try {
      final response = await _dio.post<dynamic>(
        '/api/auth/refresh',
        data: {'refreshToken': refreshToken},
      );

      final status = response.statusCode ?? 0;
      final body = response.data;
      if (status >= 200 && status < 300 && body is Map<String, dynamic> && body['success'] == true) {
        final data = body['data'] as Map<String, dynamic>;
        await _tokens.saveTokens(
          accessToken: data['accessToken'] as String,
          refreshToken: data['refreshToken'] as String,
        );
        return _Refresh.renewed;
      }
      // Only a clear "no" ends the session; a busy, waking or rate-limited server does not.
      return status == 400 || status == 401 || status == 403 ? _Refresh.rejected : _Refresh.unavailable;
    } on DioException {
      return _Refresh.unavailable;
    }
  }

// ignore: non_constant_identifier_names
MultipartFile MultipartFormFile(Uint8List bytes, String fileName) => MultipartFile.fromBytes(bytes, filename: fileName);

  static ApiErrorKind _kindOf(DioException error) => switch (error.type) {
        DioExceptionType.receiveTimeout => ApiErrorKind.timeout,
        _ => ApiErrorKind.unreachable,
      };
}

/// Seals every JSON body on the way out and opens every sealed reply on the way in.
/// Files (multipart) and downloads pass through; only the header tells the API to seal its reply.
class _SealedTraffic extends Interceptor {
  _SealedTraffic(this._cipher);

  final PayloadCipher _cipher;

  @override
  Future<void> onRequest(RequestOptions options, RequestInterceptorHandler handler) async {
    options.headers[PayloadCipher.headerName] = PayloadCipher.version;
    final data = options.data;
    if (data is Map || data is List) {
      options.data = {'payload': await _cipher.encrypt(jsonEncode(data))};
    }
    handler.next(options);
  }

  @override
  Future<void> onResponse(Response<dynamic> response, ResponseInterceptorHandler handler) async {
    final data = response.data;
    // A sealed reply is `{"payload": "..."}` and nothing else. The header says so too, but a
    // browser on another origin (or a proxy) may not let us see it, so the shape decides.
    if (data is Map && data.length == 1 && data['payload'] is String) {
      try {
        response.data = jsonDecode(await _cipher.decrypt(data['payload'] as String));
      } catch (_) {
        // A reply we cannot open is treated like no reply: _unwrap reports "something went wrong".
        response.data = null;
      }
    }
    handler.next(response);
  }
}
