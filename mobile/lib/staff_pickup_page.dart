import 'package:material_ui/material_ui.dart';
import 'package:mobile_scanner/mobile_scanner.dart';

import 'l10n/generated/app_localizations.dart';
import 'reservation_page.dart' show reservationStatus;
import 'reservation_repository.dart';
import 'staff_repository.dart' show Json;

class StaffPickupPage extends StatefulWidget {
  const StaffPickupPage({
    super.key,
    required this.repository,
    required this.branchId,
    this.readCode,
  });

  final ReservationRepository repository;
  final String branchId;
  final Future<String?> Function(BuildContext)? readCode;

  @override
  State<StaffPickupPage> createState() => _StaffPickupPageState();
}

class _StaffPickupPageState extends State<StaffPickupPage> {
  List<Json> _orders = [];
  Json? _scanned;
  String? _pickupToken;
  String? _message;
  bool _busy = false;
  bool _checked = false;

  String get _path => 'staff/branches/${widget.branchId}';
  AppLocalizations get l => AppLocalizations.of(context)!;

  @override
  void initState() {
    super.initState();
    _run(_refresh);
  }

  Future<void> _run(Future<void> Function() action) async {
    if (_busy) return;
    setState(() {
      _busy = true;
      _message = null;
    });
    try {
      await action();
    } on ReservationApiException catch (failure) {
      if (mounted) {
        setState(
          () => _message = switch (failure.status) {
            401 || 403 => l.forbidden,
            404 => l.reservationMissing,
            409 when failure.pickupStatus == 'Collected' => l.alreadyCollected,
            409 when failure.pickupStatus == 'AwaitingPayment' =>
              l.awaitingPayment,
            409 when failure.pickupStatus == 'Paid' => l.orderPaid,
            409 => l.pickupDenied,
            _ => l.reservationNetwork,
          },
        );
      }
    } on Exception {
      if (mounted) setState(() => _message = l.reservationNetwork);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _refresh() async {
    final orders = (await widget.repository.request(
      'GET',
      '$_path/reservations',
    ) as List).cast<Json>();
    if (mounted) setState(() => _orders = orders);
  }

  Future<void> _scan() async {
    final token =
        await (widget.readCode?.call(context) ??
            Navigator.of(context).push<String>(
              MaterialPageRoute(builder: (context) => const _ScannerPage()),
            ));
    if (token == null || !mounted) return;
    setState(() {
      _scanned = null;
      _checked = false;
      _pickupToken = null;
    });
    await _run(() async {
      final order = await widget.repository.request(
        'POST',
        '$_path/pickup/scan',
        {'token': token},
      ) as Json;
      if (!mounted) return;
      setState(() {
        _scanned = order;
        _pickupToken = token;
      });
    });
  }

  Future<void> _handover() async {
    await widget.repository.request('POST', '$_path/pickup/handover', {
      'token': _pickupToken,
      'goodsChecked': _checked,
    });
    if (!mounted) return;
    setState(() {
      _scanned = null;
      _pickupToken = null;
      _checked = false;
    });
    await _refresh();
    if (mounted) setState(() => _message = l.orderCollected);
  }

  Future<void> _orderAction(Json order, String action, [Json? body]) async {
    await widget.repository.request(
      'POST',
      '$_path/reservations/${order['id']}/$action',
      body,
    );
    if (!mounted) return;
    if (_scanned?['id'] == order['id']) {
      setState(() {
        _scanned = null;
        _pickupToken = null;
        _checked = false;
      });
    }
    await _refresh();
    if (mounted) setState(() => _message = l.saved);
  }

  Future<void> _cancelOrder(Json order) async {
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l.cancelOrder),
        content: Text(l.branchRefundConfirmation),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(l.close),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(l.confirm),
          ),
        ],
      ),
    );
    if (confirmed == true && mounted) {
      await _run(() => _orderAction(order, 'cancel'));
    }
  }

  Future<void> _recheck(Json order) async {
    final returnToSale = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l.recheckStock),
        content: Text(l.inspectStock),
        actions: [
          TextButton(
            onPressed: () => Navigator.pop(context),
            child: Text(l.close),
          ),
          TextButton(
            onPressed: () => Navigator.pop(context, false),
            child: Text(l.keepOutOfSale),
          ),
          FilledButton(
            onPressed: () => Navigator.pop(context, true),
            child: Text(l.returnToSale),
          ),
        ],
      ),
    );
    if (returnToSale != null && mounted) {
      await _run(
        () => _orderAction(order, 'stock-recheck', {
          'returnToSale': returnToSale,
        }),
      );
    }
  }

  @override
  Widget build(BuildContext context) => Scaffold(
    appBar: AppBar(
      title: Text(l.reservations),
      actions: [
        IconButton(
          tooltip: l.refresh,
          onPressed: _busy ? null : () => _run(_refresh),
          icon: const Icon(Icons.refresh),
        ),
      ],
    ),
    body: ListView(
      padding: const EdgeInsets.all(16),
      children: [
        if (_busy) const LinearProgressIndicator(),
        if (_message case final message?) Text(message),
        FilledButton.icon(
          onPressed: _busy ? null : _scan,
          icon: const Icon(Icons.qr_code_scanner),
          label: Text(l.scanPickup),
        ),
        if (_scanned case final scanned?) ...[
          Text(displayPickup(scanned['pickup'] as Json)),
          for (final line in reservationLines(scanned))
            Text('${line['name']} × ${(line['offer'] as Json)['quantity']}'),
          CheckboxListTile(
            value: _checked,
            title: Text(l.goodsChecked),
            onChanged: _busy
                ? null
                : (value) => setState(() => _checked = value ?? false),
          ),
          FilledButton(
            onPressed: _busy || !_checked ? null : () => _run(_handover),
            child: Text(l.recordHandover),
          ),
        ],
        if (_orders.isEmpty && !_busy) Text(l.noOrders),
        for (final order in _orders) ...[
          const Divider(),
          Text(reservationStatus(l, order['status'] as String)),
          Text(displayPickup(order['pickup'] as Json)),
          for (final line in reservationLines(order))
            Text('${line['name']} × ${(line['offer'] as Json)['quantity']}'),
          if (order['status'] == 'Paid')
            OutlinedButton(
              onPressed: _busy
                  ? null
                  : () => _run(() => _orderAction(order, 'ready')),
              child: Text(l.markReady),
            ),
          if (const {'Paid', 'Ready'}.contains(order['status']))
            OutlinedButton(
              onPressed: _busy ? null : () => _cancelOrder(order),
              child: Text(l.cancelOrder),
            ),
          if (const {'Cancelled', 'Expired'}.contains(order['status']) &&
              order['stockRecheck'] == null)
            OutlinedButton(
              onPressed: _busy ? null : () => _recheck(order),
              child: Text(l.recheckStock),
            ),
        ],
      ],
    ),
  );
}

class _ScannerPage extends StatefulWidget {
  const _ScannerPage();

  @override
  State<_ScannerPage> createState() => _ScannerPageState();
}

class _ScannerPageState extends State<_ScannerPage> {
  final _controller = MobileScannerController(
    formats: const [BarcodeFormat.qrCode],
  );
  bool _detected = false;

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final l = AppLocalizations.of(context)!;
    return Scaffold(
      appBar: AppBar(title: Text(l.scanPickup)),
      body: MobileScanner(
        controller: _controller,
        errorBuilder: (context, _) => Center(child: Text(l.cameraUnavailable)),
        onDetect: (capture) {
          final token = capture.barcodes
              .map((code) => code.rawValue)
              .whereType<String>()
              .where((value) => value.isNotEmpty)
              .firstOrNull;
          if (token == null || _detected || !mounted) return;
          _detected = true;
          Navigator.of(context).pop(token);
        },
      ),
    );
  }
}
