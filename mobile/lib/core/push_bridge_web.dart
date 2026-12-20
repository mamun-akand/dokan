import 'dart:async';
import 'dart:js_interop';

import 'package:web/web.dart' as web;

Stream<Map<String, String>> backgroundPushMessages() {
  final controller = StreamController<Map<String, String>>.broadcast();

  web.window.navigator.serviceWorker.addEventListener(
    'message',
    ((web.MessageEvent event) {
      final raw = event.data.dartify();
      if (raw is! Map || raw['type'] != 'push') return;
      final data = raw['data'];
      if (data is! Map) return;
      controller.add({
        for (final entry in data.entries) '${entry.key}': '${entry.value}',
        'title': '${raw['title'] ?? ''}',
        'body': '${raw['body'] ?? ''}',
      });
    }).toJS,
  );

  return controller.stream;
}
