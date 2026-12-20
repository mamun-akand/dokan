import 'dart:js_interop';
import 'dart:js_interop_unsafe';

import 'package:firebase_core/firebase_core.dart';

@JS('firebaseConfig')
external JSObject? get _firebaseConfig;

FirebaseOptions? firebaseOptionsFromPage() {
  final config = _config;
  if (config == null) return null;

  final apiKey = config['apiKey'];
  final appId = config['appId'];
  final senderId = config['messagingSenderId'];
  final projectId = config['projectId'];
  if (apiKey == null || appId == null || senderId == null || projectId == null) return null;

  return FirebaseOptions(
    apiKey: apiKey,
    appId: appId,
    messagingSenderId: senderId,
    projectId: projectId,
    authDomain: config['authDomain'],
  );
}

String? vapidKeyFromPage() {
  final key = _config?['vapidKey'];
  return key == null || key.isEmpty ? null : key;
}

Map<String, String?>? get _config {
  final raw = _firebaseConfig?.dartify();
  if (raw is! Map) return null;
  return {for (final entry in raw.entries) '${entry.key}': entry.value?.toString()};
}

@JS('history')
external JSObject get _history;

void forgetOrderInAddress() {
  final params = {...Uri.base.queryParameters}..remove('order');
  final clean = Uri(path: Uri.base.path, queryParameters: params.isEmpty ? null : params).toString();
  _history.callMethod('replaceState'.toJS, null, ''.toJS, clean.toJS);
}
