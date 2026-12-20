// Fetches the shop's catalog from the live API and writes it as assets/seed/catalog.json, so the
// very first open of a freshly installed app shows real products before any network call.
// Run by the release workflow; also by hand:
//
//   dart run tool/seed_catalog.dart --api https://dokan-service.azurewebsites.net --shop NGS --key <PAYLOAD_KEY>
//
// The entries are keyed the way ReadCache keys a guest's reads (path plus sorted query), and the
// app only ever uses them when it has nothing newer of its own.
import 'dart:convert';
import 'dart:io';

import 'package:ecommerce_saas/core/payload_cipher.dart';

Future<void> main(List<String> args) async {
  final options = _parse(args);
  final api = options['api'] ?? '';
  final shop = (options['shop'] ?? '').toUpperCase();
  final key = options['key'] ?? '';
  final out = options['out'] ?? 'assets/seed/catalog.json';

  if (api.isEmpty || shop.isEmpty) {
    stderr.writeln('usage: dart run tool/seed_catalog.dart --api <url> --shop <code> [--key <payload key>] [--out <file>]');
    exit(2);
  }

  final cipher = key.isEmpty ? null : PayloadCipher(key);
  final client = HttpClient()..connectionTimeout = const Duration(seconds: 30);

  const reads = <String, Map<String, String>>{
    '/api/shop': {},
    '/api/categories': {'activeOnly': 'true'},
    '/api/items': {'pageNumber': '1', 'pageSize': '30'},
    '/api/brands': {'activeOnly': 'true'},
    '/api/offers': {},
  };

  final entries = <String, dynamic>{};

  for (final read in reads.entries) {
    final path = read.key;
    final query = read.value;
    final uri = Uri.parse(api).replace(path: path, queryParameters: query.isEmpty ? null : query);

    // The free-tier database may be asleep: keep asking for up to a few minutes.
    HttpClientResponse? response;
    var text = '';
    for (var attempt = 1; attempt <= 12; attempt++) {
      try {
        final request = await client.getUrl(uri);
        request.headers.set('X-Shop-Code', shop);
        request.headers.set('Accept', 'application/json');
        if (cipher != null) request.headers.set(PayloadCipher.headerName, PayloadCipher.version);
        response = await request.close().timeout(const Duration(seconds: 90));
        text = await response.transform(utf8.decoder).join();
        if (response.statusCode == 200) break;
        stderr.writeln('$path -> HTTP ${response.statusCode} (attempt $attempt)');
      } catch (error) {
        stderr.writeln('$path -> $error (attempt $attempt)');
        response = null;
      }
      await Future<void>.delayed(const Duration(seconds: 10));
    }
    if (response == null || response.statusCode != 200) {
      stderr.writeln('$path: gave up');
      exit(1);
    }

    var body = jsonDecode(text) as Map<String, dynamic>;
    if (cipher != null && response.headers.value(PayloadCipher.headerName) == PayloadCipher.version && body['payload'] is String) {
      body = jsonDecode(await cipher.decrypt(body['payload'] as String)) as Map<String, dynamic>;
    }
    if (body['success'] != true) {
      stderr.writeln('$path -> ${body['message']}');
      exit(1);
    }

    final sorted = query.keys.toList()..sort();
    final suffix = sorted.isEmpty ? '' : '?${sorted.map((k) => '$k=${query[k]}').join('&')}';
    entries['$path$suffix'] = body['data'];
    stdout.writeln('seeded $path$suffix');
  }

  client.close();

  final file = File(out);
  await file.parent.create(recursive: true);
  await file.writeAsString(jsonEncode({'shopCode': shop, 'takenAt': DateTime.now().toUtc().toIso8601String(), 'entries': entries}));
  stdout.writeln('wrote $out (${await file.length()} bytes)');
}

Map<String, String> _parse(List<String> args) {
  final map = <String, String>{};
  for (var i = 0; i + 1 < args.length; i += 2) {
    if (args[i].startsWith('--')) map[args[i].substring(2)] = args[i + 1];
  }
  return map;
}
