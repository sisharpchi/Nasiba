# Nasiba mobile

The staff area uses Uzbek in Latin script. Install Flutter 3.50.1 with its bundled Dart 3.14.0 and restore packages with `flutter pub get --enforce-lockfile`.

To run the Android app against the [shared inventory API](../docs/engineering/inventory-api.md), supply the API origin and the UUID of the branch assigned to the staff account.

```sh
flutter run --dart-define=NASIBA_API_URL=https://api.example.test --dart-define=NASIBA_BRANCH_ID=00000000-0000-0000-0000-000000000001
```

Enter an assigned staff access token at runtime. The screen keeps it in memory until sign-out or loss of access. OIDC sign-in and the distribution route are open under D09. Android debug builds can reach a local host API at `http://10.0.2.2:<port>` from the emulator.

See the [staff workflow verification](../docs/engineering/testing.md#partner-listing-and-stock-workflow-evidence) for the synthetic fixture and the test command.
