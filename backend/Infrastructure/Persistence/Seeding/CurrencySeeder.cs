using backend.Domain.Entities;
using backend.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace backend.Infrastructure.Persistence.Seeding;

public static class CurrencySeeder
{
    // ====================================
    // SEED SUPPORTED CURRENCIES
    // ====================================

    public static async Task SeedAsync(AppDbContext context)
    {
        // ====================================
        // USD
        // ====================================

        var usdExists =
            await context.Currencies
                .AnyAsync(currency => currency.Code == "USD");

        if (!usdExists)
        {
            await context.Currencies.AddAsync(new Currency
            {
                Code = "USD",
                Name = "United States Dollar",
                Symbol = "$",
                IsActive = true
            });
        }

        // ====================================
        // ZWG
        // ====================================

        var zwgExists =
            await context.Currencies
                .AnyAsync(currency => currency.Code == "ZWG");

        if (!zwgExists)
        {
            await context.Currencies.AddAsync(new Currency
            {
                Code = "ZWG",
                Name = "Zimbabwe Gold",
                Symbol = "ZWG",
                IsActive = true
            });
        }

        // ====================================
        // ZAR
        // ====================================

        var zarExists =
            await context.Currencies
                .AnyAsync(currency => currency.Code == "ZAR");

        if (!zarExists)
        {
            await context.Currencies.AddAsync(new Currency
            {
                Code = "ZAR",
                Name = "South African Rand",
                Symbol = "R",
                IsActive = true
            });
        }

        // ====================================
        // SAVE CHANGES
        // ====================================

        await context.SaveChangesAsync();
    }
}
