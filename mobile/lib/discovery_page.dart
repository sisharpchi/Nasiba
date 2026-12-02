import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';

import 'discovery_repository.dart';
import 'l10n/generated/app_localizations.dart';
import 'reservation_page.dart';
import 'reservation_repository.dart';

class DiscoveryPage extends StatefulWidget {
  const DiscoveryPage({super.key, required this.repository});

  final DiscoveryRepository repository;

  @override
  State<DiscoveryPage> createState() => _DiscoveryPageState();
}

class _DiscoveryPageState extends State<DiscoveryPage> {
  List<PublicOffer> _offers = [];
  bool _loading = false;
  bool _failed = false;
  String _area = '';
  OfferKind? _kind;
  String? _category;
  String? _selected;
  final _cart = <String, (PublicOffer, int)>{};

  @override
  void initState() {
    super.initState();
    _refresh();
  }

  Future<void> _refresh() async {
    if (_loading) return;
    setState(() {
      _loading = true;
      _failed = false;
    });
    try {
      final offers = await widget.repository.offers();
      if (!mounted) return;
      setState(() {
        _offers = offers;
        if (!offers.any((offer) => offer.category == _category)) {
          _category = null;
        }
      });
    } on Exception {
      if (mounted) setState(() => _failed = true);
    } finally {
      if (mounted) setState(() => _loading = false);
    }
  }

