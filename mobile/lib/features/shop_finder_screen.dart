import 'dart:async';
import 'dart:convert';
import 'dart:math' as math;
import 'dart:ui' as ui;

import 'package:dio/dio.dart';
import 'package:flutter/foundation.dart' show kIsWeb;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:geolocator/geolocator.dart';
import 'package:maplibre_gl/maplibre_gl.dart'
    show
        Annotation,
        AttributionButtonPosition,
        CameraPosition,
        CameraUpdate,
        CircleLayerProperties,
        GeojsonSourceProperties,
        LatLng,
        LatLngBounds,
        MapLibreJsSource,
        MapLibreMap,
        MapLibreMapController,
        SymbolLayerProperties;
import 'package:url_launcher/url_launcher.dart';

import '../core/api_exception.dart';
import '../core/brand_mark.dart';
import '../core/keys.dart';
import '../core/l10n.dart';
import '../core/layout.dart';
import '../core/theme.dart';
import '../core/toast.dart';
import '../models/session.dart';
import '../state/providers.dart';

/// Opens the shop map from anywhere - the header lives outside the navigator on the website.
void openShopFinder() => navigatorKey.currentState?.push(MaterialPageRoute(builder: (_) => const ShopFinderScreen()));

/// The shop map's own style and pin, shared with the owner's location picker.
Future<String> loadShopMapStyle() => _ShopFinderScreenState._loadStyle();

Future<Uint8List> shopPinImage() => _ShopFinderScreenState._pinImage();

bool _warmedUp = false;

/// Gets the map ready before anyone opens it: the engine loaded and its helpers kept running (so a
/// second open does not start from nothing), the style fetched, the pin pictures drawn. Run once,
/// a few seconds after the shop is on screen, so it never slows the shop's own first paint.
void warmUpShopMap() {
  if (_warmedUp) return;
  _warmedUp = true;
  Future<void>.delayed(const Duration(seconds: 4), () async {
    try {
      _ShopFinderScreenState._useOwnMapEngine();
      await Future.wait<Object?>([
        MapLibreMap.preWarm(),
        loadShopMapStyle(),
        _ShopFinderScreenState._pinImage(),
        _ShopFinderScreenState._personImage(),
      ]);
    } catch (_) {
      // Only a head start: the map screen does all of this itself when it opens.
    }
  });
}

/// The live pin in the header: two lime ripples and a pin that hops, so it asks to be tapped.
class ShopFinderButton extends StatefulWidget {
  const ShopFinderButton({super.key, this.size = 36, this.calm = false});

  /// The circle's width; the ripples and the pin scale with it.
  final double size;

  /// On a tablet the header is wide and quiet: no ripples or hop, only the slow live dot,
  /// so the pin does not pull the eye away from the shop.
  final bool calm;

  @override
  State<ShopFinderButton> createState() => _ShopFinderButtonState();
}

class _ShopFinderButtonState extends State<ShopFinderButton> with SingleTickerProviderStateMixin {
  late final AnimationController _pulse = AnimationController(vsync: this, duration: const Duration(milliseconds: 2200));

  @override
  void initState() {
    super.initState();
    warmUpShopMap();
  }

  /// Runs only while motion is allowed: with "reduce motion" on it stops outright, not just paints still.
  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.of(context).disableAnimations) {
      _pulse.stop();
    } else if (!_pulse.isAnimating) {
      _pulse.repeat();
    }
  }

  @override
  void dispose() {
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final still = MediaQuery.of(context).disableAnimations;
    final quiet = still || widget.calm;

    return Semantics(
      button: true,
      label: context.l10n.findShops,
      child: InkResponse(
        onTap: () {
          HapticFeedback.selectionClick();
          openShopFinder();
        },
        radius: widget.size * 0.7,
        child: SizedBox(
          width: widget.size + 4,
          height: widget.size + 4,
          child: AnimatedBuilder(
            animation: _pulse,
            builder: (context, _) {
              final t = still ? 0.0 : _pulse.value;
              // The pin hops twice per beat, then rests while the rings spread.
              final hop = !quiet && t < 0.3 ? math.sin(t / 0.3 * math.pi).abs() * widget.size / 12 : 0.0;

              return Stack(
                alignment: Alignment.center,
                clipBehavior: Clip.none,
                children: [
                  if (!quiet)
                    for (final shift in const [0.0, 0.5]) _Ring(progress: (t + shift) % 1, base: widget.size),
                  Container(
                    width: widget.size,
                    height: widget.size,
                    decoration: BoxDecoration(
                      shape: BoxShape.circle,
                      color: Colors.white.withValues(alpha: 0.14),
                      border: Border.all(color: AppColors.lime, width: 1.5),
                    ),
                    child: Transform.translate(
                      offset: Offset(0, -hop),
                      child: Icon(Icons.location_on, color: AppColors.lime, size: widget.size * 0.56),
                    ),
                  ),
                  // The "live" dot.
                  Positioned(
                    right: 1,
                    top: 1,
                    child: Opacity(
                      opacity: still ? 1 : 0.45 + 0.55 * (0.5 + 0.5 * math.cos(t * 4 * math.pi)),
                      child: Container(
                        width: widget.size / 4,
                        height: widget.size / 4,
                        decoration: BoxDecoration(
                          shape: BoxShape.circle,
                          color: AppColors.lime,
                          border: Border.all(color: AppColors.forest, width: 1.5),
                        ),
                      ),
                    ),
                  ),
                ],
              );
            },
          ),
        ),
      ),
    );
  }
}

/// A small lime dot that slowly breathes - "this is live" - for the branch pill on the website.
class LiveDot extends StatefulWidget {
  const LiveDot({super.key, this.size = 7});

  final double size;

  @override
  State<LiveDot> createState() => _LiveDotState();
}

