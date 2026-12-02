import 'package:flutter/foundation.dart';
import 'package:material_ui/material_ui.dart';
import 'package:qr_flutter/qr_flutter.dart';
import 'package:url_launcher/url_launcher.dart';
import 'package:uuid/uuid.dart';

import 'l10n/generated/app_localizations.dart';
import 'reservation_repository.dart';
import 'staff_repository.dart' show Json;

class ReservationPage extends StatefulWidget {
  const ReservationPage({
    super.key,
    required this.branchId,
    required this.address,
    this.pickup,
    this.onReserved,
    required this.createRepository,
    required this.lines,
    required this.estimatedTotal,
  });

  final String branchId;
  final String address;
  final String? pickup;
  final VoidCallback? onReserved;
  final ReservationRepository Function(String token) createRepository;
  final List<Json> lines;
  final num estimatedTotal;

  @override
  State<ReservationPage> createState() => _ReservationPageState();
}

class _ReservationPageState extends State<ReservationPage>
    with WidgetsBindingObserver {
  final _token = TextEditingController();
  final _reference = TextEditingController();
  final _branch = TextEditingController();
  String? _activeBranch;
  final String _requestId = const Uuid().v4();
  ReservationRepository? _api;
  Json? _order;
  List<String> _notices = [];
  String? _error;
  bool _busy = false;

  String get _root =>
      'branches/${_activeBranch ?? widget.branchId}/reservations';
  String get _path => '$_root/${_order!['id']}';
  AppLocalizations get l => AppLocalizations.of(context)!;

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _token.dispose();
    _reference.dispose();
    _branch.dispose();
    super.dispose();
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    if (state == AppLifecycleState.resumed && _order != null) {
      _run(_refresh);
    }
  }

  Future<void> _run(Future<void> Function() action) async {
    if (_busy) return;
    setState(() {
      _busy = true;
      _error = null;
    });
    try {
      await action();
    } on ReservationApiException catch (failure) {
      if (mounted) {
        setState(
          () => _error = switch (failure.status) {
            401 || 403 => l.customerUnauthorized,
            404 => l.reservationMissing,
            409 => l.reservationConflict,
            _ => l.reservationNetwork,
          },
        );
      }
    } on Exception {
      if (mounted) setState(() => _error = l.reservationNetwork);
    } finally {
      if (mounted) setState(() => _busy = false);
    }
  }

  Future<void> _open({required bool create}) async {
    final token = _token.text.trim();
    final reference = _reference.text.trim();
    final branch = widget.branchId.isEmpty
        ? _branch.text.trim()
        : widget.branchId;
    if (token.isEmpty ||
        (!create && !Uuid.isValidUUIDFormat(fromString: reference))) {
      setState(() => _error = l.invalid);
      return;
    }
    final api = widget.createRepository(token);
    final order =
        (await (create
                ? api.request('POST', _root, {
                    'requestId': _requestId,
                    'lines': widget.lines,
                  })
                : api.request(
                    'GET',
                    'branches/$branch/reservations/$reference',
                  )))
            as Json;
    if (!mounted) return;
    setState(() {
      _api = api;
      _activeBranch = branch;
      _order = order;
      _token.clear();
      _reference.clear();
      _branch.clear();
    });
    if (create) widget.onReserved?.call();
    await _loadNotices();
  }

  Future<void> _loadNotices() async {
    final notices = (await _api!.request('GET', '$_path/notifications') as List)
        .cast<String>();
    if (mounted) setState(() => _notices = notices);
  }

  Future<void> _refresh() async {
    final order = (await _api!.request('GET', _path)) as Json;
    if (!mounted) return;
    setState(() => _order = order);
    await _loadNotices();
  }

  Future<void> _checkout() async {
    final checkout =
        (await _api!.request('GET', '$_path/click-checkout')) as Json;
    if (!mounted) return;
    final uri = Uri.tryParse(checkout['url'] as String);
    if (uri == null ||
        uri.scheme != 'https' ||
        uri.host != 'my.click.uz' ||
        uri.userInfo.isNotEmpty ||
        !await launchUrl(uri, mode: LaunchMode.externalApplication)) {
      if (mounted) setState(() => _error = l.checkoutUnavailable);
    }
  }

  Future<void> _cancel() async {
    final preview = (await _api!.request('GET', '$_path/cancellation')) as Json;
    if (!mounted) return;
    if (preview['eligible'] != true) {
      await _refresh();
      if (mounted) setState(() => _error = l.cancellationUnavailable);
      return;
    }
    final amount = preview['refundAmount'] as num;
    final confirmed = await showDialog<bool>(
      context: context,
      builder: (context) => AlertDialog(
        title: Text(l.cancelOrder),
        content: Text(
          amount > 0
              ? l.refundPreview(l.offerPrice(amount))
              : l.noRefundPreview,
        ),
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
    if (confirmed != true || !mounted) return;
    try {
      final order =
          (await _api!.request('POST', '$_path/cancellation')) as Json;
      if (mounted) setState(() => _order = order);
      await _loadNotices();
    } on ReservationApiException catch (failure) {
      if (failure.status != 409) rethrow;
      await _refresh();
      if (mounted) setState(() => _error = l.cancellationUnavailable);
    }
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: !_busy,
      child: Scaffold(
        appBar: AppBar(
          title: Text(l.reservations),
          actions: [
            if (_order != null)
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
            if (_error case final error?)
              Text(
                error,
                style: TextStyle(color: Theme.of(context).colorScheme.error),
              ),
            if (widget.address.isNotEmpty) Text(widget.address),
            if (_order case final order?)
              ..._details(order)
            else if (kDebugMode) ...[
              if (widget.lines.isNotEmpty) ...[
                Text(l.offerPrice(widget.estimatedTotal)),
                if (widget.pickup case final pickup?) Text(pickup),
              ],
              TextField(
                controller: _token,
                enabled: !_busy,
                obscureText: true,
                autocorrect: false,
                enableSuggestions: false,
                decoration: InputDecoration(labelText: l.customerTestToken),
              ),
              if (widget.lines.isNotEmpty)
                FilledButton(
                  onPressed: _busy
                      ? null
                      : () => _run(() => _open(create: true)),
                  child: Text(l.reserve),
                ),
              const SizedBox(height: 16),
              if (widget.branchId.isEmpty)
                TextField(
                  controller: _branch,
                  enabled: !_busy,
                  decoration: InputDecoration(labelText: l.branchReference),
                ),
              TextField(
                controller: _reference,
                enabled: !_busy,
                decoration: InputDecoration(labelText: l.reservationReference),
              ),
              OutlinedButton(
                onPressed: _busy
                    ? null
                    : () => _run(() => _open(create: false)),
                child: Text(l.openOrder),
              ),
            ] else
              Text(l.customerAccessPending),
          ],
        ),
      ),
    );
  }

  List<Widget> _details(Json order) {
    final state = order['status'] as String;
    final payments = (order['payments'] as List).cast<Json>();
    final payment = payments.lastOrNull?['status'];
    final active = const {'AwaitingPayment', 'Paid', 'Ready'}.contains(state);
    return [
      Text(
        reservationStatus(l, state, payment),
        style: Theme.of(context).textTheme.titleLarge,
      ),
      SelectableText('${l.reservationReference} · ${order['id']}'),
      SelectableText('${l.branchReference} · ${order['branchId']}'),
      Text(displayPickup(order['pickup'] as Json)),
      for (final line in reservationLines(order))
        Text('${line['name']} × ${(line['offer'] as Json)['quantity']}'),
      Text(l.offerPrice(order['total'] as num)),
      for (final notice in _notices)
        if (notice == 'Ready' || notice == 'BranchCancellation')
          ListTile(
            leading: const Icon(Icons.notifications_outlined),
            title: Text(notice == 'Ready' ? l.orderReady : l.branchCancelled),
          ),
      if (order['closureReason'] case 'MissedPickup') Text(l.missedPickup),
      for (final refund in (order['refunds'] as List).cast<Json>())
        Text(
          refund['status'] == 'Pending'
              ? l.pendingRefund(l.offerPrice(refund['amount'] as num))
              : l.refundPreview(l.offerPrice(refund['amount'] as num)),
        ),
      if (active) ...[
        Center(
          child: QrImageView(
            data: order['pickupToken'] as String,
            size: 232,
            backgroundColor: const Color(0xffffffff),
            semanticsLabel: l.pickupQr,
          ),
        ),
        if (state != 'Ready') Text(l.qrWait),
        OutlinedButton(
          onPressed: _busy ? null : () => _run(_cancel),
          child: Text(l.cancelOrder),
        ),
      ],
      if (state == 'AwaitingPayment') ...[
        Text(
          l.payDeadline(
            DateTime.parse(order['holdUntil'] as String)
                .toLocal()
                .toString()
                .substring(0, 16),
          ),
        ),
        if (payment != 'Pending')
          FilledButton(
            onPressed: _busy ? null : () => _run(_checkout),
            child: Text(l.clickPay),
          ),
      ],
    ];
  }
}

String reservationStatus(AppLocalizations l, String state, [Object? payment]) =>
    switch (state) {
      'AwaitingPayment' when payment == 'Pending' => l.paymentPending,
      'AwaitingPayment' when payment == 'Failed' => l.paymentFailed,
      'AwaitingPayment' => l.awaitingPayment,
      'Paid' => l.orderPaid,
      'Ready' => l.orderReady,
      'Cancelled' => l.orderCancelled,
      'Expired' => l.orderExpired,
      'Collected' => l.orderCollected,
      _ => state,
    };
