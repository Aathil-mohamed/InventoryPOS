using FluentValidation;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Application.Validators;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Domain.Enums;
using InventoryPOS.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace InventoryPOS.Infrastructure.Services;

public class SaleService : ISaleService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly ISettingsService _settingsService;
    private readonly IValidator<CreateSaleRequest> _saleValidator;

    public SaleService(
        IUnitOfWork unitOfWork,
        ISettingsService settingsService,
        IValidator<CreateSaleRequest>? saleValidator = null)
    {
        _unitOfWork = unitOfWork;
        _settingsService = settingsService;
        _saleValidator = saleValidator ?? new CreateSaleRequestValidator();
    }

    public async Task<ProcessSaleResult> ProcessSaleAsync(CreateSaleRequest request, CancellationToken cancellationToken = default)
    {
        // 1. Validation
        var validationResult = await _saleValidator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ProcessSaleResult.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        // 2. VAT & Totals Calculation
        var vatRate = await _settingsService.GetVatRateAsync(cancellationToken);
        decimal subTotal = request.Items.Sum(i => (i.UnitPrice * i.Quantity) - i.Discount);
        decimal taxAmount = subTotal * vatRate;
        decimal grandTotal = subTotal + taxAmount - request.DiscountAmount;
        decimal changeAmount = request.PaidAmount > grandTotal ? request.PaidAmount - grandTotal : 0m;

        if (request.PaymentMethod != PaymentMethod.CustomerCredit && request.PaidAmount < grandTotal)
        {
            var symbol = await _settingsService.GetCurrencySymbolAsync(cancellationToken);
            var prefix = string.IsNullOrWhiteSpace(symbol) ? string.Empty : $"{symbol} ";
            return ProcessSaleResult.Failed($"Paid amount ({prefix}{request.PaidAmount:N2}) is less than total price ({prefix}{grandTotal:N2})!");
        }

        // 3. Atomicity & Explicit Database Transaction
        await _unitOfWork.BeginTransactionAsync(cancellationToken);
        try
        {
            var invoiceNumber = await _unitOfWork.GenerateInvoiceNumberAsync(cancellationToken);

            var sale = new Sale
            {
                InvoiceNumber = invoiceNumber,
                CashierId = request.CashierId,
                CustomerId = request.CustomerId,
                SubTotal = subTotal,
                TaxAmount = taxAmount,
                DiscountAmount = request.DiscountAmount,
                GrandTotal = grandTotal,
                PaidAmount = request.PaidAmount,
                ChangeAmount = changeAmount,
                PaymentMethod = request.PaymentMethod,
                Status = SaleStatus.Completed,
                Notes = request.Notes,
                CreatedAt = DateTime.UtcNow
            };

            foreach (var itemReq in request.Items)
            {
                // Re-read stock inside transaction
                var product = await _unitOfWork.Products.GetByIdAsync(itemReq.ProductId);
                if (product == null)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return ProcessSaleResult.Failed($"Product ID {itemReq.ProductId} was not found.");
                }

                if (product.CurrentStock < itemReq.Quantity)
                {
                    await _unitOfWork.RollbackTransactionAsync(cancellationToken);
                    return ProcessSaleResult.Failed($"Insufficient stock for '{product.Name}'. Available: {product.CurrentStock}, Requested: {itemReq.Quantity}.");
                }

                // Deduct stock
                product.CurrentStock -= itemReq.Quantity;
                _unitOfWork.Products.Update(product);

                // Write InventoryLog row
                var inventoryLog = new InventoryLog
                {
                    ProductId = product.Id,
                    QuantityChanged = -itemReq.Quantity,
                    ResultingStock = product.CurrentStock,
                    TransactionType = InventoryTransactionType.SaleDeduction,
                    ReferenceNumber = invoiceNumber,
                    Remarks = $"POS Sale #{invoiceNumber}"
                };
                await _unitOfWork.InventoryLogs.AddAsync(inventoryLog);

                // Create SaleItem
                decimal itemTotal = (itemReq.UnitPrice * itemReq.Quantity) - itemReq.Discount;
                sale.SaleItems.Add(new SaleItem
                {
                    ProductId = product.Id,
                    ProductName = product.Name,
                    UnitPrice = itemReq.UnitPrice,
                    Quantity = itemReq.Quantity,
                    Discount = itemReq.Discount,
                    TotalPrice = itemTotal
                });
            }

            await _unitOfWork.Sales.AddAsync(sale);
            await _unitOfWork.CommitTransactionAsync(cancellationToken);

            return ProcessSaleResult.Succeeded(invoiceNumber, sale.Id);
        }
        catch (DbUpdateConcurrencyException)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return ProcessSaleResult.Failed("Product stock was modified by another concurrent transaction. Please refresh and try again.");
        }
        catch (Exception ex)
        {
            await _unitOfWork.RollbackTransactionAsync(cancellationToken);
            return ProcessSaleResult.Failed($"Failed to process sale: {ex.Message}");
        }
    }

    public async Task<SaleDto?> GetSaleByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var sales = await _unitOfWork.Sales.FindAsync(s => s.Id == id);
        var sale = sales.FirstOrDefault();
        if (sale == null) return null;

        return MapToDto(sale);
    }

    public async Task<IEnumerable<SaleDto>> GetRecentSalesAsync(int count, CancellationToken cancellationToken = default)
    {
        var allSales = await _unitOfWork.Sales.GetAllAsync();
        return allSales
            .OrderByDescending(s => s.CreatedAt)
            .Take(count)
            .Select(MapToDto)
            .ToList();
    }

    public async Task<decimal> GetTodaySalesTotalAsync(CancellationToken cancellationToken = default)
    {
        var allSales = await _unitOfWork.Sales.GetAllAsync();
        var today = DateTime.UtcNow.Date;
        return allSales.Where(s => s.CreatedAt.Date == today).Sum(s => s.GrandTotal);
    }

    public async Task<decimal> GetMonthlySalesTotalAsync(CancellationToken cancellationToken = default)
    {
        var allSales = await _unitOfWork.Sales.GetAllAsync();
        var now = DateTime.UtcNow;
        return allSales
            .Where(s => s.CreatedAt.Year == now.Year && s.CreatedAt.Month == now.Month)
            .Sum(s => s.GrandTotal);
    }

    private static SaleDto MapToDto(Sale s)
    {
        return new SaleDto
        {
            Id = s.Id,
            InvoiceNumber = s.InvoiceNumber,
            CashierId = s.CashierId,
            CashierName = s.Cashier?.FullName ?? string.Empty,
            CustomerId = s.CustomerId,
            CustomerName = s.Customer?.FullName,
            SubTotal = s.SubTotal,
            TaxAmount = s.TaxAmount,
            DiscountAmount = s.DiscountAmount,
            GrandTotal = s.GrandTotal,
            PaidAmount = s.PaidAmount,
            ChangeAmount = s.ChangeAmount,
            PaymentMethod = s.PaymentMethod,
            Status = s.Status,
            CreatedAt = s.CreatedAt,
            Items = s.SaleItems.Select(i => new SaleItemDto
            {
                ProductId = i.ProductId,
                ProductName = i.ProductName,
                UnitPrice = i.UnitPrice,
                Quantity = i.Quantity,
                Discount = i.Discount,
                TotalPrice = i.TotalPrice
            }).ToList()
        };
    }
}
