import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/l10n.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../state/update.dart';

/// "Dokan 1.2.0 is ready" - the note, one Update button, and Later unless the shop's API has
/// stopped accepting this build.
Future<void> showUpdateSheet(BuildContext context) {
  final forced = ProviderScope.containerOf(context).read(updateControllerProvider).mustUpdate;

  return showModalBottomSheet<void>(
    context: context,
    isScrollControlled: true,
    isDismissible: !forced,
    enableDrag: !forced,
    showDragHandle: !forced,
    builder: (_) => const _UpdateSheet(),
  );
}

class _UpdateSheet extends ConsumerWidget {
  const _UpdateSheet();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final status = ref.watch(updateControllerProvider);
    final update = status.available;
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final bangla = context.isBangla;

    if (update == null) return const SizedBox.shrink();

    return PopScope(
      canPop: !status.mustUpdate,
      child: SafeArea(
        child: Padding(
          padding: EdgeInsets.fromLTRB(24, status.mustUpdate ? 28 : 4, 24, 20),
          child: Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.stretch,
            children: [
              Container(
                height: 64,
                width: 64,
                alignment: Alignment.center,
                decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(20)),
                child: const Icon(Icons.system_update_alt_rounded, color: AppColors.forest, size: 32),
              ),
              const SizedBox(height: 16),
              Text(l10n.updateReady(update.version), style: theme.textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
              const SizedBox(height: 4),
              Text(
                status.mustUpdate ? l10n.updateRequired : l10n.updateYouHave(status.installed.version),
                style: theme.textTheme.bodyMedium?.copyWith(color: status.mustUpdate ? const Color(0xFFB42318) : AppColors.muted),
              ),
              if (update.notes.isNotEmpty) ...[
                const SizedBox(height: 16),
                Container(
                  width: double.infinity,
                  padding: const EdgeInsets.all(14),
                  decoration: BoxDecoration(color: AppColors.ground, borderRadius: BorderRadius.circular(14)),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Text(l10n.whatsNew, style: theme.textTheme.labelLarge?.copyWith(color: AppColors.forest)),
                      const SizedBox(height: 6),
                      ConstrainedBox(
                        constraints: const BoxConstraints(maxHeight: 180),
                        child: SingleChildScrollView(child: Text(update.notes, style: theme.textTheme.bodyMedium)),
                      ),
                    ],
                  ),
                ),
              ],
              const SizedBox(height: 22),
              if (status.downloading) ...[
                ClipRRect(
                  borderRadius: BorderRadius.circular(6),
                  child: LinearProgressIndicator(value: status.progress, minHeight: 8, backgroundColor: AppColors.limeSoft, color: AppColors.forest),
                ),
                const SizedBox(height: 10),
                Text(
                  localizeDigits(l10n.downloading(((status.progress ?? 0) * 100).round().toString()), bangla),
                  textAlign: TextAlign.center,
                  style: theme.textTheme.bodyMedium?.copyWith(color: AppColors.muted),
                ),
                const SizedBox(height: 8),
              ] else ...[
                FilledButton.icon(
                  onPressed: () => _install(context, ref),
                  icon: Icon(status.downloadedPath == null ? Icons.download_rounded : Icons.install_mobile_rounded),
                  label: Text(status.downloadedPath == null ? l10n.updateNow : l10n.install),
                  style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52)),
                ),
                if (!status.mustUpdate)
                  TextButton(
                    onPressed: () async {
                      await ref.read(updateControllerProvider.notifier).skip();
                      if (context.mounted) Navigator.of(context).pop();
                    },
                    style: TextButton.styleFrom(minimumSize: const Size.fromHeight(44), foregroundColor: AppColors.muted),
                    child: Text(l10n.later),
                  ),
              ],
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _install(BuildContext context, WidgetRef ref) async {
    final l10n = context.l10n;
    final ok = await ref.read(updateControllerProvider.notifier).downloadAndInstall();
    if (ok) {
      showToast(title: l10n.openingInstaller, icon: Icons.install_mobile_rounded);
    } else {
      showToast(title: l10n.updateFailed, icon: Icons.wifi_off_rounded);
    }
  }
}

/// Bottom of More: the running version, and the way to look for an update at any time.
class AppVersionTile extends ConsumerWidget {
  const AppVersionTile({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final status = ref.watch(updateControllerProvider);
    if (status.installed.version.isEmpty) return const SizedBox.shrink();

    final l10n = context.l10n;
    final update = status.available;
    final version = l10n.appVersion(status.installed.version);

    // Always here, so an update skipped with "Later" (or released while the app sat open) can be
    // found again: tap to look now, and the sheet opens when there is one.
    Future<void> tap() async {
      if (status.available == null) {
        await ref.read(updateControllerProvider.notifier).check();
        if (!context.mounted) return;
        final after = ref.read(updateControllerProvider);
        if (after.available == null) {
          showToast(title: after.failed ? l10n.updateCheckFailed : l10n.upToDate, icon: after.failed ? Icons.wifi_off_rounded : Icons.check_circle_outline);
          return;
        }
      }
      if (context.mounted) showUpdateSheet(context);
    }

    return Padding(
      padding: const EdgeInsets.only(top: 20),
      child: Card(
        color: update == null ? null : AppColors.limeSoft,
        child: ListTile(
          leading: const Icon(Icons.system_update_alt_rounded, color: AppColors.forest),
          title: Text(
            update == null ? l10n.appUpdate : l10n.updateReady(update.version),
            style: const TextStyle(fontWeight: FontWeight.w600, color: AppColors.forest),
          ),
          subtitle: Text(
            status.checking ? l10n.checkingForUpdate : (update == null ? '$version · ${status.failed ? l10n.updateCheckFailed : l10n.upToDate}' : version),
          ),
          trailing: status.checking
              ? const SizedBox(width: 20, height: 20, child: CircularProgressIndicator(strokeWidth: 2))
              : const Icon(Icons.chevron_right, color: AppColors.forest),
          onTap: status.checking ? null : tap,
        ),
      ),
    );
  }
}

/// Top of More: a lime "Update to 1.3.0" card, only while a newer build is waiting. Nothing otherwise.
class UpdateAvailableCard extends ConsumerWidget {
  const UpdateAvailableCard({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final status = ref.watch(updateControllerProvider);
    final l10n = context.l10n;

    final update = status.available;
    if (update == null) return const SizedBox.shrink();

    return Padding(
      padding: const EdgeInsets.only(bottom: 16),
      child: Card(
        color: AppColors.limeSoft,
        child: ListTile(
          leading: const Icon(Icons.system_update_alt_rounded, color: AppColors.forest),
          title: Text(l10n.updateTo(update.version), style: const TextStyle(fontWeight: FontWeight.w600, color: AppColors.forest)),
          subtitle: Text(l10n.appVersion(status.installed.version)),
          trailing: const Icon(Icons.chevron_right, color: AppColors.forest),
          onTap: () => showUpdateSheet(context),
        ),
      ),
    );
  }
}
