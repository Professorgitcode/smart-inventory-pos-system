using backend.Application.Common.Abstractions;
using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using backend.Application.Currencies.Services;
using backend.Domain.Entities;
using backend.Infrastructure.ExternalServices.ExchangeRates;
using Microsoft.Extensions.Options;
using Moq;

namespace backend.Tests;

public class ExchangeRateResolutionServiceTests
{
    private readonly Mock<IExchangeRateSyncService> _syncServiceMock;
    private readonly Mock<IExchangeRateRepository> _repositoryMock;
    private readonly Mock<IClock> _clockMock;

    private readonly ExchangeRateOptions _options;

    private readonly ExchangeRateResolutionService _service;

    public ExchangeRateResolutionServiceTests()
    {
        _syncServiceMock =
            new Mock<IExchangeRateSyncService>();

        _repositoryMock =
            new Mock<IExchangeRateRepository>();

        _clockMock =
            new Mock<IClock>();

        _options = new ExchangeRateOptions
        {
            MaximumCacheAge = TimeSpan.FromHours(24)
        };

        _service =
            new ExchangeRateResolutionService(
                _syncServiceMock.Object,
                _repositoryMock.Object,
                _clockMock.Object,
                Options.Create(_options)
            );
    }

    // ====================================
    // PROVIDER SUCCESS
    // ====================================

    [Fact]
    public async Task ResolveAsync_ProviderReturnsRequestedRate_ReturnsLiveRate()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var rate =
            CreateRate(
                "USD",
                "ZWG",
                25.50m,
                now
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new List<ExchangeRate>
                {
                    rate
                });

        var result =
            await _service.ResolveAsync(
                "USD",
                "ZWG"
            );

        Assert.Same(rate, result.Rate);
        Assert.False(result.IsCached);
        Assert.True(result.IsFresh);
        Assert.Equal(TimeSpan.Zero, result.Age);

