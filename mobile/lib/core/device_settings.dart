import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

/// The three things an Android phone must allow before an order can ring with the app closed and
/// the screen off: notifications, no battery limits, and (on Xiaomi, Realme, Oppo, Vivo, Tecno…)
/// autostart. Answers come from MainActivity; every other platform reports "nothing to do".
class DeviceSettings {
  static const _channel = MethodChannel('dokan/device');

  static bool get isAndroid => !kIsWeb && defaultTargetPlatform == TargetPlatform.android;

  static Future<bool> notificationsEnabled() => _ask('notificationsEnabled', fallback: true);

  static Future<bool> openNotificationSettings() => _ask('openNotificationSettings', fallback: false);

  static Future<bool> batteryUnrestricted() => _ask('batteryUnrestricted', fallback: true);

  static Future<bool> requestBatteryUnrestricted() => _ask('requestBatteryUnrestricted', fallback: false);

  static Future<bool> hasAutostartSettings() => _ask('hasAutostartSettings', fallback: false);

  static Future<bool> openAutostartSettings() => _ask('openAutostartSettings', fallback: false);

  /// Android 14 can switch off full-screen alerts; then a ringing order is only a banner.
  static Future<bool> fullScreenAllowed() => _ask('fullScreenAllowed', fallback: true);

  static Future<bool> openFullScreenSettings() => _ask('openFullScreenSettings', fallback: false);

  /// Silences a ringing order (all of them when [headerId] is null) - it was opened in the app.
  static Future<void> stopRing([int? headerId]) async {
    if (!isAndroid) return;
    try {
      await _channel.invokeMethod<bool>('stopRing', headerId);
    } catch (_) {}
  }

  /// The order a ring was answered with ("Open order" on the lock screen or the banner), once.
  static Future<int?> takeAnsweredOrder() async {
    if (!isAndroid) return null;
    try {
      return await _channel.invokeMethod<int>('takeAnsweredOrder');
    } catch (_) {
      return null;
    }
  }

  /// A ring answered while the app was already running.
  static void onOrderAnswered(void Function(int headerId) open) {
    if (!isAndroid) return;
    _channel.setMethodCallHandler((call) async {
      if (call.method == 'openOrder' && call.arguments is int) open(call.arguments as int);
    });
  }

  static Future<bool> _ask(String method, {required bool fallback}) async {
    if (!isAndroid) return fallback;
    try {
      return await _channel.invokeMethod<bool>(method) ?? fallback;
    } catch (_) {
      return fallback;
    }
  }
}
