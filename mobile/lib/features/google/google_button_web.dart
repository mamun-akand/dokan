import 'package:flutter/widgets.dart';
import 'package:google_sign_in_platform_interface/google_sign_in_platform_interface.dart';
import 'package:google_sign_in_web/google_sign_in_web.dart';

Widget? googleWebButton() {
  final plugin = GoogleSignInPlatform.instance;
  if (plugin is! GoogleSignInPlugin) return null;
  return plugin.renderButton(
    configuration: GSIButtonConfiguration(
      theme: GSIButtonTheme.outline,
      size: GSIButtonSize.large,
      text: GSIButtonText.continueWith,
      shape: GSIButtonShape.pill,
      minimumWidth: 300,
    ),
  );
}
