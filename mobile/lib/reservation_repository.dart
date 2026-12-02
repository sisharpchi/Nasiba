import 'dart:convert';

import 'package:http/http.dart' as http;

import 'staff_repository.dart' show Json;

class ReservationRepository {
  const ReservationRepository(this.base, this.client, this.token);

  final Uri base;
  final http.Client client;
  final String token;

  Future<Object?> request(String method, String path, [Json? body]) async {
    final request = http.Request(method, base.resolve('/api/v1/$path'))
      ..followRedirects = false
      ..headers['Accept'] = 'application/json'
      ..headers['Authorization'] = 'Bearer $token';
    if (body != null) {
      request.headers['Content-Type'] = 'application/json; charset=utf-8';
      request.body = jsonEncode(body);
    }
    final response = await client
        .send(request)
        .then(http.Response.fromStream)
        .timeout(const Duration(seconds: 15));
    if (response.statusCode < 200 || response.statusCode >= 300) {
      String? pickupStatus;
      if (response.statusCode == 409 && response.bodyBytes.isNotEmpty) {
        try {
          final problem = jsonDecode(utf8.decode(response.bodyBytes));
          if (problem is Json) {
            final status = problem['pickupStatus'];
            if (status is String) pickupStatus = status;
          }
        } on FormatException {
          // A gateway may return a non-JSON conflict response.
        }
      }
      throw ReservationApiException(
        response.statusCode,
        pickupStatus: pickupStatus,
      );
    }
    return response.bodyBytes.isEmpty
        ? null
        : jsonDecode(utf8.decode(response.bodyBytes));
  }
}

class ReservationApiException implements Exception {
  const ReservationApiException(this.status, {this.pickupStatus});
  final int status;
  final String? pickupStatus;
}

String displayPickup(Json pickup) =>
    '${pickup['date']} · '
    '${(pickup['start'] as String).substring(0, 5)}–'
    '${(pickup['end'] as String).substring(0, 5)}';

List<Json> reservationLines(Json order) =>
    (order['lines'] as List).cast<Json>();
