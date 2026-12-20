import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:flutter_riverpod/flutter_riverpod.dart';
import 'package:url_launcher/url_launcher.dart';

import '../core/api_exception.dart';
import '../core/brand_mark.dart';
import '../core/category_art.dart';
import '../core/l10n.dart';
import '../core/toast.dart';
import '../core/language_toggle.dart';
import '../core/layout.dart';
import '../core/theme.dart';
import '../models/admin.dart';
import '../models/catalog.dart';
import '../models/commerce.dart';
import '../state/cache_first.dart';
import '../state/providers.dart';
import 'bottom_bar.dart';
import 'product_detail_screen.dart';
import 'shop_finder_screen.dart';
import 'shop_widgets.dart';

class ProductsScreen extends ConsumerStatefulWidget {
  const ProductsScreen({super.key});

  @override
  ConsumerState<ProductsScreen> createState() => _ProductsScreenState();
}

const _gridDelegate = SliverGridDelegateWithMaxCrossAxisExtent(
  maxCrossAxisExtent: 230,
  mainAxisSpacing: 12,
  crossAxisSpacing: 12,
  childAspectRatio: 0.74,
);

/// How many cards before the end of the list the next page is requested (about two rows).
const _prefetchAhead = 8;

class _ProductsScreenState extends ConsumerState<ProductsScreen> {
  final _searchController = TextEditingController();
  final _scroll = ScrollController();
  Timer? _debounce;

  /// Once the shopper is a few screens down, the way back to the first row is one tap.
  bool _deepIn = false;
  static const _deepEnough = 1400.0;

  @override
  void initState() {
    super.initState();
    _scroll.addListener(_watchDepth);
  }

  @override
  void dispose() {
    _debounce?.cancel();
    _scroll.removeListener(_watchDepth);
    _scroll.dispose();
    _searchController.dispose();
    super.dispose();
  }

  void _watchDepth() {
    final deep = _scroll.hasClients && _scroll.offset > _deepEnough;
    if (deep != _deepIn) setState(() => _deepIn = deep);
  }

  void _toTop() {
    if (_scroll.hasClients) _scroll.animateTo(0, duration: const Duration(milliseconds: 420), curve: Curves.easeOutCubic);
  }

  /// Called from inside the grid's build, so the fetch is kicked off once the frame is done.
  void _loadMore() => WidgetsBinding.instance.addPostFrameCallback((_) {
        if (mounted) ref.read(productsProvider.notifier).loadMore();
      });

  void _onSearchChanged(String term) {
    _debounce?.cancel();
    _debounce = Timer(const Duration(milliseconds: 350), () {
      ref.read(catalogQueryProvider.notifier).search(term.trim());
    });
  }

