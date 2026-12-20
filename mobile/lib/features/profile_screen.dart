import 'package:flutter/foundation.dart';
import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:url_launcher/url_launcher.dart';

import '../core/api_exception.dart';
import '../core/sounds.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/device_settings.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../state/providers.dart';
import '../state/push.dart';
import 'branches_screen.dart';
import 'home_shell.dart';
import 'bottom_bar.dart';
import 'orders_screen.dart';
import 'shop_widgets.dart';
import 'login_screen.dart';
import 'setup/setup_screen.dart';
import 'staff_screens.dart';
import 'team_screen.dart';
import 'ring_setup_sheet.dart';
import 'update_sheet.dart';

class ProfileScreen extends ConsumerWidget {
  const ProfileScreen({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(authControllerProvider).session;
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final bangla = context.isBangla;

    if (session == null) return const _GuestProfile();

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.profile),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(
        child: ChromeFolder(
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 4, 20, BottomBar.clearance),
            children: [
              const UpdateAvailableCard(),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(18),
                  child: Row(
                    children: [
                      CircleAvatar(
                        radius: 28,
                        backgroundColor: theme.colorScheme.primary,
                        child: Text(
                          session.user.initials,
                          style: const TextStyle(color: Colors.white, fontSize: 18, fontWeight: FontWeight.w600),
                        ),
                      ),
                      const SizedBox(width: 16),
                      Expanded(
                        child: Column(
                          crossAxisAlignment: CrossAxisAlignment.start,
                          children: [
                            Text(session.user.fullName, style: theme.textTheme.titleMedium),
                            const SizedBox(height: 2),
                            Text(session.user.contact, style: theme.textTheme.bodySmall?.copyWith(color: theme.colorScheme.onSurfaceVariant)),
                            const SizedBox(height: 8),
                            Chip(
                              label: Text(userTypeLabel(l10n, session.user.userType)),
                              visualDensity: VisualDensity.compact,
                              side: BorderSide.none,
                              backgroundColor: theme.colorScheme.secondaryContainer,
                            ),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),
              Card(
                child: Column(
                  children: [
                    ListTile(
                      leading: const Icon(Icons.receipt_long_outlined, color: AppColors.forest),
                      title: Text(l10n.myOrders, style: const TextStyle(fontWeight: FontWeight.w600)),
                      trailing: const Icon(Icons.chevron_right),
                      onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const MyOrdersScreen())),
                    ),
                    if (session.can('order.read')) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.inventory_outlined, color: AppColors.forest),
                        title: Text(l10n.shopOrders, style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: ref
                            .watch(pendingOrdersCountProvider)
                            .maybeWhen(
                              data: (n) => Text(
                                n == 0 ? l10n.nothingWaiting : localizeDigits(l10n.waitingToConfirm(n), bangla),
                                style: TextStyle(
                                  color: n == 0 ? AppColors.muted : const Color(0xFFB42318),
                                  fontWeight: n == 0 ? FontWeight.w400 : FontWeight.w600,
                                ),
                              ),
                              orElse: () => null,
                            ),
                        trailing: ref
                            .watch(pendingOrdersCountProvider)
                            .maybeWhen(
                              data: (n) => n == 0 ? const Icon(Icons.chevron_right) : _CountBadge(count: n, bangla: bangla),
                              orElse: () => const Icon(Icons.chevron_right),
                            ),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const ShopOrdersScreen())),
                      ),
                    ],
                    if (session.can('order.read')) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.today_outlined, color: AppColors.forest),
                        title: Text(l10n.shopToday, style: const TextStyle(fontWeight: FontWeight.w600)),
                        trailing: const Icon(Icons.chevron_right),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const TodayScreen())),
                      ),
                    ],
                    if (session.can('stock.read')) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.warehouse_outlined, color: AppColors.forest),
                        title: Text(l10n.stock, style: const TextStyle(fontWeight: FontWeight.w600)),
                        trailing: const Icon(Icons.chevron_right),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const StockScreen())),
                      ),
                    ],
                    if (session.can('item.create') || session.can('category.create') || session.can('item.price')) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.storefront_outlined, color: AppColors.forest),
                        title: Text(l10n.shopSetup, style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: Text(l10n.shopSetupHint, maxLines: 1, overflow: TextOverflow.ellipsis),
                        trailing: const Icon(Icons.chevron_right),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const SetupScreen())),
                      ),
                    ],
                    if (session.can('user.read')) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.groups_outlined, color: AppColors.forest),
                        title: Text(l10n.team, style: const TextStyle(fontWeight: FontWeight.w600)),
                        subtitle: Text(l10n.teamHint, maxLines: 1, overflow: TextOverflow.ellipsis),
                        trailing: const Icon(Icons.chevron_right),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const TeamScreen())),
                      ),
                    ],
                  ],
                ),
              ),
              const SizedBox(height: 16),
              Card(
                child: Column(
                  children: [
                    ListTile(
                      leading: const Icon(Icons.storefront_outlined),
                      title: Text(l10n.shop),
                      subtitle: Text(context.pick(session.account.name, session.account.nameBn)),
                    ),
                    if (session.account.phone != null && session.account.phone!.isNotEmpty) ...[
                      const Divider(height: 1),
                      _CallShopTile(phone: session.account.phone!),
                    ],
                    const Divider(height: 1),
                    ListTile(
                      leading: const Icon(Icons.location_on_outlined),
                      title: Text(l10n.activeBranch),
                      subtitle: Text(session.activeBranch == null ? l10n.none : context.pick(session.activeBranch!.name, session.activeBranch!.nameBn)),
                      trailing: session.branches.length > 1 ? const Icon(Icons.swap_horiz) : null,
                      onTap: session.branches.length > 1 ? () => showBranchSwitcher(context, ref) : null,
                    ),
                    if (ref.watch(pushAvailableProvider)) ...[
                      const Divider(height: 1),
                      const _NotificationsSwitch(),
                      if (session.can('order.read')) ...[
                        const Divider(height: 1),
                        const _OrderSoundTile(),
                        if (DeviceSettings.isAndroid) ...[
                          const Divider(height: 1),
                          ListTile(
                            leading: const Icon(Icons.notifications_active_outlined, color: AppColors.forest),
                            title: Text(l10n.ringSetupTitle, style: const TextStyle(fontWeight: FontWeight.w600)),
                            subtitle: Text(l10n.ringSetupTileHint, maxLines: 1, overflow: TextOverflow.ellipsis),
                            trailing: const Icon(Icons.chevron_right),
                            onTap: () => showRingSetupSheet(context),
                          ),
                        ],
                      ],
                    ],
                    if ((session.user.email ?? '').isNotEmpty) ...[const Divider(height: 1), const _EmailInvoicesSwitch()],
                    if (!session.isCustomer) ...[
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.store_outlined),
                        title: Text(l10n.branchesAndWarehouses),
                        subtitle: Text(localizeDigits(l10n.branchesCount(session.branches.length), bangla)),
                        trailing: const Icon(Icons.chevron_right),
                        onTap: () => Navigator.of(context).push(MaterialPageRoute(builder: (_) => const BranchesScreen())),
                      ),
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.badge_outlined),
                        title: Text(l10n.roles),
                        subtitle: Text(session.roles.isEmpty ? l10n.none : session.roles.map((r) => roleLabel(l10n, r)).join(', ')),
                      ),
                    ],
                  ],
                ),
              ),
              const SizedBox(height: 24),
              OutlinedButton.icon(
                onPressed: () => _confirmSignOut(context, ref),
                icon: const Icon(Icons.logout),
                label: Text(l10n.signOut),
                style: OutlinedButton.styleFrom(
                  minimumSize: const Size.fromHeight(52),
                  foregroundColor: theme.colorScheme.error,
                  side: BorderSide(color: theme.colorScheme.error.withValues(alpha: 0.4)),
                  shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(12)),
                ),
              ),
              const AppVersionTile(),
              const _CompanyCredit(),
            ],
          ),
        ),
      ),
    );
  }

  Future<void> _confirmSignOut(BuildContext context, WidgetRef ref) async {
    final l10n = context.l10n;

    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l10n.signOutQuestion),
        content: Text(l10n.signOutWarning),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(false), child: Text(l10n.cancel)),
          FilledButton(onPressed: () => Navigator.of(context).pop(true), child: Text(l10n.signOut)),
        ],
      ),
    );

    if (confirmed == true) {
      await ref.read(authControllerProvider.notifier).signOut();
    }
  }
}