class _LiveDotState extends State<LiveDot> with SingleTickerProviderStateMixin {
  late final AnimationController _breath = AnimationController(vsync: this, duration: const Duration(milliseconds: 1600));

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    if (MediaQuery.of(context).disableAnimations) {
      _breath.stop();
    } else if (!_breath.isAnimating) {
      _breath.repeat(reverse: true);
    }
  }

  @override
  void dispose() {
    _breath.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final dot = Container(
      width: widget.size,
      height: widget.size,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: AppColors.lime,
        border: Border.all(color: AppColors.forest, width: 1.2),
      ),
    );
    if (MediaQuery.of(context).disableAnimations) return dot;
    return FadeTransition(opacity: Tween(begin: 0.35, end: 1.0).animate(_breath), child: dot);
  }
}

class _Ring extends StatelessWidget {
  const _Ring({required this.progress, required this.base});

  final double progress;
  final double base;

  @override
  Widget build(BuildContext context) {
    final size = base * (1 + 0.6 * progress);
    return IgnorePointer(
      child: OverflowBox(
        maxWidth: base * 1.8,
        maxHeight: base * 1.8,
        child: Container(
          width: size,
          height: size,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            border: Border.all(color: AppColors.lime.withValues(alpha: (1 - progress) * 0.7), width: 2),
          ),
        ),
      ),
    );
  }
}

/// Every shop on a map, nearest first. Free all the way: MapLibre draws OpenFreeMap's vector tiles,
/// the phone's own GPS finds the customer, and "Directions" hands over to the maps app.
class ShopFinderScreen extends ConsumerStatefulWidget {
  const ShopFinderScreen({super.key});

  @override
  ConsumerState<ShopFinderScreen> createState() => _ShopFinderScreenState();
}

class _ShopFinderScreenState extends ConsumerState<ShopFinderScreen> with SingleTickerProviderStateMixin {
  static const _styleUrl = 'https://tiles.openfreemap.org/styles/positron';
  static const _dhaka = LatLng(23.8103, 90.4125);
  static const _me = '#1A73E8';
  static String? _styleJson;

  late final Future<String> _style = _loadStyle();
  MapLibreMapController? _map;
  bool _styleReady = false;
  LatLng? _here;
  double _accuracy = 0;
  StreamSubscription<Position>? _follow;
  bool _locating = false;
  int? _selectedId;
  int? _switchingId;
  final _cardKeys = <int, GlobalKey>{};

  /// Drives the green ripples under the pins; [_camera] ticks whenever the map moves, so they follow it.
  /// Started only once the map has loaded and settled, so it never competes with the map starting up.
  late final AnimationController _ripple = AnimationController(vsync: this, duration: const Duration(milliseconds: 2700));
  final _camera = ValueNotifier<int>(0);

