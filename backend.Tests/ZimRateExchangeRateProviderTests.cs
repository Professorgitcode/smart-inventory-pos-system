using System.Net;
using System.Net.Http.Headers;
using System.Text;
using backend.Application.Currencies.Models;
using backend.Infrastructure.ExternalServices.ExchangeRates;
using Microsoft.Extensions.Options;

namespace backend.Tests;

public class ZimRateExchangeRateProviderTests
{
    // ====================================
    // TEST DATA
    // ====================================

    private const string ApiKey =
        "test-api-key";

    private static ZimRateExchangeRateProvider CreateProvider(
        HttpMessageHandler handler)
    {
        var httpClient =
            new HttpClient(handler);

        var options =
            Options.Create(
                new ZimRateOptions
                {
                    BaseUrl =
                        "https://zimrate.test/api/v1",

                    ApiKey =
                        ApiKey
                });

        return new ZimRateExchangeRateProvider(
            httpClient,
            options);
    }

    // ====================================
    // SUCCESSFUL RESPONSE
    // ====================================

    [Fact]
    public async Task GetRatesAsync_ValidResponse_ReturnsExchangeRateData()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 25.40,
                            "ask": 25.60,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                request =>
                {
                    return CreateResponse(
                        HttpStatusCode.OK,
                        responseJson);
                });

        var provider =
            CreateProvider(handler);

        var result =
            await provider.GetRatesAsync("USD");

        Assert.Single(result);

        var rate =
            result[0];

        Assert.Equal("USD", rate.BaseCurrencyCode);
        Assert.Equal("ZWG", rate.QuoteCurrencyCode);
        Assert.Equal(25.50m, rate.Rate);
        Assert.Equal("ZimRate", rate.Source);
        Assert.Equal(
            new DateTime(
                2026,
                10,
                5,
                10,
                0,
                0),
            rate.EffectiveAt);
    }

    // ====================================
    // AVERAGE RATE SELECTION
    // ====================================

    [Fact]
    public async Task GetRatesAsync_ValidResponse_UsesAverageRate()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 25.00,
                            "ask": 26.00,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.OK,
                        responseJson));

        var provider =
            CreateProvider(handler);

        var result =
            await provider.GetRatesAsync("USD");

        Assert.Equal(
            25.50m,
            result[0].Rate);
    }

    // ====================================
    // REQUEST URL
    // ====================================

    [Fact]
    public async Task GetRatesAsync_ValidCurrency_BuildsCorrectRequest()
    {
        HttpRequestMessage? capturedRequest =
            null;

        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 25.40,
                            "ask": 25.60,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                request =>
                {
                    capturedRequest =
                        request;

                    return CreateResponse(
                        HttpStatusCode.OK,
                        responseJson);
                });

        var provider =
            CreateProvider(handler);

        await provider.GetRatesAsync("USD");

        Assert.NotNull(capturedRequest);

        Assert.Equal(
            "https://zimrate.test/api/v1/rates?pair=USD/ZWG",
            capturedRequest!.RequestUri!.ToString());
    }

    // ====================================
    // AUTHENTICATION HEADER
    // ====================================

    [Fact]
    public async Task GetRatesAsync_ConfiguredApiKey_SendsBearerToken()
    {
        HttpRequestMessage? capturedRequest =
            null;

        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 25.40,
                            "ask": 25.60,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                request =>
                {
                    capturedRequest =
                        request;

                    return CreateResponse(
                        HttpStatusCode.OK,
                        responseJson);
                });

        var provider =
            CreateProvider(handler);

        await provider.GetRatesAsync("USD");

        Assert.NotNull(capturedRequest);
        Assert.NotNull(
            capturedRequest!.Headers.Authorization);

        Assert.Equal(
            "Bearer",
            capturedRequest.Headers.Authorization!.Scheme);

        Assert.Equal(
            ApiKey,
            capturedRequest.Headers.Authorization.Parameter);
    }

    // ====================================
    // LOWERCASE INPUT
    // ====================================

    [Fact]
    public async Task GetRatesAsync_LowercaseCurrency_NormalizesCurrencyPair()
    {
        HttpRequestMessage? capturedRequest =
            null;

        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 25.40,
                            "ask": 25.60,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                request =>
                {
                    capturedRequest =
                        request;

                    return CreateResponse(
                        HttpStatusCode.OK,
                        responseJson);
                });

        var provider =
            CreateProvider(handler);

        await provider.GetRatesAsync("usd");

        Assert.Equal(
            "https://zimrate.test/api/v1/rates?pair=USD/ZWG",
            capturedRequest!.RequestUri!.ToString());
    }

    // ====================================
    // MISSING API KEY
    // ====================================

    [Fact]
    public async Task GetRatesAsync_MissingApiKey_ThrowsInvalidOperationException()
    {
        var handler =
            new TestHttpMessageHandler(
                _ =>
                    throw new InvalidOperationException(
                        "HTTP should not be called."));

        var httpClient =
            new HttpClient(handler);

        var options =
            Options.Create(
                new ZimRateOptions
                {
                    BaseUrl =
                        "https://zimrate.test/api/v1",

                    ApiKey =
                        string.Empty
                });

        var provider =
            new ZimRateExchangeRateProvider(
                httpClient,
                options);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // INVALID CURRENCY
    // ====================================

    [Fact]
    public async Task GetRatesAsync_InvalidCurrencyLength_ThrowsArgumentException()
    {
        var handler =
            new TestHttpMessageHandler(
                _ =>
                    throw new InvalidOperationException(
                        "HTTP should not be called."));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<ArgumentException>(() =>
            provider.GetRatesAsync("US"));
    }

    // ====================================
    // HTTP FAILURE
    // ====================================

    [Fact]
    public async Task GetRatesAsync_HttpFailure_ThrowsHttpRequestException()
    {
        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.Unauthorized,
                        ""));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // EMPTY RATE RESPONSE
    // ====================================

    [Fact]
    public async Task GetRatesAsync_EmptyRates_ThrowsInvalidOperationException()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": []
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.OK,
                        responseJson));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // INVALID CURRENCY PAIR
    // ====================================

    [Fact]
    public async Task GetRatesAsync_InvalidCurrencyPair_ThrowsInvalidOperationException()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "INVALID",
                            "bid": 25.40,
                            "ask": 25.60,
                            "avg": 25.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.OK,
                        responseJson));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // UNEXPECTED CURRENCY PAIR
    // ====================================

    [Fact]
    public async Task GetRatesAsync_UnexpectedCurrencyPair_ThrowsInvalidOperationException()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "EUR/ZWG",
                            "bid": 30.40,
                            "ask": 30.60,
                            "avg": 30.50,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.OK,
                        responseJson));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // INVALID RATE
    // ====================================

    [Fact]
    public async Task GetRatesAsync_NonPositiveAverageRate_ThrowsInvalidOperationException()
    {
        var responseJson =
            """
            {
                "data": {
                    "rates": [
                        {
                            "currency_pair": "USD/ZWG",
                            "bid": 0,
                            "ask": 0,
                            "avg": 0,
                            "date_label": "2026-10-05"
                        }
                    ]
                },
                "meta": {
                    "last_updated": "2026-10-05T10:00:00"
                }
            }
            """;

        var handler =
            new TestHttpMessageHandler(
                _ =>
                    CreateResponse(
                        HttpStatusCode.OK,
                        responseJson));

        var provider =
            CreateProvider(handler);

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            provider.GetRatesAsync("USD"));
    }

    // ====================================
    // RESPONSE HELPER
    // ====================================

    private static HttpResponseMessage CreateResponse(
        HttpStatusCode statusCode,
        string content)
    {
        return new HttpResponseMessage(statusCode)
        {
            Content =
                new StringContent(
                    content,
                    Encoding.UTF8,
                    "application/json")
        };
    }

    // ====================================
    // TEST HTTP HANDLER
    // ====================================

    private sealed class TestHttpMessageHandler
        : HttpMessageHandler
    {
        private readonly Func<
            HttpRequestMessage,
            HttpResponseMessage> _handler;

        public TestHttpMessageHandler(
            Func<
                HttpRequestMessage,
                HttpResponseMessage> handler)
        {
            _handler = handler;
        }

        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken)
        {
            return Task.FromResult(
                _handler(request));
        }
    }
}