class _NotificationsSwitch extends ConsumerStatefulWidget {
  const _NotificationsSwitch();

  @override
  ConsumerState<_NotificationsSwitch> createState() => _NotificationsSwitchState();
}

class _NotificationsSwitchState extends ConsumerState<_NotificationsSwitch> {
  bool _busy = false;

  Future<void> _set(bool value) async {
    final l10n = context.l10n;
    setState(() => _busy = true);
    final on = await ref.read(pushControllerProvider.notifier).setEnabled(value);
    if (!mounted) return;
    setState(() => _busy = false);
    if (value && !on) {
      showToast(title: l10n.notificationsOff, subtitle: kIsWeb ? l10n.notificationsBlockedWeb : l10n.notificationsBlocked, icon: Icons.notifications_off_outlined, duration: const Duration(seconds: 8));
    } else {
      showToast(title: on ? l10n.notificationsOn : l10n.notificationsOff, icon: on ? Icons.notifications_active_outlined : Icons.notifications_off_outlined);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final session = ref.watch(authControllerProvider).session;
    final staff = session?.can('order.read') ?? false;

    return SwitchListTile(
      secondary: const Icon(Icons.notifications_outlined),
      title: Text(l10n.notifications),
      subtitle: Builder(
        builder: (context) {
          final error = ref.watch(pushRegistrationProvider);
          if (error != null) {
            return Text(l10n.notificationsNotRegistered(error), maxLines: 3, overflow: TextOverflow.ellipsis, style: const TextStyle(color: Color(0xFFB42318)));
          }
          return Text(staff ? l10n.notificationsStaffHint : l10n.notificationsCustomerHint, maxLines: 2, overflow: TextOverflow.ellipsis);
        },
      ),
      value: ref.read(pushControllerProvider.notifier).enabled,
      onChanged: _busy ? null : _set,
    );
  }
}

class _OrderSoundTile extends ConsumerStatefulWidget {
  const _OrderSoundTile();

