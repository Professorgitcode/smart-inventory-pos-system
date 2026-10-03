using backend.Application.Payments.Abstractions;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Repositories;

public class PaymentRepository : IPaymentRepository
{
    private readonly AppDbContext _context;

    public PaymentRepository(AppDbContext context)
    {
        _context = context;
    }

    // ====================================
    // FIND ORDER
    // ====================================

    public async Task<Order?> GetOrderByIdAsync(int orderId)
    {
        return await _context.Orders
            .FirstOrDefaultAsync(order => order.Id == orderId);
    }

    // ====================================
    // FIND PAYMENT
    // ====================================

    public async Task<Payment?> GetByIdAsync(int id)
    {
        return await _context.Payments
            .FirstOrDefaultAsync(payment => payment.Id == id);
    }

    // ====================================
    // ADD PAYMENT
    // ====================================

    public async Task<Payment> AddAsync(Payment payment)
    {
        await _context.Payments.AddAsync(payment);

        return payment;
    }

    // ====================================
    // SAVE CHANGES
    // ====================================

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
