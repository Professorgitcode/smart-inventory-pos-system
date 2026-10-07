using backend.Application.Currencies.Abstractions;
using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Repositories;

public class CurrencyRepository : ICurrencyRepository
{
    // ====================================
    // DATABASE CONTEXT
    // ====================================

    private readonly AppDbContext _context;

    // ====================================
    // CONSTRUCTOR
    // ====================================

    public CurrencyRepository(AppDbContext context)
    {
        _context = context;
    }

    // ====================================
    // GET CURRENCY BY ID
    // ====================================

    public async Task<Currency?> GetByIdAsync(int id)
    {
        return await _context.Currencies
            .FirstOrDefaultAsync(currency => currency.Id == id);
    }

    // ====================================
    // GET CURRENCY BY CODE
    // ====================================

    public async Task<Currency?> GetByCodeAsync(string code)
    {
        return await _context.Currencies
            .FirstOrDefaultAsync(currency => currency.Code == code);
    }

    // ====================================
    // GET ALL CURRENCIES
    // ====================================

    public async Task<List<Currency>> GetAllAsync()
    {
        return await _context.Currencies
            .ToListAsync();
    }

    // ====================================
    // GET ACTIVE CURRENCIES
    // ====================================

    public async Task<List<Currency>> GetActiveAsync()
    {
        return await _context.Currencies
            .Where(currency => currency.IsActive)
            .ToListAsync();
    }
}
