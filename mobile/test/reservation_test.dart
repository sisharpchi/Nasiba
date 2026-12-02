import 'dart:convert';

import 'package:cupertino_ui/cupertino_ui.dart'
    show GlobalCupertinoLocalizations;
import 'package:flutter_localizations/flutter_localizations.dart'
    show GlobalWidgetsLocalizations;
import 'package:flutter_test/flutter_test.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';
import 'package:material_ui/material_ui.dart';
import 'package:nasiba/l10n/generated/app_localizations.dart';
import 'package:nasiba/reservation_page.dart';
import 'package:nasiba/reservation_repository.dart';
import 'package:nasiba/staff_pickup_page.dart';
import 'package:qr_flutter/qr_flutter.dart';

const branch = 'a0000000-0000-4000-8000-000000000001';
const orderId = 'a0000000-0000-4000-8000-000000000002';
const code = 'a12a7e7e44de4a942a139f7b89f33cc4f0a2af4410205800d2d1f82044b7e3f0';
const orderPath = '/api/v1/branches/$branch/reservations';
const staffPath = '/api/v1/staff/branches/$branch';
const lines = [
  {
    'branchId': branch,
    'quantity': 2,
    'batch': {'barcode': '0123456789012', 'expiryDate': '2030-12-02'},
  },
  {
    'branchId': branch,
    'quantity': 1,
    'bagId': 'a0000000-0000-4000-8000-000000000003',
  },
];

Map<String, Object?> order(
  String status, {
  String? payment,
  bool refund = false,
}) => {
  'id': orderId,
  'branchId': branch,
  'pickup': {'date': '2030-12-02', 'start': '18:00:00', 'end': '20:00:00'},
  'holdUntil': '2030-12-02T12:59:00Z',
  'pickupToken': code,
  'status': status,
  'payments': [
    if (payment != null) {'status': payment},
  ],
  'refunds': [
    if (refund) {'status': 'Pending', 'amount': 31000},
  ],
  'total': 31000,
  'lines': [
    {'name': 'Kefir', 'offer': lines.first},
    {'name': 'Non', 'offer': lines.last},
  ],
};

http.Response reply(Object body, [int status = 200]) =>
    http.Response.bytes(utf8.encode(jsonEncode(body)), status);

Widget app(Widget page) => MaterialApp(
  locale: const Locale('uz'),
  localizationsDelegates: const [
    AppLocalizations.delegate,
    GlobalMaterialLocalizations.delegate,
    GlobalCupertinoLocalizations.delegate,
    GlobalWidgetsLocalizations.delegate,
  ],
  supportedLocales: AppLocalizations.supportedLocales,
  home: page,
);

