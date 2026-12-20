import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:maplibre_gl/maplibre_gl.dart' show AttributionButtonPosition, CameraPosition, CameraUpdate, LatLng, MapLibreMap, MapLibreMapController;

import '../core/api_exception.dart';
import '../core/l10n.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../models/branch.dart';
import '../state/providers.dart';
import 'shop_finder_screen.dart';

/// The owner puts a branch on the shop map: the green pin stays in the middle and the map moves under it,
/// so it lands exactly on the door. "I'm at the shop" jumps to the phone's GPS.
class BranchLocationScreen extends ConsumerStatefulWidget {
  const BranchLocationScreen({super.key, required this.branch});

  final Branch branch;

  @override
  ConsumerState<BranchLocationScreen> createState() => _BranchLocationScreenState();
}

class _BranchLocationScreenState extends ConsumerState<BranchLocationScreen> {
  static const _dhaka = LatLng(23.8103, 90.4125);

  late final Future<String> _style = loadShopMapStyle();
  late final Future<Uint8List> _pin = shopPinImage();
  MapLibreMapController? _map;
  bool _moving = false;
  bool _locating = false;
  bool _saving = false;

  LatLng get _start => widget.branch.hasLocation ? LatLng(widget.branch.latitude!, widget.branch.longitude!) : _dhaka;

  @override
  void dispose() {
    _map?.removeListener(_onCamera);
    super.dispose();
  }

  void _onCamera() {
    final moving = _map?.isCameraMoving ?? false;
    if (moving != _moving && mounted) setState(() => _moving = moving);
  }

  Future<void> _toMe() async {
    final l10n = context.l10n;
    setState(() => _locating = true);
    try {
      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied || permission == LocationPermission.deniedForever) {
        showToast(title: l10n.locationBlocked, icon: Icons.location_off_outlined);
        return;
      }
      final position = await Geolocator.getCurrentPosition(
        locationSettings: const LocationSettings(accuracy: LocationAccuracy.best, timeLimit: Duration(seconds: 20)),
      );
      await _map?.animateCamera(CameraUpdate.newLatLngZoom(LatLng(position.latitude, position.longitude), 18), duration: const Duration(milliseconds: 900));
    } catch (_) {
      showToast(title: l10n.locationBlocked, icon: Icons.location_off_outlined);
    } finally {
      if (mounted) setState(() => _locating = false);
    }
  }

  Future<void> _save() async {
    final target = _map?.cameraPosition?.target;
    if (target == null) return;

    final l10n = context.l10n;
    final navigator = Navigator.of(context);
    final messenger = ScaffoldMessenger.of(context);
    setState(() => _saving = true);
    try {
      await ref.read(branchServiceProvider).setLocation(widget.branch.branchId, latitude: target.latitude, longitude: target.longitude);
      ref.invalidate(branchesProvider);
      // The owner's own shop map reads the session's branches - refresh it so the new pin shows at once.
      ref.read(authControllerProvider.notifier).reloadSession();
      HapticFeedback.mediumImpact();
      showToast(title: l10n.locationSaved, icon: Icons.where_to_vote_outlined);
      navigator.pop();
    } catch (error) {
      if (!mounted) return;
      messenger.showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _saving = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;

    return Scaffold(
      appBar: AppBar(title: Text(context.pick(widget.branch.name, widget.branch.nameBn))),
      body: Stack(
        children: [
          Positioned.fill(
            child: FutureBuilder<String>(
              future: _style,
              builder: (context, style) => !style.hasData
                  ? const ColoredBox(color: AppColors.ground)
                  : MapLibreMap(
                      styleString: style.data!,
                      initialCameraPosition: CameraPosition(target: _start, zoom: widget.branch.hasLocation ? 17 : 12),
                      onMapCreated: (controller) {
                        _map = controller;
                        controller.addListener(_onCamera);
                      },
                      trackCameraPosition: true,
                      compassEnabled: false,
                      attributionButtonPosition: AttributionButtonPosition.bottomLeft,
                    ),
            ),
          ),
          // The pin never moves; its tip marks the middle of the map. It lifts while the map slides.
          IgnorePointer(
            child: Center(
              child: FutureBuilder<Uint8List>(
                future: _pin,
                builder: (context, pin) => AnimatedSlide(
                  duration: const Duration(milliseconds: 180),
                  curve: Curves.easeOut,
                  // The tip sits 150/168 down the picture: 0.39 of the height up puts it on the centre.
                  offset: Offset(0, _moving ? -0.52 : -0.39),
                  child: SizedBox(
                    width: 50,
                    height: 64,
                    child: pin.hasData ? Image.memory(pin.data!, gaplessPlayback: true) : const Icon(Icons.location_on, color: AppColors.forest, size: 50),
                  ),
                ),
              ),
            ),
          ),
          Positioned(
            left: 16,
            right: 16,
            top: 12,
            child: Material(
              color: Colors.white,
              elevation: 3,
              shadowColor: Colors.black26,
              borderRadius: BorderRadius.circular(14),
              child: Padding(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 10),
                child: Row(
                  children: [
                    const Icon(Icons.pan_tool_alt_outlined, size: 18, color: AppColors.forestLight),
                    const SizedBox(width: 8),
                    Expanded(child: Text(l10n.moveMapHint, style: const TextStyle(fontSize: 13, color: AppColors.ink))),
                  ],
                ),
              ),
            ),
          ),
          Positioned(
            left: 16,
            right: 16,
            bottom: 16,
            child: SafeArea(
              top: false,
              child: Row(
                children: [
                  Expanded(
                    child: SizedBox(
                      height: 46,
                      child: OutlinedButton.icon(
                        onPressed: _locating ? null : _toMe,
                        style: OutlinedButton.styleFrom(
                          backgroundColor: Colors.white,
                          foregroundColor: AppColors.forest,
                          side: const BorderSide(color: AppColors.line),
                          shape: const StadiumBorder(),
                        ),
                        icon: _locating
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2))
                            : const Icon(Icons.my_location, size: 18),
                        label: Text(l10n.imAtTheShop, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700)),
                      ),
                    ),
                  ),
                  const SizedBox(width: 10),
                  Expanded(
                    child: SizedBox(
                      height: 46,
                      child: FilledButton.icon(
                        onPressed: _saving ? null : _save,
                        style: FilledButton.styleFrom(backgroundColor: AppColors.forest, shape: const StadiumBorder()),
                        icon: _saving
                            ? const SizedBox(width: 16, height: 16, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                            : const Icon(Icons.check, size: 18),
                        label: Text(l10n.saveLocation, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700)),
                      ),
                    ),
                  ),
                ],
              ),
            ),
          ),
        ],
      ),
    );
  }
}
