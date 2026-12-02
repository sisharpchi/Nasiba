import 'dart:async';
import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:http/http.dart' as http;
import 'package:http/testing.dart';
import 'package:material_ui/material_ui.dart';
import 'package:nasiba/discovery_repository.dart';
import 'package:nasiba/main.dart';

const windows = {'date': '2030-12-02', 'start': '18:00:00', 'end': '20:00:00'};

String listings(int units) => jsonEncode([
  {
    'branch': {
      'id': 'branch',
      'name': 'Sinov filiali',
      'address': 'Chilonzor, Namuna ko‘chasi',
    },
    'items': [
      if (units > 0)
        {
          'batch': {'barcode': '0123456789012', 'expiryDate': '2030-12-02'},
          'details': {'name': 'Kefir', 'size': '500 ml', 'category': 'Sut'},
          'pickup': windows,
          'available': units,
          'unitPrice': 8000,
        },
    ],
    'bags': [
      {
        'id': 'bag',
        'details': {
          'name': 'Non to‘plami',
          'category': 'Non',
          'allergenInformation': 'Bug‘doy',
        },
        'pickup': windows,
        'available': 4,
        'unitPrice': 15000,
      },
    ],
  },
]);

void main() {
  testWidgets('lists, filters and opens bakery bag details', (tester) async {
    await tester.pumpWidget(
      NasibaApp(
        discovery: DiscoveryRepository(
          Uri.parse('https://example.test'),
          MockClient((request) async {
            expect(request.url.path, '/api/v1/offers');
            expect(request.headers['Authorization'], isNull);
            return http.Response(
              listings(3),
              200,
              headers: {'content-type': 'application/json; charset=utf-8'},
            );
          }),
        ),
      ),
    );
    await tester.pumpAndSettle();
    expect(find.text('Kefir'), findsOneWidget);
    expect(find.text('Non to‘plami'), findsOneWidget);
    final area = find.byKey(const ValueKey('manual-area'));
    await tester.enterText(area, 'Yunusobod');
    await tester.pumpAndSettle();
    expect(find.text('Hozircha takliflar yo‘q.'), findsOneWidget);
    await tester.enterText(area, '  CHILONZOR  ');
    await tester.pumpAndSettle();
    await tester.tap(find.text('Barcha takliflar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('To‘plam').last);
    await tester.pumpAndSettle();
    expect(find.text('Kefir'), findsNothing);
    await tester.tap(find.text('Barcha toifalar'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Sut').last);
    await tester.pumpAndSettle();
    expect(find.text('Hozircha takliflar yo‘q.'), findsOneWidget);
    await tester.tap(find.text('Sut'));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Non').last);
    await tester.pumpAndSettle();
    await tester.tap(find.text('Non to‘plami'));
    await tester.pumpAndSettle();
    expect(find.text('Toifasi · Non'), findsOneWidget);
    expect(find.text('Mavjud 4'), findsOneWidget);
    expect(find.text('Allergenlar · Bug‘doy'), findsOneWidget);
    expect(find.textContaining('tarkibi'), findsOneWidget);
    expect(find.textContaining('2030-12-02 · 18:00–20:00'), findsOneWidget);
    expect(find.text('Chilonzor, Namuna ko‘chasi'), findsOneWidget);
    expect(find.textContaining('so‘m'), findsOneWidget);
  });

  testWidgets('refresh keeps address offline and notices removed stock', (
    tester,
  ) async {
    final first = Completer<http.Response>();
    var call = 0;
    await tester.pumpWidget(
      NasibaApp(
        discovery: DiscoveryRepository(
          Uri.parse('https://example.test'),
          MockClient(
            (_) async => switch (call++) {
              0 => first.future,
              1 => http.Response('', 503),
              2 => http.Response.bytes(utf8.encode(listings(2)), 200),
              _ => http.Response.bytes(utf8.encode(listings(0)), 200),
            },
          ),
        ),
      ),
    );
    expect(find.byType(LinearProgressIndicator), findsOneWidget);
    first.complete(http.Response.bytes(utf8.encode(listings(3)), 200));
    await tester.pumpAndSettle();
    await tester.tap(find.text('Kefir'));
    await tester.pumpAndSettle();
    expect(find.text('Mavjud 3'), findsOneWidget);
    final refresh = find.byTooltip('Yangilash');
    await tester.tap(refresh);
    await tester.pumpAndSettle();
    expect(find.textContaining('yangilab bo‘lmadi'), findsOneWidget);
    expect(find.textContaining('Chilonzor'), findsOneWidget);
    await tester.tap(refresh);
    await tester.pumpAndSettle();
    expect(find.text('Mavjud 2'), findsOneWidget);
    await tester.tap(refresh);
    await tester.pumpAndSettle();
    expect(find.text('Bu taklif hozir mavjud emas.'), findsOneWidget);
  });
}
