import 'dart:convert';

import 'package:firebase_core/firebase_core.dart';
import 'package:firebase_messaging/firebase_messaging.dart';
import 'package:flutter/foundation.dart';

import '../core/api_client.dart';
import '../core/api_exception.dart';
import '../core/firebase_config_stub.dart' if (dart.library.js_interop) '../core/firebase_config_web.dart';

class PushTarget {
  const PushTarget({required this.headerId, required this.title, required this.body, this.newOrder = false, this.ring = false, this.summary});

  final int headerId;
  final String title;
  final String body;

  /// Rung like a call by the phone itself (OrderRing.kt), so the app must not ring it again.
  final bool ring;
  final bool newOrder;

  /// The order as a list row, sent with the notification so lists can change before any fetch.
  final Map<String, dynamic>? summary;

  static PushTarget? from(RemoteMessage message) =>
      fromData(message.data, title: message.notification?.title ?? message.data['title']?.toString() ?? '', body: message.notification?.body ?? message.data['body']?.toString() ?? '');

  static PushTarget? fromData(Map<String, dynamic> data, {String title = '', String body = ''}) {
    final headerId = int.tryParse(data['headerId']?.toString() ?? '');
    if (headerId == null) return null;
    final newOrder = data['type'] == 'order' && data['status'] == null;
    Map<String, dynamic>? summary;
    final raw = data['summary'];
    if (raw is String && raw.isNotEmpty) {
      try {
        summary = jsonDecode(raw) as Map<String, dynamic>;
      } catch (_) {}
    } else if (raw is Map) {
      summary = Map<String, dynamic>.from(raw);
    }
    return PushTarget(headerId: headerId, title: title, body: body, newOrder: newOrder, ring: data['ring'] == '1', summary: summary);
  }
}

class PushService {
  PushService(this._api);

  final ApiClient Function() _api;

  bool? _available;
  String? _token;

  String? get token => _token;

  /// Why the last registration failed - shown on the Profile so a silent failure is not silent.
  String? lastError;

  Future<bool> init() async {
    if (_available != null) return _available!;

    try {
      if (kIsWeb) {
        final options = firebaseOptionsFromPage();
        if (options == null) return _available = false;
        await Firebase.initializeApp(options: options);
        if (!await FirebaseMessaging.instance.isSupported()) return _available = false;
      } else {
        await Firebase.initializeApp();
      }
      return _available = true;
    } catch (_) {
      return _available = false;
    }
  }

  /// [interactive] is true when the person just tapped something. Browsers - iPhone above all -
  /// only allow the permission question inside a tap and answer "denied" to any other attempt, and
  /// iOS then remembers that answer. So on the web the automatic registration never asks; it only
  /// proceeds when permission was already granted, and the switch on the Profile does the asking.
  Future<bool> register(String language, {required String sound, bool interactive = false}) async {
    if (!await init()) return false;

    try {
      var settings = await FirebaseMessaging.instance.getNotificationSettings();
      if (settings.authorizationStatus == AuthorizationStatus.notDetermined) {
        if (kIsWeb && !interactive) {
          lastError = null;
          return false;
        }
        settings = await FirebaseMessaging.instance.requestPermission();
      }
      if (settings.authorizationStatus == AuthorizationStatus.denied) {
        lastError = 'permission denied';
        return false;
      }

      final token = await FirebaseMessaging.instance.getToken(vapidKey: kIsWeb ? vapidKeyFromPage() : null);
      if (token == null || token.isEmpty) {
        lastError = 'no device token';
        return false;
      }
      _token = token;

      await _api().put('/api/auth/device', body: {'token': token, 'platform': _platform, 'language': language, 'sound': sound});
      lastError = null;
      return true;
    } on ApiException catch (error) {
      lastError = error.message;
      return false;
    } catch (error) {
      lastError = error.toString().replaceFirst(RegExp(r'^\[[^\]]*\]\s*'), '');
      return false;
    }
  }

  Future<void> forget() async {
    final token = _token;
    if (token == null) return;
    try {
      await _api().delete('/api/auth/device', body: {'token': token});
    } catch (_) {
    }
  }

  Stream<String> get tokenRefreshed => _available == true ? FirebaseMessaging.instance.onTokenRefresh : const Stream.empty();

  Stream<PushTarget> get received =>
      _available == true ? FirebaseMessaging.onMessage.map(PushTarget.from).where((t) => t != null).cast<PushTarget>() : const Stream.empty();

  Stream<PushTarget> get opened =>
      _available == true ? FirebaseMessaging.onMessageOpenedApp.map(PushTarget.from).where((t) => t != null).cast<PushTarget>() : const Stream.empty();

  Future<PushTarget?> launchedBy() async {
    if (_available != true) return null;
    final message = await FirebaseMessaging.instance.getInitialMessage();
    return message == null ? null : PushTarget.from(message);
  }

  String get _platform {
    if (kIsWeb) return 'web';
    // "android-ring": this build rings a new order like a call (see OrderRing.kt); the server sends such
    // phones the order as data only. Older builds say "android" and keep the plain notification.
    return defaultTargetPlatform == TargetPlatform.iOS ? 'ios' : 'android-ring';
  }
}
