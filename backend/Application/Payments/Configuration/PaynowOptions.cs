namespace backend.Application.Payments.Configuration;

public class PaynowOptions
{
    // ====================================
    // PAYNOW CONFIGURATION
    // ====================================

    public string IntegrationId { get; set; } = string.Empty;

    public string IntegrationKey { get; set; } = string.Empty;

    public string BaseUrl { get; set; } = string.Empty;

    public string ReturnUrl { get; set; } = string.Empty;

    public string ResultUrl { get; set; } = string.Empty;
}
