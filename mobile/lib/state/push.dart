import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/device_settings.dart';
import '../core/sounds.dart';
import '../core/firebase_config_stub.dart' if (dart.library.js_interop) '../core/firebase_config_web.dart';
import '../core/push_bridge_stub.dart' if (dart.library.js_interop) '../core/push_bridge_web.dart';
import '../core/keys.dart';
import '../core/l10n.dart';
import '../features/order_screen.dart';
import '../services/push_service.dart';
import 'providers.dart';

final pushServiceProvider = Provider<PushService>((ref) => PushService(() => ref.read(apiClientProvider)));

final pushAvailableProvider = NotifierProvider<_PushAvailable, bool>(_PushAvailable.new);

class _PushAvailable extends Notifier<bool> {
  @override
  bool build() => false;

  void set(bool value) => state = value;
}

class PushController extends Notifier<PushTarget?> {
  bool _started = false;

  String? _registeredAs;

  /// Null when the last registration worked; otherwise the reason it did not.
  String? get registrationError => _service.lastError;

  bool get registered => _registeredAs != null && _service.lastError == null;

  @override
  PushTarget? build() {
    ref.listen(authControllerProvider, (_, _) => _sync());
    ref.listen(localeProvider, (_, _) => _sync());
    return null;
  }

  PushService get _service => ref.read(pushServiceProvider);

  bool get enabled {
    final saved = ref.read(tokenStoreProvider).pushEnabled;
    if (saved != null) return saved;
    return ref.read(authControllerProvider).session?.can('order.read') ?? false;
  }

  Future<bool> setEnabled(bool value) async {
    final store = ref.read(tokenStoreProvider);

    if (!value) {
      await store.savePushEnabled(false);
      await forget();
      return false;
    }

    final session = ref.read(authControllerProvider).session;
    if (session == null) return false;

    final language = ref.read(localeProvider).languageCode;
    final ok = await _service.register(language, sound: store.orderSound, interactive: true);
    _registeredAs = ok ? _key(session.user.userId, language, store.orderSound) : null;
    await store.savePushEnabled(ok);
    return ok;
  }

  String get orderSound => ref.read(tokenStoreProvider).orderSound;

  Future<void> setOrderSound(String name) async {
    await ref.read(tokenStoreProvider).saveOrderSound(name);
    _sync();
  }

  static String _key(int userId, String language, String sound) => '$userId:$language:$sound';

  Future<void> _arrived(PushTarget target) async {
    state = target;
    // A ringing order is already ringing on the alarm stream (OrderRing.kt); a second sound would clash.
    if (target.newOrder && !target.ring) playOrderSound(orderSound);
    // The row in the notification lands in the local lists first; the fetch behind it only confirms.
    final summary = target.summary;
    final api = ref.read(apiClientProvider);
    if (summary != null) await api.cache?.applyOrder(api.cacheScope, summary);
    api.cache?.expire('${api.cacheScope}/api/orders');
    ref.invalidate(shopOrdersProvider);
    ref.invalidate(pendingOrdersCountProvider);
    ref.invalidate(myOrdersProvider);
    ref.invalidate(orderProvider(target.headerId));
  }

  Future<void> start() async {
    if (_started) return;
    _started = true;

    if (!await _service.init()) return;
    ref.read(pushAvailableProvider.notifier).set(true);

    _service.received.listen(_arrived);
    backgroundPushMessages().listen((data) {
      final target = PushTarget.fromData(data, title: data['title'] ?? '', body: data['body'] ?? '');
      if (target != null) _arrived(target);
    });
    _service.opened.listen(open);
    // "Open order" on the lock screen or the ringing banner.
    DeviceSettings.onOrderAnswered((headerId) => open(PushTarget(headerId: headerId, title: '', body: '')));
    _service.tokenRefreshed.listen((_) {
      _registeredAs = null;
      _sync();
    });

    final launched = await _service.launchedBy();
    if (launched != null) open(launched);
    final answered = await DeviceSettings.takeAnsweredOrder();
    if (answered != null) open(PushTarget(headerId: answered, title: '', body: ''));

    final fromLink = int.tryParse(Uri.base.queryParameters['order'] ?? '');
    if (fromLink != null) {
      forgetOrderInAddress();
      if (ref.read(authControllerProvider).isSignedIn) open(PushTarget(headerId: fromLink, title: '', body: ''));
    }

    _sync();
  }

  void _sync() {
    final auth = ref.read(authControllerProvider);
    final session = auth.session;
    if (!auth.isSignedIn || session == null || !enabled) return;

    final language = ref.read(localeProvider).languageCode;
    final sound = ref.read(tokenStoreProvider).orderSound;
    final key = _key(session.user.userId, language, sound);
    if (key == _registeredAs) return;
    _registeredAs = key;

    _service.register(language, sound: sound).then((ok) {
      if (!ok) _registeredAs = null;
      ref.read(pushRegistrationProvider.notifier).set(ok ? null : _service.lastError ?? 'unknown');
    });
  }

  Future<void> forget() async {
    _registeredAs = null;
    await _service.forget();
  }

  void open(PushTarget target) {
    state = null;
    DeviceSettings.stopRing(target.headerId);
    navigatorKey.currentState?.push(MaterialPageRoute(builder: (_) => OrderScreen(headerId: target.headerId)));
  }

  void shown() => state = null;
}

final pushControllerProvider = NotifierProvider<PushController, PushTarget?>(PushController.new);

/// The last registration failure, if any - so the Profile can show it instead of pretending.
class PushRegistration extends Notifier<String?> {
  @override
  String? build() => null;

  void set(String? error) => state = error;
}

final pushRegistrationProvider = NotifierProvider<PushRegistration, String?>(PushRegistration.new);
