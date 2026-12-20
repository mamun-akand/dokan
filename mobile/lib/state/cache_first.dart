import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_client.dart';
import '../core/api_exception.dart';
import 'providers.dart';

/// What the app knows about the server right now. `waking` is the free-tier database coming back
/// from sleep (up to a minute); `offline` is a phone with no connection.
enum ServerState { ok, waking, offline }

class ServerStateController extends Notifier<ServerState> {
  @override
  ServerState build() => ServerState.ok;

  void set(ServerState value) {
    if (state != value) state = value;
  }
}

final serverStateProvider = NotifierProvider<ServerStateController, ServerState>(ServerStateController.new);

final Set<String> _refreshing = {};

/// Answers from the phone's copy at once and refreshes it in the background; only when nothing is
/// cached does it wait for the server - and then it keeps trying while the server wakes up.
/// [request] names the cache entry and parses it; [live] is the service call that fetches it (and
/// fills the cache on the way), so a swapped-in service is still honoured.
Future<T> cacheFirst<T>(Ref ref, ApiRequest<T> request, Future<T> Function() live) {
  final api = ref.read(apiClientProvider);
  final key = api.cacheKey(request.path, request.query);
  final entry = api.cache?.peek(key);

  if (entry == null) return liveWithWake(ref.read(serverStateProvider.notifier), live);

  if (!entry.isFresh) _refresh(ref, live, key);
  return Future.value(request.parse(entry.raw));
}

Future<void> _refresh<T>(Ref ref, Future<T> Function() live, String key) async {
  if (!_refreshing.add(key)) return;
  try {
    await live();
    ref.read(serverStateProvider.notifier).set(ServerState.ok);
    if (ref.mounted) ref.invalidateSelf();
  } on ApiException catch (error) {
    if (error.kind != ApiErrorKind.server) ref.read(serverStateProvider.notifier).set(ServerState.offline);
  } finally {
    _refreshing.remove(key);
  }
}

/// A call that must reach the server: retried through the database's wake-up window instead of
/// giving up at the first timeout. A 5xx counts as "still waking" too - the database's own login
/// can fail while it resumes; a 4xx is an answer and is not retried.
Future<T> liveWithWake<T>(ServerStateController server, Future<T> Function() call, {int attempts = 4}) async {
  for (var attempt = 1; ; attempt++) {
    try {
      final result = await call();
      server.set(ServerState.ok);
      return result;
    } on ApiException catch (error) {
      if (error.kind == ApiErrorKind.server && (error.statusCode ?? 0) < 500) rethrow;
      if (attempt >= attempts) {
        server.set(ServerState.offline);
        rethrow;
      }
      server.set(ServerState.waking);
      await Future<void>.delayed(const Duration(seconds: 2));
    }
  }
}
