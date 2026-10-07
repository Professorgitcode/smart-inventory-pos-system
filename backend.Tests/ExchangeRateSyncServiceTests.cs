using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using backend.Application.Currencies.Services;
using backend.Domain.Entities;
using Moq;

namespace backend.Tests;

public class ExchangeRateSyncServiceTests
{
    private readonly Mock<ICurrencyRepository> _currencyRepository;
    private readonly Mock<IExchangeRateRepository> _exchangeRateRepository;
    private readonly Mock<IExchangeRateProvider> _exchangeRateProvider;

    private readonly ExchangeRateSyncService _service;

    public ExchangeRateSyncServiceTests()
    {
        _currencyRepository =
            new Mock<ICurrencyRepository>();

        _exchangeRateRepository =
            new Mock<IExchangeRateRepository>();

        _exchangeRateProvider =
            new Mock<IExchangeRateProvider>();

        _exchangeRateProvider
            .Setup(provider => provider.Name)
            .Returns("TestProvider");

        _service =
            new ExchangeRateSyncService(
                _currencyRepository.Object,
                _exchangeRateRepository.Object,
                _exchangeRateProvider.Object);
    }

    // ====================================
    // SUCCESSFUL SYNCHRONIZATION
    // ====================================

    [Fact]
    public async Task SynchronizeAsync_WithValidProviderData_PersistsRates()
    {
        var effectiveAt =
            new DateTime(2026, 10, 5, 10, 0, 0);

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync(new Currency
            {
                Code = "USD",
                Name = "United States Dollar",
                Symbol = "$",
                IsActive = true
            });

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync(new Currency
            {
                Code = "ZWG",
                Name = "Zimbabwe Gold",
                Symbol = "ZWG",
                IsActive = true
            });

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "TestProvider",
                    EffectiveAt = effectiveAt
                }
            });

        var result =
            await _service.SynchronizeAsync("usd");

        Assert.Single(result);

        var synchronizedRate =
            result[0];

        Assert.Equal("USD", synchronizedRate.BaseCurrencyCode);
        Assert.Equal("ZWG", synchronizedRate.QuoteCurrencyCode);
        Assert.Equal(25.50m, synchronizedRate.Rate);
        Assert.Equal("TestProvider", synchronizedRate.Source);
        Assert.Equal(effectiveAt, synchronizedRate.EffectiveAt);
        Assert.True(synchronizedRate.IsActive);
        Assert.NotEqual(default, synchronizedRate.RetrievedAt);

        _exchangeRateRepository
            .Verify(repository =>
                repository.AddAsync(
                    It.Is<ExchangeRate>(rate =>
                        rate.BaseCurrencyCode == "USD" &&
                        rate.QuoteCurrencyCode == "ZWG" &&
                        rate.Rate == 25.50m)),
                Times.Once);

        _exchangeRateRepository
            .Verify(repository =>
                repository.SaveChangesAsync(),
                Times.Once);
    }

    // ====================================
    // BASE CURRENCY VALIDATION
    // ====================================

    [Fact]
    public async Task SynchronizeAsync_WithMissingBaseCurrency_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SynchronizeAsync(""));
    }

    [Fact]
    public async Task SynchronizeAsync_WithInvalidBaseCurrencyLength_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _service.SynchronizeAsync("US"));
    }

    [Fact]
    public async Task SynchronizeAsync_WithUnknownBaseCurrency_Throws()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync((Currency?)null);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "does not exist",
            exception.Message);
    }

    [Fact]
    public async Task SynchronizeAsync_WithInactiveBaseCurrency_Throws()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync(new Currency
            {
                Code = "USD",
                Name = "United States Dollar",
                Symbol = "$",
                IsActive = false
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "inactive",
            exception.Message);
    }

    // ====================================
    // PROVIDER VALIDATION
    // ====================================

    [Fact]
    public async Task SynchronizeAsync_WhenProviderReturnsNoRates_Throws()
    {
        SetupActiveCurrency("USD");

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>());

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "returned no rates",
            exception.Message);
    }

    [Fact]
    public async Task SynchronizeAsync_WhenProviderReturnsUnexpectedBaseCurrency_Throws()
    {
        SetupActiveCurrency("USD");
        SetupActiveCurrency("ZWG");

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "ZAR",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "TestProvider",
                    EffectiveAt = DateTime.Now
                }
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "unexpected base currency",
            exception.Message);
    }

    [Fact]
    public async Task SynchronizeAsync_WhenProviderReturnsInvalidRate_Throws()
    {
        SetupActiveCurrency("USD");
        SetupActiveCurrency("ZWG");

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 0,
                    Source = "TestProvider",
                    EffectiveAt = DateTime.Now
                }
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "invalid rate",
            exception.Message);
    }

    [Fact]
    public async Task SynchronizeAsync_WhenProviderReturnsEmptySource_Throws()
    {
        SetupActiveCurrency("USD");
        SetupActiveCurrency("ZWG");

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "",
                    EffectiveAt = DateTime.Now
                }
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "empty source",
            exception.Message);
    }

    // ====================================
    // QUOTE CURRENCY VALIDATION
    // ====================================

    [Fact]
    public async Task SynchronizeAsync_WithUnknownQuoteCurrency_Throws()
    {
        SetupActiveCurrency("USD");

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync((Currency?)null);

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "TestProvider",
                    EffectiveAt = DateTime.Now
                }
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "does not exist",
            exception.Message);
    }

    [Fact]
    public async Task SynchronizeAsync_WithInactiveQuoteCurrency_Throws()
    {
        SetupActiveCurrency("USD");

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync(new Currency
            {
                Code = "ZWG",
                Name = "Zimbabwe Gold",
                Symbol = "ZWG",
                IsActive = false
            });

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "TestProvider",
                    EffectiveAt = DateTime.Now
                }
            });

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                _service.SynchronizeAsync("USD"));

        Assert.Contains(
            "inactive",
            exception.Message);
    }

    // ====================================
    // CANCELLATION
    // ====================================

    [Fact]
    public async Task SynchronizeAsync_WhenCancellationRequested_Throws()
    {
        SetupActiveCurrency("USD");
        SetupActiveCurrency("ZWG");

        _exchangeRateProvider
            .Setup(provider =>
                provider.GetRatesAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(new List<ExchangeRateData>
            {
                new()
                {
                    BaseCurrencyCode = "USD",
                    QuoteCurrencyCode = "ZWG",
                    Rate = 25.50m,
                    Source = "TestProvider",
                    EffectiveAt = DateTime.Now
                }
            });

        using var cancellationTokenSource =
            new CancellationTokenSource();

        cancellationTokenSource.Cancel();

        await Assert.ThrowsAsync<OperationCanceledException>(() =>
            _service.SynchronizeAsync(
                "USD",
                cancellationTokenSource.Token));
    }

    // ====================================
    // TEST HELPERS
    // ====================================

    private void SetupActiveCurrency(string code)
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync(code))
            .ReturnsAsync(new Currency
            {
                Code = code,
                Name = code,
                Symbol = code,
                IsActive = true
            });
    }
}
