using backend.Domain.Entities;

namespace backend.Application.Currencies.Abstractions;

public interface ICurrencyRepository
{
    Task<Currency?> GetByIdAsync(int id);

    Task<Currency?> GetByCodeAsync(string code);

    Task<List<Currency>> GetAllAsync();

    Task<List<Currency>> GetActiveAsync();
}
