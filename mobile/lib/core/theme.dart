import 'package:flutter/cupertino.dart';
import 'package:flutter/material.dart';

class AppColors {
  const AppColors._();

  static const forest = Color(0xFF14382C);
  static const forestDeep = Color(0xFF0E2A21);
  static const forestLight = Color(0xFF2A6B4F);
  static const ground = Color(0xFFF6F7F4);
  static const ink = Color(0xFF14211B);
  static const muted = Color(0xFF6B7A72);
  static const line = Color(0xFFE6EAE6);

  static const lime = Color(0xFFB5E26B);
  static const limeSoft = Color(0xFFEAF6D3);
}

ThemeData buildTheme({bool bangla = false}) {
  final scheme = ColorScheme.fromSeed(seedColor: AppColors.forest).copyWith(
    primary: AppColors.forest,
    onPrimary: Colors.white,
    primaryContainer: AppColors.limeSoft,
    onPrimaryContainer: AppColors.forest,
    secondary: AppColors.lime,
    onSecondary: AppColors.forest,
    surface: Colors.white,
    onSurface: AppColors.ink,
    onSurfaceVariant: AppColors.muted,
    outlineVariant: AppColors.line,
  );

  final typography = Typography.material2021();
  final base = typography.englishLike.merge(typography.black);
  // The base styles name Roboto, and an explicit textTheme wins over ThemeData.fontFamily - so the
  // face is set here too, or Bengali would be drawn in whatever fallback the platform finds.
  final text = bangla
      ? base
            .apply(fontFamily: 'HindSiliguri', fontSizeFactor: 1.08)
            .copyWith(
              bodyLarge: base.bodyLarge?.copyWith(fontSize: 17, height: 1.55),
              bodyMedium: base.bodyMedium?.copyWith(fontSize: 15, height: 1.5),
              bodySmall: base.bodySmall?.copyWith(fontSize: 13, height: 1.45),
              labelLarge: base.labelLarge?.copyWith(fontSize: 15, height: 1.4),
            )
      : null;

  return ThemeData(
    colorScheme: scheme,
    useMaterial3: true,
    fontFamily: 'HindSiliguri',
    textTheme: text,
    scaffoldBackgroundColor: AppColors.ground,
    appBarTheme: const AppBarTheme(
      backgroundColor: AppColors.ground,
      foregroundColor: AppColors.ink,
      elevation: 0,
      scrolledUnderElevation: 0,
      centerTitle: false,
      titleTextStyle: TextStyle(
        color: AppColors.ink,
        fontSize: 20,
        fontWeight: FontWeight.w600,
        fontFamily: 'HindSiliguri',
      ),
    ),
    cardTheme: CardThemeData(
      elevation: 0,
      color: Colors.white,
      margin: EdgeInsets.zero,
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(18)),
    ),
    inputDecorationTheme: InputDecorationTheme(
      filled: true,
      fillColor: Colors.white,
      border: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: AppColors.line),
      ),
      enabledBorder: OutlineInputBorder(
        borderRadius: BorderRadius.circular(14),
        borderSide: const BorderSide(color: AppColors.line),
      ),
      contentPadding: const EdgeInsets.symmetric(horizontal: 16, vertical: 18),
    ),
    filledButtonTheme: FilledButtonThemeData(
      style: FilledButton.styleFrom(
        minimumSize: const Size.fromHeight(54),
        shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(16)),
        textStyle: const TextStyle(fontSize: 16, fontWeight: FontWeight.w600),
      ),
    ),
    listTileTheme: const ListTileThemeData(
      contentPadding: EdgeInsets.symmetric(horizontal: 16, vertical: 4),
    ),
    dividerTheme: const DividerThemeData(color: AppColors.line, space: 1),
    snackBarTheme: SnackBarThemeData(
      behavior: SnackBarBehavior.floating,
      backgroundColor: AppColors.ink,
      contentTextStyle: const TextStyle(color: Colors.white, fontFamily: 'HindSiliguri', fontSize: 15),
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(14)),
      insetPadding: const EdgeInsets.fromLTRB(16, 0, 16, 96),
    ),
    pageTransitionsTheme: const PageTransitionsTheme(
      builders: {
        TargetPlatform.android: CupertinoPageTransitionsBuilder(),
        TargetPlatform.iOS: CupertinoPageTransitionsBuilder(),
        TargetPlatform.windows: CupertinoPageTransitionsBuilder(),
        TargetPlatform.macOS: CupertinoPageTransitionsBuilder(),
        TargetPlatform.linux: CupertinoPageTransitionsBuilder(),
      },
    ),
    chipTheme: ChipThemeData(
      shape: RoundedRectangleBorder(borderRadius: BorderRadius.circular(22)),
      side: BorderSide.none,
      backgroundColor: Colors.white,
      labelPadding: const EdgeInsets.symmetric(horizontal: 6),
      padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 8),
    ),
  );
}

class AppScrollBehavior extends MaterialScrollBehavior {
  const AppScrollBehavior();

  @override
  ScrollPhysics getScrollPhysics(BuildContext context) =>
      const BouncingScrollPhysics(parent: AlwaysScrollableScrollPhysics());
}

class Skeleton extends StatefulWidget {
  const Skeleton({super.key, this.width, this.height = 16, this.radius = 10});

  final double? width;
  final double height;
  final double radius;

  @override
  State<Skeleton> createState() => _SkeletonState();
}

class _SkeletonState extends State<Skeleton> with SingleTickerProviderStateMixin {
  late final AnimationController _controller = AnimationController(vsync: this, duration: const Duration(milliseconds: 1400))..repeat();

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return AnimatedBuilder(
      animation: _controller,
      builder: (context, _) => Container(
        width: widget.width,
        height: widget.height,
        decoration: BoxDecoration(
          borderRadius: BorderRadius.circular(widget.radius),
          gradient: LinearGradient(
            begin: Alignment(-1 + 3 * _controller.value, 0),
            end: Alignment(3 * _controller.value, 0),
            colors: const [Color(0xFFEDEFEA), Color(0xFFF7F8F5), Color(0xFFEDEFEA)],
          ),
        ),
      ),
    );
  }
}
