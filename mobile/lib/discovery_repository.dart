import 'dart:convert';

import 'package:http/http.dart' as http;

import 'staff_repository.dart' show Json;

class DiscoveryRepository {
  const DiscoveryRepository(this.base, this.client);

  final Uri base;
  final http.Client client;

  Future<List<Json>> listings() async {
    final request = http.Request('GET', base.resolve('/api/v1/offers'))
      ..followRedirects = false
      ..headers['Accept'] = 'application/json';
    final response = await client
        .send(request)
        .then(http.Response.fromStream)
        .timeout(const Duration(seconds: 15));
    if (response.statusCode != 200) {
      throw http.ClientException('Unexpected offers response', request.url);
    }
    return (jsonDecode(utf8.decode(response.bodyBytes)) as List<dynamic>)
        .cast<Json>();
  }

  Future<List<PublicOffer>> offers() async => [
    for (final listing in await listings())
      for (final kind in OfferKind.values)
        for (final offer in (listing[kind.name] as List<dynamic>).cast<Json>())
          PublicOffer.fromJson(listing['branch'] as Json, kind, offer),
  ];
}

enum OfferKind { items, bags }

class PublicOffer {
  PublicOffer.fromJson(this.branch, this.kind, this.data);

  final Json branch;
  final OfferKind kind;
  final Json data;

  Json get _details => data['details'] as Json;
  Json get _pickup => data['pickup'] as Json;
  Json? get batch => data['batch'] as Json?;
  String get branchId => branch['id'] as String;
  String get branchName => branch['name'] as String;
  String get address => branch['address'] as String;
  String get name => _details['name'] as String;
  String? get category => _details['category'] as String?;
  String? get size => _details['size'] as String?;
  String? get allergens => _details['allergenInformation'] as String?;
  String? get expiry => batch?['expiryDate'] as String?;
  int get available => data['available'] as int;
  num get price => data['unitPrice'] as num;
  String get pickup =>
      '${_pickup['date']} · '
      '${(_pickup['start'] as String).substring(0, 5)}–'
      '${(_pickup['end'] as String).substring(0, 5)}';
  String get key => '$branchId/${data['id'] ?? '${batch!['barcode']}/$expiry'}';

  bool matchesArea(String query) => '$branchName $address'
      .toLowerCase()
      .replaceAll(RegExp("[‘’ʻʼ']"), '')
      .contains(query.trim().toLowerCase().replaceAll(RegExp("[‘’ʻʼ']"), ''));
}