  @override
  Widget build(BuildContext context) {
    final strings = AppLocalizations.of(context)!;
    final categories =
        _offers
            .map((offer) => offer.category)
            .whereType<String>()
            .toSet()
            .toList()
          ..sort();
    final visible = _offers.where(
      (offer) =>
          offer.matchesArea(_area) &&
          (_kind == null || offer.kind == _kind) &&
          (_category == null || offer.category == _category),
    );
    final selected = _offers
        .where((offer) => offer.key == _selected)
        .firstOrNull;
    return PopScope(
      canPop: _selected == null,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop && _selected != null) setState(() => _selected = null);
      },
      child: Scaffold(
        appBar: AppBar(
          title: Text(
            _selected == null
                ? strings.discover
                : selected?.name ?? strings.offerDetails,
          ),
          leading: _selected == null
              ? null
              : BackButton(onPressed: () => setState(() => _selected = null)),
          actions: [
            if (kDebugMode) ...[
              IconButton(
                tooltip: strings.reservations,
                onPressed: () => _openOrder(),
                icon: const Icon(Icons.receipt_long_outlined),
              ),
              if (_cart.isNotEmpty)
                IconButton(
                  tooltip: strings.cart,
                  onPressed: _showCart,
                  icon: const Icon(Icons.shopping_basket_outlined),
                ),
            ],
            IconButton(
              tooltip: strings.refresh,
              onPressed: _loading ? null : _refresh,
              icon: const Icon(Icons.refresh),
            ),
          ],
        ),
        body: ListView(
          padding: const EdgeInsets.all(16),
          children: [
            if (_loading) const LinearProgressIndicator(),
            if (_failed)
              Padding(
                padding: const EdgeInsets.only(bottom: 12),
                child: Text(strings.discoveryOffline),
              ),
            if (_selected != null)
              if (selected != null)
                ..._details(selected, strings)
              else
                Text(strings.offerUnavailable)
            else ...[
              TextField(
                key: const ValueKey('manual-area'),
                controller: _areaController,
                decoration: InputDecoration(labelText: strings.manualArea),
                onChanged: (value) => setState(() => _area = value),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<OfferKind>(
                initialValue: _kind,
                decoration: InputDecoration(labelText: strings.offerType),
                items: [
                  DropdownMenuItem(value: null, child: Text(strings.allOffers)),
                  DropdownMenuItem(
                    value: OfferKind.items,
                    child: Text(strings.item),
                  ),
                  DropdownMenuItem(
                    value: OfferKind.bags,
                    child: Text(strings.bag),
                  ),
                ],
                onChanged: (value) => setState(() => _kind = value),
              ),
              const SizedBox(height: 12),
              DropdownButtonFormField<String>(
                key: ValueKey(
                  _category == null ? 'all-categories' : 'selected-category',
                ),
                initialValue: _category,
                isExpanded: true,
                decoration: InputDecoration(labelText: strings.category),
                items: [
                  DropdownMenuItem(
                    value: null,
                    child: Text(strings.allCategories),
                  ),
                  for (final category in categories)
                    DropdownMenuItem(value: category, child: Text(category)),
                ],
                onChanged: (value) => setState(() => _category = value),
              ),
              if (visible.isEmpty && !_loading && !_failed)
                Padding(
                  padding: const EdgeInsets.only(top: 16),
                  child: Text(strings.noOffers),
                ),
              for (final offer in visible)
                ListTile(
                  contentPadding: EdgeInsets.zero,
                  leading: Icon(
                    offer.kind == OfferKind.items
                        ? Icons.local_grocery_store_outlined
                        : Icons.shopping_bag_outlined,
                  ),
                  title: Text(offer.name),
                  subtitle: Text(
                    '${offer.branchName}\n${offer.address}\n${strings.offerCount(offer.available)} · ${strings.offerPrice(offer.price)}',
                  ),
                  trailing: const Icon(Icons.chevron_right),
                  onTap: () => setState(() => _selected = offer.key),
                ),
            ],
          ],
        ),
      ),
    );
  }

  void _add(PublicOffer offer) {
    final strings = AppLocalizations.of(context)!;
    final first = _cart.values.firstOrNull?.$1;
    if (first != null &&
        (first.branchId != offer.branchId || first.pickup != offer.pickup)) {
      ScaffoldMessenger.of(context)
          .showSnackBar(SnackBar(content: Text(strings.samePickup)));
      return;
    }
    final next = (_cart[offer.key]?.$2 ?? 0) + 1;
    if (next > offer.available) {
      ScaffoldMessenger.of(context).showSnackBar(
        SnackBar(content: Text(strings.offerCount(offer.available))),
      );
      return;
    }
    setState(() => _cart[offer.key] = (offer, next));
    ScaffoldMessenger.of(context).showSnackBar(
      SnackBar(content: Text(strings.addedToOrder(offer.name, next))),
    );
  }

  Future<void> _showCart() async {
    final strings = AppLocalizations.of(context)!;
    final selected = await showModalBottomSheet<bool>(
      context: context,
      builder: (context) => SafeArea(
        child: StatefulBuilder(
          builder: (context, update) {
            return ListView(
              shrinkWrap: true,
              padding: const EdgeInsets.all(16),
              children: [
                Text(
                  strings.cart,
                  style: Theme.of(context).textTheme.titleLarge,
                ),
                for (final (offer, quantity) in _cart.values)
                  ListTile(
                    title: Text('${offer.name} × $quantity'),
                    subtitle: Text(strings.offerPrice(offer.price * quantity)),
                    trailing: IconButton(
                      tooltip: strings.removeLine,
                      icon: const Icon(Icons.remove_circle_outline),
                      onPressed: () {
                        setState(() {
                          if (quantity == 1) {
                            _cart.remove(offer.key);
                          } else {
                            _cart[offer.key] = (offer, quantity - 1);
                          }
                        });
                        update(() {});
                      },
                    ),
                  ),
                FilledButton(
                  onPressed: _cart.isEmpty
                      ? null
                      : () => Navigator.pop(context, true),
                  child: Text(strings.reserve),
                ),
              ],
            );
          },
        ),
      ),
    );
    if (selected == true && mounted) await _openOrder(create: true);
  }

  Future<void> _openOrder({bool create = false}) async {
    final lines = create ? _cart.values.toList() : <(PublicOffer, int)>[];
    final branch = lines.firstOrNull?.$1;
    var reserved = false;
    await Navigator.of(context).push<void>(
      MaterialPageRoute(
        builder: (context) => ReservationPage(
          branchId: branch?.branchId ?? '',
          address: branch?.address ?? '',
          pickup: branch?.pickup,
          onReserved: () => reserved = true,
          createRepository: (token) => ReservationRepository(
            widget.repository.base,
            widget.repository.client,
            token,
          ),
          lines: [
            for (final (offer, quantity) in lines)
              <String, dynamic>{
                'branchId': offer.branchId,
                if (offer.batch case final batch?)
                  'batch': batch
                else
                  'bagId': offer.data['id'],
                'quantity': quantity,
              },
          ],
          estimatedTotal: lines.fold<num>(
            0,
            (total, line) => total + line.$1.price * line.$2,
          ),
        ),
      ),
    );
    if (reserved && mounted) {
      setState(_cart.clear);
      await _refresh();
    }
  }

  final _areaController = TextEditingController();

  @override
  void dispose() {
    _areaController.dispose();
    super.dispose();
  }

  List<Widget> _details(PublicOffer offer, AppLocalizations strings) => [
    Text(offer.kind == OfferKind.items ? strings.item : strings.bag),
    Text(offer.branchName),
    Text(offer.address),
    Text(strings.offerPrice(offer.price)),
    Text(strings.offerCount(offer.available)),
    Text('${strings.pickupWindow}\n${offer.pickup}'),
    if (offer.category case final category?)
      Text('${strings.category} · $category'),
    if (offer.size case final size?) Text('${strings.size} · $size'),
    if (offer.expiry case final expiry?) Text(strings.packageExpiry(expiry)),
    if (offer.kind == OfferKind.bags) Text(strings.variableContents),
    Text(strings.offerAllergens(offer.allergens ?? strings.allergensUnknown)),
    if (kDebugMode)
      FilledButton(
        onPressed: _failed || _loading ? null : () => _add(offer),
        child: Text(strings.addToOrder),
      ),
  ];
}
