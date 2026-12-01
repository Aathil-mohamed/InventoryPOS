using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Application.Interfaces;

public interface ISaleService
{
    Task<ProcessSaleResult> ProcessSaleAsync(CreateSaleRequest request, CancellationToken cancellationToken = default);
    Task<SaleDto?> GetSaleByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<SaleDto>> GetRecentSalesAsync(int count, CancellationToken cancellationToken = default);
    Task<decimal> GetTodaySalesTotalAsync(CancellationToken cancellationToken = default);
    Task<decimal> GetMonthlySalesTotalAsync(CancellationToken cancellationToken = default);
}
