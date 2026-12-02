import 'dart:convert';

import 'package:http/http.dart' as http;

typedef Json = Map<String, dynamic>;

class StaffRepository {
  StaffRepository(this.base, this.branchId, this.client);

  final Uri base;
  final String branchId;
  final http.Client client;

  Future<Json> inventory(String token) async =>
      (await _request('GET', '/inventory', token)) as Json;

  Future<Json?> findProduct(String token, String barcode) async =>
      (await _request('GET', '/catalog/$barcode', token, missingIsNull: true))
          as Json?;

  Future<Json> registerProduct(
    String token,
    String barcode,
    Json product,
  ) async =>
      (await _request('PUT', '/catalog/$barcode', token, body: product))
          as Json;

  Future<void> change(
    String token,
    String method,
    String route,
    Json body,
  ) async {
    await _request(method, route, token, body: body);
  }

  Future<Json?> publicOffers() async {
    final response = await _send('GET', '/api/v1/offers');
    final branches = jsonDecode(response.body) as List<dynamic>;
    for (final branch in branches.cast<Json>()) {
      if ((branch['branch'] as Json)['id'] == branchId.toLowerCase()) {
        return branch;
      }
    }
    return null;
  }

  Future<Object?> _request(
    String method,
    String route,
    String token, {
    Json? body,
    bool missingIsNull = false,
  }) async {
    final response = await _send(
      method,
      '/api/v1/staff/branches/$branchId$route',
      token: token,
      body: body,
      missingIsNull: missingIsNull,
    );
    if (response.statusCode == 404 || response.body.isEmpty) return null;
    return jsonDecode(response.body);
  }

  Future<http.Response> _send(
    String method,
    String path, {
    String? token,
    Json? body,
    bool missingIsNull = false,
  }) async {
    final request = http.Request(method, base.resolve(path))
      ..followRedirects = false
      ..headers['Accept'] = 'application/json';
    if (token != null) request.headers['Authorization'] = 'Bearer $token';
    if (body != null) {
      request.headers['Content-Type'] = 'application/json; charset=utf-8';
      request.body = jsonEncode(body);
    }
    final response = await client
        .send(request)
        .then(http.Response.fromStream)
        .timeout(const Duration(seconds: 15));
    if (missingIsNull && response.statusCode == 404) return response;
    if (response.statusCode < 200 || response.statusCode >= 300) {
      throw StaffApiException(response.statusCode);
    }
    return response;
  }
}

class StaffApiException implements Exception {
  const StaffApiException(this.statusCode);
  final int statusCode;
}
