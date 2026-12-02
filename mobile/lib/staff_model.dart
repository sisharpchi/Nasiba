import 'package:flutter/foundation.dart';

import 'reservation_repository.dart';
import 'staff_repository.dart';

enum StaffFeedback {
  unauthorized,
  forbidden,
  missing,
  invalid,
  conflict,
  network,
}

class StaffModel extends ChangeNotifier {
  StaffModel(this.repository);

  final StaffRepository repository;
  String? _token;
  Json? inventory;
  Json? publicOffers;
  bool busy = false;
  StaffFeedback? error;
  bool _disposed = false;

  ReservationRepository get pickup =>
      ReservationRepository(repository.base, repository.client, _token!);

  bool get connected => _token != null && inventory != null;

  Future<bool> connect(String token) => _run(() async {
    final branch = await repository.inventory(token);
    _token = token;
    inventory = branch;
  });

  void disconnect() {
    _token = null;
    inventory = null;
    publicOffers = null;
    error = null;
    notifyListeners();
  }

  Future<bool> refresh() => _run(() async {
    inventory = await repository.inventory(_token!);
  });

  Future<bool> loadPublicOffers() => _run(() async {
    publicOffers = await repository.publicOffers();
  });

  Future<bool> change(String method, String route, Json body) => _run(() async {
    await repository.change(_token!, method, route, body);
  });

  Future<Json?> findProduct(String barcode) async {
    Json? product;
    await _run(() async {
      product = await repository.findProduct(_token!, barcode);
    });
    return product;
  }

  Future<Json?> registerProduct(String barcode, Json fields) async {
    Json? product;
    await _run(() async {
      product = await repository.registerProduct(_token!, barcode, fields);
    });
    return product;
  }

  Future<bool> _run(Future<void> Function() action) async {
    if (busy) return false;
    busy = true;
    error = null;
    notifyListeners();
    try {
      await action();
      return true;
    } on StaffApiException catch (failure) {
      error = switch (failure.statusCode) {
        400 => StaffFeedback.invalid,
        401 => StaffFeedback.unauthorized,
        403 => StaffFeedback.forbidden,
        404 => StaffFeedback.missing,
        409 => StaffFeedback.conflict,
        _ => StaffFeedback.network,
      };
      if (failure.statusCode == 401 || failure.statusCode == 403) {
        _token = null;
        inventory = null;
        publicOffers = null;
      }
      return false;
    } on Exception {
      error = StaffFeedback.network;
      return false;
    } finally {
      busy = false;
      if (!_disposed) notifyListeners();
    }
  }

  @override
  void dispose() {
    _disposed = true;
    super.dispose();
  }
}
