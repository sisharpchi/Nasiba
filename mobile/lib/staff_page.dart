import 'package:material_ui/material_ui.dart';
import 'package:intl/intl.dart';

import 'l10n/generated/app_localizations.dart';
import 'staff_model.dart';
import 'staff_pickup_page.dart';
import 'staff_repository.dart';

class StaffPage extends StatefulWidget {
  const StaffPage({super.key, required this.model});

  final StaffModel model;

  @override
  State<StaffPage> createState() => _StaffPageState();
}

class _StaffPageState extends State<StaffPage> {
  final _token = TextEditingController();
  final _barcode = TextEditingController();
  int _section = 0;
  bool _showPublic = false;
  bool _searched = false;
  Json? _product;
  String? _message;

  StaffModel get model => widget.model;
  AppLocalizations get l => AppLocalizations.of(context)!;

  @override
  void dispose() {
    _token.dispose();
    _barcode.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return ListenableBuilder(
      listenable: model,
      builder: (context, _) => Scaffold(
        appBar: AppBar(
          title: Text(l.title),
          actions: [
            if (model.connected)
              IconButton(
                tooltip: l.reservations,
                icon: const Icon(Icons.qr_code_scanner),
                onPressed: model.busy
                    ? null
                    : () => Navigator.of(context).push(
                        MaterialPageRoute(
                          builder: (context) => StaffPickupPage(
                            repository: model.pickup,
                            branchId: model.repository.branchId,
                          ),
                        ),
                      ),
              ),
            if (model.connected)
              TextButton(
                onPressed: model.busy ? null : _disconnect,
                child: Text(l.disconnect),
              ),
          ],
        ),
        bottomNavigationBar: model.connected
            ? NavigationBar(
                selectedIndex: _section,
                onDestinationSelected: model.busy ? null : _navigate,
                destinations: [
                  NavigationDestination(
                    icon: const Icon(Icons.calendar_month_outlined),
                    label: l.schedule,
                  ),
                  NavigationDestination(
                    icon: const Icon(Icons.qr_code_2),
                    label: l.item,
                  ),
                  NavigationDestination(
                    icon: const Icon(Icons.shopping_bag_outlined),
                    label: l.bag,
                  ),
                  NavigationDestination(
                    icon: const Icon(Icons.inventory_2_outlined),
                    label: l.stock,
                  ),
                ],
              )
            : null,
        body: SafeArea(
          child: Center(
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 680),
              child: ListView(
                padding: const EdgeInsets.all(20),
                children: [
                  if (model.busy) const LinearProgressIndicator(),
                  if (model.error case final error?)
                    _notice(_error(error), error: true),
                  if (_message case final message?) _notice(message),
                  if (!model.connected)
                    ..._signIn()
                  else ...[
                    Text(
                      (model.inventory!['branch'] as Json)['name'] as String,
                      style: Theme.of(context).textTheme.headlineSmall,
                    ),
                    const SizedBox(height: 16),
                    ...switch (_section) {
                      0 => _schedule(),
                      1 => _items(),
                      2 => _bags(),
                      _ => _stock(),
                    },
                  ],
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  List<Widget> _signIn() => [
    TextField(
      controller: _token,
      decoration: InputDecoration(labelText: l.token),
      obscureText: true,
      autocorrect: false,
      enableSuggestions: false,
    ),
    const SizedBox(height: 12),
    FilledButton(
      onPressed: model.busy ? null : _connect,
      child: Text(l.connect),
    ),
  ];

  List<Widget> _schedule() {
    final windows = (model.inventory!['windows'] as List).cast<Json>();
    return [
      _action(l.openingHours, () => _setSchedule(openingHours: true)),
      _action(l.pickupWindow, () => _setSchedule(openingHours: false)),
      const SizedBox(height: 12),
      Text(l.scheduled, style: Theme.of(context).textTheme.titleMedium),
      if (windows.isEmpty) _notice(l.noSchedule),
      for (final window in windows)
        ListTile(
          leading: const Icon(Icons.event_available),
          title: Text(window['date'] as String),
          subtitle: Text(_interval(window)),
          contentPadding: EdgeInsets.zero,
        ),
    ];
  }

  List<Widget> _items() => [
    TextField(
      controller: _barcode,
      decoration: InputDecoration(labelText: l.barcode),
      keyboardType: TextInputType.number,
      enabled: !model.busy,
      onChanged: (_) => setState(() {
        _searched = false;
        _product = null;
        _message = null;
      }),
    ),
    const SizedBox(height: 8),
    _action(l.lookup, _lookUp),
    if (_product case final product?) ...[
      ListTile(
        contentPadding: EdgeInsets.zero,
        leading: const Icon(Icons.verified_outlined),
        title: Text(product['name'] as String),
        subtitle: Text(product['size'] as String),
      ),
      _action(l.publishItem, () => _publish(product: product)),
    ] else if (_searched) ...[
      _notice(l.unknown),
      _action(l.register, _register),
    ],
  ];

  List<Widget> _bags() => [_action(l.publishBag, _publish)];

  List<Widget> _stock() {
    final inventory = model.inventory!;
    final batches = (inventory['batches'] as List).cast<Json>();
    final bags = (inventory['bags'] as List).cast<Json>();
    final activeBags = bags
        .where((bag) => !(bag['offer'] as Json)['paused'])
        .toList();
    return [
      _action(l.refresh, _refreshStock),
      _action(l.customerView, _showPublicOffers),
      if (_showPublic) ...[
        Text(l.customerView, style: Theme.of(context).textTheme.titleMedium),
        if (model.publicOffers == null) _notice(l.noOffers),
        for (final kind in ['items', 'bags'])
          for (final offer
              in (model.publicOffers?[kind] as List? ?? []).cast<Json>())
            _stockTile(
              offer['details'] as Json,
              offer['available'] as int,
              subtitle: _interval(offer['pickup'] as Json),
            ),
      ],
      const Divider(),
      Text(l.stock, style: Theme.of(context).textTheme.titleMedium),
      for (final batch in batches)
        _stockTile(
          (batch['offer'] as Json)['details'] as Json,
          ((batch['offer'] as Json)['stock'] as Json)['available'] as int,
          subtitle: (batch['key'] as Json)['expiryDate'] as String,
          trailing: IconButton(
            onPressed:
                model.busy ||
                    (batch['offer'] as Json)['paused'] as bool ||
                    ((batch['offer'] as Json)['stock'] as Json)['available'] ==
                        0
                ? null
                : () => _transfer(batch['key'] as Json, activeBags),
            tooltip: l.transfer,
            icon: const Icon(Icons.move_to_inbox_outlined),
          ),
        ),
      for (final bag in bags)
        _stockTile(
          (bag['offer'] as Json)['details'] as Json,
          ((bag['offer'] as Json)['stock'] as Json)['available'] as int,
        ),
    ];
  }

  Widget _stockTile(
    Json details,
    int available, {
    String? subtitle,
    Widget? trailing,
  }) => ListTile(
    contentPadding: EdgeInsets.zero,
    title: Text('${details['name']} · ${l.available} $available'),
    subtitle: subtitle == null ? null : Text(subtitle),
    trailing: trailing,
  );

  Widget _action(String label, VoidCallback action) => Padding(
    padding: const EdgeInsets.only(bottom: 8),
    child: FilledButton.tonal(
      onPressed: model.busy ? null : action,
      child: Text(label),
    ),
  );

  Widget _notice(String message, {bool error = false}) => Padding(
    padding: const EdgeInsets.symmetric(vertical: 8),
    child: Semantics(
      liveRegion: true,
      child: Text(
        message,
        style: TextStyle(
          color: error ? Theme.of(context).colorScheme.error : null,
        ),
      ),
    ),
  );

  Future<void> _connect() async {
    final token = _token.text.trim();
    if (token.isEmpty) {
      _notify(l.invalid);
      return;
    }
    _token.clear();
    _notify(null);
    await model.connect(token);
  }

  void _disconnect() {
    _token.clear();
    _barcode.clear();
    _section = 0;
    _showPublic = false;
    _searched = false;
    _product = null;
    _message = null;
    model.disconnect();
  }

  void _navigate(int section) {
    setState(() {
      _section = section;
      _message = null;
    });
  }

  Future<void> _setSchedule({required bool openingHours}) async {
    final fields = await _form(
      openingHours ? l.openingHours : l.pickupWindow,
      {'date': l.date, 'start': l.start, 'end': l.end},
      l.save,
      validate: (v) =>
          _date(v['date']!) &&
          _time(v['start']!) &&
          _time(v['end']!) &&
          v['start']!.compareTo(v['end']!) < 0,
    );
    if (fields == null || !mounted) return;
    final updated = await _change(
      'PUT',
      openingHours ? '/opening-hours' : '/pickup-windows',
      {
        'date': fields['date'],
        (openingHours ? 'opens' : 'start'): "${fields['start']}:00",
        (openingHours ? 'closes' : 'end'): "${fields['end']}:00",
      },
    );
    if (updated && mounted) _notify(l.saved);
  }

  Future<void> _lookUp() async {
    final barcode = _barcode.text.trim();
    if (!RegExp(r'^[0-9]{1,32}$').hasMatch(barcode)) {
      _notify(l.invalid);
      return;
    }
    _notify(null);
    final product = await model.findProduct(barcode);
    if (!mounted) return;
    setState(() {
      _searched = model.error == null;
      _product = product;
    });
  }

  Future<void> _register() async {
    final barcode = _barcode.text.trim();
    final fields = await _form(l.register, {
      'name': l.name,
      'category': l.category,
      'size': l.size,
      'allergenInformation': l.allergens,
    }, l.save);
    if (fields == null || !mounted) return;
    _notify(null);
    final product = await model.registerProduct(barcode, fields);
    if (mounted && product != null) {
      setState(() => _product = product);
      _notify(l.registered);
    }
  }

  Future<void> _publish({Json? product}) async {
    final item = product != null;
    final heading = item ? l.publishItem : l.publishBag;
    final fields = await _form(
      heading,
      {
        if (!item) ...{
          'name': l.name,
          'category': l.category,
          'allergenInformation': l.allergens,
        },
        'date': l.date,
        if (item) 'expiry': l.expiry,
        'cutoff': l.cutoff,
        if (item) ...{
          'total': l.total,
          'allocated': l.allocated,
        } else
          'prepared': l.prepared,
        'price': l.price,
      },
      l.save,
      confirmation: item ? l.expiryChecked : null,
      validate: (v) {
        final price = num.tryParse(v['price']!.replaceAll(',', '.'));
        if (price == null ||
            !price.isFinite ||
            price <= 0 ||
            price > 1000000000 ||
            !_date(v['date']!) ||
            !_time(v['cutoff']!)) {
          return false;
        }
        if (!item) return _quantity(v['prepared']!) != null;
        final total = _quantity(v['total']!);
        final allocated = _quantity(v['allocated']!);
        return total != null &&
            allocated != null &&
            allocated <= total &&
            _date(v['expiry']!);
      },
    );
    if (fields == null || !mounted) return;
    final info = product ?? fields;
    final updated = await _change('POST', item ? '/batches' : '/bags', {
      'details': {
        'name': info['name'],
        'category': info['category'],
        'size': info['size'],
        'allergenInformation': info['allergenInformation'],
        'pickupDate': fields['date'],
        'safeCutoff': "${fields['date']}T${fields['cutoff']}:00",
      },
      if (item) ...{
        'batch': {
          'barcode': product['barcode'],
          'expiryDate': fields['expiry'],
        },
        'total': _quantity(fields['total']!),
        'allocated': _quantity(fields['allocated']!),
      } else
        'prepared': _quantity(fields['prepared']!),
      'unitPrice': num.parse(fields['price']!.replaceAll(',', '.')),
    });
    if (updated && mounted) _notify(l.published);
  }

  Future<void> _transfer(Json batch, List<Json> bags) async {
    if (bags.isEmpty) {
      _notify(l.noBag);
      return;
    }
    final id = await showDialog<String>(
      context: context,
      builder: (context) => SimpleDialog(
        title: Text(l.selectBag),
        children: [
          for (final bag in bags)
            SimpleDialogOption(
              onPressed: () => Navigator.pop(context, bag['id'] as String),
              child: Text(
                ((bag['offer'] as Json)['details'] as Json)['name'] as String,
              ),
            ),
        ],
      ),
    );
    if (id == null || !mounted) return;
    final updated = await _change('POST', '/transfers', {
      'batch': batch,
      'bagId': id,
    });
    if (updated && mounted) _notify(l.transferred);
  }

  Future<bool> _change(String method, String path, Json body) async {
    _notify(null);
    if (!await model.change(method, path, body) || !mounted) return false;
    await _refreshStock();
    return true;
  }

  Future<void> _refreshStock() async {
    if (await model.refresh() && mounted && _showPublic) {
      await model.loadPublicOffers();
    }
  }

  Future<void> _showPublicOffers() async {
    _notify(null);
    if (await model.loadPublicOffers() && mounted) {
      setState(() => _showPublic = true);
    }
  }

  Future<Map<String, String>?> _form(
    String title,
    Map<String, String> labels,
    String submit, {
    String? confirmation,
    bool Function(Map<String, String>)? validate,
  }) => showDialog<Map<String, String>>(
    context: context,
    builder: (_) => _StaffForm(
      title: title,
      labels: labels,
      submit: submit,
      confirmation: confirmation,
      validate: validate,
    ),
  );

  bool _date(String value) {
    if (!RegExp(r'^[0-9]{4}-[0-9]{2}-[0-9]{2}$').hasMatch(value)) return false;
    return DateFormat('yyyy-MM-dd', 'en').tryParseStrict(value) != null &&
        !value.startsWith('0000');
  }

  bool _time(String value) =>
      RegExp(r'^([01][0-9]|2[0-3]):[0-5][0-9]$').hasMatch(value);

  int? _quantity(String value) {
    final result = int.tryParse(value);
    return result != null && result > 0 && result <= 2147483647 ? result : null;
  }

  String _interval(Json window) =>
      "${window['date']} · ${(window['start'] as String).substring(0, 5)}–${(window['end'] as String).substring(0, 5)}";

  void _notify(String? text) => setState(() => _message = text);

  String _error(StaffFeedback feedback) => switch (feedback) {
    StaffFeedback.unauthorized => l.unauthorized,
    StaffFeedback.forbidden => l.forbidden,
    StaffFeedback.missing => l.missing,
    StaffFeedback.invalid => l.invalid,
    StaffFeedback.conflict => l.conflict,
    StaffFeedback.network => l.network,
  };
}

class _StaffForm extends StatefulWidget {
  const _StaffForm({
    required this.title,
    required this.labels,
    required this.submit,
    this.confirmation,
    this.validate,
  });

  final String title;
  final Map<String, String> labels;
  final String submit;
  final String? confirmation;
  final bool Function(Map<String, String>)? validate;

  @override
  State<_StaffForm> createState() => _StaffFormState();
}

class _StaffFormState extends State<_StaffForm> {
  late final _controllers = {
    for (final key in widget.labels.keys) key: TextEditingController(),
  };
  bool _confirmed = false;
  bool _invalid = false;

  @override
  void dispose() {
    for (final controller in _controllers.values) {
      controller.dispose();
    }
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l = AppLocalizations.of(context)!;
    return AlertDialog(
      title: Text(widget.title),
      scrollable: true,
      content: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          for (final entry in widget.labels.entries)
            Padding(
              padding: const EdgeInsets.only(bottom: 8),
              child: TextField(
                key: ValueKey(entry.key),
                controller: _controllers[entry.key],
                decoration: InputDecoration(labelText: entry.value),
              ),
            ),
          if (widget.confirmation case final confirmation?)
            CheckboxListTile(
              value: _confirmed,
              onChanged: (value) => setState(() => _confirmed = value ?? false),
              title: Text(confirmation),
              contentPadding: EdgeInsets.zero,
            ),
          if (_invalid)
            Text(
              l.invalid,
              style: TextStyle(color: Theme.of(context).colorScheme.error),
            ),
        ],
      ),
      actions: [
        TextButton(
          onPressed: () => Navigator.pop(context),
          child: Text(l.cancel),
        ),
        FilledButton(
          onPressed: widget.confirmation == null || _confirmed ? _submit : null,
          child: Text(widget.submit),
        ),
      ],
    );
  }

  void _submit() {
    final fields = _controllers.map(
      (key, value) => MapEntry(key, value.text.trim()),
    );
    if (fields.entries.any(
          (entry) => entry.key != 'allergenInformation' && entry.value.isEmpty,
        ) ||
        widget.validate?.call(fields) == false) {
      setState(() => _invalid = true);
      return;
    }
    Navigator.pop(context, fields);
  }
}
