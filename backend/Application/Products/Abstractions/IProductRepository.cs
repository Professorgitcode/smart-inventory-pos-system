using backend.Domain.Entities;

namespace backend.Application.Products.Abstractions;

public interface IProductRepository
{
    // ====================================
    // GET ALL PRODUCTS
    // ====================================

    Task<List<Product>> GetAllAsync();

    // ====================================
    // FIND PRODUCT
    // ====================================

    Task<Product?> GetByIdAsync(int id);

    // ====================================
    // ADD PRODUCT
    // ====================================

    Task<Product> AddAsync(Product product);

    // ====================================
    // DELETE PRODUCT
    // ====================================

    Task DeleteAsync(Product product);

    // ====================================
    // SAVE CHANGES
    // ====================================

    Task SaveChangesAsync();
}