  @override
  Widget build(BuildContext context) {
    final products = ref.watch(productsProvider);
    final categories = ref.watch(categoriesProvider);
    final query = ref.watch(catalogQueryProvider);
    final l10n = context.l10n;

    final wide = isWide(context);
    final chromeVisible = wide || ref.watch(chromeVisibleProvider);

    return Scaffold(
      body: Column(
        children: [
          if (!wide)
            ClipRect(
              child: AnimatedAlign(
                duration: const Duration(milliseconds: 260),
                curve: Curves.easeOutCubic,
                alignment: Alignment.bottomCenter,
                heightFactor: chromeVisible ? 1 : 0,
                child: _Header(
                  searchController: _searchController,
                  onSearchChanged: _onSearchChanged,
                  onClearSearch: query.search.isEmpty
                      ? null
                      : () {
                          _searchController.clear();
                          ref.read(catalogQueryProvider.notifier).search('');
                        },
                ),
              ),
            ),
          Expanded(
            child: Stack(
              children: [
                ChromeFolder(
              child: products.when(
                skipLoadingOnReload: true,
                loading: () => const _GridSkeleton(),
                error: (error, _) => _Message(icon: Icons.wifi_off_outlined, text: describeError(context, error), onRetry: () => ref.invalidate(productsProvider)),
                data: (page) => page.items.isEmpty && query.categoryId == null && query.filterCount == 0 && query.search.isEmpty
                    ? _Message(icon: Icons.inventory_2_outlined, text: l10n.nothingHereYet)
                    : RefreshIndicator(
                        onRefresh: () => ref.read(productsProvider.notifier).refresh(),
                        child: CustomScrollView(
                          controller: _scroll,
                          slivers: [
                            if (query.search.isEmpty) const SliverToBoxAdapter(child: _OfferBanners()),
                            if (wide)
                              SliverToBoxAdapter(
                                child: _SearchRow(
                                  controller: _searchController,
                                  onChanged: _onSearchChanged,
                                  onClear: query.search.isEmpty
                                      ? null
                                      : () {
                                          _searchController.clear();
                                          ref.read(catalogQueryProvider.notifier).search('');
                                        },
                                  filterCount: query.filterCount,
                                  onFilter: () => _openFilters(context, ref, categories.value ?? const [], query),
                                  onClearFilters: () => ref.read(catalogQueryProvider.notifier).filters(subCategoryIds: const {}, brandIds: const {}),
                                ),
                              ),
                            SliverToBoxAdapter(
                              child: Padding(
                                padding: EdgeInsets.only(top: chromeVisible ? 8 : MediaQuery.paddingOf(context).top + 8, bottom: 4),
                                child: _CategoryStrip(categories: categories, query: query),
                              ),
                            ),
                            if (page.items.isEmpty)
                              SliverFillRemaining(
                                hasScrollBody: false,
                                child: _Message(icon: Icons.inventory_2_outlined, text: l10n.nothingHereYet),
                              ),
                            SliverPadding(
                              padding: EdgeInsets.fromLTRB(16, 8, 16, page.hasMore ? 0 : (wide ? 24 : BottomBar.clearance)),
                              sliver: SliverGrid(
                                gridDelegate: _gridDelegate,
                                delegate: SliverChildBuilderDelegate(
                                  (context, index) {
                                    // Ask for the next page while the shopper is still a couple of rows
                                    // away from the end, so it is there before they reach it.
                                    if (index >= page.items.length - _prefetchAhead) _loadMore();
                                    return ProductCard(product: page.items[index]);
                                  },
                                  childCount: page.items.length,
                                ),
                              ),
                            ),
                            if (page.hasMore)
                              SliverPadding(
                                padding: EdgeInsets.fromLTRB(16, 12, 16, wide ? 24 : BottomBar.clearance),
                                sliver: page.moreFailed
                                    ? SliverToBoxAdapter(
                                        child: Center(
                                          child: TextButton.icon(
                                            onPressed: _loadMore,
                                            icon: const Icon(Icons.refresh),
                                            label: Text(l10n.retry),
                                          ),
                                        ),
                                      )
                                    : SliverGrid(
                                        gridDelegate: _gridDelegate,
                                        delegate: SliverChildBuilderDelegate((context, index) => const _CardSkeleton(), childCount: 4),
                                      ),
                              ),
                          ],
                        ),
                      ),
              ),
                ),
                Positioned(
                  left: 16,
                  bottom: (wide ? 24 : BottomBar.clearance) + 4,
                  child: _ToTopButton(shown: _deepIn, onTap: _toTop),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }
}

/// Back to the first row from wherever the shopper has got to.
class _ToTopButton extends StatelessWidget {
  const _ToTopButton({required this.shown, required this.onTap});

  final bool shown;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => IgnorePointer(
        ignoring: !shown,
        child: AnimatedSlide(
          duration: const Duration(milliseconds: 240),
          curve: Curves.easeOutCubic,
          offset: shown ? Offset.zero : const Offset(-1.4, 0),
          child: AnimatedOpacity(
            duration: const Duration(milliseconds: 200),
            opacity: shown ? 1 : 0,
            child: Material(
              color: Colors.white,
              shape: const CircleBorder(),
              elevation: 3,
              shadowColor: AppColors.forest.withValues(alpha: 0.3),
              clipBehavior: Clip.antiAlias,
              child: InkWell(
                onTap: onTap,
                child: const SizedBox(
                  width: 42,
                  height: 42,
                  child: Icon(Icons.arrow_upward_rounded, size: 20, color: AppColors.forest),
                ),
              ),
            ),
          ),
        ),
      );
}

/// The shop's number, one tap from the phone's dialler.
class CallChip extends StatelessWidget {
  const CallChip({super.key, required this.phone, this.tooltip = true, this.iconOnly = false});

  final String phone;
  final bool tooltip;

  /// A 26px round button - the phone header has no room to spell the number out.
  final bool iconOnly;

  @override
  Widget build(BuildContext context) {
    final bangla = Localizations.localeOf(context).languageCode == 'bn';

    return Tooltip(
      message: tooltip ? context.l10n.callShop : '',
      child: InkWell(
        onTap: () => launchUrl(Uri(scheme: 'tel', path: phone)),
        borderRadius: BorderRadius.circular(iconOnly ? 13 : 10),
        child: iconOnly
            ? Container(
                width: 26,
                height: 26,
                decoration: BoxDecoration(color: AppColors.lime.withValues(alpha: 0.22), shape: BoxShape.circle),
                child: const Icon(Icons.call, color: AppColors.lime, size: 14),
              )
            : Container(
                padding: const EdgeInsets.fromLTRB(8, 2, 8, 2),
                decoration: BoxDecoration(color: AppColors.lime.withValues(alpha: 0.22), borderRadius: BorderRadius.circular(10)),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Icon(Icons.call, color: AppColors.lime, size: 13),
                    const SizedBox(width: 4),
                    Text(
                      localizeDigits(phone, bangla),
                      style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600),
                    ),
                  ],
                ),
              ),
      ),
    );
  }
}

class _Header extends ConsumerWidget {
  const _Header({required this.searchController, required this.onSearchChanged, required this.onClearSearch});

  final TextEditingController searchController;
  final ValueChanged<String> onSearchChanged;
  final VoidCallback? onClearSearch;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final session = ref.watch(storefrontProvider);
    final l10n = context.l10n;
    if (session == null) return const SizedBox.shrink();

    final branch = session.activeBranch;
    final canSwitch = session.canSwitch;

    return Container(
      decoration: const BoxDecoration(
        gradient: LinearGradient(begin: Alignment.topLeft, end: Alignment.bottomRight, colors: [AppColors.forest, AppColors.forestLight]),
        borderRadius: BorderRadius.vertical(bottom: Radius.circular(24)),
      ),
      padding: const EdgeInsets.fromLTRB(16, 0, 16, 14),
      child: SafeArea(
        bottom: false,
        child: Column(
          crossAxisAlignment: CrossAxisAlignment.start,
          children: [
            const SizedBox(height: 6),
            // One grid, two rows: name with the live pin, then branch and call with the language.
            // Row two is all 26px chips with 12px text, so everything lines up edge to edge.
            Row(
              children: [
                GestureDetector(onTap: openShopFinder, child: const BrandMark(size: 46)),
                const SizedBox(width: 12),
                Expanded(
                  child: Column(
                    children: [
                      SizedBox(
                        height: 28,
                        child: Row(
                          children: [
                            Expanded(
                              child: GestureDetector(
                                onTap: openShopFinder,
                                child: Text(
                                  context.pick(session.name, session.nameBn),
                                  maxLines: 1,
                                  overflow: TextOverflow.ellipsis,
                                  style: const TextStyle(color: Colors.white, fontSize: 16, fontWeight: FontWeight.w700, height: 1.2),
                                ),
                              ),
                            ),
                            const SizedBox(width: 8),
                            const ShopFinderButton(size: 24, calm: true),
                          ],
                        ),
                      ),
                      const SizedBox(height: 6),
                      SizedBox(
                        height: 26,
                        child: Row(
                          children: [
                            // The branch takes all the free width; only an over-long name is cut.
                            Expanded(
                              child: Row(
                                children: [
                                  Flexible(
                                    child: InkWell(
                                      onTap: openShopFinder,
                                      borderRadius: BorderRadius.circular(13),
                                      child: Container(
                                        height: 26,
                                        padding: EdgeInsets.fromLTRB(8, 0, canSwitch ? 4 : 10, 0),
                                        decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.14), borderRadius: BorderRadius.circular(13)),
                                        child: Row(
                                          mainAxisSize: MainAxisSize.min,
                                          children: [
                                            const Icon(Icons.location_on, color: AppColors.lime, size: 14),
                                            const SizedBox(width: 4),
                                            Flexible(
                                              child: Text(
                                                branch == null ? l10n.none : context.pick(branch.name, branch.nameBn),
                                                maxLines: 1,
                                                overflow: TextOverflow.ellipsis,
                                                style: const TextStyle(color: Colors.white, fontSize: 12, fontWeight: FontWeight.w600),
                                              ),
                                            ),
                                            if (canSwitch) const Icon(Icons.expand_more, color: Colors.white70, size: 16),
                                          ],
                                        ),
                                      ),
                                    ),
                                  ),
                                  if (session.phone != null && session.phone!.isNotEmpty) ...[
                                    const SizedBox(width: 6),
                                    CallChip(phone: session.phone!, iconOnly: true),
                                  ],
                                ],
                              ),
                            ),
                            const SizedBox(width: 8),
                            const LanguageToggle(onDark: true, compact: true),
                          ],
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            ),
            const SizedBox(height: 10),
            TextField(
              controller: searchController,
              onChanged: onSearchChanged,
              textInputAction: TextInputAction.search,
              decoration: InputDecoration(
                hintText: l10n.searchProducts,
                prefixIcon: const Icon(Icons.search),
                suffixIcon: onClearSearch == null ? null : IconButton(icon: const Icon(Icons.close), onPressed: onClearSearch),
                border: const OutlineInputBorder(borderRadius: BorderRadius.all(Radius.circular(28)), borderSide: BorderSide.none),
                enabledBorder: const OutlineInputBorder(borderRadius: BorderRadius.all(Radius.circular(28)), borderSide: BorderSide.none),
                focusedBorder: const OutlineInputBorder(borderRadius: BorderRadius.all(Radius.circular(28)), borderSide: BorderSide.none),
                contentPadding: const EdgeInsets.symmetric(horizontal: 18, vertical: 0),
                isDense: true,
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _CategoryStrip extends ConsumerWidget {
  const _CategoryStrip({required this.categories, required this.query});

  final AsyncValue<List<Category>> categories;
  final CatalogQuery query;

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    return categories.maybeWhen(
      data: (all) {
        if (all.isEmpty) return const SizedBox.shrink();

        final roots = all.where((c) => c.isRoot).toList();
        final selected = query.categoryId;

        if (isWide(context)) {
          return Padding(
            padding: const EdgeInsets.fromLTRB(16, 4, 16, 4),
            child: Wrap(
              spacing: 8,
              runSpacing: 8,
              children: [
                _CategoryPill(label: context.l10n.all, isSelected: selected == null, onTap: () => ref.read(catalogQueryProvider.notifier).category(null)),
                for (final category in roots)
                  _CategoryPill(
                    label: context.pick(category.name, category.nameBn),
                    category: category,
                    isSelected: selected == category.categoryId,
                    onTap: () => ref.read(catalogQueryProvider.notifier).category(selected == category.categoryId ? null : category.categoryId),
                  ),
              ],
            ),
          );
        }

        return SizedBox(
          height: 44,
          child: Row(
            children: [
              Expanded(
                child: ShaderMask(
                  shaderCallback: (rect) =>
                      const LinearGradient(colors: [Colors.white, Colors.white, Colors.transparent], stops: [0, 0.95, 1]).createShader(rect),
                  blendMode: BlendMode.dstIn,
                  child: ListView.separated(
                    key: const PageStorageKey('categories'),
                    scrollDirection: Axis.horizontal,
                    padding: const EdgeInsets.only(left: 16, right: 24),
                    itemCount: roots.length + 1,
                    separatorBuilder: (_, _) => const SizedBox(width: 8),
                    itemBuilder: (context, index) {
                      if (index == 0) {
                        return _CategoryPill(
                          label: context.l10n.all,
                          isSelected: selected == null,
                          onTap: () => ref.read(catalogQueryProvider.notifier).category(null),
                        );
                      }

                      final category = roots[index - 1];

                      return _CategoryPill(
                        label: context.pick(category.name, category.nameBn),
                        category: category,
                        isSelected: selected == category.categoryId,
                        onTap: () => ref.read(catalogQueryProvider.notifier).category(selected == category.categoryId ? null : category.categoryId),
                      );
                    },
                  ),
                ),
              ),
              Padding(
                padding: const EdgeInsets.only(left: 4, right: 16),
                child: _FilterButton(
                  count: query.filterCount,
                  onTap: () => _openFilters(context, ref, all, query),
                  onClear: () => ref.read(catalogQueryProvider.notifier).filters(subCategoryIds: const {}, brandIds: const {}),
                ),
              ),
            ],
          ),
        );
      },
      orElse: () => const SizedBox(height: 44),
    );
  }
}

/// The sheet filters the shop as it is tapped, so there is nothing to bring back from it.
Future<void> _openFilters(BuildContext context, WidgetRef ref, List<Category> all, CatalogQuery query) => showModalBottomSheet<void>(
      context: context,
      isScrollControlled: true,
      showDragHandle: true,
      useSafeArea: true,
      builder: (_) => _FilterSheet(all: all, query: query),
    );

class _SearchRow extends StatelessWidget {
  const _SearchRow({required this.controller, required this.onChanged, required this.onClear, required this.filterCount, required this.onFilter, required this.onClearFilters});

  final TextEditingController controller;
  final ValueChanged<String> onChanged;
  final VoidCallback? onClear;
  final int filterCount;
  final VoidCallback onFilter;
  final VoidCallback onClearFilters;

  @override
  Widget build(BuildContext context) {
    const shape = OutlineInputBorder(
      borderRadius: BorderRadius.all(Radius.circular(24)),
      borderSide: BorderSide(color: AppColors.line),
    );

    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 16, 16, 8),
      child: Row(
        children: [
          Flexible(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 640),
              child: TextField(
                controller: controller,
                onChanged: onChanged,
                textInputAction: TextInputAction.search,
                decoration: InputDecoration(
                  hintText: context.l10n.searchProducts,
                  prefixIcon: const Icon(Icons.search),
                  suffixIcon: onClear == null ? null : IconButton(icon: const Icon(Icons.close), onPressed: onClear),
                  border: shape,
                  enabledBorder: shape,
                  focusedBorder: const OutlineInputBorder(
                    borderRadius: BorderRadius.all(Radius.circular(24)),
                    borderSide: BorderSide(color: AppColors.forest, width: 1.5),
                  ),
                  contentPadding: const EdgeInsets.symmetric(horizontal: 18, vertical: 12),
                  isDense: true,
                ),
              ),
            ),
          ),
          const SizedBox(width: 12),
          _FilterButton(count: filterCount, onTap: onFilter, onClear: onClearFilters),
        ],
      ),
    );
  }
}

/// Idle it is a plain round button. Once something is filtered it grows into a pill saying how many
/// are on, with a cross that takes them all off without opening the sheet.
class _FilterButton extends StatelessWidget {
  const _FilterButton({required this.count, required this.onTap, required this.onClear});

  final int count;
  final VoidCallback onTap;
  final VoidCallback onClear;

  @override
  Widget build(BuildContext context) {
    final active = count > 0;
    final shape = BorderRadius.circular(22);

    return AnimatedContainer(
      duration: const Duration(milliseconds: 220),
      curve: Curves.easeOutCubic,
      height: 44,
      decoration: BoxDecoration(
        color: active ? AppColors.forest : Colors.white,
        borderRadius: shape,
        boxShadow: [
          BoxShadow(
            color: AppColors.forest.withValues(alpha: active ? 0.22 : 0.07),
            blurRadius: 10,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Material(
        color: Colors.transparent,
        borderRadius: shape,
        clipBehavior: Clip.antiAlias,
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            InkWell(
              onTap: onTap,
              child: SizedBox(
                width: 44,
                height: 44,
                child: Stack(
                  alignment: Alignment.center,
                  children: [
                    Icon(Icons.tune_rounded, size: 20, color: active ? Colors.white : AppColors.ink),
                    if (active)
                      Positioned(
                        top: 6,
                        right: 6,
                        child: Container(
                          padding: const EdgeInsets.symmetric(horizontal: 5, vertical: 1),
                          decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(999)),
                          child: Text(
                            localizeDigits('$count', context.isBangla),
                            style: const TextStyle(fontSize: 10, fontWeight: FontWeight.w800, color: AppColors.forest, height: 1.2),
                          ),
                        ),
                      ),
                  ],
                ),
              ),
            ),
            if (active)
              InkWell(
                onTap: onClear,
                child: const Padding(
                  padding: EdgeInsets.only(left: 2, right: 12),
                  child: Icon(Icons.close_rounded, size: 18, color: Colors.white),
                ),
              ),
          ],
        ),
      ),
    );
  }
}

class _FilterSheet extends ConsumerStatefulWidget {
  const _FilterSheet({required this.all, required this.query});

  final List<Category> all;
  final CatalogQuery query;

  @override
  ConsumerState<_FilterSheet> createState() => _FilterSheetState();
}

class _FilterSheetState extends ConsumerState<_FilterSheet> {
  static const _brandFold = 24;

  late final Set<int> _subCategories = {...widget.query.subCategoryIds};
  late final Set<int> _brands = {...widget.query.brandIds};
  late final Set<int> _open = {
    if (widget.query.categoryId != null) widget.query.categoryId!,
    for (final c in widget.all)
      if (_subCategories.contains(c.categoryId)) c.parentCategoryId,
  };
  final _brandSearch = TextEditingController();
  bool _allBrands = false;

  @override
  void dispose() {
    _brandSearch.dispose();
    super.dispose();
  }

  /// Every tap lands on the shop at once - there is nothing to confirm and no button to reach for
  /// at the bottom of the sheet.
  void _toggle(Set<int> set, int id) {
    setState(() => set.contains(id) ? set.remove(id) : set.add(id));
    _apply();
  }

  void _apply() => ref.read(catalogQueryProvider.notifier).filters(subCategoryIds: {..._subCategories}, brandIds: {..._brands});

  void _clear() {
    setState(() {
      _subCategories.clear();
      _brands.clear();
    });
    _apply();
  }

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final theme = Theme.of(context);
    final picked = _subCategories.length + _brands.length;
    final found = ref.watch(productsProvider).value?.totalCount;

    return DefaultTabController(
      length: 2,
      initialIndex: _subCategories.isEmpty && _brands.isNotEmpty ? 1 : 0,
      child: SizedBox(
        height: MediaQuery.sizeOf(context).height * 0.8,
        child: Column(
          children: [
            Padding(
              padding: const EdgeInsets.fromLTRB(20, 0, 8, 0),
              child: Row(
                children: [
                  Expanded(
                    child: Column(
                      crossAxisAlignment: CrossAxisAlignment.start,
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Text(l10n.filters, style: theme.textTheme.titleLarge?.copyWith(fontWeight: FontWeight.w700)),
                        // The shop behind the sheet has already changed; this says by how much.
                        AnimatedSwitcher(
                          duration: const Duration(milliseconds: 200),
                          child: Text(
                            found == null ? '' : localizeDigits(l10n.productsFound(found), context.isBangla),
                            key: ValueKey(found),
                            style: theme.textTheme.bodySmall?.copyWith(color: AppColors.muted, fontWeight: FontWeight.w600),
                          ),
                        ),
                      ],
                    ),
                  ),
                  AnimatedOpacity(
                    duration: const Duration(milliseconds: 180),
                    opacity: picked == 0 ? 0 : 1,
                    child: TextButton.icon(
                      onPressed: picked == 0 ? null : _clear,
                      icon: const Icon(Icons.close_rounded, size: 18),
                      label: Text(l10n.clearFilters),
                      style: TextButton.styleFrom(foregroundColor: AppColors.forest),
                    ),
                  ),
                  IconButton(
                    onPressed: () => Navigator.of(context).pop(),
                    icon: const Icon(Icons.close_rounded),
                    tooltip: l10n.close,
                    color: AppColors.muted,
                  ),
                ],
              ),
            ),
            TabBar(
              labelColor: AppColors.forest,
              unselectedLabelColor: AppColors.muted,
              indicatorColor: AppColors.forest,
              indicatorSize: TabBarIndicatorSize.label,
              dividerColor: AppColors.line,
              labelStyle: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700),
              tabs: [
                _Tab(label: l10n.categories, count: _subCategories.length),
                _Tab(label: l10n.brands, count: _brands.length),
              ],
            ),
            Expanded(
              child: ColoredBox(
                color: AppColors.ground,
                child: TabBarView(children: [_categoriesTab(context), _brandsTab(context)]),
              ),
            ),
            SizedBox(height: MediaQuery.paddingOf(context).bottom),
          ],
        ),
      ),
    );
  }

  Widget _categoriesTab(BuildContext context) {
    final roots = widget.all.where((c) => c.isRoot && (widget.query.categoryId == null || c.categoryId == widget.query.categoryId)).toList();
    final shelves = [for (final root in roots) (root, widget.all.where((c) => c.parentCategoryId == root.categoryId).toList())]
        .where((s) => s.$2.isNotEmpty)
        .toList();

    return ListView.separated(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
      itemCount: shelves.length,
      separatorBuilder: (_, _) => const SizedBox(height: 8),
      itemBuilder: (context, index) {
        final (root, children) = shelves[index];
        final ticked = children.where((c) => _subCategories.contains(c.categoryId)).length;

        return _ShelfFold(
          root: root,
          ticked: ticked,
          open: _open.contains(root.categoryId),
          onToggle: () => _toggle(_open, root.categoryId),
          child: Wrap(
            spacing: 8,
            runSpacing: 8,
            children: [
              for (final child in children)
                _TickChip(
                  label: context.pick(child.name, child.nameBn),
                  icon: categoryIcon(child),
                  selected: _subCategories.contains(child.categoryId),
                  onTap: () => _toggle(_subCategories, child.categoryId),
                ),
            ],
          ),
        );
      },
    );
  }

  Widget _brandsTab(BuildContext context) {
    final l10n = context.l10n;
    final brands = ref.watch(shopBrandsProvider).value ?? const <Brand>[];

    final term = _brandSearch.text.trim().toLowerCase();
    final matching = term.isEmpty ? brands : brands.where((b) => b.name.toLowerCase().contains(term) || (b.nameBn ?? '').contains(term)).toList();
    final ordered = [...matching.where((b) => _brands.contains(b.brandId)), ...matching.where((b) => !_brands.contains(b.brandId))];
    final folded = term.isEmpty && !_allBrands && ordered.length > _brandFold;
    final shown = folded ? ordered.take(_brandFold).toList() : ordered;

    return ListView(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 16),
      children: [
        TextField(
          controller: _brandSearch,
          onChanged: (_) => setState(() {}),
          decoration: InputDecoration(
            hintText: l10n.searchBrands,
            prefixIcon: const Icon(Icons.search, size: 20),
            suffixIcon: term.isEmpty ? null : IconButton(icon: const Icon(Icons.close, size: 18), onPressed: () => setState(_brandSearch.clear)),
            isDense: true,
            contentPadding: const EdgeInsets.symmetric(horizontal: 14, vertical: 12),
            border: const OutlineInputBorder(borderRadius: BorderRadius.all(Radius.circular(14)), borderSide: BorderSide.none),
            enabledBorder: const OutlineInputBorder(borderRadius: BorderRadius.all(Radius.circular(14)), borderSide: BorderSide.none),
            focusedBorder: const OutlineInputBorder(
              borderRadius: BorderRadius.all(Radius.circular(14)),
              borderSide: BorderSide(color: AppColors.forest),
            ),
          ),
        ),
        const SizedBox(height: 12),
        Wrap(
          spacing: 8,
          runSpacing: 8,
          children: [
            for (final brand in shown)
              _TickChip(label: context.pick(brand.name, brand.nameBn), selected: _brands.contains(brand.brandId), onTap: () => _toggle(_brands, brand.brandId)),
          ],
        ),
        if (shown.isEmpty)
          Padding(
            padding: const EdgeInsets.symmetric(vertical: 8),
            child: Text(l10n.nothingHereYet, style: const TextStyle(color: AppColors.muted, fontSize: 13)),
          ),
        if (folded)
          Align(
            alignment: Alignment.centerLeft,
            child: TextButton(
              onPressed: () => setState(() => _allBrands = true),
              style: TextButton.styleFrom(foregroundColor: AppColors.forest, padding: const EdgeInsets.symmetric(horizontal: 4)),
              child: Text(l10n.showAllCount(ordered.length)),
            ),
          ),
      ],
    );
  }
}

class _Tab extends StatelessWidget {
  const _Tab({required this.label, required this.count});

  final String label;
  final int count;

  @override
  Widget build(BuildContext context) => Tab(
    child: Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Text(label),
        AnimatedSize(
          duration: const Duration(milliseconds: 180),
          curve: Curves.easeOutCubic,
          child: count == 0
              ? const SizedBox.shrink()
              : Container(
                  margin: const EdgeInsets.only(left: 6),
                  padding: const EdgeInsets.symmetric(horizontal: 7, vertical: 1),
                  decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(999)),
                  child: Text(
                    '$count',
                    style: const TextStyle(fontSize: 11, fontWeight: FontWeight.w800, color: AppColors.forest),
                  ),
                ),
        ),
      ],
    ),
  );
}

class _ShelfFold extends StatelessWidget {
  const _ShelfFold({required this.root, required this.ticked, required this.open, required this.onToggle, required this.child});

  final Category root;
  final int ticked;
  final bool open;
  final VoidCallback onToggle;
  final Widget child;

  @override
  Widget build(BuildContext context) => Card(
    clipBehavior: Clip.antiAlias,
    child: Column(
      children: [
        InkWell(
          onTap: onToggle,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(14, 10, 10, 10),
            child: Row(
              children: [
                CategoryAvatar(category: root, size: 34),
                const SizedBox(width: 12),
                Expanded(
                  child: Text(
                    context.pick(root.name, root.nameBn),
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    style: const TextStyle(fontSize: 14, fontWeight: FontWeight.w700, color: AppColors.ink),
                  ),
                ),
                if (ticked > 0)
                  Container(
                    margin: const EdgeInsets.only(right: 6),
                    padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 2),
                    decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(999)),
                    child: Text(
                      '$ticked',
                      style: const TextStyle(fontSize: 12, fontWeight: FontWeight.w800, color: AppColors.forest),
                    ),
                  ),
                AnimatedRotation(
                  turns: open ? 0.5 : 0,
                  duration: const Duration(milliseconds: 240),
                  curve: Curves.easeOutCubic,
                  child: const Icon(Icons.expand_more_rounded, color: AppColors.muted),
                ),
              ],
            ),
          ),
        ),
        AnimatedSize(
          duration: const Duration(milliseconds: 260),
          curve: Curves.easeOutCubic,
          alignment: Alignment.topCenter,
          child: open
              ? Padding(
                  padding: const EdgeInsets.fromLTRB(14, 0, 14, 14),
                  child: Align(alignment: Alignment.centerLeft, child: child),
                )
              : const SizedBox(width: double.infinity),
        ),
      ],
    ),
  );
}

