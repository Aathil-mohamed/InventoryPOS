using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Application.Interfaces;

public interface IInventoryService
{
    Task<IEnumerable<InventoryLogDto>> GetLogsForProductAsync(int productId, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProductDto>> GetLowStockProductsAsync(CancellationToken cancellationToken = default);
    Task<int> GetLowStockCountAsync(CancellationToken cancellationToken = default);
    Task<ServiceResult> AdjustStockAsync(StockAdjustmentDto dto, CancellationToken cancellationToken = default);
}
