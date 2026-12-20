import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/device_settings.dart';
import '../core/l10n.dart';
import '../core/sounds.dart';
import '../core/theme.dart';
import '../state/push.dart';

/// "Make sure the phone rings": the checks a shop phone must pass before an order can ring with
/// the app closed and the screen off, each with the one button that fixes it, and a test ring.
Future<void> showRingSetupSheet(BuildContext context) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      useSafeArea: true,
      showDragHandle: true,
      builder: (_) => const _RingSetupSheet(),
    );

class _RingSetupSheet extends ConsumerStatefulWidget {
  const _RingSetupSheet();

  @override
  ConsumerState<_RingSetupSheet> createState() => _RingSetupSheetState();
}

class _RingSetupSheetState extends ConsumerState<_RingSetupSheet> with WidgetsBindingObserver {
  bool _notifications = true;
  bool _battery = true;
  bool _hasAutostart = false;
  bool _autostartVisited = false;

  /// Android 14: may the ringing order light up the whole screen, or only show a banner?
  bool _fullScreen = true;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    _check();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    // The test ring stops with the sheet.
    stopOrderSound();
    super.dispose();
  }

  // Coming back from a settings page: read the switches again.
  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed) _check();
  }

  Future<void> _check() async {
    final results = await Future.wait([DeviceSettings.notificationsEnabled(), DeviceSettings.batteryUnrestricted(), DeviceSettings.hasAutostartSettings(), DeviceSettings.fullScreenAllowed()]);
    if (!mounted) return;
    setState(() {
      _notifications = results[0];
      _battery = results[1];
      _hasAutostart = results[2];
      _fullScreen = results[3];
    });
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final registrationError = ref.watch(pushRegistrationProvider);
    final sound = ref.watch(pushControllerProvider.notifier).orderSound;

    return SingleChildScrollView(
      padding: const EdgeInsets.fromLTRB(20, 0, 20, 24),
      child: Column(
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.ringSetupTitle, style: theme.textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
          const SizedBox(height: 6),
          Text(l10n.ringSetupHint, style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted)),
          const SizedBox(height: 18),
          _Step(
            ok: registrationError == null,
            title: l10n.stepRegistered,
            hint: registrationError == null ? null : l10n.notificationsNotRegistered(registrationError),
            action: registrationError == null ? null : l10n.retry,
            onAction: () => ref.read(pushControllerProvider.notifier).setEnabled(true),
          ),
          _Step(
            ok: _notifications,
            title: l10n.stepNotifications,
            action: _notifications ? null : l10n.fix,
            onAction: DeviceSettings.openNotificationSettings,
          ),
          _Step(
            ok: _battery,
            title: l10n.stepBattery,
            hint: _battery ? null : l10n.stepBatteryHint,
            action: _battery ? null : l10n.fix,
            onAction: DeviceSettings.requestBatteryUnrestricted,
          ),
          _Step(
            ok: _fullScreen,
            title: l10n.stepFullScreen,
            hint: _fullScreen ? null : l10n.stepFullScreenHint,
            action: _fullScreen ? null : l10n.fix,
            onAction: DeviceSettings.openFullScreenSettings,
          ),
          if (_hasAutostart)
            _Step(
              ok: _autostartVisited,
              title: l10n.stepAutostart,
              hint: l10n.stepAutostartHint,
              action: _autostartVisited ? null : l10n.open,
              onAction: () async {
                await DeviceSettings.openAutostartSettings();
                if (mounted) setState(() => _autostartVisited = true);
              },
            ),
          _Step(ok: true, title: l10n.stepRecents, hint: l10n.stepRecentsHint),
          const SizedBox(height: 14),
          OutlinedButton.icon(
            onPressed: sound == orderSoundOff ? null : () => playOrderSound(sound),
            icon: const Icon(Icons.volume_up_rounded),
            label: Text(l10n.testRing),
            style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(48)),
          ),
          const SizedBox(height: 6),
          Text(l10n.testRingHint, textAlign: TextAlign.center, style: theme.textTheme.bodySmall?.copyWith(color: AppColors.muted)),
        ],
      ),
    );
  }
}

class _Step extends StatelessWidget {
  const _Step({required this.ok, required this.title, this.hint, this.action, this.onAction});

  final bool ok;
  final String title;
  final String? hint;
  final String? action;
  final Future<void> Function()? onAction;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Padding(
      padding: const EdgeInsets.symmetric(vertical: 8),
      child: Row(
        crossAxisAlignment: CrossAxisAlignment.start,
        children: [
          Container(
            width: 28,
            height: 28,
            margin: const EdgeInsets.only(top: 2),
            decoration: BoxDecoration(color: ok ? AppColors.limeSoft : const Color(0xFFFDECEA), shape: BoxShape.circle),
            child: Icon(ok ? Icons.check_rounded : Icons.priority_high_rounded, size: 18, color: ok ? AppColors.forest : const Color(0xFFB42318)),
          ),
          const SizedBox(width: 12),
          Expanded(
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Text(title, style: theme.textTheme.titleSmall?.copyWith(fontWeight: FontWeight.w600)),
                if (hint != null) ...[
                  const SizedBox(height: 2),
                  Text(hint!, style: theme.textTheme.bodySmall?.copyWith(color: AppColors.muted, height: 1.35)),
                ],
              ],
            ),
          ),
          if (action != null) ...[
            const SizedBox(width: 10),
            // The theme makes filled buttons full width; here it must fit beside the text.
            FilledButton.tonal(
              onPressed: () => onAction?.call(),
              style: FilledButton.styleFrom(minimumSize: const Size(0, 40), padding: const EdgeInsets.symmetric(horizontal: 16)),
              child: Text(action!),
            ),
          ],
        ],
      ),
    );
  }
}