  /// The map is built only once the page has finished sliding in: built mid-slide, Safari can give it the
  /// wrong size (or none) and it stays blank until something makes it measure again.
  bool _routeSettled = false;
  Animation<double>? _routeAnimation;

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    final animation = ModalRoute.of(context)?.animation;
    if (animation == _routeAnimation) return;
    _routeAnimation?.removeStatusListener(_onRouteStatus);
    _routeAnimation = animation;
    if (animation == null || animation.status == AnimationStatus.completed) {
      _routeSettled = true;
    } else {
      animation.addStatusListener(_onRouteStatus);
    }
  }

  void _onRouteStatus(AnimationStatus status) {
    if (status == AnimationStatus.completed && mounted && !_routeSettled) setState(() => _routeSettled = true);
  }

  @override
  void initState() {
    super.initState();
    _locateQuietly();
  }

  @override
  void dispose() {
    _follow?.cancel();
    _ripple.dispose();
    _map?.removeListener(_onCamera);
    _camera.dispose();
    _routeAnimation?.removeStatusListener(_onRouteStatus);
    _map?.onFeatureTapped.remove(_onFeatureTap);
    super.dispose();
  }

  List<BranchOption> get _branches => ref.read(storefrontProvider)?.branches ?? const [];

  int get _activeId => ref.read(storefrontProvider)?.activeBranchId ?? 0;

  double? _distanceKm(BranchOption b) {
    final here = _here;
    if (here == null || !b.hasLocation) return null;
    return Geolocator.distanceBetween(here.latitude, here.longitude, b.latitude!, b.longitude!) / 1000;
  }

  /// Nearest first once we know where the customer is; otherwise the current shop first.
  List<BranchOption> _ordered(List<BranchOption> all, int activeId) {
    final list = [...all];
    list.sort((a, b) {
      final da = _distanceKm(a);
      final db = _distanceKm(b);
      if (da != null && db != null) return da.compareTo(db);
      if (da != null) return -1;
      if (db != null) return 1;
      if (a.branchId == activeId) return -1;
      if (b.branchId == activeId) return 1;
      return a.name.compareTo(b.name);
    });
    return list;
  }

  // ---- location ----

  /// Uses the location only if the customer already allowed it - never a prompt on arrival.
  Future<void> _locateQuietly() async {
    try {
      final permission = await Geolocator.checkPermission();
      if (permission != LocationPermission.always && permission != LocationPermission.whileInUse) return;
      final position = await Geolocator.getCurrentPosition(locationSettings: _precise);
      if (!mounted) return;
      await _applyFix(position);
      await _fitAll();
      _startFollowing();
    } catch (_) {
      // Quiet by design: the map works without the customer's location.
    }
  }

  Future<void> _nearMe() async {
    final l10n = context.l10n;
    setState(() => _locating = true);
    try {
      var permission = await Geolocator.checkPermission();
      if (permission == LocationPermission.denied) permission = await Geolocator.requestPermission();
      if (permission == LocationPermission.denied || permission == LocationPermission.deniedForever) {
        showToast(title: l10n.locationBlocked, icon: Icons.location_off_outlined);
        return;
      }

      // Already following the customer: use that fix at once instead of waiting for a fresh one.
      if (_here == null) {
        final position = await Geolocator.getCurrentPosition(locationSettings: _precise);
        if (!mounted) return;
        await _applyFix(position);
      }
      _startFollowing();

      final nearest = _ordered(_branches, _activeId).where((b) => b.hasLocation).firstOrNull;
      if (nearest == null) {
        await _map?.animateCamera(CameraUpdate.newLatLngZoom(_here!, 14), duration: const Duration(milliseconds: 900));
        return;
      }
      _select(nearest.branchId, reveal: true);
      await _fitPoints([_here!, LatLng(nearest.latitude!, nearest.longitude!)]);
    } catch (_) {
      showToast(title: l10n.locationBlocked, icon: Icons.location_off_outlined);
    } finally {
      if (mounted) setState(() => _locating = false);
    }
  }

  /// The phone's best fix (GPS, not the rough network guess), given up to 20 seconds to settle.
  static const _precise = LocationSettings(accuracy: LocationAccuracy.best, timeLimit: Duration(seconds: 20));

  Future<void> _applyFix(Position position) async {
    setState(() {
      _here = LatLng(position.latitude, position.longitude);
      _accuracy = position.accuracy;
    });
    await _drawHere();
  }

  /// Keeps the blue dot on the customer as they walk, and sharpens it as the GPS settles.
  void _startFollowing() {
    _follow ??= Geolocator.getPositionStream(
      locationSettings: const LocationSettings(accuracy: LocationAccuracy.best, distanceFilter: 3),
    ).listen((position) {
      if (mounted) _applyFix(position);
    }, onError: (_) {});
  }

  // ---- map ----

  /// The clean Positron map in standard colours - green parks, blue water, white streets with amber main
  /// roads - and street names in English only (the map's text engine breaks Bengali conjuncts; our own
  /// cards stay bilingual). No place icons: the shops are the only thing on it that asks for attention.
  static Future<String> _loadStyle() async {
    _useOwnMapEngine();
    final cached = _styleJson;
    if (cached != null) return cached;
    try {
      final response = await Dio().get<Map<String, dynamic>>(_styleUrl);
      final style = response.data!;
      const colours = {
        'background': '#F4F3EF',
        'landuse_residential': '#EFEDE8',
        'park': '#CDE8C1',
        'landcover_wood': '#C2DFB2',
        'water': '#A9D3EE',
        'building': '#E4E1DB',
        'highway_minor': '#FFFFFF',
        'highway_major_casing': '#D8D4CC',
        'highway_major_inner': '#FFFFFF',
        'highway_motorway_casing': '#E3B45C',
        'highway_motorway_inner': '#FBD88B',
        'highway_motorway_bridge_casing': '#E3B45C',
        'highway_motorway_bridge_inner': '#FBD88B',
      };
      const paintKey = {'background': 'background-color', 'fill': 'fill-color', 'line': 'line-color'};
      for (final layer in (style['layers'] as List).cast<Map<String, dynamic>>()) {
        final layout = layer['layout'] as Map<String, dynamic>?;
        final label = layout?['text-field'];
        if (label != null && jsonEncode(label).contains('name:nonlatin')) {
          layout!['text-field'] = [
            'coalesce',
            ['get', 'name:latin'],
            ['get', 'name_en'],
            ['get', 'name'],
          ];
        }
        final colour = colours[layer['id']];
        final key = paintKey[layer['type']];
        if (colour != null && key != null) (layer['paint'] ??= <String, dynamic>{})[key] = colour;
      }
      return _styleJson = jsonEncode(style);
    } catch (_) {
      return _styleUrl;
    }
  }

  /// On the website the map engine (MapLibre GL JS) comes from our own server - web/maplibre, the build
  /// this plugin is tested against - not a public CDN, which can be slow or down and leave the map blank.
  static void _useOwnMapEngine() {
    if (!kIsWeb || MapLibreMap.webLibrarySource != null) return;
    final root = Uri.base.origin;
    MapLibreMap.webLibrarySource = MapLibreJsSource.urls(
      scriptUrl: '$root/maplibre/maplibre-gl.mjs',
      styleUrl: '$root/maplibre/maplibre-gl.css',
    );
  }

  /// The map pin, drawn once at 3x: a drop in the app's green with a white rim, the shop's picture
  /// in a white window ringed in lime (the brand mark's rim), and a soft shadow where it meets the ground.
  static Future<Uint8List>? _pinCache;
  static Future<Uint8List> _pinImage() => _pinCache ??= _drawPin();

  static Future<Uint8List> _drawPin() async {
    const w = 132.0, h = 168.0, cx = w / 2, cy = 60.0, r = 54.0, tip = 150.0;
    final recorder = ui.PictureRecorder();
    final canvas = Canvas(recorder);

    canvas.drawOval(
      Rect.fromCenter(center: const Offset(cx, tip + 4), width: 46, height: 14),
      Paint()
        ..color = Colors.black.withValues(alpha: 0.28)
        ..maskFilter = const MaskFilter.blur(BlurStyle.normal, 4),
    );

    Path drop(double inset) {
      final radius = r - inset;
      // The two sides leave the circle where a line from the tip touches it.
      final d = tip - inset * 1.4 - cy;
      final angle = math.acos(radius / d);
      final left = Offset(cx - radius * math.sin(angle), cy + radius * math.cos(angle));
      final right = Offset(cx + radius * math.sin(angle), cy + radius * math.cos(angle));
      return Path()
        ..moveTo(cx, tip - inset * 1.4)
        ..lineTo(left.dx, left.dy)
        ..arcToPoint(right, radius: Radius.circular(radius), largeArc: true)
        ..close();
    }

    canvas.drawPath(drop(0), Paint()..color = Colors.white);
    canvas.drawPath(
      drop(6),
      Paint()
        ..shader = ui.Gradient.linear(const Offset(cx, 0), const Offset(cx, tip), const [AppColors.forestLight, AppColors.forest]),
    );
    canvas.drawCircle(const Offset(cx, cy), 40, Paint()..color = AppColors.lime);
    canvas.drawCircle(const Offset(cx, cy), 36, Paint()..color = Colors.white);

    final bytes = await rootBundle.load('assets/brand/dokan-logo.png');
    final codec = await ui.instantiateImageCodec(bytes.buffer.asUint8List(), targetWidth: 128);
    final picture = (await codec.getNextFrame()).image;
    canvas.save();
    canvas.clipPath(Path()..addOval(Rect.fromCircle(center: const Offset(cx, cy), radius: 33)));
    paintImage(canvas: canvas, rect: Rect.fromCircle(center: const Offset(cx, cy), radius: 33), image: picture, fit: BoxFit.cover);
    canvas.restore();

    final image = await recorder.endRecording().toImage(w.toInt(), h.toInt());
    final png = await image.toByteData(format: ui.ImageByteFormat.png);
    return png!.buffer.asUint8List();
  }

  String get _shopName => ref.read(storefrontProvider)?.name ?? '';

  /// "You are here": a person on a Google-blue disc with a white rim and a soft shadow, drawn at 3x.
  static Future<Uint8List>? _personCache;
  static Future<Uint8List> _personImage() => _personCache ??= _drawPerson();

  static Future<Uint8List> _drawPerson() async {
    const size = 96.0, c = size / 2;
    final recorder = ui.PictureRecorder();
    final canvas = Canvas(recorder);

    canvas.drawCircle(
      const Offset(c, c + 3),
      38,
      Paint()
        ..color = Colors.black.withValues(alpha: 0.30)
        ..maskFilter = const MaskFilter.blur(BlurStyle.normal, 5),
    );
    canvas.drawCircle(const Offset(c, c), 38, Paint()..color = Colors.white);
    canvas.drawCircle(const Offset(c, c), 31, Paint()..color = const Color(0xFF1A73E8));

    const person = Icons.person_rounded;
    final glyph = TextPainter(
      text: TextSpan(
        text: String.fromCharCode(person.codePoint),
        style: TextStyle(fontFamily: person.fontFamily, package: person.fontPackage, fontSize: 46, color: Colors.white),
      ),
      textDirection: TextDirection.ltr,
    )..layout();
    glyph.paint(canvas, Offset(c - glyph.width / 2, c - glyph.height / 2));

    final image = await recorder.endRecording().toImage(size.toInt(), size.toInt());
    final png = await image.toByteData(format: ui.ImageByteFormat.png);
    return png!.buffer.asUint8List();
  }

  static String _hex(Color c) => '#${(c.toARGB32() & 0xFFFFFF).toRadixString(16).padLeft(6, '0')}';

  Map<String, dynamic> _shopsData() => {
    'type': 'FeatureCollection',
    'features': [
      for (final b in _branches)
        if (b.hasLocation)
          {
            'type': 'Feature',
            'id': b.branchId,
            // Map labels stay in English: the free map fonts carry no Bengali letters.
            'properties': {
              'shop': _shopName,
              'branch': b.name,
              'selected': b.branchId == _selectedId,
              'current': b.branchId == _activeId,
            },
            'geometry': {
              'type': 'Point',
              'coordinates': [b.longitude, b.latitude],
            },
          },
    ],
  };

  Map<String, dynamic> _hereData() => {
    'type': 'FeatureCollection',
    'features': [
      if (_here != null)
        {
          'type': 'Feature',
          'properties': <String, dynamic>{},
          'geometry': {
            'type': 'Point',
            'coordinates': [_here!.longitude, _here!.latitude],
          },
        },
    ],
  };

  Future<void> _onStyleLoaded() async {
    final map = _map;
    if (map == null) return;
    // Safari can create the map before its box has its final size (the page is still sliding in):
    // measure again now, so it never stays small or blank.
    if (kIsWeb) map.forceResizeWebMap();

    final forest = _hex(AppColors.forest);
    final lime = _hex(AppColors.lime);
    const isCluster = ['has', 'point_count'];
    const isShop = [
      '!',
      ['has', 'point_count'],
    ];

    await map.addSource('shops', GeojsonSourceProperties(data: _shopsData(), cluster: true, clusterRadius: 48, clusterMaxZoom: 14));
    await map.addCircleLayer(
      'shops',
      'shop-clusters',
      CircleLayerProperties(
        circleColor: forest,
        circleRadius: [
          'step',
          ['get', 'point_count'],
          18,
          10,
          22,
          50,
          28,
        ],
        circleStrokeWidth: 3,
        circleStrokeColor: lime,
      ),
      filter: isCluster,
    );
    await map.addSymbolLayer(
      'shops',
      'shop-cluster-count',
      SymbolLayerProperties(
        textField: ['get', 'point_count_abbreviated'],
        textFont: ['Noto Sans Bold'],
        textSize: 13,
        textColor: '#FFFFFF',
        textAllowOverlap: true,
      ),
      filter: isCluster,
    );
    // Pins in the app's green carrying the shop's picture; the chosen one grows and sits on top.
    await map.addImage('shop-pin', await _pinImage());
    await map.addSymbolLayer(
      'shops',
      'shop-pins',
      SymbolLayerProperties(
        iconImage: 'shop-pin',
        iconAnchor: 'bottom',
        // The picture ends 18px below the tip (the ground shadow): drop it by that so the tip is the spot.
        iconOffset: [0, 18],
        iconSize: ['case', ['get', 'selected'], 0.5, 0.38],
        iconAllowOverlap: true,
        symbolSortKey: ['case', ['get', 'selected'], 2, ['get', 'current'], 1, 0],
        // Above the pin, centred over it: the shop name bold, the branch under it in grey. Nothing below
        // the pin, so the street it points at stays clear.
        textField: [
          'format',
          ['get', 'shop'],
          {'text-font': ['literal', ['Noto Sans Bold']]},
          '\n',
          <String, dynamic>{},
          ['get', 'branch'],
          {'font-scale': 0.9, 'text-font': ['literal', ['Noto Sans Regular']], 'text-color': '#33413A'},
        ],
        textFont: ['Noto Sans Bold'],
        textSize: 13,
        textLineHeight: 1.2,
        textColor: _hex(AppColors.ink),
        textHaloColor: '#FFFFFF',
        // A wide, solid white outline keeps both lines readable over amber main roads and parks.
        textHaloWidth: 2.6,
        textHaloBlur: 0.3,
        textAnchor: 'bottom',
        textJustify: 'center',
        textMaxWidth: 12,
        // In ems of 13px up from the pin's tip to just over its head; the chosen pin is taller.
        textOffset: [
          'case',
          ['get', 'selected'],
          ['literal', [0, -5.3]],
          ['literal', [0, -4.2]],
        ],
        textOptional: true,
      ),
      filter: isShop,
    );

    await map.addSource('here', GeojsonSourceProperties(data: _hereData()));
    // A soft light-blue glow that is always there, like Google's blue dot, with the true-to-scale
    // accuracy circle on top of it.
    await map.addCircleLayer(
      'here',
      'here-glow',
      const CircleLayerProperties(circleColor: _me, circleOpacity: 0.18, circleRadius: 24, circleBlur: 0.35),
      enableInteraction: false,
    );
    await map.addCircleLayer(
      'here',
      'here-halo',
      _accuracyHalo(),
      enableInteraction: false,
    );
    await map.addImage('me-person', await _personImage());
    await map.addSymbolLayer(
      'here',
      'here-dot',
      const SymbolLayerProperties(iconImage: 'me-person', iconSize: 0.36, iconAllowOverlap: true, iconIgnorePlacement: true),
      enableInteraction: false,
    );

    _styleReady = true;
    await _fitAll();
    if (mounted && !kIsWeb) _ripple.repeat();
  }

  /// The light-blue circle around the person: the GPS's own accuracy in metres, drawn true to scale
  /// at every zoom (a metre is 0.0373 x cos(latitude) pixels wide at zoom 22).
  CircleLayerProperties _accuracyHalo() {
    final here = _here;
    final metres = math.max(_accuracy, 5.0);
    final atZoom22 = here == null ? 0.0 : metres / (0.0373 * math.cos(here.latitude * math.pi / 180));
    return CircleLayerProperties(
      circleColor: _me,
      circleOpacity: 0.14,
      circleStrokeColor: _me,
      circleStrokeWidth: 1,
      circleStrokeOpacity: 0.35,
      circlePitchAlignment: 'map',
      circleRadius: ['interpolate', ['exponential', 2], ['zoom'], 0, 0, 22, atZoom22],
    );
  }

  Future<void> _drawShops() async {
    if (_styleReady) await _map?.setGeoJsonSource('shops', _shopsData());
  }

  Future<void> _drawHere() async {
    if (!_styleReady) return;
    await _map?.setGeoJsonSource('here', _hereData());
    await _map?.setLayerProperties('here-halo', _accuracyHalo());
  }

  EdgeInsets _mapPadding() {
    final size = MediaQuery.sizeOf(context);
    // Labels sit centred above the pins: keep room on both sides and above for them to show in full.
    if (isWide(context)) return const EdgeInsets.fromLTRB(140, 170, 140, 80);
    return EdgeInsets.fromLTRB(100, 190, 100, size.height * 0.42 + 32);
  }

  Future<void> _fitAll() async {
    final points = [
      for (final b in _branches)
        if (b.hasLocation) LatLng(b.latitude!, b.longitude!),
      ?_here,
    ];
    await _fitPoints(points);
  }

  Future<void> _fitPoints(List<LatLng> points) async {
    final map = _map;
    if (map == null || !_styleReady) return;
    const pace = Duration(milliseconds: 900);

    if (points.isEmpty) {
      await map.animateCamera(CameraUpdate.newLatLngZoom(_dhaka, 11), duration: pace);
      return;
    }
    if (points.length == 1) {
      await map.animateCamera(CameraUpdate.newLatLngZoom(points.first, 15), duration: pace);
      return;
    }

    final lats = points.map((p) => p.latitude);
    final lngs = points.map((p) => p.longitude);
    final pad = _mapPadding();
    await map.animateCamera(
      CameraUpdate.newLatLngBounds(
        LatLngBounds(southwest: LatLng(lats.reduce(math.min), lngs.reduce(math.min)), northeast: LatLng(lats.reduce(math.max), lngs.reduce(math.max))),
        left: pad.left,
        top: pad.top,
        right: pad.right,
        bottom: pad.bottom,
      ),
      duration: pace,
    );
  }

  void _onFeatureTap(math.Point<double> point, LatLng at, String id, String layerId, Annotation? annotation) {
    final map = _map;
    if (map == null) return;

    if (layerId == 'shop-clusters' || layerId == 'shop-cluster-count') {
      final zoom = (map.cameraPosition?.zoom ?? 12) + 2;
      map.animateCamera(CameraUpdate.newLatLngZoom(at, zoom), duration: const Duration(milliseconds: 600));
      return;
    }

    if (layerId == 'shop-pins' || layerId == 'shop-labels') {
      final branchId = int.tryParse(id) ?? double.tryParse(id)?.toInt();
      if (branchId != null) _select(branchId, fly: true, reveal: true);
    }
  }

  void _select(int branchId, {bool fly = false, bool reveal = false}) {
    HapticFeedback.selectionClick();
    setState(() => _selectedId = branchId);
    _drawShops();

    final branch = _branches.where((b) => b.branchId == branchId).firstOrNull;
    if (fly && branch != null && branch.hasLocation) {
      final zoom = math.max(_map?.cameraPosition?.zoom ?? 15, 15).toDouble();
      _map?.animateCamera(CameraUpdate.newLatLngZoom(LatLng(branch.latitude!, branch.longitude!), zoom), duration: const Duration(milliseconds: 700));
    }

    if (reveal) {
      WidgetsBinding.instance.addPostFrameCallback((_) {
        final card = _cardKeys[branchId]?.currentContext;
        if (card != null) Scrollable.ensureVisible(card, duration: const Duration(milliseconds: 350), curve: Curves.easeOutCubic, alignment: 0.05);
      });
    }
  }

  // ---- ripples ----

  void _onCamera() => _camera.value++;

  /// Where a place is on screen right now, from the camera alone (MapLibre's world is 512 px at zoom 0),
  /// so the ripples move in the same frame as the map instead of waiting on the map engine.
  Offset? _toScreen(LatLng place, Size size) {
    final camera = _map?.cameraPosition;
    if (camera == null) return null;
    final world = 512 * math.pow(2, camera.zoom);
    double x(double lng) => (lng + 180) / 360 * world;
    double y(double lat) {
      final s = math.sin(lat * math.pi / 180);
      return (0.5 - math.log((1 + s) / (1 - s)) / (4 * math.pi)) * world;
    }

    final dx = x(place.longitude) - x(camera.target.longitude);
    final dy = y(place.latitude) - y(camera.target.latitude);
    final turn = -camera.bearing * math.pi / 180;
    return Offset(
      size.width / 2 + dx * math.cos(turn) - dy * math.sin(turn),
      size.height / 2 + dx * math.sin(turn) + dy * math.cos(turn),
    );
  }

  /// Small green ripples spreading on the ground under every pin, drawn by Flutter at full frame rate.
  Widget _groundRipples() {
    // Not on the website: drawing over the map every frame is expensive in Safari. The phone app has them.
    if (kIsWeb || MediaQuery.of(context).disableAnimations) return const SizedBox.shrink();
    return IgnorePointer(
      child: LayoutBuilder(
        builder: (context, box) => AnimatedBuilder(
          animation: Listenable.merge([_ripple, _camera]),
          builder: (context, _) {
            if (!_ripple.isAnimating) return const SizedBox.shrink();
            final spots = <Offset>[
              if (_styleReady)
                for (final b in _branches)
                  if (b.hasLocation) ?_toScreen(LatLng(b.latitude!, b.longitude!), box.biggest),
            ];
            return CustomPaint(size: box.biggest, painter: _RipplePainter(spots, _ripple.value));
          },
        ),
      ),
    );
  }

  // ---- actions ----

  Future<void> _shopHere(BranchOption branch) async {
    final l10n = context.l10n;
    final name = context.pick(branch.name, branch.nameBn);
    final navigator = Navigator.of(context);
    final messenger = ScaffoldMessenger.of(context);

    setState(() => _switchingId = branch.branchId);
    try {
      await ref.read(authControllerProvider.notifier).switchBranch(branch.branchId);
      navigator.pop();
      showToast(title: l10n.nowWorkingIn(name), icon: Icons.storefront_outlined);
    } catch (error) {
      if (!mounted) return;
      messenger.showSnackBar(SnackBar(content: Text(describeError(context, error))));
    } finally {
      if (mounted) setState(() => _switchingId = null);
    }
  }

  void _directions(BranchOption branch) => launchUrl(
    Uri.https('www.google.com', '/maps/dir/', {'api': '1', 'destination': '${branch.latitude},${branch.longitude}'}),
    mode: LaunchMode.externalApplication,
  );

  // ---- layout ----

  @override
  Widget build(BuildContext context) {
    final session = ref.watch(storefrontProvider);
    final branches = _ordered(session?.branches ?? const [], session?.activeBranchId ?? 0);
    final initial = branches.where((b) => b.hasLocation).map((b) => LatLng(b.latitude!, b.longitude!)).firstOrNull ?? _dhaka;

    final map = FutureBuilder<String>(
      future: _style,
      builder: (context, style) => !style.hasData || !_routeSettled
          ? const ColoredBox(color: AppColors.ground)
          : MapLibreMap(
              styleString: style.data!,
              initialCameraPosition: CameraPosition(target: initial, zoom: 12),
              onMapCreated: (controller) {
                _map = controller;
                controller.onFeatureTapped.add(_onFeatureTap);
                controller.addListener(_onCamera);
              },
              onStyleLoadedCallback: _onStyleLoaded,
              trackCameraPosition: true,
              // Flat map only: the ripples under the pins are placed by 2D maths, which tilting would break.
              tiltGesturesEnabled: false,
              compassEnabled: false,
              // The map's own credit sits under the list; the small chip below keeps OpenStreetMap credited.
              attributionButtonPosition: AttributionButtonPosition.bottomLeft,
            ),
    );

    final list = _ShopList(
      shopName: session == null ? '' : context.pick(session.name, session.nameBn),
      branches: branches,
      activeId: session?.activeBranchId ?? 0,
      selectedId: _selectedId,
      switchingId: _switchingId,
      nearestFirst: _here != null,
      cardKeys: _cardKeys,
      distanceOf: _distanceKm,
      onTap: (b) => _select(b.branchId, fly: true),
      onShopHere: _shopHere,
      onDirections: _directions,
    );

    final topBar = _TopBar(locating: _locating, onNearMe: _locating ? null : _nearMe);

    if (isWide(context)) {
      return Scaffold(
        backgroundColor: AppColors.ground,
        body: Row(
          crossAxisAlignment: CrossAxisAlignment.stretch,
          children: [
            SizedBox(
              width: 420,
              child: Material(
                color: AppColors.ground,
                child: SafeArea(child: list.scrolling(null)),
              ),
            ),
            Expanded(
              child: Stack(
                children: [
                  Positioned.fill(child: Stack(children: [Positioned.fill(child: map), Positioned.fill(child: _groundRipples())])),
                  topBar,
                ],
              ),
            ),
          ],
        ),
      );
    }

    return Scaffold(
      backgroundColor: AppColors.ground,
      body: Stack(
        children: [
          Positioned.fill(child: Stack(children: [Positioned.fill(child: map), Positioned.fill(child: _groundRipples())])),
          topBar,
          DraggableScrollableSheet(
            initialChildSize: 0.42,
            minChildSize: 0.2,
            maxChildSize: 0.9,
            snap: true,
            snapSizes: const [0.42],
            builder: (context, controller) => DecoratedBox(
              decoration: BoxDecoration(
                color: AppColors.ground,
                borderRadius: const BorderRadius.vertical(top: Radius.circular(24)),
                boxShadow: [BoxShadow(color: Colors.black.withValues(alpha: 0.16), blurRadius: 18, offset: const Offset(0, -4))],
              ),
              child: ClipRRect(
                borderRadius: const BorderRadius.vertical(top: Radius.circular(24)),
                child: list.scrolling(controller),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _RipplePainter extends CustomPainter {
  _RipplePainter(this.spots, this.progress);

  final List<Offset> spots;
  final double progress;

  @override
  void paint(Canvas canvas, Size size) {
    for (final spot in spots) {
      // Three rings a third of a beat apart, so one is always rising, flattened like a ripple on the
      // ground. Each eases out as it spreads and fades on a curve, which reads as smooth, not ticking.
      for (final shift in const [0.0, 1 / 3, 2 / 3]) {
        final p = (progress + shift) % 1;
        final radius = 3 + 16 * Curves.easeOutCubic.transform(p);
        final fade = math.pow(1 - p, 1.6).toDouble();
        final ring = Rect.fromCenter(center: spot, width: radius * 2, height: radius * 0.9);
        canvas.drawOval(ring, Paint()..color = AppColors.forestLight.withValues(alpha: 0.16 * fade));
        canvas.drawOval(
          ring,
          Paint()
            ..style = PaintingStyle.stroke
            ..strokeWidth = 1.6
            ..color = AppColors.forestLight.withValues(alpha: 0.75 * fade),
        );
      }
    }
  }

  @override
  bool shouldRepaint(_RipplePainter old) => true;
}

class _TopBar extends StatelessWidget {
  const _TopBar({required this.locating, required this.onNearMe});

  final bool locating;
  final VoidCallback? onNearMe;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final canPop = Navigator.of(context).canPop();

    return SafeArea(
      child: Padding(
        padding: const EdgeInsets.fromLTRB(12, 8, 12, 0),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            _bar(context, l10n, canPop),
            const SizedBox(height: 8),
            GestureDetector(
              onTap: () => launchUrl(Uri.https('www.openstreetmap.org', '/copyright'), mode: LaunchMode.externalApplication),
              child: Container(
                padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.85), borderRadius: BorderRadius.circular(8)),
                child: const Text('© OpenStreetMap', style: TextStyle(fontSize: 10, color: AppColors.muted)),
              ),
            ),
          ],
        ),
      ),
    );
  }

  Widget _bar(BuildContext context, AppLocalizations l10n, bool canPop) => Row(
    children: [
      if (canPop) ...[
        _Floating(
          child: IconButton(
            onPressed: () => Navigator.of(context).maybePop(),
            icon: const Icon(Icons.arrow_back, color: AppColors.ink),
          ),
        ),
        const SizedBox(width: 8),
      ],
      _Floating(
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 16, vertical: 12),
          child: Text(
            l10n.ourShops,
            style: const TextStyle(fontWeight: FontWeight.w700, fontSize: 14, color: AppColors.ink),
          ),
        ),
      ),
      const Spacer(),
      Material(
        color: AppColors.forest,
        shape: const StadiumBorder(),
        elevation: 4,
        shadowColor: Colors.black38,
        child: InkWell(
          onTap: onNearMe,
          customBorder: const StadiumBorder(),
          child: Padding(
            padding: const EdgeInsets.fromLTRB(12, 10, 16, 10),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                AnimatedSwitcher(
                  duration: const Duration(milliseconds: 200),
                  child: locating
                      ? const SizedBox(
                          key: ValueKey('busy'),
                          width: 18,
                          height: 18,
                          child: CircularProgressIndicator(strokeWidth: 2, color: AppColors.lime),
                        )
                      : const Icon(Icons.my_location, key: ValueKey('idle'), color: AppColors.lime, size: 18),
                ),
                const SizedBox(width: 8),
                Text(
                  locating ? l10n.findingYou : l10n.nearMe,
                  style: const TextStyle(color: Colors.white, fontSize: 13, fontWeight: FontWeight.w700),
                ),
              ],
            ),
          ),
        ),
      ),
    ],
  );
}