void main() {
  testWidgets(
    'mixed request retries once, maintains QR, shows notices and refunds',
    (tester) async {
      await tester.binding.setSurfaceSize(const Size(420, 940));
      addTearDown(() => tester.binding.setSurfaceSize(null));
      final requests = <String>[];
      var state = 'AwaitingPayment';
      String? payment;
      final client = MockClient((request) async {
        expect(request.headers['Authorization'], 'Bearer customer-fixture');
        if (request.url.path == orderPath) {
          final body = jsonDecode(request.body) as Map;
          expect(body['lines'], lines);
          requests.add(body['requestId'] as String);
          return requests.length == 1
              ? http.Response('', 503)
              : reply(order(state), 201);
        }
        if (request.url.path.endsWith('/notifications')) {
          return reply(state == 'Ready' ? ['Ready'] : []);
        }
        if (request.url.path.endsWith('/cancellation')) {
          if (request.method == 'GET') {
            return reply({'eligible': true, 'refundAmount': 31000});
          }
          state = 'Cancelled';
          return reply(order(state, refund: true));
        }
        expect(request.url.path, '$orderPath/$orderId');
        return reply(order(state, payment: payment));
      });
      addTearDown(client.close);
      await tester.pumpWidget(
        app(
          ReservationPage(
            branchId: branch,
            address: 'Chilonzor, Namuna ko‘chasi',
            estimatedTotal: 31000,
            lines: lines,
            createRepository: (token) => ReservationRepository(
              Uri.parse('https://example.test'),
              client,
              token,
            ),
          ),
        ),
      );
      await tester.enterText(
        find.widgetWithText(TextField, 'Xaridor sinov tokeni'),
        'customer-fixture',
      );
      final hold = find.text('Band qilish');
      await tester.tap(hold);
      await tester.pumpAndSettle();
      expect(find.textContaining('Ulanish uzildi'), findsOneWidget);
      await tester.tap(hold);
      await tester.pumpAndSettle();
      expect(requests, hasLength(2));
      expect(requests.toSet(), hasLength(1));
      expect(find.text('Kefir × 2'), findsOneWidget);
      expect(find.text('Non × 1'), findsOneWidget);
      expect(find.text('2030-12-02 · 18:00–20:00'), findsOneWidget);
      final qr = find.descendant(
        of: find.byType(QrImageView),
        matching: find.byType(CustomPaint),
      );
      Future<List<int>> renderedQr() async {
        final painter = tester.widget<CustomPaint>(qr).painter! as QrPainter;
        return (await tester.runAsync(
          () async => (await painter.toImageData(180))!.buffer.asUint8List(),
        ))!;
      }

      final originalQr = await renderedQr();
      expect(originalQr, isNotEmpty);

      final refresh = find.byTooltip('Yangilash');
      for (final (newState, newPayment, label) in [
        (
          'AwaitingPayment',
          'Pending',
          'Click to‘lovni tekshirmoqda. Holatni yangilang.',
        ),
        ('AwaitingPayment', 'Failed', 'To‘lov o‘tmadi. Qayta urinib ko‘ring.'),
        ('Paid', 'Accepted', 'To‘langan · Filial tayyorlamoqda'),
        ('Ready', 'Accepted', 'Olib ketishga tayyor'),
      ]) {
        state = newState;
        payment = newPayment;
        await tester.tap(refresh);
        await tester.pumpAndSettle();
        expect(find.text(label), findsWidgets);
        expect(await renderedQr(), originalQr);
      }
      expect(find.byIcon(Icons.notifications_outlined), findsOneWidget);
      await tester.tap(find.text('Buyurtmani bekor qilish'));
      await tester.pump();
      await tester.pump(const Duration(milliseconds: 300));
      expect(find.textContaining('Qaytariladigan summa'), findsOneWidget);
      await tester.tap(find.text('Tasdiqlash'));
      await tester.pumpAndSettle();
      expect(find.textContaining('Qaytarish kutilmoqda'), findsOneWidget);
      expect(find.byType(QrImageView), findsNothing);
    },
  );

  testWidgets('staff verifies the scan before recording one checked handover', (
    tester,
  ) async {
    var scans = 0;
    var handovers = 0;
    final client = MockClient((request) async {
      expect(request.headers['Authorization'], 'Bearer staff-fixture');
      if (request.url.path == '$staffPath/reservations') return reply([]);
      final body = jsonDecode(request.body) as Map;
      expect(body['token'], code);
      if (request.url.path == '$staffPath/pickup/scan') {
        scans++;
        return switch (scans) {
          1 => reply({'pickupStatus': 'AwaitingPayment'}, 409),
          2 => reply(order('Ready')),
          _ => reply({'pickupStatus': 'Collected'}, 409),
        };
      }
      expect(request.url.path, '$staffPath/pickup/handover');
      expect(body['goodsChecked'], isTrue);
      handovers++;
      return reply(order('Collected'));
    });
    addTearDown(client.close);
    await tester.pumpWidget(
      app(
        StaffPickupPage(
          repository: ReservationRepository(
            Uri.parse('https://example.test'),
            client,
            'staff-fixture',
          ),
          branchId: branch,
          readCode: (_) async => code,
        ),
      ),
    );
    await tester.pumpAndSettle();
    final scan = find.text('QR kodni skanerlash');
    await tester.tap(scan);
    await tester.pumpAndSettle();
    expect(find.text('To‘lov kutilmoqda'), findsOneWidget);
    await tester.tap(scan);
    await tester.pumpAndSettle();
    expect(find.text('Kefir × 2'), findsOneWidget);
    final handover = find.widgetWithText(
      FilledButton,
      'Topshirilganini qayd etish',
    );
    expect(tester.widget<FilledButton>(handover).onPressed, isNull);
    await tester.tap(find.byType(CheckboxListTile));
    await tester.pumpAndSettle();
    await tester.tap(handover);
    await tester.pumpAndSettle();
    expect(find.text('Topshirildi'), findsOneWidget);
    expect(handover, findsNothing);
    await tester.tap(scan);
    await tester.pumpAndSettle();
    expect(find.text('Buyurtma avval topshirilgan.'), findsOneWidget);
    expect(handovers, 1);
  });
  testWidgets(
    'branch cancellation and stock return require explicit confirmation',
    (tester) async {
      var state = 'Ready';
      final actions = <String>[];
      final client = MockClient((request) async {
        if (request.method == 'GET') {
          expect(request.url.path, '$staffPath/reservations');
          return reply(state == 'Closed' ? [] : [order(state)]);
        }
        actions.add(request.url.pathSegments.last);
        if (state == 'Ready') {
          expect(actions.last, 'cancel');
          state = 'Cancelled';
        } else {
          expect(actions.last, 'stock-recheck');
          expect(jsonDecode(request.body), {'returnToSale': true});
          state = 'Closed';
        }
        return http.Response('', 204);
      });
      addTearDown(client.close);
      await tester.pumpWidget(
        app(
          StaffPickupPage(
            repository: ReservationRepository(
              Uri.parse('https://example.test'),
              client,
              'staff-fixture',
            ),
            branchId: branch,
          ),
        ),
      );
      await tester.pumpAndSettle();
      await tester.tap(find.text('Buyurtmani bekor qilish'));
      await tester.pumpAndSettle();
      expect(actions, isEmpty);
      expect(find.textContaining('to‘liq qaytarish'), findsOneWidget);
      await tester.tap(find.text('Tasdiqlash'));
      await tester.pumpAndSettle();
      expect(find.text('Buyurtma bekor qilindi'), findsOneWidget);
      await tester.tap(find.text('Qoldiqni tekshirish'));
      await tester.pumpAndSettle();
      expect(actions, ['cancel']);
      await tester.tap(find.text('Sotuvga qaytarish'));
      await tester.pumpAndSettle();
      expect(actions, ['cancel', 'stock-recheck']);
      expect(find.text('Navbatda buyurtmalar yo‘q.'), findsOneWidget);
    },
  );
}
