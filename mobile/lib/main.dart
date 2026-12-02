import 'package:cupertino_ui/cupertino_ui.dart'
    show GlobalCupertinoLocalizations;
import 'package:flutter/foundation.dart';
import 'package:flutter_localizations/flutter_localizations.dart'
    show GlobalWidgetsLocalizations;
import 'package:http/http.dart' as http;

import 'discovery_page.dart';
import 'discovery_repository.dart';

import 'package:material_ui/material_ui.dart';

import 'l10n/generated/app_localizations.dart';
import 'staff_model.dart';
import 'staff_page.dart';
import 'staff_repository.dart';

void main() {
  final base = Uri.tryParse(const String.fromEnvironment('NASIBA_API_URL'));
  const branch = String.fromEnvironment('NASIBA_BRANCH_ID');
  final hasBranch = RegExp(
    r'^[a-fA-F0-9]{8}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{4}-[a-fA-F0-9]{12}$',
  ).hasMatch(branch);
  final hasApi =
      base != null &&
      base.host.isNotEmpty &&
      base.userInfo.isEmpty &&
      (base.scheme == 'https' ||
          (kDebugMode &&
              base.scheme == 'http' &&
              const {
                '127.0.0.1',
                'localhost',
                '10.0.2.2',
              }.contains(base.host)));
  runApp(
    NasibaApp(
      repository: hasApi && hasBranch
          ? StaffRepository(base, branch, http.Client())
          : null,
      discovery: hasApi && !hasBranch
          ? DiscoveryRepository(base, http.Client())
          : null,
    ),
  );
}

class NasibaApp extends StatefulWidget {
  const NasibaApp({super.key, this.repository, this.discovery});

  final StaffRepository? repository;
  final DiscoveryRepository? discovery;

  @override
  State<NasibaApp> createState() => _NasibaAppState();
}

class _NasibaAppState extends State<NasibaApp> {
  late final StaffModel? _model = widget.repository == null
      ? null
      : StaffModel(widget.repository!);

  @override
  void dispose() {
    _model?.dispose();
    widget.repository?.client.close();
    widget.discovery?.client.close();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      debugShowCheckedModeBanner: false,
      locale: const Locale('uz'),
      localizationsDelegates: const [
        AppLocalizations.delegate,
        GlobalMaterialLocalizations.delegate,
        GlobalCupertinoLocalizations.delegate,
        GlobalWidgetsLocalizations.delegate,
      ],
      supportedLocales: AppLocalizations.supportedLocales,
      theme: ThemeData(
        colorScheme: ColorScheme.fromSeed(seedColor: const Color(0xff21664C)),
        inputDecorationTheme: const InputDecorationTheme(
          border: OutlineInputBorder(),
        ),
      ),
      home: _model != null
          ? StaffPage(model: _model)
          : widget.discovery != null
          ? DiscoveryPage(repository: widget.discovery!)
          : Builder(
              builder: (context) => Scaffold(
                body: Center(
                  child: Padding(
                    padding: const EdgeInsets.all(24),
                    child: Text(AppLocalizations.of(context)!.configuration),
                  ),
                ),
              ),
            ),
    );
  }
}
