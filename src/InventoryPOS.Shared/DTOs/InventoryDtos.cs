using InventoryPOS.Domain.Enums;

namespace InventoryPOS.Shared.DTOs;

public class InventoryLogDto
{
    public int Id { get; set; }
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public int QuantityChanged { get; set; }
    public int ResultingStock { get; set; }
    public InventoryTransactionType TransactionType { get; set; }
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
    public DateTime CreatedAt { get; set; }
}

public class StockAdjustmentDto
{
    public int ProductId { get; set; }
    public int QuantityChanged { get; set; }
    public InventoryTransactionType TransactionType { get; set; } = InventoryTransactionType.Adjustment;
    public string ReferenceNumber { get; set; } = string.Empty;
    public string Remarks { get; set; } = string.Empty;
}
