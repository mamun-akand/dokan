import 'dart:convert';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'core/api_client.dart';
import 'core/keys.dart';
import 'core/l10n.dart';
import 'core/read_cache.dart';
import 'core/sounds.dart';
import 'core/layout.dart';
import 'core/theme.dart';
import 'core/toast.dart';
import 'core/token_store.dart';
import 'core/device_settings.dart';
import 'features/home_shell.dart';
import 'features/ring_setup_sheet.dart';
import 'features/update_sheet.dart';
import 'features/web_header.dart';
import 'features/welcome_screen.dart';
import 'state/cache_first.dart';
import 'state/providers.dart';
import 'state/push.dart';
import 'state/update.dart';

Future<void> main() async {
  WidgetsFlutterBinding.ensureInitialized();

  final prefs = await SharedPreferences.getInstance();
  final tokens = TokenStore(prefs);
  final cache = ReadCache(prefs);

  await _seedCatalog(cache, tokens);

  runApp(
    ProviderScope(
      overrides: [tokenStoreProvider.overrideWithValue(tokens), readCacheProvider.overrideWithValue(cache)],
      child: const EcommerceApp(),
    ),
  );
}

/// The catalog baked into the app at release time, so even the very first open shows real products.
/// Never overrides anything the phone fetched itself.
Future<void> _seedCatalog(ReadCache cache, TokenStore tokens) async {
  try {
    final raw = jsonDecode(await rootBundle.loadString('assets/seed/catalog.json')) as Map<String, dynamic>;
    final shop = (tokens.lastShopCode ?? builtInShopCode).toUpperCase();
    if (raw['shopCode'] != shop) return;
    final entries = raw['entries'] as Map<String, dynamic>? ?? const {};
    for (final entry in entries.entries) {
      await cache.seed('s$shop/b0${entry.key}', entry.value);
    }
  } catch (_) {
    // No seed in this build - the shop loads from the server as before.
  }
}

class EcommerceApp extends ConsumerWidget {
  const EcommerceApp({super.key});

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final locale = ref.watch(localeProvider);

    return MaterialApp(
      onGenerateTitle: (context) => context.l10n.appTitle,
      debugShowCheckedModeBanner: false,
      navigatorKey: navigatorKey,
      scaffoldMessengerKey: scaffoldMessengerKey,
      theme: buildTheme(bangla: locale.languageCode == 'bn'),
      scrollBehavior: const AppScrollBehavior(),
      locale: locale,
      supportedLocales: supportedLocales,
      localizationsDelegates: AppLocalizations.localizationsDelegates,
      builder: (context, child) => Listener(onPointerDown: (_) => unlockAudio(), behavior: HitTestBehavior.translucent, child: _SiteFrame(child: child!)),
      home: const _Root(),
    );
  }
}

class _SiteFrame extends ConsumerWidget {
  const _SiteFrame({required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final status = ref.watch(authControllerProvider.select((s) => s.status));
    final shopOpen = status == AuthStatus.guest || status == AuthStatus.signedIn;
    if (!shopOpen || !isWide(context)) return child;

    return ColoredBox(
      color: AppColors.ground,
      child: Column(
        children: [
          const WebHeader(),
          Expanded(
            child: Center(
              child: ConstrainedBox(constraints: const BoxConstraints(maxWidth: pageWidth), child: ClipRect(child: child)),
            ),
          ),
        ],
      ),
    );
  }
}

class _Root extends ConsumerStatefulWidget {
  const _Root();

  @override
  ConsumerState<_Root> createState() => _RootState();
}

class _RootState extends ConsumerState<_Root> {
  /// Back from the background: an update released meanwhile shows on More without a restart.
  late final AppLifecycleListener _lifecycle = AppLifecycleListener(
    onResume: () => ref.read(updateControllerProvider.notifier).checkIfStale(),
  );

  @override
  void dispose() {
    _lifecycle.dispose();
    super.dispose();
  }

