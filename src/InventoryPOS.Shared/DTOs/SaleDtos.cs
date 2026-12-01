using InventoryPOS.Domain.Enums;

namespace InventoryPOS.Shared.DTOs;

public class CreateSaleRequest
{
    public int CashierId { get; set; }
    public int? CustomerId { get; set; }
    public PaymentMethod PaymentMethod { get; set; } = PaymentMethod.Cash;
    public decimal PaidAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public string? Notes { get; set; }
    public List<CreateSaleItemRequest> Items { get; set; } = new();
}

public class CreateSaleItemRequest
{
    public int ProductId { get; set; }
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public decimal Discount { get; set; }
}

public class ProcessSaleResult
{
    public bool Success { get; set; }
    public string? InvoiceNumber { get; set; }
    public List<string> Errors { get; set; } = new();
    public int? SaleId { get; set; }

    public static ProcessSaleResult Succeeded(string invoiceNumber, int? saleId = null) =>
        new() { Success = true, InvoiceNumber = invoiceNumber, SaleId = saleId };

    public static ProcessSaleResult Failed(params string[] errors) =>
        new() { Success = false, Errors = errors.ToList() };

    public static ProcessSaleResult Failed(IEnumerable<string> errors) =>
        new() { Success = false, Errors = errors.ToList() };
}

public class SaleDto
{
    public int Id { get; set; }
    public string InvoiceNumber { get; set; } = string.Empty;
    public int CashierId { get; set; }
    public string CashierName { get; set; } = string.Empty;
    public int? CustomerId { get; set; }
    public string? CustomerName { get; set; }
    public decimal SubTotal { get; set; }
    public decimal TaxAmount { get; set; }
    public decimal DiscountAmount { get; set; }
    public decimal GrandTotal { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal ChangeAmount { get; set; }
    public PaymentMethod PaymentMethod { get; set; }
    public SaleStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public List<SaleItemDto> Items { get; set; } = new();
}

public class SaleItemDto
{
    public int ProductId { get; set; }
    public string ProductName { get; set; } = string.Empty;
    public decimal UnitPrice { get; set; }
    public int Quantity { get; set; }
    public decimal Discount { get; set; }
    public decimal TotalPrice { get; set; }
}
