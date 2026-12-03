using FluentValidation;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Application.Validators;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace InventoryPOS.Infrastructure.Services;

public class InventoryService : IInventoryService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<StockAdjustmentDto> _adjustmentValidator;

    public InventoryService(
        IUnitOfWork unitOfWork,
        IValidator<StockAdjustmentDto>? adjustmentValidator = null)
    {
        _unitOfWork = unitOfWork;
        _adjustmentValidator = adjustmentValidator ?? new StockAdjustmentDtoValidator();
    }

    public async Task<IEnumerable<InventoryLogDto>> GetLogsForProductAsync(int productId, CancellationToken cancellationToken = default)
    {
        var logs = await _unitOfWork.InventoryLogs.FindAsync(l => l.ProductId == productId);
        return logs
            .OrderByDescending(l => l.CreatedAt)
            .Select(l => new InventoryLogDto
            {
                Id = l.Id,
                ProductId = l.ProductId,
                ProductName = l.Product?.Name ?? string.Empty,
                QuantityChanged = l.QuantityChanged,
                ResultingStock = l.ResultingStock,
                TransactionType = l.TransactionType,
                ReferenceNumber = l.ReferenceNumber,
                Remarks = l.Remarks,
                CreatedAt = l.CreatedAt
            }).ToList();
    }

    public async Task<IEnumerable<ProductDto>> GetLowStockProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        return products
            .Where(p => p.CurrentStock <= p.ReorderLevel)
            .Select(p => new ProductDto
            {
                Id = p.Id,
                Name = p.Name,
                SKU = p.SKU,
                Barcode = p.Barcode,
                CostPrice = p.CostPrice,
                SellingPrice = p.SellingPrice,
                CurrentStock = p.CurrentStock,
                ReorderLevel = p.ReorderLevel
            }).ToList();
    }

    public async Task<int> GetLowStockCountAsync(CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        return products.Count(p => p.CurrentStock <= p.ReorderLevel);
    }

    public async Task<ServiceResult> AdjustStockAsync(StockAdjustmentDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _adjustmentValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ServiceResult.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        try
        {
            var product = await _unitOfWork.Products.GetByIdAsync(dto.ProductId);
            if (product == null)
            {
                return ServiceResult.Failed($"Product with ID {dto.ProductId} was not found.");
            }

            int newStock = product.CurrentStock + dto.QuantityChanged;
            if (newStock < 0)
            {
                return ServiceResult.Failed($"Cannot adjust stock below zero. Current: {product.CurrentStock}, Adjustment: {dto.QuantityChanged}.");
            }

            product.CurrentStock = newStock;
            _unitOfWork.Products.Update(product);

            var log = new InventoryLog
            {
                ProductId = product.Id,
                QuantityChanged = dto.QuantityChanged,
                ResultingStock = newStock,
                TransactionType = dto.TransactionType,
                ReferenceNumber = dto.ReferenceNumber,
                Remarks = dto.Remarks
            };

            await _unitOfWork.InventoryLogs.AddAsync(log);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult.Succeeded();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Failed("The product stock was modified by another concurrent transaction. Please refresh and try again.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Failed($"Error adjusting stock: {ex.Message}");
        }
    }
}
