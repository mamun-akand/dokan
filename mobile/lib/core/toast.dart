import 'dart:async';
import 'dart:math';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import 'keys.dart';
import 'theme.dart';

void showToast({
  required String title,
  String? subtitle,
  IconData icon = Icons.check_rounded,
  VoidCallback? onTap,
  Duration? duration,
}) {
  final overlay = navigatorKey.currentState?.overlay;
  if (overlay == null) return;

  HapticFeedback.lightImpact();
  _current?.remove();

  late final OverlayEntry entry;
  entry = OverlayEntry(
    builder: (_) => _Toast(
      title: title,
      subtitle: subtitle,
      icon: icon,
      onTap: onTap,
      duration: duration ?? Duration(milliseconds: subtitle == null ? 3000 : 4200),
      onDone: () {
        entry.remove();
        if (_current == entry) _current = null;
      },
    ),
  );
  _current = entry;
  overlay.insert(entry);
}

OverlayEntry? _current;

double _restingBottom(BuildContext context) => MediaQuery.paddingOf(context).bottom + 12 + 64 + 12;

class _Toast extends StatefulWidget {
  const _Toast({
    required this.title,
    this.subtitle,
    required this.icon,
    this.onTap,
    required this.duration,
    required this.onDone,
  });

  final String title;
  final String? subtitle;
  final IconData icon;
  final VoidCallback? onTap;
  final Duration duration;
  final VoidCallback onDone;

  @override
  State<_Toast> createState() => _ToastState();
}

class _ToastState extends State<_Toast> with SingleTickerProviderStateMixin {
  late final AnimationController _controller = AnimationController(
    vsync: this,
    duration: const Duration(milliseconds: 420),
    reverseDuration: const Duration(milliseconds: 240),
  );
  late final Animation<double> _in = CurvedAnimation(parent: _controller, curve: Curves.easeOutCubic, reverseCurve: Curves.easeIn);
  Timer? _timer;
  bool _leaving = false;

  @override
  void initState() {
    super.initState();
    _controller.forward();
    _timer = Timer(widget.duration, _dismiss);
  }

  Future<void> _dismiss() async {
    if (_leaving) return;
    _leaving = true;
    _timer?.cancel();
    await _controller.reverse();
    if (mounted) widget.onDone();
  }

