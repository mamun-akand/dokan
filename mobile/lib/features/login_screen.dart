import 'dart:async';

import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:google_sign_in/google_sign_in.dart';

import '../core/api_client.dart';
import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/language_toggle.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../services/api_services.dart';
import '../state/providers.dart';
import 'google/google_button.dart';
import 'shop_widgets.dart';

class AuthScreen extends ConsumerStatefulWidget {
  const AuthScreen({super.key, this.createFirst = false});

  final bool createFirst;

  static Future<bool> open(
    BuildContext context, {
    bool createFirst = false,
  }) async {
    final result = await Navigator.of(context).push<bool>(
      MaterialPageRoute(
        fullscreenDialog: true,
        builder: (_) => AuthScreen(createFirst: createFirst),
      ),
    );
    return result ?? false;
  }

  @override
  ConsumerState<AuthScreen> createState() => _AuthScreenState();
}

enum _Mode { signIn, create }

class _AuthScreenState extends ConsumerState<AuthScreen> {
  final _formKey = GlobalKey<FormState>();
  final _name = TextEditingController();
  final _login = TextEditingController();
  final _password = TextEditingController();

  late _Mode _mode = widget.createFirst ? _Mode.create : _Mode.signIn;
  bool _obscure = true;

  StreamSubscription<GoogleSignInAuthenticationEvent>? _googleEvents;
  bool _googleReady = false;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addPostFrameCallback((_) {
      if (mounted) ref.read(authControllerProvider.notifier).dismissError();
    });
    if (googleClientId.isNotEmpty) _prepareGoogle();
  }

  Future<void> _prepareGoogle() async {
    try {
      await GoogleSignIn.instance.initialize(
        clientId: kIsWeb ? googleClientId : null,
        serverClientId: googleClientId,
      );
      _googleEvents = GoogleSignIn.instance.authenticationEvents.listen((
        event,
      ) {
        if (event is GoogleSignInAuthenticationEventSignIn)
          _finishGoogle(event.user);
      }, onError: (Object error) => _googleFailed(error));
      if (mounted) setState(() => _googleReady = true);
    } catch (error) {
      _googleFailed(error);
    }
  }

  Future<void> _finishGoogle(GoogleSignInAccount account) async {
    final messenger = ScaffoldMessenger.of(context);
    final l10n = context.l10n;
    final idToken = account.authentication.idToken;
    if (idToken == null) {
      messenger.showSnackBar(SnackBar(content: Text(l10n.errorGeneric)));
      return;
    }

    final ok = await ref
        .read(authControllerProvider.notifier)
        .signInWithGoogle(idToken);
    if (!ok || !mounted) return;

    final name = ref.read(authControllerProvider).session?.user.fullName ?? '';
    showToast(title: l10n.welcomeBack(name), icon: Icons.waving_hand_outlined);
    celebrate();
    Navigator.of(context).pop(true);
  }

  void _googleFailed(Object error) {
    if (!mounted) return;
    if (error is GoogleSignInException &&
        error.code == GoogleSignInExceptionCode.canceled)
      return;
    final text = error is GoogleSignInException
        ? (error.description ?? error.code.name)
        : error.toString();
    ScaffoldMessenger.of(context).showSnackBar(SnackBar(content: Text(text)));
  }

  @override
  void dispose() {
    _googleEvents?.cancel();
    _name.dispose();
    _login.dispose();
    _password.dispose();
    super.dispose();
  }

  void _switch(_Mode mode) {
    if (mode == _mode) return;
    ref.read(authControllerProvider.notifier).dismissError();
    setState(() => _mode = mode);
  }

  static bool _looksLikeEmail(String value) => value.contains('@');

  Future<void> _submit() async {
    if (!_formKey.currentState!.validate()) return;
    FocusScope.of(context).unfocus();

    final auth = ref.read(authControllerProvider.notifier);
    final l10n = context.l10n;
    final messenger = ScaffoldMessenger.of(context);

    if (_mode == _Mode.signIn) {
      final ok = await auth.signIn(
        userNameOrEmail: _login.text,
        password: _password.text,
      );
      if (!ok || !mounted) return;

      final name =
          ref.read(authControllerProvider).session?.user.fullName ?? '';
      showToast(title: l10n.welcomeBack(name), icon: Icons.waving_hand_outlined);
      celebrate();
      Navigator.of(context).pop(true);
      return;
    }

    final contact = _login.text.trim();
    final result = await auth.register(
      fullName: _name.text,
      email: _looksLikeEmail(contact) ? contact : null,
      phone: _looksLikeEmail(contact) ? null : contact,
      password: _password.text,
    );
    if (result == null || !mounted) return;

    if (result.verification != null) {
      await _confirmEmail(result.verification!);
      if (!mounted) return;
    }

    showToast(title: l10n.accountCreated, icon: Icons.celebration_outlined);
    celebrate();
    Navigator.of(context).pop(true);
  }

  Future<void> _confirmEmail(Verification verification) =>
      showModalBottomSheet<void>(
        context: context,
        isScrollControlled: true,
        showDragHandle: true,
        builder: (_) => _CodeSheet(verification: verification),
      );

  Future<void> _google() async {
    try {
      final account = await GoogleSignIn.instance.authenticate();
      await _finishGoogle(account);
    } catch (error) {
      _googleFailed(error);
    }
  }

  @override
  Widget build(BuildContext context) {
    final state = ref.watch(authControllerProvider);
    final storefront = ref.watch(storefrontProvider);
    final theme = Theme.of(context);
    final l10n = context.l10n;
    final creating = _mode == _Mode.create;

    return Scaffold(
      body: Center(
        child: ConstrainedBox(
          constraints: const BoxConstraints(maxWidth: 520),
          child: Column(
            children: [
              Container(
                width: double.infinity,
                decoration: const BoxDecoration(
                  gradient: LinearGradient(
                    begin: Alignment.topLeft,
                    end: Alignment.bottomRight,
                    colors: [AppColors.forest, AppColors.forestLight],
                  ),
                  borderRadius: BorderRadius.vertical(bottom: Radius.circular(28)),
                ),
                padding: const EdgeInsets.fromLTRB(20, 0, 20, 22),
                child: SafeArea(
                  bottom: false,
                  child: Column(
                    crossAxisAlignment: CrossAxisAlignment.start,
                    children: [
                      Row(
                        children: [
                          IconButton(
                            onPressed: () => Navigator.of(context).pop(false),
                            icon: const Icon(Icons.close, color: Colors.white),
                          ),
                          const Spacer(),
                          const LanguageToggle(onDark: true),
                        ],
                      ),
                      const SizedBox(height: 6),
                      Text(
                        creating ? l10n.createAccount : l10n.signIn,
                        style: theme.textTheme.headlineMedium?.copyWith(
                          color: Colors.white,
                          fontWeight: FontWeight.w700,
                        ),
                      ),
                      const SizedBox(height: 4),
                      Row(
                        children: [
                          const Icon(
                            Icons.storefront_outlined,
                            size: 16,
                            color: AppColors.lime,
                          ),
                          const SizedBox(width: 6),
                          Flexible(
                            child: Text(
                              storefront == null
                                  ? ''
                                  : context.pick(
                                      storefront.name,
                                      storefront.nameBn,
                                    ),
                              overflow: TextOverflow.ellipsis,
                              style: const TextStyle(
                                color: Colors.white,
                                fontWeight: FontWeight.w600,
                              ),
                            ),
                          ),
                        ],
                      ),
                    ],
                  ),
                ),
              ),
              Expanded(
                child: SingleChildScrollView(
                  padding: const EdgeInsets.fromLTRB(24, 20, 24, 24),
                  child: Center(
                    child: ConstrainedBox(
                      constraints: const BoxConstraints(maxWidth: 420),
                      child: Form(
                        key: _formKey,
                        child: AutofillGroup(
                          child: Column(
                            crossAxisAlignment: CrossAxisAlignment.stretch,
                            children: [
                              _ModeSwitch(mode: _mode, onChanged: _switch),
                              const SizedBox(height: 20),
                              AnimatedSize(
                                duration: const Duration(milliseconds: 220),
                                curve: Curves.easeOutCubic,
                                alignment: Alignment.topCenter,
                                child: creating
                                    ? Padding(
                                        padding: const EdgeInsets.only(bottom: 14),
                                        child: TextFormField(
                                          controller: _name,
                                          textCapitalization:
                                              TextCapitalization.words,
                                          textInputAction: TextInputAction.next,
                                          autofillHints: const [AutofillHints.name],
                                          decoration: InputDecoration(
                                            label: requiredLabel(l10n.fullName),
                                          ),
                                          validator: (v) =>
                                              (v == null || v.trim().isEmpty)
                                              ? l10n.enterYourName
                                              : null,
                                        ),
                                      )
                                    : const SizedBox(width: double.infinity),
                              ),
                              TextFormField(
                                controller: _login,
                                keyboardType: TextInputType.emailAddress,
                                textInputAction: TextInputAction.next,
                                autocorrect: false,
                                autofillHints: const [
                                  AutofillHints.username,
                                  AutofillHints.email,
                                  AutofillHints.telephoneNumber,
                                ],
                                decoration: InputDecoration(
                                  label: requiredLabel(
                                    creating
                                        ? l10n.phoneOrEmail
                                        : l10n.phoneEmailOrUserName,
                                  ),
                                  prefixIcon: const Icon(Icons.person_outline),
                                ),
                                validator: (v) => (v == null || v.trim().isEmpty)
                                    ? l10n.enterPhoneOrEmail
                                    : null,
                              ),
                              const SizedBox(height: 14),
                              TextFormField(
                                controller: _password,
                                obscureText: _obscure,
                                autofillHints: [
                                  creating
                                      ? AutofillHints.newPassword
                                      : AutofillHints.password,
                                ],
                                textInputAction: TextInputAction.done,
                                decoration: InputDecoration(
                                  label: requiredLabel(l10n.password),
                                  helperText: creating ? l10n.passwordHint : null,
                                  prefixIcon: const Icon(Icons.lock_outline),
                                  suffixIcon: IconButton(
                                    icon: Icon(
                                      _obscure
                                          ? Icons.visibility_outlined
                                          : Icons.visibility_off_outlined,
                                    ),
                                    onPressed: () =>
                                        setState(() => _obscure = !_obscure),
                                  ),
                                ),
                                onFieldSubmitted: (_) => _submit(),
                                validator: (v) => (v == null || v.isEmpty)
                                    ? l10n.enterPassword
                                    : creating && v.length < 8
                                    ? l10n.passwordHint
                                    : null,
                              ),
                              AnimatedSize(
                                duration: const Duration(milliseconds: 220),
                                curve: Curves.easeOutCubic,
                                alignment: Alignment.topCenter,
                                child: state.error == null
                                    ? const SizedBox(width: double.infinity)
                                    : Padding(
                                        padding: const EdgeInsets.only(top: 16),
                                        child: _ErrorBanner(
                                          message: state.error!.localized(context),
                                        ),
                                      ),
                              ),
                              const SizedBox(height: 24),
                              FilledButton(
                                onPressed: state.busy ? null : _submit,
                                style: FilledButton.styleFrom(
                                  minimumSize: const Size.fromHeight(52),
                                ),
                                child: state.busy
                                    ? const SizedBox(
                                        height: 20,
                                        width: 20,
                                        child: CircularProgressIndicator(
                                          strokeWidth: 2,
                                          color: Colors.white,
                                        ),
                                      )
                                    : Text(
                                        creating ? l10n.createAccount : l10n.signIn,
                                      ),
                              ),
                              if (googleClientId.isNotEmpty) ...[
                                const SizedBox(height: 18),
                                Row(
                                  children: [
                                    const Expanded(child: Divider()),
                                    Padding(
                                      padding: const EdgeInsets.symmetric(
                                        horizontal: 12,
                                      ),
                                      child: Text(
                                        l10n.or,
                                        style: const TextStyle(
                                          color: AppColors.muted,
                                          fontSize: 12,
                                        ),
                                      ),
                                    ),
                                    const Expanded(child: Divider()),
                                  ],
                                ),
                                const SizedBox(height: 14),
                                if (kIsWeb &&
                                    _googleReady &&
                                    googleWebButton() != null)
                                  Center(
                                    child: SizedBox(
                                      height: 44,
                                      child: googleWebButton(),
                                    ),
                                  )
                                else
                                  OutlinedButton.icon(
                                    onPressed: state.busy || !_googleReady
                                        ? null
                                        : _google,
                                    style: OutlinedButton.styleFrom(
                                      minimumSize: const Size.fromHeight(50),
                                    ),
                                    icon: const _GoogleMark(),
                                    label: Text(l10n.continueWithGoogle),
                                  ),
                              ],
                              const SizedBox(height: 14),
                              TextButton(
                                onPressed: state.busy
                                    ? null
                                    : () => _switch(
                                        creating ? _Mode.signIn : _Mode.create,
                                      ),
                                child: Text(
                                  creating
                                      ? '${l10n.haveAccount} ${l10n.signIn}'
                                      : '${l10n.newHere} ${l10n.createAccount}',
                                ),
                              ),
                            ],
                          ),
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _ModeSwitch extends StatelessWidget {
  const _ModeSwitch({required this.mode, required this.onChanged});

  final _Mode mode;
  final ValueChanged<_Mode> onChanged;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Container(
      height: 44,
      padding: const EdgeInsets.all(4),
      decoration: BoxDecoration(
        color: const Color(0xFFECEEEA),
        borderRadius: BorderRadius.circular(14),
      ),
      child: LayoutBuilder(
        builder: (context, constraints) {
          final half = (constraints.maxWidth - 0) / 2;
          return Stack(
            children: [
              AnimatedAlign(
                duration: const Duration(milliseconds: 220),
                curve: Curves.easeOutCubic,
                alignment: mode == _Mode.signIn
                    ? Alignment.centerLeft
                    : Alignment.centerRight,
                child: Container(
                  width: half,
                  decoration: BoxDecoration(
                    color: Colors.white,
                    borderRadius: BorderRadius.circular(11),
                    boxShadow: const [
                      BoxShadow(
                        color: Color(0x14000000),
                        blurRadius: 6,
                        offset: Offset(0, 2),
                      ),
                    ],
                  ),
                ),
              ),
              Row(
                children: [
                  _ModeTab(
                    label: l10n.signIn,
                    selected: mode == _Mode.signIn,
                    onTap: () => onChanged(_Mode.signIn),
                  ),
                  _ModeTab(
                    label: l10n.createAccount,
                    selected: mode == _Mode.create,
                    onTap: () => onChanged(_Mode.create),
                  ),
                ],
              ),
            ],
          );
        },
      ),
    );
  }
}

class _ModeTab extends StatelessWidget {
  const _ModeTab({
    required this.label,
    required this.selected,
    required this.onTap,
  });

  final String label;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Expanded(
    child: InkWell(
      onTap: onTap,
      borderRadius: BorderRadius.circular(11),
      child: Center(
        child: AnimatedDefaultTextStyle(
          duration: const Duration(milliseconds: 180),
          style: TextStyle(
            fontFamily: DefaultTextStyle.of(context).style.fontFamily,
            fontSize: 14,
            fontWeight: FontWeight.w600,
            color: selected ? AppColors.forest : AppColors.muted,
          ),
          child: Text(label),
        ),
      ),
    ),
  );
}

class _CodeSheet extends ConsumerStatefulWidget {
  const _CodeSheet({required this.verification});

  final Verification verification;

  @override
  ConsumerState<_CodeSheet> createState() => _CodeSheetState();
}

class _CodeSheetState extends ConsumerState<_CodeSheet> {
  final _code = TextEditingController();
  late Verification _verification = widget.verification;
  String? _error;
  bool _busy = false;

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  Future<void> _verify() async {
    setState(() {
      _busy = true;
      _error = null;
    });

    try {
      await ref.read(authServiceProvider).verifyCode(_code.text.trim());
      if (!mounted) return;
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(context.l10n.emailConfirmed)));
      Navigator.of(context).pop();
    } on ApiException catch (error) {
      setState(
        () => _error = error.fieldErrors['code'] ?? error.localized(context),
      );
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _resend() async {
    try {
      final next = await ref.read(authServiceProvider).sendCode();
      if (!mounted) return;
      setState(() => _verification = next);
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(context.l10n.codeSent)));
    } on ApiException catch (error) {
      if (mounted) setState(() => _error = error.localized(context));
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final devCode = _verification.devCode;

    return Padding(
      padding: EdgeInsets.fromLTRB(
        24,
        0,
        24,
        24 + MediaQuery.viewInsetsOf(context).bottom,
      ),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        crossAxisAlignment: CrossAxisAlignment.stretch,
        children: [
          Text(l10n.confirmEmail, style: theme.textTheme.titleLarge),
          const SizedBox(height: 6),
          Text(
            l10n.codeSentTo(_verification.target),
            style: const TextStyle(color: AppColors.muted),
          ),
          if (devCode != null) ...[
            const SizedBox(height: 10),
            InkWell(
              borderRadius: BorderRadius.circular(10),
              onTap: () => _code.text = devCode,
              child: Container(
                padding: const EdgeInsets.symmetric(
                  horizontal: 12,
                  vertical: 8,
                ),
                decoration: BoxDecoration(
                  color: AppColors.limeSoft,
                  borderRadius: BorderRadius.circular(10),
                ),
                child: Text(
                  l10n.testCode(devCode),
                  style: const TextStyle(
                    color: AppColors.forest,
                    fontWeight: FontWeight.w600,
                    fontSize: 12,
                  ),
                ),
              ),
            ),
          ],
          const SizedBox(height: 16),
          TextField(
            controller: _code,
            autofocus: true,
            keyboardType: TextInputType.number,
            inputFormatters: [
              FilteringTextInputFormatter.digitsOnly,
              LengthLimitingTextInputFormatter(6),
            ],
            textAlign: TextAlign.center,
            style: const TextStyle(
              fontSize: 24,
              letterSpacing: 8,
              fontWeight: FontWeight.w600,
            ),
            decoration: InputDecoration(hintText: '000000', errorText: _error),
            onSubmitted: (_) => _verify(),
          ),
          const SizedBox(height: 16),
          FilledButton(
            onPressed: _busy ? null : _verify,
            style: FilledButton.styleFrom(
              minimumSize: const Size.fromHeight(50),
            ),
            child: _busy
                ? const SizedBox(
                    height: 20,
                    width: 20,
                    child: CircularProgressIndicator(
                      strokeWidth: 2,
                      color: Colors.white,
                    ),
                  )
                : Text(l10n.verify),
          ),
          Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            children: [
              TextButton(
                onPressed: _busy ? null : _resend,
                child: Text(l10n.resendCode),
              ),
              TextButton(
                onPressed: () => Navigator.of(context).pop(),
                child: Text(l10n.later),
              ),
            ],
          ),
        ],
      ),
    );
  }
}

class _GoogleMark extends StatelessWidget {
  const _GoogleMark();

  @override
  Widget build(BuildContext context) => SizedBox(
    width: 20,
    height: 20,
    child: CustomPaint(painter: _GoogleMarkPainter()),
  );
}

class _GoogleMarkPainter extends CustomPainter {
  @override
  void paint(Canvas canvas, Size size) {
    final rect = Rect.fromLTWH(1.5, 1.5, size.width - 3, size.height - 3);
    final paint = Paint()
      ..style = PaintingStyle.stroke
      ..strokeWidth = 3;
    const colors = [
      Color(0xFF4285F4),
      Color(0xFF34A853),
      Color(0xFFFBBC05),
      Color(0xFFEA4335),
    ];
    const starts = [-0.35, 0.45, 1.55, 2.4];
    const sweeps = [0.8, 1.1, 0.85, 0.9];
    for (var i = 0; i < 4; i++) {
      canvas.drawArc(
        rect,
        starts[i],
        sweeps[i],
        false,
        paint..color = colors[i],
      );
    }
    canvas.drawLine(
      Offset(size.width / 2, size.height / 2),
      Offset(size.width - 1.5, size.height / 2),
      paint..color = colors[0],
    );
  }

  @override
  bool shouldRepaint(covariant CustomPainter oldDelegate) => false;
}

class _ErrorBanner extends StatelessWidget {
  const _ErrorBanner({required this.message});

  final String message;

  @override
  Widget build(BuildContext context) {
    final scheme = Theme.of(context).colorScheme;

    return Container(
      padding: const EdgeInsets.all(14),
      decoration: BoxDecoration(
        color: scheme.errorContainer,
        borderRadius: BorderRadius.circular(12),
      ),
      child: Row(
        children: [
          Icon(Icons.error_outline, color: scheme.onErrorContainer, size: 20),
          const SizedBox(width: 10),
          Expanded(
            child: Text(
              message,
              style: TextStyle(color: scheme.onErrorContainer),
            ),
          ),
        ],
      ),
    );
  }
}