class _Floating extends StatelessWidget {
  const _Floating({required this.child});

  final Widget child;

  @override
  Widget build(BuildContext context) => Material(color: Colors.white, shape: const StadiumBorder(), elevation: 4, shadowColor: Colors.black26, child: child);
}

class _ShopList {
  const _ShopList({
    required this.shopName,
    required this.branches,
    required this.activeId,
    required this.selectedId,
    required this.switchingId,
    required this.nearestFirst,
    required this.cardKeys,
    required this.distanceOf,
    required this.onTap,
    required this.onShopHere,
    required this.onDirections,
  });

  final String shopName;
  final List<BranchOption> branches;
  final int activeId;
  final int? selectedId;
  final int? switchingId;
  final bool nearestFirst;
  final Map<int, GlobalKey> cardKeys;
  final double? Function(BranchOption) distanceOf;
  final ValueChanged<BranchOption> onTap;
  final ValueChanged<BranchOption> onShopHere;
  final ValueChanged<BranchOption> onDirections;

  Widget scrolling(ScrollController? controller) => Builder(
    builder: (context) {
      final l10n = context.l10n;
      final count = localizeDigits('${branches.length}', context.isBangla);

      return ListView(
        controller: controller,
        padding: const EdgeInsets.only(bottom: 24),
        children: [
          if (controller != null)
            Center(
              child: Container(
                margin: const EdgeInsets.only(top: 10, bottom: 4),
                width: 40,
                height: 4,
                decoration: BoxDecoration(color: AppColors.line, borderRadius: BorderRadius.circular(2)),
              ),
            ),
          Padding(
            padding: const EdgeInsets.fromLTRB(20, 12, 20, 12),
            child: Text(
              nearestFirst ? l10n.shopsNearestFirst(count) : l10n.shopsCount(count),
              style: const TextStyle(fontSize: 15, fontWeight: FontWeight.w700, color: AppColors.ink),
            ),
          ),
          for (final branch in branches)
            _ShopCard(
              key: cardKeys.putIfAbsent(branch.branchId, GlobalKey.new),
              shopName: shopName,
              branch: branch,
              current: branch.branchId == activeId,
              selected: branch.branchId == selectedId,
              switching: branch.branchId == switchingId,
              distanceKm: distanceOf(branch),
              onTap: () => onTap(branch),
              onShopHere: switchingId == null ? () => onShopHere(branch) : null,
              onDirections: () => onDirections(branch),
            ),
        ],
      );
    },
  );
}

