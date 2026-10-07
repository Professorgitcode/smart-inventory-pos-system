using backend.Application.Currencies.Abstractions;
using backend.Domain.Entities;
using backend.Services;
using Moq;

namespace backend.Tests;

public class ExchangeRateServiceTests
{
    private readonly ExchangeRateService _exchangeRateService;
    private readonly Mock<ICurrencyRepository> _currencyRepository;
    private readonly Mock<IExchangeRateRepository> _exchangeRateRepository;

    public ExchangeRateServiceTests()
    {
        _currencyRepository = new Mock<ICurrencyRepository>();
        _exchangeRateRepository = new Mock<IExchangeRateRepository>();

        _exchangeRateService = new ExchangeRateService(
            _currencyRepository.Object,
            _exchangeRateRepository.Object
        );
    }

    // ====================================
    // TEST DATA
    // ====================================

    private static Currency CreateCurrency(
        string code,
        bool isActive = true)
    {
        return new Currency
        {
            Id = 1,
            Code = code,
            Name = code,
            Symbol = code,
            IsActive = isActive
        };
    }

    private void SetupActiveCurrencyPair(
        string baseCurrency = "USD",
        string quoteCurrency = "ZWG")
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync(baseCurrency))
            .ReturnsAsync(
                CreateCurrency(baseCurrency));

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync(quoteCurrency))
            .ReturnsAsync(
                CreateCurrency(quoteCurrency));
    }

    // ====================================
    // CURRENCY VALIDATION TESTS
    // ====================================

    [Fact]
    public async Task GetLatestRateAsync_MissingBaseCurrency_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _exchangeRateService.GetLatestRateAsync("", "ZWG"));
    }

    [Fact]
    public async Task GetLatestRateAsync_InvalidBaseCurrencyLength_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _exchangeRateService.GetLatestRateAsync("US", "ZWG"));
    }

    [Fact]
    public async Task GetLatestRateAsync_SameCurrencyPair_ThrowsArgumentException()
    {
        await Assert.ThrowsAsync<ArgumentException>(() =>
            _exchangeRateService.GetLatestRateAsync("USD", "USD"));
    }

    [Fact]
    public async Task GetLatestRateAsync_BaseCurrencyNotFound_ThrowsInvalidOperationException()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync((Currency?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _exchangeRateService.GetLatestRateAsync("USD", "ZWG"));
    }

    [Fact]
    public async Task GetLatestRateAsync_QuoteCurrencyNotFound_ThrowsInvalidOperationException()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync(
                CreateCurrency("USD"));

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync((Currency?)null);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _exchangeRateService.GetLatestRateAsync("USD", "ZWG"));
    }

    [Fact]
    public async Task GetLatestRateAsync_InactiveBaseCurrency_ThrowsInvalidOperationException()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync(
                CreateCurrency("USD", isActive: false));

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync(
                CreateCurrency("ZWG"));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _exchangeRateService.GetLatestRateAsync("USD", "ZWG"));
    }

    [Fact]
    public async Task GetLatestRateAsync_InactiveQuoteCurrency_ThrowsInvalidOperationException()
    {
        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("USD"))
            .ReturnsAsync(
                CreateCurrency("USD"));

        _currencyRepository
            .Setup(repository =>
                repository.GetByCodeAsync("ZWG"))
            .ReturnsAsync(
                CreateCurrency("ZWG", isActive: false));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            _exchangeRateService.GetLatestRateAsync("USD", "ZWG"));
    }

    // ====================================
    // RATE RETRIEVAL TESTS
    // ====================================

    [Fact]
    public async Task GetLatestRateAsync_ValidCurrencyPair_ReturnsLatestRate()
    {
        SetupActiveCurrencyPair();

        var expectedRate = new ExchangeRate
        {
            Id = 1,
            BaseCurrencyCode = "USD",
            QuoteCurrencyCode = "ZWG",
            Rate = 25.50m,
            Source = "Manual",
            EffectiveAt = DateTime.Now.AddMinutes(-10),
            RetrievedAt = DateTime.Now,
            IsActive = true
        };

        _exchangeRateRepository
            .Setup(repository =>
                repository.GetLatestAsync("USD", "ZWG"))
            .ReturnsAsync(expectedRate);

        var result =
            await _exchangeRateService.GetLatestRateAsync(
                "USD",
                "ZWG");

        Assert.NotNull(result);
        Assert.Equal(25.50m, result.Rate);
        Assert.Equal("USD", result.BaseCurrencyCode);
        Assert.Equal("ZWG", result.QuoteCurrencyCode);

        _exchangeRateRepository.Verify(
            repository =>
                repository.GetLatestAsync("USD", "ZWG"),
            Times.Once);
    }

    // ====================================
    // RATE HISTORY TESTS
    // ====================================

    [Fact]
    public async Task GetRateHistoryAsync_ValidCurrencyPair_ReturnsHistory()
    {
        SetupActiveCurrencyPair();

        var history = new List<ExchangeRate>
        {
            new()
            {
                Id = 2,
                BaseCurrencyCode = "USD",
                QuoteCurrencyCode = "ZWG",
                Rate = 26.00m,
                Source = "Manual",
                EffectiveAt = DateTime.Now,
                RetrievedAt = DateTime.Now,
                IsActive = true
            },
            new()
            {
                Id = 1,
                BaseCurrencyCode = "USD",
                QuoteCurrencyCode = "ZWG",
                Rate = 25.50m,
                Source = "Manual",
                EffectiveAt = DateTime.Now.AddDays(-1),
                RetrievedAt = DateTime.Now.AddDays(-1),
                IsActive = true
            }
        };

        _exchangeRateRepository
            .Setup(repository =>
                repository.GetHistoryAsync("USD", "ZWG"))
            .ReturnsAsync(history);

        var result =
            await _exchangeRateService.GetRateHistoryAsync(
                "USD",
                "ZWG");

        Assert.Equal(2, result.Count);
        Assert.Equal(26.00m, result[0].Rate);
        Assert.Equal(25.50m, result[1].Rate);

        _exchangeRateRepository.Verify(
            repository =>
                repository.GetHistoryAsync("USD", "ZWG"),
            Times.Once);
    }

    // ====================================
    // RATE CREATION VALIDATION TESTS
    // ====================================

    [Fact]
    public async Task AddRateAsync_InvalidRate_ThrowsArgumentException()
    {
        SetupActiveCurrencyPair();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _exchangeRateService.AddRateAsync(
                "USD",
                "ZWG",
                0m,
                "Manual",
                DateTime.Now));
    }

    [Fact]
    public async Task AddRateAsync_MissingSource_ThrowsArgumentException()
    {
        SetupActiveCurrencyPair();

        await Assert.ThrowsAsync<ArgumentException>(() =>
            _exchangeRateService.AddRateAsync(
                "USD",
                "ZWG",
                25.50m,
                "",
                DateTime.Now));
    }

    // ====================================
    // RATE CREATION SUCCESS TESTS
    // ====================================

    [Fact]
    public async Task AddRateAsync_ValidRate_CreatesExchangeRate()
    {
        SetupActiveCurrencyPair();

        ExchangeRate? savedRate = null;

        _exchangeRateRepository
            .Setup(repository =>
                repository.AddAsync(It.IsAny<ExchangeRate>()))
            .Callback<ExchangeRate>(rate =>
                savedRate = rate)
            .Returns(Task.CompletedTask);

        _exchangeRateRepository
            .Setup(repository =>
                repository.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var effectiveAt =
            new DateTime(2026, 10, 5, 10, 0, 0);

        var result =
            await _exchangeRateService.AddRateAsync(
                "USD",
                "ZWG",
                25.50m,
                "Manual",
                effectiveAt);

        Assert.NotNull(savedRate);
        Assert.Equal("USD", result.BaseCurrencyCode);
        Assert.Equal("ZWG", result.QuoteCurrencyCode);
        Assert.Equal(25.50m, result.Rate);
        Assert.Equal("Manual", result.Source);
        Assert.Equal(effectiveAt, result.EffectiveAt);
        Assert.True(result.IsActive);
    }

    [Fact]
    public async Task AddRateAsync_ValidRate_SetsRetrievedAt()
    {
        SetupActiveCurrencyPair();

        _exchangeRateRepository
            .Setup(repository =>
                repository.AddAsync(It.IsAny<ExchangeRate>()))
            .Returns(Task.CompletedTask);

        _exchangeRateRepository
            .Setup(repository =>
                repository.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        var before = DateTime.Now;

        var result =
            await _exchangeRateService.AddRateAsync(
                "USD",
                "ZWG",
                25.50m,
                "Manual",
                DateTime.Now);

        var after = DateTime.Now;

        Assert.InRange(
            result.RetrievedAt,
            before,
            after);
    }

    [Fact]
    public async Task AddRateAsync_ValidRate_SavesRate()
    {
        SetupActiveCurrencyPair();

        _exchangeRateRepository
            .Setup(repository =>
                repository.AddAsync(It.IsAny<ExchangeRate>()))
            .Returns(Task.CompletedTask);

        _exchangeRateRepository
            .Setup(repository =>
                repository.SaveChangesAsync())
            .Returns(Task.CompletedTask);

        await _exchangeRateService.AddRateAsync(
            "USD",
            "ZWG",
            25.50m,
            "Manual",
            DateTime.Now);

        _exchangeRateRepository.Verify(
            repository =>
                repository.AddAsync(
                    It.IsAny<ExchangeRate>()),
            Times.Once);

        _exchangeRateRepository.Verify(
            repository =>
                repository.SaveChangesAsync(),
            Times.Once);
    }
}