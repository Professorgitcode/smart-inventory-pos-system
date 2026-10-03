using backend.Domain.Entities;

namespace backend.Application.Orders.Abstractions;

public interface IOrderRepository
{
    // ====================================
    // FIND CASHIER
    // ====================================

    Task<User?> GetUserByIdAsync(int id);

    // ====================================
    // FIND PRODUCT
    // ====================================

    Task<Product?> GetProductByIdAsync(int id);

    // ====================================
    // ADD ORDER
    // ====================================

    Task<Order> AddAsync(Order order);

    // ====================================
    // SAVE CHANGES
    // ====================================

    Task SaveChangesAsync();
}
