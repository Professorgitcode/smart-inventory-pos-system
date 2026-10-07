using backend.Application.Currencies.Abstractions;
using backend.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Repositories;

public class ExchangeRateRepository : IExchangeRateRepository
{
    // ====================================
    // DATABASE CONTEXT
    // ====================================

    private readonly AppDbContext _context;

    // ====================================
    // CONSTRUCTOR
    // ====================================

    public ExchangeRateRepository(AppDbContext context)
    {
        _context = context;
    }

    // ====================================
    // GET EXCHANGE RATE BY ID
    // ====================================

    public async Task<ExchangeRate?> GetByIdAsync(int id)
    {
        return await _context.ExchangeRates
            .FirstOrDefaultAsync(rate => rate.Id == id);
    }

    // ====================================
    // GET LATEST EXCHANGE RATE
    // ====================================

    public async Task<ExchangeRate?> GetLatestAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        return await _context.ExchangeRates
            .Where(rate =>
                rate.BaseCurrencyCode == baseCurrencyCode &&
                rate.QuoteCurrencyCode == quoteCurrencyCode)
            .OrderByDescending(rate => rate.EffectiveAt)
            .FirstOrDefaultAsync();
    }

    // ====================================
    // GET EXCHANGE RATE HISTORY
    // ====================================

    public async Task<List<ExchangeRate>> GetHistoryAsync(
        string baseCurrencyCode,
        string quoteCurrencyCode)
    {
        return await _context.ExchangeRates
            .Where(rate =>
                rate.BaseCurrencyCode == baseCurrencyCode &&
                rate.QuoteCurrencyCode == quoteCurrencyCode)
            .OrderByDescending(rate => rate.EffectiveAt)
            .ToListAsync();
    }

    // ====================================
    // ADD EXCHANGE RATE
    // ====================================

    public async Task AddAsync(ExchangeRate exchangeRate)
    {
        await _context.ExchangeRates.AddAsync(exchangeRate);
    }

    // ====================================
    // SAVE CHANGES
    // ====================================

    public async Task SaveChangesAsync()
    {
        await _context.SaveChangesAsync();
    }
}