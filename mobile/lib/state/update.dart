import 'package:flutter/foundation.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../services/update_service.dart';
import 'providers.dart';

final updateServiceProvider = Provider<UpdateService>((ref) => UpdateService());

class UpdateStatus {
  const UpdateStatus({
    this.installed = const InstalledApp(version: '', build: 0),
    this.available,
    this.progress,
    this.downloadedPath,
    this.checking = false,
    this.failed = false,
  });

  final InstalledApp installed;

  /// A newer build than the one running, or null.
  final AppUpdate? available;

  /// 0..1 while the APK downloads, null otherwise.
  final double? progress;

  /// Set once the APK is on disk, so "Install" can reopen the installer without downloading again.
  final String? downloadedPath;

  /// A look at the releases page is under way (the More row says "Checking...").
  final bool checking;

  /// The last look could not reach the releases page - so "up to date" would be a guess.
  final bool failed;

  bool get hasUpdate => available != null;

  /// The shop's API no longer accepts this build; the sheet cannot be dismissed.
  bool get mustUpdate => available != null && installed.build < plainBuildOf(available!.minBuild);

  bool get downloading => progress != null;

  UpdateStatus copyWith({InstalledApp? installed, AppUpdate? available, double? progress, String? downloadedPath, bool? checking, bool? failed, bool clearProgress = false}) =>
      UpdateStatus(
        installed: installed ?? this.installed,
        available: available ?? this.available,
        progress: clearProgress ? null : progress ?? this.progress,
        downloadedPath: downloadedPath ?? this.downloadedPath,
        checking: checking ?? this.checking,
        failed: failed ?? this.failed,
      );
}

/// Looks for a newer APK on the public releases page when the app starts (Android only - the web
/// app is deployed on its own), and drives the download + install once the user says yes.
class UpdateController extends Notifier<UpdateStatus> {
  @override
  UpdateStatus build() => const UpdateStatus();

  UpdateService get _service => ref.read(updateServiceProvider);

  static bool get supported => !kIsWeb && defaultTargetPlatform == TargetPlatform.android;

  /// Fills in the installed version, then the newer one if there is any. Never throws: a shop
  /// with no internet just sees no update.
  Future<void> check() async {
    if (!supported || state.checking) return;
    _lastCheck = DateTime.now();
    state = state.copyWith(checking: true);
    try {
      final installed = await _service.installed();
      state = state.copyWith(installed: installed);

      final latest = await _service.latest();
      state = state.copyWith(failed: false);
      if (latest.isNewerThan(installed) && latest.arm64Url.isNotEmpty) {
        state = state.copyWith(available: latest);
      }
    } catch (_) {
      // Offline, or the releases page is unreachable - said as such, and the next check tries again.
      state = state.copyWith(failed: true);
    } finally {
      state = state.copyWith(checking: false);
    }
  }

  DateTime? _lastCheck;

  /// Back in the foreground: look again, so a release that came out while the app sat open is
  /// found without a restart. At most every ten minutes.
  Future<void> checkIfStale() async {
    final last = _lastCheck;
    if (last != null && DateTime.now().difference(last) < const Duration(minutes: 10)) return;
    await check();
  }

  /// Whether the launch-time sheet should show: a newer build the user has not said "Later" to.
  bool get shouldPrompt {
    final update = state.available;
    if (update == null) return false;
    if (state.mustUpdate) return true;
    return ref.read(tokenStoreProvider).skippedUpdateBuild < update.build;
  }

  Future<void> skip() async {
    final update = state.available;
    if (update != null) await ref.read(tokenStoreProvider).saveSkippedUpdateBuild(update.build);
  }

  /// Downloads (once) and opens the installer. Returns false when something went wrong.
  Future<bool> downloadAndInstall() async {
    final update = state.available;
    if (update == null || state.downloading) return false;

    try {
      var path = state.downloadedPath;
      if (path == null) {
        state = state.copyWith(progress: 0);
        path = await _service.download(update, onProgress: (f) => state = state.copyWith(progress: f));
        state = state.copyWith(downloadedPath: path, clearProgress: true);
      }
      return await _service.install(path);
    } catch (_) {
      state = state.copyWith(clearProgress: true);
      return false;
    }
  }
}

final updateControllerProvider = NotifierProvider<UpdateController, UpdateStatus>(UpdateController.new);
