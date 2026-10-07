namespace backend.Domain.Entities;

public class Currency
{
    public int Id { get; set; }

    // ISO 4217 currency code, e.g. USD, ZWG, ZAR.
    public string Code { get; set; } = string.Empty;

    // Human-readable currency name.
    public string Name { get; set; } = string.Empty;

    // Display symbol, e.g. $, ZWG, R.
    public string Symbol { get; set; } = string.Empty;

    // Allows the business to disable a currency
    // without deleting historical currency data.
    public bool IsActive { get; set; } = true;
}
