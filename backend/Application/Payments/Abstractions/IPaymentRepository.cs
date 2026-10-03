using backend.Domain.Entities;

namespace backend.Application.Payments.Abstractions;

public interface IPaymentRepository
{
    // ====================================
    // FIND ORDER
    // ====================================

    Task<Order?> GetOrderByIdAsync(int orderId);

    // ====================================
    // FIND PAYMENT
    // ====================================

    Task<Payment?> GetByIdAsync(int id);

    // ====================================
    // ADD PAYMENT
    // ====================================

    Task<Payment> AddAsync(Payment payment);

    // ====================================
    // SAVE CHANGES
    // ====================================

    Task SaveChangesAsync();
}