  @override
  ConsumerState<_OrderSoundTile> createState() => _OrderSoundTileState();
}

class _OrderSoundTileState extends ConsumerState<_OrderSoundTile> {
  Future<void> _pick() async {
    final current = ref.read(pushControllerProvider.notifier).orderSound;
    final chosen = await showModalBottomSheet<String>(
      context: context,
      showDragHandle: true,
      useSafeArea: true,
      isScrollControlled: true,
      builder: (_) => _SoundSheet(current: current),
    );
    if (chosen == null || !mounted) return;
    await ref.read(pushControllerProvider.notifier).setOrderSound(chosen);
    if (!mounted) return;
    setState(() {});
    if (chosen == orderSoundOff) showToast(title: context.l10n.orderSoundOff, icon: Icons.volume_off_outlined);
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final current = ref.read(pushControllerProvider.notifier).orderSound;
    final off = current == orderSoundOff;

    return ListTile(
      leading: Icon(off ? Icons.volume_off_outlined : Icons.volume_up_outlined),
      title: Text(l10n.orderSound),
      subtitle: Text(orderSoundLabel(l10n, current)),
      trailing: const Icon(Icons.chevron_right),
      onTap: _pick,
    );
  }
}

class _SoundSheet extends StatefulWidget {
  const _SoundSheet({required this.current});

  final String current;

  @override
  State<_SoundSheet> createState() => _SoundSheetState();
}

class _SoundSheetState extends State<_SoundSheet> {
  late String _selected = widget.current;

