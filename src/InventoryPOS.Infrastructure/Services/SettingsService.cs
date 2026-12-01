using System.Collections.Concurrent;
using System.Globalization;
using InventoryPOS.Application.Common;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Shared.DTOs;
using Microsoft.Extensions.DependencyInjection;

namespace InventoryPOS.Infrastructure.Services;

public class SettingsService : ISettingsService
{
    private readonly IServiceScopeFactory? _scopeFactory;
    private readonly IUnitOfWork? _unitOfWork;
    private readonly ConcurrentDictionary<string, string> _cache = new();
    private readonly SemaphoreSlim _initLock = new(1, 1);
    private volatile bool _isInitialized;

    public SettingsService(IServiceScopeFactory scopeFactory)
    {
        _scopeFactory = scopeFactory;
    }

    public SettingsService(IUnitOfWork unitOfWork)
    {
        _unitOfWork = unitOfWork;
    }

    private async Task EnsureInitializedAsync(CancellationToken cancellationToken = default)
    {
        if (_isInitialized) return;

        await _initLock.WaitAsync(cancellationToken);
        try
        {
            if (!_isInitialized)
            {
                await RefreshCacheInternalAsync(cancellationToken);
                _isInitialized = true;
            }
        }
        finally
        {
            _initLock.Release();
        }
    }

    public async Task RefreshCacheAsync(CancellationToken cancellationToken = default)
    {
        await _initLock.WaitAsync(cancellationToken);
        try
        {
            await RefreshCacheInternalAsync(cancellationToken);
            _isInitialized = true;
        }
        finally
        {
            _initLock.Release();
        }
    }

    private async Task RefreshCacheInternalAsync(CancellationToken cancellationToken)
    {
        if (_unitOfWork != null)
        {
            var settings = await _unitOfWork.SystemSettings.GetAllAsync();
            UpdateCacheFromList(settings);
        }
        else if (_scopeFactory != null)
        {
            using var scope = _scopeFactory.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            var settings = await unitOfWork.SystemSettings.GetAllAsync();
            UpdateCacheFromList(settings);
        }
    }

    private void UpdateCacheFromList(IEnumerable<SystemSetting> settings)
    {
        _cache.Clear();
        foreach (var setting in settings)
        {
            _cache[setting.Key] = setting.Value;
        }
    }

    public void InvalidateCache()
    {
        _cache.Clear();
        _isInitialized = false;
    }

    public async Task<string?> GetSettingAsync(string key, CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return _cache.TryGetValue(key, out var val) ? val : null;
    }

    public async Task<T> GetSettingAsync<T>(string key, T defaultValue, CancellationToken cancellationToken = default)
    {
        var val = await GetSettingAsync(key, cancellationToken);
        if (string.IsNullOrWhiteSpace(val)) return defaultValue;

        try
        {
            return (T)Convert.ChangeType(val, typeof(T), CultureInfo.InvariantCulture);
        }
        catch
        {
            return defaultValue;
        }
    }

    public async Task<decimal> GetVatRateAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return VatRate;
    }

    public async Task<string> GetCurrencySymbolAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);
        return CurrencySymbol;
    }

    public string CurrencySymbol
    {
        get
        {
            if (_cache.TryGetValue(SettingKeys.CurrencySymbol, out var symbol) && !string.IsNullOrWhiteSpace(symbol))
                return symbol;
            if (_cache.TryGetValue(SettingKeys.CurrencySymbolFallback, out var fallback) && !string.IsNullOrWhiteSpace(fallback))
                return fallback;
            return string.Empty;
        }
    }

    public decimal VatRate
    {
        get
        {
            if (_cache.TryGetValue(SettingKeys.VatRate, out var vatStr) && decimal.TryParse(vatStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var rate))
                return rate;
            if (_cache.TryGetValue(SettingKeys.VatRateFallback, out var fbStr) && decimal.TryParse(fbStr, NumberStyles.Any, CultureInfo.InvariantCulture, out var fbRate))
                return fbRate;
            return 0m;
        }
    }

    public async Task<StoreSettingsDto> GetStoreSettingsAsync(CancellationToken cancellationToken = default)
    {
        await EnsureInitializedAsync(cancellationToken);

        return new StoreSettingsDto
        {
            StoreName = _cache.TryGetValue(SettingKeys.StoreName, out var name) ? name : (_cache.TryGetValue(SettingKeys.StoreNameFallback, out var nfb) ? nfb : string.Empty),
            Address = _cache.TryGetValue(SettingKeys.StoreAddress, out var addr) ? addr : (_cache.TryGetValue(SettingKeys.StoreAddressFallback, out var afb) ? afb : string.Empty),
            Phone = _cache.TryGetValue(SettingKeys.StorePhone, out var phone) ? phone : (_cache.TryGetValue(SettingKeys.StorePhoneFallback, out var pfb) ? pfb : string.Empty),
            CurrencySymbol = CurrencySymbol,
            VatRate = VatRate
        };
    }

    public async Task SetSettingAsync(string key, string value, string? category = null, CancellationToken cancellationToken = default)
    {
        if (_unitOfWork != null)
        {
            await SaveSettingInternalAsync(_unitOfWork, key, value, category);
        }
        else if (_scopeFactory != null)
        {
            using var scope = _scopeFactory.CreateScope();
            var unitOfWork = scope.ServiceProvider.GetRequiredService<IUnitOfWork>();
            await SaveSettingInternalAsync(unitOfWork, key, value, category);
        }

        _cache[key] = value;
    }

    private static async Task SaveSettingInternalAsync(IUnitOfWork unitOfWork, string key, string value, string? category)
    {
        var existing = (await unitOfWork.SystemSettings.FindAsync(s => s.Key == key)).FirstOrDefault();
        if (existing != null)
        {
            existing.Value = value;
            if (category != null) existing.Category = category;
            unitOfWork.SystemSettings.Update(existing);
        }
        else
        {
            await unitOfWork.SystemSettings.AddAsync(new SystemSetting
            {
                Key = key,
                Value = value,
                Category = category
            });
        }
        await unitOfWork.SaveChangesAsync();
    }
}
