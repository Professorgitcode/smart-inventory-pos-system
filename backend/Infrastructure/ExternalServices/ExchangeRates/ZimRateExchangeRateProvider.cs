using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.Json.Serialization;
using backend.Application.Currencies.Abstractions;
using backend.Application.Currencies.Models;
using Microsoft.Extensions.Options;

namespace backend.Infrastructure.ExternalServices.ExchangeRates;

public class ZimRateExchangeRateProvider : IExchangeRateProvider
{
    private readonly HttpClient _httpClient;
    private readonly ZimRateOptions _options;

    public ZimRateExchangeRateProvider(
        HttpClient httpClient,
        IOptions<ZimRateOptions> options)
    {
        _httpClient = httpClient;
        _options = options.Value;
    }

    public string Name => "ZimRate";

    // ====================================
    // GET RATES
    // ====================================

    public async Task<List<ExchangeRateData>> GetRatesAsync(
        string baseCurrencyCode,
        CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(baseCurrencyCode))
        {
            throw new ArgumentException(
                "Base currency code is required.",
                nameof(baseCurrencyCode));
        }

        if (baseCurrencyCode.Trim().Length != 3)
        {
            throw new ArgumentException(
                "Base currency code must contain exactly 3 characters.",
                nameof(baseCurrencyCode));
        }

        if (string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            throw new InvalidOperationException(
                "ZimRate API key is not configured.");
        }

        var normalizedBaseCurrency =
            baseCurrencyCode.Trim().ToUpperInvariant();

        var pair =
            $"{normalizedBaseCurrency}/ZWG";

        var request =
            new HttpRequestMessage(
                HttpMethod.Get,
                $"{_options.BaseUrl.TrimEnd('/')}/rates?pair={pair}");

        request.Headers.Authorization =
            new AuthenticationHeaderValue(
                "Bearer",
                _options.ApiKey);

        using var response =
            await _httpClient.SendAsync(
                request,
                cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            throw new HttpRequestException(
                $"ZimRate API returned HTTP {(int)response.StatusCode}.");
        }

        var json =
            await response.Content.ReadAsStringAsync(
                cancellationToken);

        var result =
            JsonSerializer.Deserialize<ZimRateResponse>(
                json,
                new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

        if (result is null)
        {
            throw new InvalidOperationException(
                "ZimRate returned an invalid response.");
        }

        if (result.Data?.Rates is null ||
            result.Data.Rates.Count == 0)
        {
            throw new InvalidOperationException(
                $"ZimRate returned no rate for pair '{pair}'.");
        }

        if (result.Meta is null)
        {
            throw new InvalidOperationException(
                "ZimRate response did not contain metadata.");
        }

        var rate =
            result.Data.Rates[0];

        // ====================================
        // VALIDATE CURRENCY PAIR
        // ====================================

        if (string.IsNullOrWhiteSpace(rate.CurrencyPair))
        {
            throw new InvalidOperationException(
                "ZimRate returned an empty currency pair.");
        }

        var pairParts =
            rate.CurrencyPair.Split(
                '/',
                StringSplitOptions.TrimEntries);

        if (pairParts.Length != 2 ||
            string.IsNullOrWhiteSpace(pairParts[0]) ||
            string.IsNullOrWhiteSpace(pairParts[1]))
        {
            throw new InvalidOperationException(
                $"ZimRate returned an invalid currency pair '{rate.CurrencyPair}'.");
        }

        var returnedBaseCurrency =
            pairParts[0].ToUpperInvariant();

        var returnedQuoteCurrency =
            pairParts[1].ToUpperInvariant();

        if (returnedBaseCurrency != normalizedBaseCurrency ||
            returnedQuoteCurrency != "ZWG")
        {
            throw new InvalidOperationException(
                $"ZimRate returned unexpected currency pair '{rate.CurrencyPair}'.");
        }

        // ====================================
        // VALIDATE RATE
        // ====================================

        if (rate.Avg <= 0)
        {
            throw new InvalidOperationException(
                $"ZimRate returned an invalid average rate for '{pair}'.");
        }

        // ====================================
        // VALIDATE EFFECTIVE TIME
        // ====================================

        if (result.Meta.LastUpdated == default)
        {
            throw new InvalidOperationException(
                "ZimRate response did not contain a valid last-updated time.");
        }

        // ====================================
        // MAP PROVIDER DATA
        // ====================================

        return new List<ExchangeRateData>
        {
            new()
            {
                BaseCurrencyCode =
                    returnedBaseCurrency,

                QuoteCurrencyCode =
                    returnedQuoteCurrency,

                Rate =
                    rate.Avg,

                Source =
                    Name,

                EffectiveAt =
                    result.Meta.LastUpdated
            }
        };
    }

    // ====================================
    // ZIMRATE RESPONSE MODELS
    // ====================================

    private class ZimRateResponse
    {
        public ZimRateData? Data { get; set; }

        public ZimRateMeta? Meta { get; set; }
    }

    private class ZimRateData
    {
        public List<ZimRateEntry> Rates { get; set; } = new();
    }

    private class ZimRateEntry
    {
        [JsonPropertyName("currency_pair")]
        public string CurrencyPair { get; set; } = string.Empty;

        public decimal Bid { get; set; }

        public decimal Ask { get; set; }

        public decimal Avg { get; set; }

        [JsonPropertyName("date_label")]
        public string DateLabel { get; set; } = string.Empty;
    }

    private class ZimRateMeta
    {
        [JsonPropertyName("last_updated")]
        public DateTime LastUpdated { get; set; }
    }
}