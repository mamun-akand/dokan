import 'dart:convert';
import 'dart:io';

import 'package:ecommerce_saas/core/api_client.dart';
import 'package:ecommerce_saas/core/api_exception.dart';
import 'package:ecommerce_saas/core/token_store.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:shared_preferences/shared_preferences.dart';

/// A tiny server: the old access token gets 401; /api/auth/refresh swaps the (single-use) refresh
/// token for a new pair after a short delay, like the real one.
Future<(HttpServer, List<String>)> _server() async {
  final refreshCalls = <String>[];
  var refreshToken = 'refresh-1';
  final server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);
  server.listen((request) async {
    final body = await utf8.decodeStream(request);
    request.response.headers.contentType = ContentType.json;
    if (request.uri.path == '/api/auth/refresh') {
      final sent = (jsonDecode(body) as Map)['refreshToken'] as String;
      refreshCalls.add(sent);
      await Future<void>.delayed(const Duration(milliseconds: 150));
      if (sent != refreshToken) {
        request.response.statusCode = 401;
        request.response.write(jsonEncode({'success': false, 'message': 'Refresh token is no longer valid'}));
      } else {
        refreshToken = 'refresh-${refreshCalls.length + 1}';
        request.response.write(jsonEncode({'success': true, 'data': {'accessToken': 'access-new', 'refreshToken': refreshToken}}));
      }
    } else if (request.headers.value('authorization') == 'Bearer access-new') {
      request.response.write(jsonEncode({'success': true, 'data': {'path': request.uri.path}}));
    } else {
      request.response.statusCode = 401;
      request.response.write(jsonEncode({'success': false, 'message': 'Expired'}));
    }
    await request.response.close();
  });
  return (server, refreshCalls);
}

void main() {
  test('six requests that all find the session expired share one refresh, and all succeed', () async {
    final (server, refreshCalls) = await _server();
    addTearDown(() => server.close(force: true));
    SharedPreferences.setMockInitialValues({
      'api_base_url': 'http://127.0.0.1:${server.port}',
      'access_token': 'access-old',
      'refresh_token': 'refresh-1',
    });
    final tokens = TokenStore(await SharedPreferences.getInstance());
    final api = ApiClient(tokens);

    final results = await Future.wait([for (var i = 0; i < 6; i++) api.get('/api/thing$i')]);

    expect(refreshCalls, ['refresh-1'], reason: 'one refresh, not one per request');
    expect(results.map((r) => (r as Map)['path']), [for (var i = 0; i < 6; i++) '/api/thing$i']);
    expect(tokens.accessToken, 'access-new');
    expect(tokens.refreshToken, 'refresh-2');
  });

  test('a refresh the server cannot answer right now (busy, rate-limited) keeps the user signed in', () async {
    final server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);
    addTearDown(() => server.close(force: true));
    server.listen((request) async {
      await utf8.decodeStream(request);
      request.response.headers.contentType = ContentType.json;
      request.response.statusCode = request.uri.path == '/api/auth/refresh' ? 429 : 401;
      request.response.write(jsonEncode({'success': false, 'message': 'Too many attempts'}));
      await request.response.close();
    });
    SharedPreferences.setMockInitialValues({
      'api_base_url': 'http://127.0.0.1:${server.port}',
      'access_token': 'access-old',
      'refresh_token': 'refresh-1',
    });
    final tokens = TokenStore(await SharedPreferences.getInstance());

    await expectLater(
      ApiClient(tokens).get('/api/thing'),
      throwsA(isA<ApiException>().having((e) => e.kind, 'kind', ApiErrorKind.unreachable).having((e) => e.isUnauthorized, 'isUnauthorized', false)),
    );
    expect(tokens.refreshToken, 'refresh-1', reason: 'the session is kept for the next try');
    expect(tokens.hasSession, isTrue);
  });

  test('a later expiry refreshes again (the shared refresh is not kept forever)', () async {
    final (server, refreshCalls) = await _server();
    addTearDown(() => server.close(force: true));
    SharedPreferences.setMockInitialValues({
      'api_base_url': 'http://127.0.0.1:${server.port}',
      'access_token': 'access-old',
      'refresh_token': 'refresh-1',
    });
    final tokens = TokenStore(await SharedPreferences.getInstance());
    final api = ApiClient(tokens);

    await api.get('/api/first');
    await tokens.saveTokens(accessToken: 'access-old', refreshToken: tokens.refreshToken!);
    await api.get('/api/second');

    expect(refreshCalls.length, 2);
  });
}
