import 'package:flutter/material.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';

import '../l10n/app_localizations.dart';
import '../state/providers.dart';

export '../l10n/app_localizations.dart';

const supportedLocales = [Locale('en'), Locale('bn')];

extension L10nContext on BuildContext {
  AppLocalizations get l10n => AppLocalizations.of(this);

  bool get isBangla => Localizations.localeOf(this).languageCode == 'bn';

  String pick(String english, String? bengali) =>
      isBangla && bengali != null && bengali.trim().isNotEmpty ? bengali : english;
}

class LocaleController extends Notifier<Locale> {
  @override
  Locale build() {
    // The shop is in Bangladesh: Bengali unless the user picked English.
    final saved = ref.read(tokenStoreProvider).languageCode;
    return saved == 'en' ? const Locale('en') : const Locale('bn');
  }

  Future<void> set(Locale locale) async {
    state = locale;
    await ref.read(tokenStoreProvider).saveLanguage(locale.languageCode);
  }

  Future<void> toggle() => set(state.languageCode == 'bn' ? const Locale('en') : const Locale('bn'));
}

final localeProvider = NotifierProvider<LocaleController, Locale>(LocaleController.new);

const _bengaliDigits = ['০', '১', '২', '৩', '৪', '৫', '৬', '৭', '৮', '৯'];

String localizeDigits(String text, bool bangla) {
  if (!bangla) return text;

  final buffer = StringBuffer();
  for (final rune in text.runes) {
    if (rune >= 0x30 && rune <= 0x39) {
      buffer.write(_bengaliDigits[rune - 0x30]);
    } else {
      buffer.writeCharCode(rune);
    }
  }

  return buffer.toString();
}

String formatMoney(double amount, {bool bangla = false}) {
  final rounded = amount.roundToDouble() == amount ? amount.toStringAsFixed(0) : amount.toStringAsFixed(2);
  final parts = rounded.split('.');
  final digits = parts[0];

  final buffer = StringBuffer();
  for (var i = 0; i < digits.length; i++) {
    if (i > 0 && (digits.length - i) % 3 == 0) buffer.write(',');
    buffer.write(digits[i]);
  }

  final text = '৳$buffer${parts.length > 1 ? '.${parts[1]}' : ''}';

  return localizeDigits(text, bangla);
}

String roleLabel(AppLocalizations l10n, String roleCode) => switch (roleCode) {
      'AccountOwner' => l10n.roleAccountOwner,
      'Admin' => l10n.roleAdmin,
      'BranchManager' => l10n.roleBranchManager,
      'Staff' => l10n.roleStaff,
      'Customer' => l10n.roleCustomer,
      _ => roleCode,
    };

String userTypeLabel(AppLocalizations l10n, String userType) =>
    userType == 'Customer' ? l10n.userTypeCustomer : l10n.userTypeStaff;
