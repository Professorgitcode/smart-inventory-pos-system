using backend.Application.Products.Abstractions;
using backend.Domain.Entities;

namespace backend.Services
{
    public class ProductService
    {
        private readonly IProductRepository _productRepository;

        public ProductService(IProductRepository productRepository)
        {
            _productRepository = productRepository;
        }

        // ====================================
        // GET ALL PRODUCTS
        // ====================================

        public async Task<List<Product>> GetAll()
        {
            return await _productRepository.GetAllAsync();
        }

        // ====================================
        // GET PRODUCT BY ID
        // ====================================

        public async Task<Product?> GetById(int id)
        {
            return await _productRepository.GetByIdAsync(id);
        }

        // ====================================
        // ADD PRODUCT
        // ====================================

        public async Task<Product> Add(Product product)
        {
            await _productRepository.AddAsync(product);
            await _productRepository.SaveChangesAsync();

            return product;
        }

        // ====================================
        // UPDATE PRODUCT
        // ====================================

        public async Task<Product?> Update(
            int id,
            Product updatedProduct
        )
        {
            var product =
                await _productRepository.GetByIdAsync(id);

            if (product == null)
                return null;

            product.Name = updatedProduct.Name;
            product.Price = updatedProduct.Price;
            product.StockQuantity = updatedProduct.StockQuantity;

            await _productRepository.SaveChangesAsync();

            return product;
        }

        // ====================================
        // DELETE PRODUCT
        // ====================================

        public async Task<bool> Delete(int id)
        {
            var product =
                await _productRepository.GetByIdAsync(id);

            if (product == null)
                return false;

            await _productRepository.DeleteAsync(product);
            await _productRepository.SaveChangesAsync();

            return true;
        }
    }
}
