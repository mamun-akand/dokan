import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../core/api_client.dart';
import '../core/l10n.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../state/providers.dart';
import 'shop_widgets.dart';

class WelcomeScreen extends ConsumerStatefulWidget {
  const WelcomeScreen({super.key});

  @override
  ConsumerState<WelcomeScreen> createState() => _WelcomeScreenState();
}

class _WelcomeScreenState extends ConsumerState<WelcomeScreen> {
  final _shop = TextEditingController();

  @override
  void dispose() {
    _shop.dispose();
    super.dispose();
  }

  Future<void> _open() async {
    final code = _shop.text.trim();
    if (code.isEmpty) return;
    FocusScope.of(context).unfocus();
    await ref.read(authControllerProvider.notifier).enterShop(code);
  }

  static String _serverLabel(String? saved) => 'Server: ${saved ?? (apiBaseUrl.isEmpty ? 'this site' : apiBaseUrl)}';

  Future<void> _changeServer() async {
    final store = ref.read(tokenStoreProvider);
    final controller = TextEditingController(text: store.serverUrl ?? apiBaseUrl);

    final url = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        title: const Text('Server'),
        content: TextField(
          controller: controller,
          keyboardType: TextInputType.url,
          autocorrect: false,
          decoration: const InputDecoration(hintText: 'https://shop.example.com'),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.of(context).pop(), child: Text(context.l10n.cancel)),
          FilledButton(onPressed: () => Navigator.of(context).pop(controller.text.trim()), child: const Text('OK')),
        ],
      ),
    );

    if (url == null) return;

    await store.saveServerUrl(url.replaceAll(RegExp(r'/+$'), ''));
    ref.invalidate(apiClientProvider);
    if (mounted) setState(() {});
  }

  @override
  Widget build(BuildContext context) {
    final state = ref.watch(authControllerProvider);
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final error = state.error;

    return Scaffold(
      body: Column(
        children: [
          Container(
            width: double.infinity,
            decoration: const BoxDecoration(
              gradient: LinearGradient(begin: Alignment.topLeft, end: Alignment.bottomRight, colors: [AppColors.forest, AppColors.forestLight]),
              borderRadius: BorderRadius.vertical(bottom: Radius.circular(28)),
            ),
            padding: const EdgeInsets.fromLTRB(24, 0, 24, 32),
            child: SafeArea(
              bottom: false,
              child: Column(
                crossAxisAlignment: CrossAxisAlignment.start,
                children: [
                  const SizedBox(height: 8),
                  const Align(alignment: Alignment.centerRight, child: LanguageToggle(onDark: true)),
                  const SizedBox(height: 20),
                  Container(
                    height: 56,
                    width: 56,
                    decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(16)),
                    child: const Icon(Icons.storefront_outlined, color: AppColors.forest, size: 30),
                  ),
                  const SizedBox(height: 18),
                  Text(
                    l10n.welcomeTitle,
                    style: theme.textTheme.headlineMedium?.copyWith(color: Colors.white, fontWeight: FontWeight.w700),
                  ),
                  const SizedBox(height: 6),
                  Text(l10n.welcomeHint, style: theme.textTheme.bodyMedium?.copyWith(color: Colors.white70)),
                ],
              ),
            ),
          ),
          Expanded(
            child: SingleChildScrollView(
              padding: const EdgeInsets.all(24),
              child: Center(
                child: ConstrainedBox(
                  constraints: const BoxConstraints(maxWidth: 420),
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.stretch,
                    children: [
                      TextField(
                        controller: _shop,
                        autofocus: true,
                        textCapitalization: TextCapitalization.characters,
                        textInputAction: TextInputAction.go,
                        decoration: InputDecoration(label: requiredLabel(l10n.shopCode), hintText: 'NGS', prefixIcon: const Icon(Icons.storefront_outlined)),
                        onSubmitted: (_) => _open(),
                      ),
                      AnimatedSize(
                        duration: const Duration(milliseconds: 220),
                        curve: Curves.easeOutCubic,
                        alignment: Alignment.topCenter,
                        child: error == null
                            ? const SizedBox(width: double.infinity)
                            : Padding(
                                padding: const EdgeInsets.only(top: 12),
                                child: Text(
                                  error.statusCode == 404 ? l10n.shopNotFound : error.localized(context),
                                  style: TextStyle(color: theme.colorScheme.error),
                                ),
                              ),
                      ),
                      const SizedBox(height: 20),
                      FilledButton(
                        onPressed: state.busy ? null : _open,
                        style: FilledButton.styleFrom(minimumSize: const Size.fromHeight(52)),
                        child: state.busy
                            ? const SizedBox(height: 20, width: 20, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                            : Text(l10n.openShop),
                      ),
                      const SizedBox(height: 12),
                      TextButton(
                        onPressed: state.busy ? null : _changeServer,
                        style: TextButton.styleFrom(foregroundColor: AppColors.muted, textStyle: const TextStyle(fontSize: 12)),
                        child: Text(_serverLabel(ref.read(tokenStoreProvider).serverUrl)),
                      ),
                    ],
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}