  // However the sheet goes (the button, the cross, a swipe down, back), the preview goes with it.
  @override
  void dispose() {
    stopOrderSound();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return SafeArea(
      child: SingleChildScrollView(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 4, 8, 4),
              child: Row(
                children: [
                  Expanded(child: Text(l10n.orderSound, style: Theme.of(context).textTheme.titleLarge)),
                  const SheetClose(),
                ],
              ),
            ),
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 0, 20, 8),
              child: Text(l10n.orderSoundHint, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
            ),
            for (final name in [...orderSounds, orderSoundOff])
              ListTile(
                leading: Icon(
                  _selected == name ? Icons.radio_button_checked : Icons.radio_button_unchecked,
                  color: _selected == name ? AppColors.forest : null,
                ),
                title: Text(orderSoundLabel(l10n, name)),
                trailing: name == orderSoundOff
                    ? null
                    : IconButton(
                        tooltip: l10n.playSound,
                        icon: const Icon(Icons.play_circle_outline, color: AppColors.forest),
                        onPressed: () => playOrderSound(name),
                      ),
                onTap: () {
                  setState(() => _selected = name);
                  playOrderSound(name);
                },
              ),
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 8, 16, 8),
              child: FilledButton(onPressed: () => Navigator.of(context).pop(_selected), child: Text(l10n.useThisSound)),
            ),
          ],
        ),
      ),
    );
  }
}

/// The shop's number: shown as is, and one tap opens the dialler.
class _CallShopTile extends StatelessWidget {
  const _CallShopTile({required this.phone});

  final String phone;

  @override
  Widget build(BuildContext context) {
    final bangla = Localizations.localeOf(context).languageCode == 'bn';

    return ListTile(
      leading: const Icon(Icons.call_outlined),
      title: Text(context.l10n.callShop),
      subtitle: Text(localizeDigits(phone, bangla)),
      trailing: const Icon(Icons.chevron_right),
      onTap: () => launchUrl(Uri(scheme: 'tel', path: phone)),
    );
  }
}

/// Foot of More: who made the app. Always English, whatever the app language; tap to call.
class _CompanyCredit extends StatelessWidget {
  const _CompanyCredit();

  static const _phone = '+8801886625528';

  @override
  Widget build(BuildContext context) {
    const style = TextStyle(color: AppColors.muted, fontSize: 12, height: 1.6);

    return Padding(
      padding: const EdgeInsets.only(top: 28, bottom: 8),
      child: InkWell(
        onTap: () => launchUrl(Uri(scheme: 'tel', path: _phone)),
        borderRadius: BorderRadius.circular(8),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 4),
          child: Column(
            children: [
              Text('© ${DateTime.now().year} Starfield Software', style: style),
              const Text('Starfield & Co. ($_phone)', style: style),
            ],
          ),
        ),
      ),
    );
  }
}

class _EmailInvoicesSwitch extends ConsumerStatefulWidget {
  const _EmailInvoicesSwitch();

  @override
  ConsumerState<_EmailInvoicesSwitch> createState() => _EmailInvoicesSwitchState();
}

class _EmailInvoicesSwitchState extends ConsumerState<_EmailInvoicesSwitch> {
  bool? _pending;

  Future<void> _set(bool enabled) async {
    setState(() => _pending = enabled);
    try {
      await ref.read(customerServiceProvider).setEmailInvoices(enabled);
      ref.invalidate(myCustomerProvider);
      if (mounted) showToast(title: enabled ? context.l10n.emailInvoicesOn : context.l10n.emailInvoicesOff, icon: Icons.mark_email_read_outlined);
    } on ApiException catch (error) {
      if (mounted) ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _pending = null);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final customer = ref.watch(myCustomerProvider);
    final email = customer.value?.email ?? ref.watch(authControllerProvider).session?.user.email ?? '';
    final on = _pending ?? customer.value?.emailInvoices ?? false;

    // Locked until the shop has a mail sender: the switch shows what it will do, but cannot be moved yet.
    // Flip to false when Mail:* is configured on the server.
    const locked = true;
    if (locked) {
      return SwitchListTile(
        secondary: const Icon(Icons.mark_email_read_outlined, color: AppColors.muted),
        title: Text(l10n.emailInvoices, style: const TextStyle(color: AppColors.muted)),
        subtitle: Row(
          children: [
            const Icon(Icons.lock_outline, size: 14, color: AppColors.muted),
            const SizedBox(width: 4),
            Text(l10n.comingSoon, style: const TextStyle(color: AppColors.muted)),
          ],
        ),
        value: false,
        onChanged: null,
      );
    }

    // ignore: dead_code
    return SwitchListTile(
      secondary: const Icon(Icons.mark_email_read_outlined),
      title: Text(l10n.emailInvoices),
      subtitle: Text(l10n.emailInvoicesHint(email), maxLines: 2, overflow: TextOverflow.ellipsis),
      value: on,
      onChanged: customer.isLoading || _pending != null ? null : _set,
    );
  }
}