        _repositoryMock.Verify(
            repository =>
                repository.GetLatestAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>()),
            Times.Never
        );
    }

    // ====================================
    // PROVIDER SUCCESS WITH OTHER PAIR
    // ====================================

    [Fact]
    public async Task ResolveAsync_ProviderDoesNotReturnRequestedPair_FallsBackToCache()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var unrelatedRate =
            CreateRate(
                "ZAR",
                "ZWG",
                14.20m,
                now
            );

        var cachedRate =
            CreateRate(
                "USD",
                "ZWG",
                25.10m,
                now.AddHours(-2)
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new List<ExchangeRate>
                {
                    unrelatedRate
                });

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(cachedRate);

        var result =
            await _service.ResolveAsync(
                "USD",
                "ZWG"
            );

        Assert.Same(cachedRate, result.Rate);
        Assert.True(result.IsCached);
        Assert.True(result.IsFresh);
        Assert.Equal(
            TimeSpan.FromHours(2),
            result.Age
        );
    }

    // ====================================
    // PROVIDER FAILURE
    // ====================================

    [Fact]
    public async Task ResolveAsync_ProviderFails_UsesFreshCachedRate()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var cachedRate =
            CreateRate(
                "USD",
                "ZWG",
                25.10m,
                now.AddHours(-6)
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new HttpRequestException(
                    "Provider unavailable."
                ));

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(cachedRate);

        var result =
            await _service.ResolveAsync(
                "USD",
                "ZWG"
            );

        Assert.Same(cachedRate, result.Rate);
        Assert.True(result.IsCached);
        Assert.True(result.IsFresh);
        Assert.Equal(
            TimeSpan.FromHours(6),
            result.Age
        );
    }

    // ====================================
    // CACHE EXACTLY AT LIMIT
    // ====================================

    [Fact]
    public async Task ResolveAsync_CacheAgeExactlyAtMaximum_IsAccepted()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var cachedRate =
            CreateRate(
                "USD",
                "ZWG",
                25.10m,
                now.AddHours(-24)
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new HttpRequestException(
                    "Provider unavailable."
                ));

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(cachedRate);

        var result =
            await _service.ResolveAsync(
                "USD",
                "ZWG"
            );

        Assert.True(result.IsCached);
        Assert.True(result.IsFresh);
        Assert.Equal(
            TimeSpan.FromHours(24),
            result.Age
        );
    }

    // ====================================
    // EXPIRED CACHE
    // ====================================

    [Fact]
    public async Task ResolveAsync_CachedRateIsExpired_Throws()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var cachedRate =
            CreateRate(
                "USD",
                "ZWG",
                25.10m,
                now.AddHours(-25)
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new HttpRequestException(
                    "Provider unavailable."
                ));

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(cachedRate);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    _service.ResolveAsync(
                        "USD",
                        "ZWG"
                    )
            );

        Assert.Contains(
            "has expired",
            exception.Message
        );
    }

    // ====================================
    // NO CACHE
    // ====================================

    [Fact]
    public async Task ResolveAsync_ProviderFailsAndNoCacheExists_Throws()
    {
        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new HttpRequestException(
                    "Provider unavailable."
                ));

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(
                (ExchangeRate?)null
            );

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    _service.ResolveAsync(
                        "USD",
                        "ZWG"
                    )
            );

        Assert.Contains(
            "No exchange rate is available",
            exception.Message
        );
    }

    // ====================================
    // FUTURE CACHE TIMESTAMP
    // ====================================

    [Fact]
    public async Task ResolveAsync_CachedRateHasFutureTimestamp_Throws()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var cachedRate =
            CreateRate(
                "USD",
                "ZWG",
                25.10m,
                now.AddMinutes(1)
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ThrowsAsync(
                new HttpRequestException(
                    "Provider unavailable."
                ));

        _repositoryMock
            .Setup(repository =>
                repository.GetLatestAsync(
                    "USD",
                    "ZWG"))
            .ReturnsAsync(cachedRate);

        var exception =
            await Assert.ThrowsAsync<InvalidOperationException>(
                () =>
                    _service.ResolveAsync(
                        "USD",
                        "ZWG"
                    )
            );

        Assert.Contains(
            "future retrieval timestamp",
            exception.Message
        );
    }

    // ====================================
    // CANCELLATION
    // ====================================

    [Fact]
    public async Task ResolveAsync_ProviderCancellation_IsPropagated()
    {
        using var cancellationSource =
            new CancellationTokenSource();

        var cancellationToken =
            cancellationSource.Token;

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    cancellationToken))
            .ThrowsAsync(
                new OperationCanceledException(
                    cancellationToken
                ));

        await Assert.ThrowsAsync<OperationCanceledException>(
            () =>
                _service.ResolveAsync(
                    "USD",
                    "ZWG",
                    cancellationToken
                )
        );

        _repositoryMock.Verify(
            repository =>
                repository.GetLatestAsync(
                    It.IsAny<string>(),
                    It.IsAny<string>()),
            Times.Never
        );
    }

    // ====================================
    // LOWERCASE NORMALIZATION
    // ====================================

    [Fact]
    public async Task ResolveAsync_LowercaseCurrencyCodes_AreNormalized()
    {
        var now =
            new DateTime(
                2026,
                10,
                5,
                12,
                0,
                0
            );

        _clockMock
            .Setup(clock => clock.Now)
            .Returns(now);

        var rate =
            CreateRate(
                "USD",
                "ZWG",
                25.50m,
                now
            );

        _syncServiceMock
            .Setup(service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()))
            .ReturnsAsync(
                new List<ExchangeRate>
                {
                    rate
                });

        var result =
            await _service.ResolveAsync(
                " usd ",
                " zwg "
            );

        Assert.Same(rate, result.Rate);

        _syncServiceMock.Verify(
            service =>
                service.SynchronizeAsync(
                    "USD",
                    It.IsAny<CancellationToken>()),
            Times.Once
        );
    }

    // ====================================
    // INVALID BASE CURRENCY
    // ====================================

    [Fact]
    public async Task ResolveAsync_InvalidBaseCurrency_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () =>
                _service.ResolveAsync(
                    "US",
                    "ZWG"
                )
        );

        _syncServiceMock.Verify(
            service =>
                service.SynchronizeAsync(
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    // ====================================
    // INVALID QUOTE CURRENCY
    // ====================================

    [Fact]
    public async Task ResolveAsync_InvalidQuoteCurrency_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () =>
                _service.ResolveAsync(
                    "USD",
                    "ZW"
                )
        );

        _syncServiceMock.Verify(
            service =>
                service.SynchronizeAsync(
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    // ====================================
    // SAME CURRENCY
    // ====================================

    [Fact]
    public async Task ResolveAsync_SameCurrency_Throws()
    {
        await Assert.ThrowsAsync<ArgumentException>(
            () =>
                _service.ResolveAsync(
                    "USD",
                    "USD"
                )
        );

        _syncServiceMock.Verify(
            service =>
                service.SynchronizeAsync(
                    It.IsAny<string>(),
                    It.IsAny<CancellationToken>()),
            Times.Never
        );
    }

    // ====================================
    // TEST RATE FACTORY
    // ====================================

    private static ExchangeRate CreateRate(
        string baseCurrencyCode,
        string quoteCurrencyCode,
        decimal rate,
        DateTime retrievedAt)
    {
        return new ExchangeRate
        {
            Id = 1,
            BaseCurrencyCode = baseCurrencyCode,
            QuoteCurrencyCode = quoteCurrencyCode,
            Rate = rate,
            Source = "Test",
            EffectiveAt = retrievedAt,
            RetrievedAt = retrievedAt,
            IsActive = true
        };
    }
}