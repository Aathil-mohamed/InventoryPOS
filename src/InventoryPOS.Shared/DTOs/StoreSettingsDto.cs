namespace InventoryPOS.Shared.DTOs;

public class StoreSettingsDto
{
    public string StoreName { get; set; } = string.Empty;
    public string Address { get; set; } = string.Empty;
    public string Phone { get; set; } = string.Empty;
    public string CurrencySymbol { get; set; } = string.Empty;
    public decimal VatRate { get; set; }
}