class _TickChip extends StatelessWidget {
  const _TickChip({required this.label, required this.selected, required this.onTap, this.icon});

  final String label;
  final IconData? icon;
  final bool selected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return AnimatedContainer(
      duration: const Duration(milliseconds: 180),
      decoration: BoxDecoration(
        color: selected ? AppColors.forest : Colors.white,
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: selected ? AppColors.forest : AppColors.line, width: 1.2),
      ),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          borderRadius: BorderRadius.circular(999),
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(12, 8, 14, 8),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                if (selected)
                  const Padding(
                    padding: EdgeInsets.only(right: 6),
                    child: Icon(Icons.check_rounded, size: 16, color: AppColors.lime),
                  )
                else if (icon != null)
                  Padding(
                    padding: const EdgeInsets.only(right: 6),
                    child: Icon(icon, size: 16, color: AppColors.forest),
                  ),
                Text(
                  label,
                  style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: selected ? Colors.white : AppColors.ink),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class _CategoryPill extends StatelessWidget {
  const _CategoryPill({required this.label, required this.isSelected, required this.onTap, this.category});

  final String label;
  final Category? category;
  final bool isSelected;
  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) {
    return AnimatedContainer(
      duration: const Duration(milliseconds: 180),
      decoration: BoxDecoration(
        color: isSelected ? AppColors.forest : Colors.white,
        borderRadius: BorderRadius.circular(22),
        boxShadow: [
          BoxShadow(
            color: AppColors.forest.withValues(alpha: isSelected ? 0.22 : 0.07),
            blurRadius: 10,
            offset: const Offset(0, 3),
          ),
        ],
      ),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          borderRadius: BorderRadius.circular(22),
          onTap: onTap,
          child: Padding(
            padding: const EdgeInsets.fromLTRB(6, 6, 14, 6),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                if (category == null)
                  Container(
                    width: 32,
                    height: 32,
                    decoration: BoxDecoration(shape: BoxShape.circle, color: isSelected ? AppColors.lime : AppColors.limeSoft),
                    child: const Icon(Icons.grid_view_rounded, color: AppColors.forest, size: 15),
                  )
                else
                  CategoryAvatar(category: category!, size: 32, filled: isSelected),
                const SizedBox(width: 8),
                Text(
                  label,
                  style: TextStyle(fontSize: 13, fontWeight: FontWeight.w600, color: isSelected ? Colors.white : AppColors.ink),
                ),
              ],
            ),
          ),
        ),
      ),
    );
  }
}