class _ShopCard extends StatelessWidget {
  const _ShopCard({
    super.key,
    required this.shopName,
    required this.branch,
    required this.current,
    required this.selected,
    required this.switching,
    required this.distanceKm,
    required this.onTap,
    required this.onShopHere,
    required this.onDirections,
  });

  final String shopName;
  final BranchOption branch;
  final bool current;
  final bool selected;
  final bool switching;
  final double? distanceKm;
  final VoidCallback onTap;
  final VoidCallback? onShopHere;
  final VoidCallback onDirections;

  String? _distance(BuildContext context) {
    final km = distanceKm;
    if (km == null) return null;
    final bangla = context.isBangla;
    if (km < 1) return context.l10n.metersAway(localizeDigits('${(km * 100).round() * 10}', bangla));
    return context.l10n.kmAway(localizeDigits(km.toStringAsFixed(km < 10 ? 1 : 0), bangla));
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final place = [branch.address, branch.city].where((s) => s != null && s.trim().isNotEmpty).join(', ');
    final distance = _distance(context);

    return AnimatedContainer(
      duration: const Duration(milliseconds: 250),
      curve: Curves.easeOutCubic,
      margin: const EdgeInsets.fromLTRB(16, 0, 16, 10),
      decoration: BoxDecoration(
        color: Colors.white,
        borderRadius: BorderRadius.circular(18),
        border: Border.all(color: selected ? AppColors.forestLight : AppColors.line, width: selected ? 2 : 1),
        boxShadow: [
          BoxShadow(
            color: Colors.black.withValues(alpha: selected ? 0.10 : 0.04),
            blurRadius: selected ? 16 : 8,
            offset: const Offset(0, 4),
          ),
        ],
      ),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          onTap: onTap,
          borderRadius: BorderRadius.circular(18),
          child: Padding(
            padding: const EdgeInsets.all(12),
            child: Column(
              crossAxisAlignment: CrossAxisAlignment.start,
              children: [
                Row(
                  crossAxisAlignment: CrossAxisAlignment.start,
                  children: [
                    const BrandMark(size: 42),
                    const SizedBox(width: 12),
                    Expanded(
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        children: [
                          Text(
                            shopName,
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700, color: AppColors.ink),
                          ),
                          const SizedBox(height: 2),
                          Row(
                            children: [
                              const Icon(Icons.storefront_outlined, size: 13, color: AppColors.forestLight),
                              const SizedBox(width: 4),
                              Expanded(
                                child: Text(
                                  context.pick(branch.name, branch.nameBn),
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w600, color: AppColors.forestLight),
                                ),
                              ),
                            ],
                          ),
                          const SizedBox(height: 2),
                          Row(
                            children: [
                              Icon(branch.hasLocation ? Icons.place_outlined : Icons.location_off_outlined, size: 13, color: AppColors.muted),
                              const SizedBox(width: 4),
                              Expanded(
                                child: Text(
                                  place.isNotEmpty ? place : l10n.locationNotSet,
                                  maxLines: 2,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(fontSize: 12, color: AppColors.muted),
                                ),
                              ),
                            ],
                          ),
                        ],
                      ),
                    ),
                    if (distance != null) ...[
                      const SizedBox(width: 8),
                      Container(
                        padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 3),
                        decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(10)),
                        child: Text(
                          distance,
                          style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w700, color: AppColors.forest),
                        ),
                      ),
                    ],
                  ],
                ),
                const SizedBox(height: 10),
                Row(
                  children: [
                    Expanded(
                      child: current
                          ? Container(
                              height: 36,
                              alignment: Alignment.center,
                              decoration: BoxDecoration(color: AppColors.limeSoft, borderRadius: BorderRadius.circular(20)),
                              child: Row(
                                mainAxisSize: MainAxisSize.min,
                                children: [
                                  const Icon(Icons.check_circle, size: 16, color: AppColors.forest),
                                  const SizedBox(width: 6),
                                  Text(
                                    l10n.shoppingHere,
                                    style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700, color: AppColors.forest),
                                  ),
                                ],
                              ),
                            )
                          : SizedBox(
                              height: 36,
                              child: FilledButton(
                                onPressed: onShopHere,
                                style: FilledButton.styleFrom(backgroundColor: AppColors.forest, shape: const StadiumBorder()),
                                child: switching
                                    ? const SizedBox(width: 18, height: 18, child: CircularProgressIndicator(strokeWidth: 2, color: Colors.white))
                                    : Text(l10n.shopHere, style: const TextStyle(fontSize: 13, fontWeight: FontWeight.w700)),
                              ),
                            ),
                    ),
                    if (branch.hasLocation) ...[
                      const SizedBox(width: 8),
                      IconButton.filledTonal(
                        tooltip: l10n.directions,
                        visualDensity: VisualDensity.compact,
                        onPressed: onDirections,
                        icon: const Icon(Icons.directions_outlined, size: 20),
                      ),
                    ],
                    if (branch.phone != null && branch.phone!.isNotEmpty) ...[
                      const SizedBox(width: 4),
                      IconButton.filledTonal(
                        visualDensity: VisualDensity.compact,
                        onPressed: () => launchUrl(Uri(scheme: 'tel', path: branch.phone)),
                        icon: const Icon(Icons.call_outlined, size: 20),
                      ),
                    ],
                  ],
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}
