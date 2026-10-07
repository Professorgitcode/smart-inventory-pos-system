namespace backend.Infrastructure.ExternalServices.ExchangeRates;

public class ZimRateOptions
{
    public string BaseUrl { get; set; } =
        "https://zimrate.statotec.com/api/v1";

    public string ApiKey { get; set; } =
        string.Empty;
}