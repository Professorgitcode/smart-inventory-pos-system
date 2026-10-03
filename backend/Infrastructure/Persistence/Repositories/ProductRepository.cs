using backend.Application.Products.Abstractions;
using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Repositories;

public class ProductRepository : IProductRepository
{
    // ====================================
    // DATABASE CONTEXT
    // ====================================

    private readonly AppDbContext _context;

    // ====================================
    // CONSTRUCTOR
    // ====================================

    public ProductRepository(AppDbContext context)
    {
        _context = context;
    }

    // ====================================
    // GET ALL PRODUCTS
    // ====================================

    public async Task<List<Product>> GetAllAsync()
    {
        return await _context.Products.ToListAsync();
    }

    // ====================================
    // FIND PRODUCT
    // ====================================

    public async Task<Product?> GetByIdAsync(int id)
    {
        return await _context.Products
            .FirstOrDefaultAsync(product => product.Id == id);
    }

    // ====================================
    // ADD PRODUCT
    // ====================================

    public async Task<Product> AddAsync(Product product)
    {
        await _context.Products.AddAsync(product);

        return product;
    }

    // ====================================
    // DELETE PRODUCT
    // ====================================

    public async Task DeleteAsync(Product product)
    {
        _context.Products.Remove(product);
    }

    // ====================================
    // SAVE CHANGES
    // ====================================

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}
