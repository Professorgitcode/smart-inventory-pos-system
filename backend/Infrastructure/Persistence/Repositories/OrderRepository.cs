using backend.Application.Orders.Abstractions;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Repositories;

public class OrderRepository : IOrderRepository
{
    // ====================================
    // DATABASE CONTEXT
    // ====================================

    private readonly AppDbContext _context;

    // ====================================
    // CONSTRUCTOR
    // ====================================

    public OrderRepository(AppDbContext context)
    {
        _context = context;
    }

    // ====================================
    // FIND CASHIER
    // ====================================

    public async Task<User?> GetUserByIdAsync(int id)
    {
        return await _context.Users
            .FirstOrDefaultAsync(user => user.Id == id);
    }

    // ====================================
    // FIND PRODUCT
    // ====================================

    public async Task<Product?> GetProductByIdAsync(int id)
    {
        return await _context.Products
            .FirstOrDefaultAsync(product => product.Id == id);
    }

    // ====================================
    // ADD ORDER
    // ====================================

    public async Task<Order> AddAsync(Order order)
    {
        await _context.Orders.AddAsync(order);

        return order;
    }

    // ====================================
    // SAVE CHANGES
    // ====================================

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
