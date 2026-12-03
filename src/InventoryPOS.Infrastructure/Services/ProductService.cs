using FluentValidation;
using InventoryPOS.Application.Interfaces;
using InventoryPOS.Application.Validators;
using InventoryPOS.Domain.Entities;
using InventoryPOS.Shared.DTOs;
using Microsoft.EntityFrameworkCore;

namespace InventoryPOS.Infrastructure.Services;

public class ProductService : IProductService
{
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateProductDto> _createValidator;
    private readonly IValidator<UpdateProductDto> _updateValidator;

    public ProductService(
        IUnitOfWork unitOfWork,
        IValidator<CreateProductDto>? createValidator = null,
        IValidator<UpdateProductDto>? updateValidator = null)
    {
        _unitOfWork = unitOfWork;
        _createValidator = createValidator ?? new CreateProductDtoValidator();
        _updateValidator = updateValidator ?? new UpdateProductDtoValidator();
    }

    public async Task<IEnumerable<ProductDto>> GetAllProductsAsync(CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.Products.GetAllAsync();
        return products.Select(MapToDto).ToList();
    }

    public async Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var product = await _unitOfWork.Products.GetByIdAsync(id);
        return product == null ? null : MapToDto(product);
    }

    public async Task<ProductDto?> GetProductByBarcodeAsync(string barcode, CancellationToken cancellationToken = default)
    {
        var products = await _unitOfWork.Products.FindAsync(p => p.Barcode == barcode);
        var product = products.FirstOrDefault();
        return product == null ? null : MapToDto(product);
    }

    public async Task<ServiceResult<ProductDto>> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _createValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ServiceResult<ProductDto>.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        try
        {
            var existing = await _unitOfWork.Products.FindAsync(p => p.SKU == dto.SKU);
            if (existing.Any())
            {
                return ServiceResult<ProductDto>.Failed($"Product with SKU '{dto.SKU}' already exists.");
            }

            var product = new Product
            {
                Name = dto.Name,
                SKU = dto.SKU,
                Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? dto.SKU : dto.Barcode,
                Description = dto.Description,
                CategoryId = dto.CategoryId,
                BrandId = dto.BrandId,
                SupplierId = dto.SupplierId,
                CostPrice = dto.CostPrice,
                SellingPrice = dto.SellingPrice,
                CurrentStock = dto.CurrentStock,
                ReorderLevel = dto.ReorderLevel
            };

            await _unitOfWork.Products.AddAsync(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<ProductDto>.Succeeded(MapToDto(product));
        }
        catch (Exception ex)
        {
            return ServiceResult<ProductDto>.Failed($"Error creating product: {ex.Message}");
        }
    }

    public async Task<ServiceResult<ProductDto>> UpdateProductAsync(UpdateProductDto dto, CancellationToken cancellationToken = default)
    {
        var validationResult = await _updateValidator.ValidateAsync(dto, cancellationToken);
        if (!validationResult.IsValid)
        {
            return ServiceResult<ProductDto>.Failed(validationResult.Errors.Select(e => e.ErrorMessage));
        }

        try
        {
            var existingWithSku = await _unitOfWork.Products.FindAsync(p => p.SKU == dto.SKU && p.Id != dto.Id);
            if (existingWithSku.Any())
            {
                return ServiceResult<ProductDto>.Failed($"Another product with SKU '{dto.SKU}' already exists.");
            }

            var product = await _unitOfWork.Products.GetByIdAsync(dto.Id);
            if (product == null)
            {
                return ServiceResult<ProductDto>.Failed($"Product with ID {dto.Id} was not found.");
            }

            product.Name = dto.Name;
            product.SKU = dto.SKU;
            product.Barcode = string.IsNullOrWhiteSpace(dto.Barcode) ? dto.SKU : dto.Barcode;
            product.Description = dto.Description;
            product.CategoryId = dto.CategoryId;
            product.BrandId = dto.BrandId;
            product.SupplierId = dto.SupplierId;
            product.CostPrice = dto.CostPrice;
            product.SellingPrice = dto.SellingPrice;
            product.CurrentStock = dto.CurrentStock;
            product.ReorderLevel = dto.ReorderLevel;

            if (dto.RowVersion != null)
            {
                _unitOfWork.Products.SetOriginalValue(product, nameof(Product.RowVersion), dto.RowVersion);
                product.RowVersion = dto.RowVersion;
            }

            _unitOfWork.Products.Update(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);

            return ServiceResult<ProductDto>.Succeeded(MapToDto(product));
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult<ProductDto>.Failed("The product was updated or deleted by another user. Please refresh and try again.");
        }
        catch (Exception ex)
        {
            return ServiceResult<ProductDto>.Failed($"Error saving product: {ex.Message}");
        }
    }

    public async Task<ServiceResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default)
    {
        try
        {
            var product = await _unitOfWork.Products.GetByIdAsync(id);
            if (product == null)
            {
                return ServiceResult.Failed($"Product with ID {id} was not found.");
            }

            _unitOfWork.Products.Delete(product);
            await _unitOfWork.SaveChangesAsync(cancellationToken);
            return ServiceResult.Succeeded();
        }
        catch (DbUpdateConcurrencyException)
        {
            return ServiceResult.Failed("The product was updated or deleted by another user. Please refresh and try again.");
        }
        catch (Exception ex)
        {
            return ServiceResult.Failed($"Error deleting product: {ex.Message}");
        }
    }

    public async Task<IEnumerable<ProductDto>> SearchProductsAsync(string query, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(query))
        {
            return await GetAllProductsAsync(cancellationToken);
        }

        var q = query.Trim().ToLowerInvariant();
        var products = await _unitOfWork.Products.FindAsync(p =>
            p.Name.ToLower().Contains(q) ||
            p.SKU.ToLower().Contains(q) ||
            p.Barcode.ToLower().Contains(q));

        return products.Select(MapToDto).ToList();
    }

    public async Task<IEnumerable<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Categories.GetAllAsync();
    }

    public async Task<IEnumerable<Brand>> GetBrandsAsync(CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Brands.GetAllAsync();
    }

    public async Task<IEnumerable<Supplier>> GetSuppliersAsync(CancellationToken cancellationToken = default)
    {
        return await _unitOfWork.Suppliers.GetAllAsync();
    }

    private static ProductDto MapToDto(Product p)
    {
        return new ProductDto
        {
            Id = p.Id,
            Name = p.Name,
            SKU = p.SKU,
            Barcode = p.Barcode,
            Description = p.Description,
            CategoryId = p.CategoryId,
            CategoryName = p.Category?.Name,
            BrandId = p.BrandId,
            BrandName = p.Brand?.Name,
            SupplierId = p.SupplierId,
            SupplierName = p.Supplier?.CompanyName,
            CostPrice = p.CostPrice,
            SellingPrice = p.SellingPrice,
            CurrentStock = p.CurrentStock,
            ReorderLevel = p.ReorderLevel,
            RowVersion = p.RowVersion
        };
    }
}
