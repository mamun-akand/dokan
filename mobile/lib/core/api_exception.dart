import 'package:flutter/widgets.dart';

import 'l10n.dart';

enum ApiErrorKind {
  server,

  unreachable,

  timeout,
}

class ApiException implements Exception {
  ApiException(this.message, {this.statusCode, this.fieldErrors = const {}, this.kind = ApiErrorKind.server});

  final String message;
  final int? statusCode;
  final ApiErrorKind kind;

  final Map<String, String> fieldErrors;

  bool get isUnauthorized => statusCode == 401;

  String localized(BuildContext context) => switch (kind) {
        ApiErrorKind.unreachable => context.l10n.errorCannotReachServer,
        ApiErrorKind.timeout => context.l10n.errorServerTooSlow,
        ApiErrorKind.server => message,
      };

  @override
  String toString() => message;
}

String describeError(BuildContext context, Object error) =>
    error is ApiException ? error.localized(context) : context.l10n.errorGeneric;