  @override
  void dispose() {
    _timer?.cancel();
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Positioned(
      left: 0,
      right: 0,
      bottom: _restingBottom(context),
      child: IgnorePointer(
        ignoring: _leaving,
        child: Center(
          child: ConstrainedBox(
            constraints: const BoxConstraints(maxWidth: 640 - 32),
            child: Padding(
              padding: const EdgeInsets.symmetric(horizontal: 16),
              child: AnimatedBuilder(
                animation: _in,
                builder: (_, child) => Opacity(
                  opacity: _in.value,
                  child: Transform.translate(offset: Offset(0, 36 * (1 - _in.value)), child: child),
                ),
                child: Dismissible(
                  key: UniqueKey(),
                  direction: DismissDirection.horizontal,
                  onDismissed: (_) => widget.onDone(),
                  child: Material(
                    type: MaterialType.transparency,
                    child: GestureDetector(
                      behavior: HitTestBehavior.opaque,
                      onTap: () {
                        _dismiss();
                        widget.onTap?.call();
                      },
                      child: Container(
                        padding: const EdgeInsets.fromLTRB(12, 12, 14, 12),
                        decoration: BoxDecoration(
                          color: Colors.white,
                          borderRadius: BorderRadius.circular(22),
                          border: Border.all(color: AppColors.line),
                          boxShadow: [BoxShadow(color: AppColors.forest.withValues(alpha: 0.18), blurRadius: 26, offset: const Offset(0, 10))],
                        ),
                        child: Row(
                          children: [
                            TweenAnimationBuilder<double>(
                              tween: Tween(begin: 0, end: 1),
                              duration: const Duration(milliseconds: 620),
                              curve: Curves.elasticOut,
                              builder: (_, scale, child) => Transform.scale(scale: scale, child: child),
                              child: Container(
                                width: 44,
                                height: 44,
                                decoration: const BoxDecoration(color: AppColors.lime, shape: BoxShape.circle),
                                child: Icon(widget.icon, color: AppColors.forest, size: 24),
                              ),
                            ),
                            const SizedBox(width: 12),
                            Expanded(
                              child: Column(
                                mainAxisSize: MainAxisSize.min,
                                crossAxisAlignment: CrossAxisAlignment.start,
                                children: [
                                  Text(
                                    widget.title,
                                    maxLines: 2,
                                    overflow: TextOverflow.ellipsis,
                                    style: theme.textTheme.titleSmall?.copyWith(color: AppColors.ink, fontWeight: FontWeight.w700, height: 1.2),
                                  ),
                                  if (widget.subtitle != null && widget.subtitle!.isNotEmpty) ...[
                                    const SizedBox(height: 2),
                                    Text(
                                      widget.subtitle!,
                                      maxLines: 2,
                                      overflow: TextOverflow.ellipsis,
                                      style: theme.textTheme.bodySmall?.copyWith(color: AppColors.muted, height: 1.25),
                                    ),
                                  ],
                                ],
                              ),
                            ),
                            if (widget.onTap != null) const Icon(Icons.chevron_right, color: AppColors.muted),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

void celebrate() {
  final overlay = navigatorKey.currentState?.overlay;
  if (overlay == null) return;

  late final OverlayEntry entry;
  entry = OverlayEntry(builder: (_) => _Confetti(onDone: () => entry.remove()));
  overlay.insert(entry, below: _current);
}

class _Confetti extends StatefulWidget {
  const _Confetti({required this.onDone});

  final VoidCallback onDone;

  @override
  State<_Confetti> createState() => _ConfettiState();
}

class _ConfettiState extends State<_Confetti> with SingleTickerProviderStateMixin {
  late final AnimationController _controller =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 2200))
        ..addStatusListener((status) {
          if (status == AnimationStatus.completed) widget.onDone();
        })
        ..forward();

  final _pieces = List.generate(80, (i) => _Piece(Random(i * 7919 + 17)));

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final barCentre = MediaQuery.paddingOf(context).bottom + 12 + 32;

    return IgnorePointer(
      child: RepaintBoundary(
        child: AnimatedBuilder(
          animation: _controller,
          builder: (_, _) => CustomPaint(
            size: Size.infinite,
            painter: _ConfettiPainter(_pieces, _controller.value, barCentre),
          ),
        ),
      ),
    );
  }
}

class _Piece {
  _Piece(Random random)
      : left = random.nextBool(),
        delay = random.nextDouble() * 0.12,
        angle = -pi / 2 + random.nextDouble() * pi * 0.3,
        speed = 0.55 + random.nextDouble() * 0.5,
        spin = (random.nextDouble() - 0.5) * 8,
        sway = 4 + random.nextDouble() * 8,
        size = 6 + random.nextDouble() * 4,
        round = random.nextDouble() < 0.35,
        color = _colors[random.nextInt(_colors.length)];

  static const _colors = [
    AppColors.lime,
    AppColors.forestLight,
    Color(0xFFFFD166),
    Color(0xFFFF7B72),
    Color(0xFF5AC8FA),
    Colors.white,
  ];

  final bool left;
  final double delay;

  final double angle;
  final double speed;
  final double spin;

  final double sway;
  final double size;
  final bool round;
  final Color color;
}

class _ConfettiPainter extends CustomPainter {
  _ConfettiPainter(this.pieces, this.t, this.barCentre);

  final List<_Piece> pieces;

  final double t;

  final double barCentre;

  @override
  void paint(Canvas canvas, Size size) {
    final paint = Paint();
    final baseline = size.height - barCentre;

    for (final piece in pieces) {
      final tt = ((t - piece.delay) / (1 - piece.delay)).clamp(0.0, 1.0);
      if (tt == 0) continue;

      final reach = piece.speed * size.height * Curves.easeOutCubic.transform(tt);
      final fall = 0.75 * size.height * tt * tt;
      final dx = cos(piece.angle) * reach + sin(tt * 2.5 * pi) * piece.sway;
      final x = piece.left ? 40 + dx : size.width - 40 - dx;
      final y = baseline + sin(piece.angle) * reach + fall;
      if (y > size.height + 20) continue;

      final fade = tt < 0.7 ? 1.0 : Curves.easeOut.transform(1 - (tt - 0.7) / 0.3);
      paint.color = piece.color.withValues(alpha: fade);

      final tumble = 0.35 + 0.65 * (0.5 + 0.5 * sin(piece.spin * 2 * tt + piece.delay * 40));

      canvas
        ..save()
        ..translate(x, y)
        ..rotate(piece.spin * tt);
      if (piece.round) {
        canvas.drawOval(Rect.fromCenter(center: Offset.zero, width: piece.size, height: piece.size * tumble), paint);
      } else {
        canvas.drawRRect(
          RRect.fromRectAndRadius(Rect.fromCenter(center: Offset.zero, width: piece.size * 1.6, height: piece.size * 0.6 * tumble), const Radius.circular(1.5)),
          paint,
        );
      }
      canvas.restore();
    }
  }

  @override
  bool shouldRepaint(_ConfettiPainter old) => old.t != t;
}
