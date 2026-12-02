import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:http/io_client.dart';
import 'package:material_ui/material_ui.dart';
import 'package:nasiba/discovery_repository.dart';
import 'package:nasiba/main.dart';
import 'package:nasiba/staff_page.dart';
import 'package:nasiba/staff_repository.dart';

class _LocalHttp extends HttpOverrides {}

void main() {
  final environment = Platform.environment;
  final api = environment['NASIBA_WORKFLOW_API'];
  const name = 'Staff verifies expiry, publishes offers and transfers stock';
  testWidgets(name, skip: api == null, (tester) async {
    await tester.binding.setSurfaceSize(const Size(414, 900));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    final token = environment['NASIBA_WORKFLOW_TOKEN']!;
    StaffRepository repository(String branch) => StaffRepository(
      Uri.parse(api!),
      branch,
      IOClient(_LocalHttp().createHttpClient(null)),
    );

    await tester.pumpWidget(
      NasibaApp(
        key: const ValueKey('wrong-branch'),
        repository: repository(environment['NASIBA_WORKFLOW_OTHER_BRANCH']!),
      ),
    );
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), token);
    await _tap(tester, find.text('Ulanish'), request: true);
    expect(find.text('Bu filialga kirish huquqingiz yo‘q.'), findsOneWidget);
    expect(find.text('Qoldiq'), findsNothing);

    await tester.pumpWidget(
      NasibaApp(
        key: const ValueKey('assigned-branch'),
        repository: repository(environment['NASIBA_WORKFLOW_BRANCH']!),
      ),
    );
    await tester.pumpAndSettle();
    await tester.enterText(find.byType(TextField), token);
    await _tap(tester, find.text('Ulanish'), request: true);
    expect(find.text('Synthetic Branch'), findsOneWidget);

    await _tap(tester, find.text('Ish vaqti'));
    await _submit(tester, {
      'date': '2030-12-02',
      'start': '09:00',
      'end': '21:00',
    });
    expect(find.text('Saqlandi.'), findsOneWidget);
    await _tap(tester, find.text('Olib ketish vaqti'));
    await _submit(tester, {
      'date': '2030-12-02',
      'start': '18:00',
      'end': '20:00',
    });
    const interval = '2030-12-02 · 18:00–20:00';
    expect(find.text(interval), findsOneWidget);

    await _tap(tester, find.text('Mahsulot'));
    await tester.enterText(find.byType(TextField), '0123456789012');
    await _tap(tester, find.text('Qidirish'), request: true);
    expect(find.text('Mahsulot katalogda topilmadi.'), findsOneWidget);
    await _tap(tester, find.text('Katalogga qo‘shish'));
    await _submit(tester, {
      'name': 'Kefir',
      'category': 'Sut mahsulotlari',
      'size': '500 ml',
      'allergenInformation': 'Sut',
    });
    await _tap(tester, find.text('Qidirish'), request: true);
    expect(find.text('Kefir'), findsOneWidget);
    await _tap(tester, find.text('Partiyani e’lon qilish'));
    final save = find.widgetWithText(FilledButton, 'Saqlash');
    expect(tester.widget<FilledButton>(save).onPressed, isNull);
    await _submit(tester, {
      'date': '2030-12-02',
      'expiry': '2030-12-02',
      'cutoff': '20:00',
      'total': '20',
      'allocated': '3',
      'price': '5000',
    }, verifyExpiry: true);
    expect(find.text('E’lon qilindi.'), findsOneWidget);

    await _tap(tester, find.text('To‘plam'));
    await _tap(tester, find.text('To‘plamni e’lon qilish'));
    await _submit(tester, {
      'name': 'Non to‘plami',
      'category': 'Non mahsulotlari',
      'allergenInformation': 'Bug‘doy',
      'date': '2030-12-02',
      'cutoff': '21:00',
      'prepared': '4',
      'price': '15000',
    });
    expect(find.text('E’lon qilindi.'), findsOneWidget);

    await _tap(tester, find.text('Qoldiq'));
    await _tap(
      tester,
      find.widgetWithText(FilledButton, 'Xaridor ko‘radigan takliflar'),
      request: true,
    );
    Finder publicOffer(String label) => find.ancestor(
      of: find.text(interval),
      matching: find.widgetWithText(ListTile, label),
    );
    expect(publicOffer('Kefir · Mavjud 3'), findsOneWidget);
    expect(publicOffer('Non to‘plami · Mavjud 4'), findsOneWidget);
    await _tap(tester, find.byTooltip('Bir donani to‘plamga o‘tkazish'));
    await _tap(tester, find.text('Non to‘plami'), request: true);
    expect(publicOffer('Kefir · Mavjud 2'), findsOneWidget);
    expect(publicOffer('Non to‘plami · Mavjud 4'), findsOneWidget);

    await tester.runAsync(() async {
      await tester.pumpWidget(
        NasibaApp(
          key: const ValueKey('customer-discovery'),
          discovery: DiscoveryRepository(
            Uri.parse(api!),
            IOClient(_LocalHttp().createHttpClient(null)),
          ),
        ),
      );
      final watchdog = Stopwatch()..start();
      while (find.byType(LinearProgressIndicator).evaluate().isNotEmpty &&
          watchdog.elapsed < const Duration(seconds: 20)) {
        await Future<void>.delayed(const Duration(milliseconds: 20));
        await tester.pump();
      }
    });
    await tester.pumpAndSettle();
    await tester.enterText(
      find.byKey(const ValueKey('manual-area')),
      'Chilonzor',
    );
    await tester.pumpAndSettle();
    expect(find.text('Kefir'), findsOneWidget);
    expect(find.text('Non to‘plami'), findsOneWidget);
    expect(find.textContaining('Mavjud 2'), findsOneWidget);
    expect(find.textContaining('Mavjud 4'), findsOneWidget);
    await tester.tap(find.text('Kefir'));
    await tester.pumpAndSettle();
    expect(find.text('Hajmi · 500 ml'), findsOneWidget);
    expect(find.text('Yaroqlilik sanasi · 2030-12-02'), findsOneWidget);
    expect(find.textContaining(interval), findsOneWidget);
    expect(find.text('10 Example Street, Chilonzor'), findsOneWidget);
  });

  testWidgets('shows setup instructions in Uzbek when API is unconfigured', (
    tester,
  ) async {
    await tester.pumpWidget(const NasibaApp());
    await tester.pumpAndSettle();
    expect(
      find.text('API manzili va filial identifikatorini sozlang.'),
      findsOneWidget,
    );
  });
}

Future<void> _tap(
  WidgetTester tester,
  Finder target, {
  bool request = false,
}) async {
  await tester.ensureVisible(target);
  await tester.runAsync(() async {
    final model = tester.widget<StaffPage>(find.byType(StaffPage)).model;
    await tester.tap(target);
    if (request) {
      await Future<void>.delayed(const Duration(milliseconds: 20));
      final watchdog = Stopwatch()..start();
      while (model.busy && watchdog.elapsed < const Duration(seconds: 25)) {
        await Future<void>.delayed(const Duration(milliseconds: 20));
      }
      expect(model.busy, isFalse);
    }
  });
  await tester.pumpAndSettle();
}

Future<void> _submit(
  WidgetTester tester,
  Map<String, String> fields, {
  bool verifyExpiry = false,
}) async {
  for (final entry in fields.entries) {
    final field = find.byKey(ValueKey(entry.key));
    await tester.ensureVisible(field);
    await tester.enterText(field, entry.value);
  }
  if (verifyExpiry) await _tap(tester, find.byType(CheckboxListTile));
  await _tap(
    tester,
    find.widgetWithText(FilledButton, 'Saqlash'),
    request: true,
  );
}