class ProductCard extends StatelessWidget {
  const ProductCard({super.key, required this.product, this.showSaving = false});

  final Product product;

  final bool showSaving;

  @override
  Widget build(BuildContext context) {
    final name = context.pick(product.name, product.nameBn);
    final brand = product.brandName == null ? null : context.pick(product.brandName!, product.brandNameBn);
    final unit = product.unitShortName == null ? null : context.pick(product.unitShortName!, product.unitShortNameBn);
    final brandLine = [if (brand != null) brand, if (unit != null) '($unit)'].join(' ');
    void open() => showProductSheet(context, product);

    return Card(
      clipBehavior: Clip.antiAlias,
      child: InkWell(
        onTap: open,
        child: Padding(
          padding: const EdgeInsets.all(10),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Expanded(
                child: ClipRRect(
                  borderRadius: BorderRadius.circular(12),
                  child: Stack(
                    fit: StackFit.expand,
                    children: [
                      ProductImage(url: product.imageUrl),
                      if (showSaving && product.hasSaving)
                        Positioned(
                          left: 8,
                          top: 8,
                          child: Container(
                            padding: const EdgeInsets.symmetric(horizontal: 8, vertical: 3),
                            decoration: BoxDecoration(color: AppColors.lime, borderRadius: BorderRadius.circular(8)),
                            child: Text(
                              localizeDigits('${product.discountPercent}% ${context.l10n.off}', context.isBangla),
                              style: const TextStyle(color: AppColors.forest, fontSize: 11, fontWeight: FontWeight.w800),
                            ),
                          ),
                        ),
                      // Staff only (shoppers are never told): the item scans, its barcode is on file.
                      if (product.hasBarcode)
                        Positioned(
                          right: 6,
                          top: 6,
                          child: Tooltip(
                            message: context.l10n.withBarcode,
                            child: Container(
                              padding: const EdgeInsets.all(3),
                              decoration: BoxDecoration(color: Colors.white.withValues(alpha: 0.92), borderRadius: BorderRadius.circular(7)),
                              child: Icon(Icons.qr_code_2_rounded, size: 16, color: AppColors.forest, semanticLabel: context.l10n.withBarcode),
                            ),
                          ),
                        ),
                    ],
                  ),
                ),
              ),
              const SizedBox(height: 8),
              if (brandLine.isNotEmpty)
                Text(
                  brandLine,
                  maxLines: 1,
                  overflow: TextOverflow.ellipsis,
                  style: const TextStyle(color: AppColors.muted, fontSize: 11, fontWeight: FontWeight.w600, height: 1.2),
                ),
              Text(
                name,
                maxLines: 1,
                overflow: TextOverflow.ellipsis,
                style: const TextStyle(fontWeight: FontWeight.w600, fontSize: 14, height: 1.3),
              ),
              Row(
                children: [
                  Expanded(
                    child: PriceLine(price: product.price, mrp: product.mrp, size: 15),
                  ),
                  if (product.hasVariant)
                    _OutlinedAdd(onTap: open)
                  else
                    AddControl(itemId: product.itemId, isSellable: product.isSellableOnline && product.isActive),
                ],
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _OutlinedAdd extends StatelessWidget {
  const _OutlinedAdd({required this.onTap});

  final VoidCallback onTap;

  @override
  Widget build(BuildContext context) => Material(
    color: Colors.white,
    shape: const CircleBorder(side: BorderSide(color: AppColors.forest, width: 1.5)),
    child: InkWell(
      customBorder: const CircleBorder(),
      onTap: onTap,
      child: const SizedBox(width: 34, height: 34, child: Icon(Icons.add, color: AppColors.forest, size: 20)),
    ),
  );
}

class _Message extends StatelessWidget {
  const _Message({required this.icon, required this.text, this.onRetry});

  final IconData icon;
  final String text;
  final VoidCallback? onRetry;

  @override
  Widget build(BuildContext context) {
    final theme = Theme.of(context);

    return Center(
      child: Padding(
        padding: const EdgeInsets.all(32),
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(icon, size: 40, color: theme.colorScheme.onSurfaceVariant),
            const SizedBox(height: 12),
            Text(
              text,
              textAlign: TextAlign.center,
              style: theme.textTheme.bodyMedium?.copyWith(color: theme.colorScheme.onSurfaceVariant),
            ),
            if (onRetry != null) ...[
              const SizedBox(height: 16),
              FilledButton.tonal(onPressed: onRetry, child: Text(context.l10n.retry)),
            ],
          ],
        ),
      ),
    );
  }
}

class _OfferBanners extends ConsumerStatefulWidget {
  const _OfferBanners();

  @override
  ConsumerState<_OfferBanners> createState() => _OfferBannersState();
}

class _OfferBannersState extends ConsumerState<_OfferBanners> {
  final _controller = PageController(viewportFraction: 0.92);

  /// The website shows two banners side by side and slides one step at a time.
  final _wideController = PageController(viewportFraction: 0.5);
  Timer? _timer;
  int _page = 0;
  bool _wide = false;

  /// How many stops the carousel has: every banner on a phone; on the website the last stop
  /// already shows the last two, so there is one fewer.
  int _stops(int count) => _wide ? count - 1 : count;

  PageController get _active => _wide ? _wideController : _controller;

  @override
  void initState() {
    super.initState();
    _timer = Timer.periodic(const Duration(seconds: 6), (_) {
      final count = ref.read(offerBannersProvider).value?.length ?? 0;
      final stops = _stops(count);
      if (stops < 2 || (_wide && count <= 2) || !_active.hasClients) return;
      _go((_page + 1) % stops);
    });
  }

  void _go(int page) => _active.animateToPage(page, duration: const Duration(milliseconds: 700), curve: Curves.easeInOutCubic);

  @override
  void dispose() {
    _timer?.cancel();
    _controller.dispose();
    _wideController.dispose();
    super.dispose();
  }

  Widget _dots(int stops) => Row(
        mainAxisAlignment: MainAxisAlignment.center,
        children: [
          for (var i = 0; i < stops; i++)
            GestureDetector(
              onTap: () => _go(i),
              child: AnimatedContainer(
                duration: const Duration(milliseconds: 220),
                margin: const EdgeInsets.symmetric(horizontal: 3),
                width: i == _page ? 18 : 6,
                height: 6,
                decoration: BoxDecoration(color: i == _page ? AppColors.forest : AppColors.line, borderRadius: BorderRadius.circular(3)),
              ),
            ),
        ],
      );

  @override
  Widget build(BuildContext context) {
    final banners = ref.watch(offerBannersProvider).value ?? const <OfferBanner>[];
    if (banners.isEmpty) return const SizedBox.shrink();

    final wide = isWide(context);
    if (wide != _wide) {
      _wide = wide;
      _page = 0;
    }

    // Three or more on the website: slide like the app, two in view at a time.
    if (wide && banners.length > 2) {
      return Padding(
        padding: const EdgeInsets.fromLTRB(10, 16, 10, 0),
        child: Column(
          children: [
            SizedBox(
              height: 128,
              child: PageView.builder(
                controller: _wideController,
                padEnds: false,
                itemCount: banners.length,
                onPageChanged: (i) => setState(() => _page = i.clamp(0, _stops(banners.length) - 1)),
                itemBuilder: (context, i) => Padding(
                  padding: const EdgeInsets.symmetric(horizontal: 6),
                  child: _Banner(banner: banners[i], index: i),
                ),
              ),
            ),
            const SizedBox(height: 8),
            _dots(_stops(banners.length)),
          ],
        ),
      );
    }

    if (wide) {
      return Padding(
        padding: const EdgeInsets.fromLTRB(16, 16, 16, 0),
        child: LayoutBuilder(
          builder: (context, constraints) {
            final width = banners.length == 1 ? constraints.maxWidth : (constraints.maxWidth - 12) / 2;
            return Wrap(
              spacing: 12,
              runSpacing: 12,
              children: [
                for (var i = 0; i < banners.length; i++)
                  SizedBox(
                    width: width,
                    height: 128,
                    child: _Banner(banner: banners[i], index: i),
                  ),
              ],
            );
          },
        ),
      );
    }

    return Padding(
      padding: const EdgeInsets.only(top: 12),
      child: Column(
        children: [
          SizedBox(
            height: 128,
            child: PageView.builder(
              controller: _controller,
              itemCount: banners.length,
              onPageChanged: (i) => setState(() => _page = i),
              itemBuilder: (context, i) => Padding(
                padding: const EdgeInsets.symmetric(horizontal: 5),
                child: _Banner(banner: banners[i], index: i),
              ),
            ),
          ),
          if (banners.length > 1) ...[
            const SizedBox(height: 8),
            _dots(banners.length),
          ],
        ],
      ),
    );
  }
}

class _Banner extends StatelessWidget {
  const _Banner({required this.banner, required this.index});

  final OfferBanner banner;
  final int index;

  static const _stubWidth = 84.0;

  @override
  Widget build(BuildContext context) {
    final l10n = context.l10n;
    final dark = index.isEven;
    final icon = switch (banner.kind) {
      'coupon' => Icons.confirmation_number_outlined,
      'delivery' => Icons.local_shipping_outlined,
      _ => Icons.local_offer_outlined,
    };
    final perforation = dark ? Colors.white.withValues(alpha: 0.45) : AppColors.forest.withValues(alpha: 0.35);

    return ClipPath(
      clipper: const _CouponClipper(stubWidth: _stubWidth),
      child: Material(
        color: Colors.transparent,
        child: InkWell(
          onTap: banner.code == null
              ? null
              : () {
                  Clipboard.setData(ClipboardData(text: banner.code!));
                  showToast(title: l10n.codeCopied(banner.code!), icon: Icons.content_copy_rounded);
                },
          child: Ink(
            decoration: BoxDecoration(
              gradient: LinearGradient(
                begin: Alignment.topLeft,
                end: Alignment.bottomRight,
                colors: dark ? const [AppColors.forest, AppColors.forestLight] : const [AppColors.limeSoft, Colors.white],
              ),
            ),
            child: CustomPaint(
              foregroundPainter: _CouponPainter(stubWidth: _stubWidth, perforation: perforation, border: dark ? null : AppColors.lime.withValues(alpha: 0.6)),
              child: Row(
                children: [
                  Expanded(
                    child: Padding(
                      padding: const EdgeInsets.fromLTRB(18, 14, 14, 14),
                      child: Column(
                        crossAxisAlignment: CrossAxisAlignment.start,
                        mainAxisAlignment: MainAxisAlignment.center,
                        children: [
                          Text(
                            context.pick(banner.title, banner.titleBn),
                            maxLines: 1,
                            overflow: TextOverflow.ellipsis,
                            style: TextStyle(color: dark ? AppColors.lime : AppColors.forest, fontSize: 26, fontWeight: FontWeight.w800, height: 1.1),
                          ),
                          const SizedBox(height: 6),
                          Text(
                            context.pick(banner.subtitle, banner.subtitleBn),
                            maxLines: 2,
                            overflow: TextOverflow.ellipsis,
                            style: TextStyle(
                              color: dark ? Colors.white.withValues(alpha: 0.88) : AppColors.ink.withValues(alpha: 0.8),
                              fontSize: 13,
                              height: 1.3,
                            ),
                          ),
                          if (banner.code != null) ...[
                            const SizedBox(height: 8),
                            Container(
                              padding: const EdgeInsets.symmetric(horizontal: 10, vertical: 4),
                              decoration: BoxDecoration(
                                color: dark ? Colors.white.withValues(alpha: 0.14) : AppColors.forest,
                                borderRadius: BorderRadius.circular(8),
                              ),
                              child: Text(
                                banner.code!,
                                style: TextStyle(color: dark ? Colors.white : AppColors.lime, fontWeight: FontWeight.w800, letterSpacing: 1),
                              ),
                            ),
                          ],
                        ],
                      ),
                    ),
                  ),
                  SizedBox(
                    width: _stubWidth,
                    child: Center(child: Icon(icon, size: 40, color: dark ? AppColors.lime.withValues(alpha: 0.9) : AppColors.forest.withValues(alpha: 0.4))),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

Path _couponPath(Size size, double stubWidth) {
  const radius = 20.0;
  const notch = 9.0;
  final x = size.width - stubWidth;
  final body = Path()..addRRect(RRect.fromRectAndRadius(Offset.zero & size, const Radius.circular(radius)));
  final bites = Path()
    ..addOval(Rect.fromCircle(center: Offset(x, 0), radius: notch))
    ..addOval(Rect.fromCircle(center: Offset(x, size.height), radius: notch));
  return Path.combine(PathOperation.difference, body, bites);
}

class _CouponClipper extends CustomClipper<Path> {
  const _CouponClipper({required this.stubWidth});

  final double stubWidth;

  @override
  Path getClip(Size size) => _couponPath(size, stubWidth);

  @override
  bool shouldReclip(_CouponClipper old) => old.stubWidth != stubWidth;
}

class _CouponPainter extends CustomPainter {
  const _CouponPainter({required this.stubWidth, required this.perforation, this.border});

  final double stubWidth;
  final Color perforation;
  final Color? border;

  @override
  void paint(Canvas canvas, Size size) {
    final x = size.width - stubWidth;
    final dash = Paint()
      ..color = perforation
      ..strokeWidth = 1.5
      ..strokeCap = StrokeCap.round;
    const dashLength = 5.0;
    const gap = 5.0;
    const inset = 14.0;
    for (var y = inset; y < size.height - inset; y += dashLength + gap) {
      canvas.drawLine(Offset(x, y), Offset(x, math.min(y + dashLength, size.height - inset)), dash);
    }
    if (border != null) {
      final stroke = Paint()
        ..color = border!
        ..style = PaintingStyle.stroke
        ..strokeWidth = 2;
      canvas.drawPath(_couponPath(size, stubWidth), stroke);
    }
  }

  @override
  bool shouldRepaint(_CouponPainter old) => old.stubWidth != stubWidth || old.perforation != perforation || old.border != border;
}

class _GridSkeleton extends ConsumerWidget {
  const _GridSkeleton();

  @override
  Widget build(BuildContext context, WidgetRef ref) {
    final waking = ref.watch(serverStateProvider) == ServerState.waking;

    return Column(
      children: [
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
        Expanded(child: _grid()),
      ],
    );
  }

  Widget _grid() {
    return GridView.builder(
      padding: const EdgeInsets.fromLTRB(16, 12, 16, 24),
      physics: const NeverScrollableScrollPhysics(),
      gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 150, mainAxisSpacing: 10, crossAxisSpacing: 10, childAspectRatio: 0.64),
      itemCount: 6,
      itemBuilder: (context, i) => const _CardSkeleton(),
    );
  }
}

/// A product card's shape while its content is on the way.
class _CardSkeleton extends StatelessWidget {
  const _CardSkeleton();

  @override
  Widget build(BuildContext context) => Card(
        child: Padding(
          padding: const EdgeInsets.all(12),
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              const Expanded(child: Skeleton(height: double.infinity, radius: 12)),
              const SizedBox(height: 12),
              const Skeleton(width: 120),
              const SizedBox(height: 6),
              const Skeleton(width: 70, height: 12),
              const SizedBox(height: 10),
              Row(children: [const Skeleton(width: 56, height: 18), const Spacer(), Skeleton(width: 36, height: 36, radius: 18)]),
            ],
          ),
        ),
      );
}

class ProductGrid extends StatelessWidget {
  const ProductGrid({super.key, required this.products});

  final List<Product> products;

  @override
  Widget build(BuildContext context) => GridView.builder(
    padding: const EdgeInsets.fromLTRB(16, 12, 16, BottomBar.clearance),
    gridDelegate: const SliverGridDelegateWithMaxCrossAxisExtent(maxCrossAxisExtent: 230, mainAxisSpacing: 12, crossAxisSpacing: 12, childAspectRatio: 0.74),
    itemCount: products.length,
    itemBuilder: (context, i) => ProductCard(product: products[i]),
  );
}