  @override
  void initState() {
    super.initState();
    _lifecycle;
    WidgetsBinding.instance.addPostFrameCallback((_) async {
      await ref.read(authControllerProvider.notifier).restore();
      await ref.read(pushControllerProvider.notifier).start();

      final updates = ref.read(updateControllerProvider.notifier);
      await updates.check();
      if (mounted && updates.shouldPrompt) {
        showUpdateSheet(context);
        return;
      }

      // Staff on Android: once, walk them through what the phone must allow so orders ring.
      final tokens = ref.read(tokenStoreProvider);
      final session = ref.read(authControllerProvider).session;
      if (mounted && DeviceSettings.isAndroid && !tokens.ringSetupShown && session != null && session.can('order.read')) {
        await tokens.saveRingSetupShown();
        if (mounted) showRingSetupSheet(context);
      }
    });
  }

  @override
  Widget build(BuildContext context) {
    final status = ref.watch(authControllerProvider).status;

    ref.listen(pushControllerProvider, (_, target) {
      if (target == null) return;
      final push = ref.read(pushControllerProvider.notifier);
      push.shown();
      showToast(
        title: target.title,
        subtitle: target.body.isEmpty ? null : target.body,
        icon: Icons.notifications_active_outlined,
        duration: const Duration(seconds: 6),
        onTap: () => push.open(target),
      );
    });

    return switch (status) {
      AuthStatus.checking => const _Splash(),
      AuthStatus.noShop => const WelcomeScreen(),
      AuthStatus.guest || AuthStatus.signedIn => const HomeShell(),
    };
  }
}

/// Only ever seen on a first open with nothing cached: the shape of the shop, with one honest line
/// once the server is known to be waking up. Never a logo - the shopper came for products.
class _Splash extends ConsumerWidget {
  const _Splash();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final waking = ref.watch(serverStateProvider) == ServerState.waking;

    return Scaffold(
      body: SafeArea(
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(16, 14, 16, 8),
              child: Row(
                children: [
                  const Skeleton(width: 140, height: 22),
                  const Spacer(),
                  const Skeleton(width: 36, height: 36, radius: 18),
                ],
              ),
            ),
            const Padding(padding: EdgeInsets.fromLTRB(16, 4, 16, 12), child: Skeleton(height: 44, radius: 14)),
            SizedBox(
              height: 40,
              child: ListView.separated(
                padding: const EdgeInsets.symmetric(horizontal: 16),
                scrollDirection: Axis.horizontal,
                physics: const NeverScrollableScrollPhysics(),
                itemCount: 5,
                separatorBuilder: (_, _) => const SizedBox(width: 8),
                itemBuilder: (_, i) => Skeleton(width: 72.0 + (i % 3) * 16, height: 34, radius: 17),
              ),
            ),
            AnimatedSize(
              duration: const Duration(milliseconds: 250),
              child: waking
                  ? Padding(
                      padding: const EdgeInsets.fromLTRB(16, 14, 16, 0),
                      child: Row(
                        children: [
                          const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.forest)),
                          const SizedBox(width: 10),
                          Text(context.l10n.openingShop, style: const TextStyle(color: AppColors.muted, fontWeight: FontWeight.w500)),
                        ],
                      ),
                    )
                  : const SizedBox.shrink(),
            ),
            Expanded(
              child: GridView.builder(
                padding: const EdgeInsets.fromLTRB(16, 12, 16, 24),
                physics: const NeverScrollableScrollPhysics(),
                gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 150, mainAxisSpacing: 10, crossAxisSpacing: 10, childAspectRatio: 0.64),
                itemCount: 6,
                itemBuilder: (_, _) => const Card(
                  child: Padding(
                    padding: EdgeInsets.all(12),
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      children: [
                        Expanded(child: Skeleton(height: double.infinity, radius: 12)),
                        SizedBox(height: 12),
                        Skeleton(width: 120),
                        SizedBox(height: 6),
                        Skeleton(width: 70, height: 12),
                      ],
                    ),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}
