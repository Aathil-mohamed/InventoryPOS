using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Application.Interfaces;

public interface ISettingsService
{
    Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken = default);
    Task<T> GetSettingAsync<T>(string key, T defaultValue, CancellationToken cancellationToken = default);
    Task<decimal> GetVatRateAsync(CancellationToken cancellationToken = default);
    Task<string> GetCurrencySymbolAsync(CancellationToken cancellationToken = default);
    Task<StoreSettingsDto> GetStoreSettingsAsync(CancellationToken cancellationToken = default);
    Task SetSettingAsync(string key, string value, string? category = null, CancellationToken cancellationToken = default);

    string CurrencySymbol { get; }
    decimal VatRate { get; }

    Task RefreshCacheAsync(CancellationToken cancellationToken = default);
    void InvalidateCache();
}
