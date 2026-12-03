using InventoryPOS.Domain.Entities;
using InventoryPOS.Shared.DTOs;

namespace InventoryPOS.Application.Interfaces;

public interface IProductService
{
    Task<IEnumerable<ProductDto>> GetAllProductsAsync(CancellationToken cancellationToken = default);
    Task<ProductDto?> GetProductByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ProductDto?> GetProductByBarcodeAsync(string barcode, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> CreateProductAsync(CreateProductDto dto, CancellationToken cancellationToken = default);
    Task<ServiceResult<ProductDto>> UpdateProductAsync(UpdateProductDto dto, CancellationToken cancellationToken = default);
    Task<ServiceResult> DeleteProductAsync(int id, CancellationToken cancellationToken = default);
    Task<IEnumerable<ProductDto>> SearchProductsAsync(string query, CancellationToken cancellationToken = default);
    Task<IEnumerable<Category>> GetCategoriesAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Brand>> GetBrandsAsync(CancellationToken cancellationToken = default);
    Task<IEnumerable<Supplier>> GetSuppliersAsync(CancellationToken cancellationToken = default);
}