class _CountBadge extends StatelessWidget {
  const _CountBadge({required this.count, required this.bangla});

  final int count;
  final bool bangla;

  @override
  Widget build(BuildContext context) => Container(
    padding: const EdgeInsets.symmetric(horizontal: 9, vertical: 3),
    decoration: BoxDecoration(color: const Color(0xFFB42318), borderRadius: BorderRadius.circular(12)),
    child: Text(
      localizeDigits('$count', bangla),
      style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w700),
    ),
  );
}

class _GuestProfile extends ConsumerWidget {
  const _GuestProfile();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final shop = ref.watch(storefrontProvider);

    return Scaffold(
      appBar: AppBar(
        title: Text(l10n.navMore),
        actions: const [Padding(padding: EdgeInsets.only(right: 12), child: LanguageToggle())],
      ),
      body: ReadingColumn(
        child: ChromeFolder(
          child: ListView(
            padding: const EdgeInsets.fromLTRB(20, 4, 20, BottomBar.clearance),
            children: [
              const UpdateAvailableCard(),
              Card(
                child: Padding(
                  padding: const EdgeInsets.all(18),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      Row(
                        children: [
                          const CircleAvatar(
                            radius: 24,
                            backgroundColor: AppColors.limeSoft,
                            child: Icon(Icons.person_outline, color: AppColors.forest),
                          ),
                          const SizedBox(width: 14),
                          Expanded(
                            child: Column(
                              crossAxisAlignment: CrossAxisAlignment.start,
                              children: [
                                Text(l10n.browsingAsGuest, style: theme.textTheme.titleMedium),
                                const SizedBox(height: 2),
                                Text(l10n.browsingAsGuestHint, style: theme.textTheme.bodySmall?.copyWith(color: AppColors.muted)),
                              ],
                            ),
                          ),
                        ],
                      ),
                      const SizedBox(height: 16),
                      FilledButton(
                        onPressed: () => _signInThenShop(context, ref),
                        style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(48)),
                        child: Text(l10n.signIn),
                      ),
                      const SizedBox(height: 8),
                      OutlinedButton(
                        onPressed: () => _signInThenShop(context, ref, createFirst: true),
                        style: OutlinedButton.styleFrom(minimumSize: const Size.fromHeight(48)),
                        child: Text(l10n.createAccount),
                      ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 16),
              if (shop != null)
                Card(
                  child: Column(
                    children: [
                      ListTile(leading: const Icon(Icons.storefront_outlined), title: Text(l10n.shop), subtitle: Text(context.pick(shop.name, shop.nameBn))),
                      if (shop.phone != null && shop.phone!.isNotEmpty) ...[const Divider(height: 1), _CallShopTile(phone: shop.phone!)],
                      const Divider(height: 1),
                      ListTile(
                        leading: const Icon(Icons.location_on_outlined),
                        title: Text(l10n.activeBranch),
                        subtitle: Text(shop.activeBranch == null ? l10n.none : context.pick(shop.activeBranch!.name, shop.activeBranch!.nameBn)),
                        trailing: shop.canSwitch ? const Icon(Icons.swap_horiz) : null,
                        onTap: shop.canSwitch ? () => showBranchSwitcher(context, ref) : null,
                      ),
                    ],
                  ),
                ),
              const AppVersionTile(),
              const _CompanyCredit(),
            ],
          ),
        ),
      ),
    );
  }
}

Future<void> _signInThenShop(BuildContext context, WidgetRef ref, {bool createFirst = false}) async {
  final ok = await AuthScreen.open(context, createFirst: createFirst);
  if (ok) ref.read(homeTabProvider.notifier).go(HomeTab.shop);
}
